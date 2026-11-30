import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocation } from 'react-router-dom';
import {
  AlertOctagon,
  AlertTriangle,
  Ban,
  CheckCircle2,
  History,
  Minus,
  Plus,
  Printer,
  ShoppingCart,
  Trash2,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDateTime,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateDocumentStatus,
  translatePaymentMethod,
  type CustomerTier,
  type DocumentStatus,
  type PaymentMethod,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { cn } from '../../lib/cn';

interface DrugDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
  isPrescriptionOnly: boolean;
}

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  allergyHistory: string | null;
  memberTier: CustomerTier;
  loyaltyPoints: number;
}

interface PrescriptionDto {
  id: number;
  prescriptionCode: string;
  prescribingDoctor: string;
  items: { drugId: number; prescribedQuantity: number; dosage: string; usageInstructions?: string | null }[];
}

interface DiscountStrategyOption {
  code: string;
  displayName: string;
}

interface DiscountPreviewDto {
  strategyCode: string;
  strategyDisplayName: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  estimatedPoints: number;
}

interface ClinicalSafetyDto {
  hasCritical: boolean;
  hasWarnings: boolean;
  warnings: {
    severity: 'Info' | 'Warning' | 'Critical';
    category: string;
    title: string;
    detail: string;
    recommendation: string;
  }[];
}

interface InvoiceDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  prescriptionId: number | null;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  paymentMethod: PaymentMethod;
  status: DocumentStatus;
  notes: string | null;
  items: {
    drugId: number;
    batchId: number;
    quantity: number;
    historicalUnitPrice: number;
    historicalCostPrice: number;
  }[];
}

interface CompleteSaleResultDto {
  invoice: InvoiceDto;
  pointsEarned: number;
  previousTier: CustomerTier | null;
  currentTier: CustomerTier | null;
}

interface CartLine {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  unitPrice: number;
  quantity: number;
  maxStock: number;
  isRx: boolean;
}

interface ExchangeLocationState {
  exchangeCustomerId?: number | null;
  exchangeNote?: string;
  replacementDrugId?: number | null;
  replacementQuantity?: number;
}

const QUICK_CASH_VALUES = [50000, 100000, 200000, 500000];

export function PosCheckoutPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const { refreshNow } = useAlertStream();
  const qc = useQueryClient();
  const location = useLocation();

  const [tab, setTab] = useState<'pos' | 'history'>('pos');
  const [drugSearch, setDrugSearch] = useState('');
  const [invoiceCode, setInvoiceCode] = useState(`HD-${Date.now().toString().slice(-6)}`);
  const [customerId, setCustomerId] = useState<number>(0);
  const [prescriptionId, setPrescriptionId] = useState<number>(0);
  const [strategyCode, setStrategyCode] = useState<string>('NONE');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [notes, setNotes] = useState('');
  const [cashTendered, setCashTendered] = useState<number>(0);
  const [cart, setCart] = useState<CartLine[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [completedReceipt, setCompletedReceipt] = useState<CompleteSaleResultDto | null>(null);

  const { data: drugs = [] } = useQuery({
    queryKey: ['pos-drugs'],
    queryFn: () => apiGet<DrugDto[]>('/api/catalog/drugs'),
  });

  const { data: customers = [] } = useQuery({
    queryKey: ['pos-customers'],
    queryFn: () => apiGet<CustomerDto[]>('/api/customers'),
  });

  const { data: strategies = [] } = useQuery({
    queryKey: ['pos-discount-strategies'],
    queryFn: () => apiGet<DiscountStrategyOption[]>('/api/sales/discount-strategies'),
  });

  const { data: pendingRxList = [] } = useQuery({
    queryKey: ['pos-valid-rx', customerId],
    enabled: customerId > 0,
    queryFn: () => apiGet<PrescriptionDto[]>(`/api/prescriptions/valid-pending?customerId=${customerId}`),
  });

  const { data: invoices = [], isLoading: loadingInvoices } = useQuery({
    queryKey: ['pos-invoices'],
    queryFn: () => {
      const from = toIsoDateInput(addDays(new Date(), -90));
      const to = toIsoDateInput(new Date());
      return apiGet<InvoiceDto[]>(`/api/sales/invoices?fromDate=${from}&toDate=${to}`);
    },
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);

  // Apply prefill state if navigated from ReturnExchangePage
  useEffect(() => {
    const state = location.state as ExchangeLocationState | null;
    if (!state || drugs.length === 0) return;

    if (state.exchangeCustomerId) setCustomerId(state.exchangeCustomerId);
    if (state.exchangeNote) setNotes(state.exchangeNote);
    if (state.replacementDrugId) {
      const d = drugMap.get(state.replacementDrugId);
      if (d) {
        setCart([
          {
            drugId: d.drugId,
            drugCode: d.drugCode,
            drugName: d.drugName,
            activeIngredient: d.activeIngredient,
            unit: d.unit,
            unitPrice: d.listPrice,
            quantity: Math.max(1, state.replacementQuantity || 1),
            maxStock: d.totalAvailableStock,
            isRx: d.isPrescriptionOnly,
          },
        ]);
      }
    }
    window.history.replaceState({}, document.title);
  }, [location.state, drugs.length, drugMap]);

  const filteredDrugs = useMemo(() => {
    const q = drugSearch.trim().toLowerCase();
    if (!q) return drugs.slice(0, 12);
    return drugs
      .filter(
        (d) =>
          d.drugCode.toLowerCase().includes(q) ||
          d.drugName.toLowerCase().includes(q) ||
          d.activeIngredient.toLowerCase().includes(q)
      )
      .slice(0, 12);
  }, [drugs, drugSearch]);

  const subtotal = useMemo(() => cart.reduce((s, l) => s + l.quantity * l.unitPrice, 0), [cart]);

  // Live Discount Preview
  const { data: discountPreview } = useQuery({
    queryKey: ['pos-preview-discount', subtotal, strategyCode, customerId],
    queryFn: () =>
      apiPost<DiscountPreviewDto>('/api/sales/preview-discount', {
        subtotal,
        strategyCode,
        customerId: customerId > 0 ? customerId : null,
      }),
    enabled: subtotal > 0,
  });

  // Live Clinical Safety Advisor (BR07+ / BR11)
  const cartDrugIds = useMemo(() => cart.map((c) => c.drugId), [cart]);
  const { data: safetyReport } = useQuery({
    queryKey: ['pos-clinical-safety', cartDrugIds, customerId],
    queryFn: () =>
      apiPost<ClinicalSafetyDto>('/api/sales/clinical-safety', {
        drugIds: cartDrugIds,
        customerId: customerId > 0 ? customerId : null,
      }),
    enabled: cartDrugIds.length > 0,
  });

  const finalTotal = subtotal > 0 ? (discountPreview?.totalAmount ?? subtotal) : 0;
  const discountAmount = subtotal > 0 ? (discountPreview?.discountAmount ?? 0) : 0;
  const estimatedPoints = subtotal > 0 && customerId > 0 ? (discountPreview?.estimatedPoints ?? 0) : 0;
  const changeAmount = Math.max(0, cashTendered - finalTotal);

  const addDrugToCart = (d: DrugDto) => {
    setError(null);
    setCart((prev) => {
      const existing = prev.find((l) => l.drugId === d.drugId);
      if (existing) {
        return prev.map((l) => (l.drugId === d.drugId ? { ...l, quantity: l.quantity + 1 } : l));
      }
      return [
        ...prev,
        {
          drugId: d.drugId,
          drugCode: d.drugCode,
          drugName: d.drugName,
          activeIngredient: d.activeIngredient,
          unit: d.unit,
          unitPrice: d.listPrice,
          quantity: 1,
          maxStock: d.totalAvailableStock,
          isRx: d.isPrescriptionOnly,
        },
      ];
    });
  };

  const handleSelectPrescription = (rxId: number) => {
    setPrescriptionId(rxId);
    const rx = pendingRxList.find((r) => r.id === rxId);
    if (!rx) return;
    const nextCart: CartLine[] = [];
    for (const item of rx.items) {
      const d = drugMap.get(item.drugId);
      if (d) {
        nextCart.push({
          drugId: d.drugId,
          drugCode: d.drugCode,
          drugName: d.drugName,
          activeIngredient: d.activeIngredient,
          unit: d.unit,
          unitPrice: d.listPrice,
          quantity: item.prescribedQuantity,
          maxStock: d.totalAvailableStock,
          isRx: d.isPrescriptionOnly,
        });
      }
    }
    setCart(nextCart);
    toast.info(`Đã nạp ${nextCart.length} thuốc từ đơn ${rx.prescriptionCode}.`);
  };

  const checkoutMutation = useMutation({
    mutationFn: async () => {
      if (!invoiceCode.trim()) throw new Error('Mã hóa đơn không được để trống.');
      if (cart.length === 0) throw new Error('Giỏ hàng đang trống.');

      return apiPost<CompleteSaleResultDto>('/api/sales/invoices', {
        invoiceCode: invoiceCode.trim(),
        items: cart.map((c) => ({ drugId: c.drugId, quantity: c.quantity })),
        customerId: customerId > 0 ? customerId : null,
        prescriptionId: prescriptionId > 0 ? prescriptionId : null,
        discountStrategyCode: strategyCode,
        paymentMethod,
        notes: notes.trim() || null,
      });
    },
    onSuccess: (res) => {
      toast.success(`Thanh toán thành công hóa đơn ${res.invoice.invoiceCode}!`);
      setCompletedReceipt(res);
      setCart([]);
      setPrescriptionId(0);
      setNotes('');
      setCashTendered(0);
      setInvoiceCode(`HD-${Date.now().toString().slice(-6)}`);
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      refreshNow();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi thanh toán.'),
  });

  const cancelInvoiceMutation = useMutation({
    mutationFn: (id: number) => {
      const reason = window.prompt('Nhập lý do hủy hóa đơn (Admin ≤ 24h):');
      if (!reason || !reason.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost(`/api/sales/invoices/${id}/cancel`, { reason: reason.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy hóa đơn và hoàn tồn kho FEFO.');
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      refreshNow();
    },
    onError: (e) => {
      if (e instanceof Error && e.message === 'CANCELLED_PROMPT') return;
      toast.error(e instanceof ApiError ? e.message : 'Không thể hủy hóa đơn.');
    },
  });

  const historyCols: DataTableColumn<InvoiceDto>[] = [
    { key: 'code', header: 'Mã Hóa Đơn', render: (i) => <span className="font-mono-data font-bold text-primary">{i.invoiceCode}</span> },
    { key: 'date', header: 'Thời gian', render: (i) => <span className="font-mono-data text-xs">{formatDateTime(i.documentDate)}</span> },
    {
      key: 'channel',
      header: 'Kênh',
      render: (i) => <StatusBadge label={i.prescriptionId ? 'Đơn Rx' : 'Bán lẻ OTC'} tone={i.prescriptionId ? 'warning' : 'safe'} />,
    },
    { key: 'pay', header: 'Thanh toán', render: (i) => <span className="text-xs">{translatePaymentMethod(i.paymentMethod)}</span> },
    { key: 'total', header: 'Tổng tiền', align: 'right', render: (i) => <span className="font-mono-data font-bold">{formatVnd(i.totalAmount)}</span> },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (i) => (
        <StatusBadge
          label={translateDocumentStatus(i.status)}
          tone={i.status === 'Completed' ? 'safe' : i.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (i) =>
        isAdmin && i.status === 'Completed' ? (
          <button
            type="button"
            onClick={() => cancelInvoiceMutation.mutate(i.id)}
            className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer"
          >
            <Ban className="w-3.5 h-3.5" /> Hủy 24h
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Bán thuốc POS &amp; Hóa đơn [Master-Detail #4]</h2>
          <p className="text-xs text-outline">Xuất kho FEFO qua PharmacyCheckoutFacade, cảnh báo lâm sàng BR07+/BR11 &amp; Strategy chiết khấu động (BFD 4.2)</p>
        </div>
        <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
          <button
            type="button"
            onClick={() => setTab('pos')}
            className={cn(
              'inline-flex items-center gap-1.5 px-4 py-1.5 rounded-lg text-xs font-semibold cursor-pointer',
              tab === 'pos' ? 'bg-primary text-white' : 'text-on-surface-variant'
            )}
          >
            <ShoppingCart className="w-3.5 h-3.5" /> Quầy POS
          </button>
          <button
            type="button"
            onClick={() => setTab('history')}
            className={cn(
              'inline-flex items-center gap-1.5 px-4 py-1.5 rounded-lg text-xs font-semibold cursor-pointer',
              tab === 'history' ? 'bg-primary text-white' : 'text-on-surface-variant'
            )}
          >
            <History className="w-3.5 h-3.5" /> Lịch sử Hóa đơn ({invoices.length})
          </button>
        </div>
      </div>

      {tab === 'pos' ? (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          {/* Left: Drug Picker & Cart */}
          <div className="lg:col-span-7 space-y-4">
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 space-y-3">
              <input
                type="text"
                value={drugSearch}
                onChange={(e) => setDrugSearch(e.target.value)}
                placeholder="Tìm nhanh thuốc theo mã, tên biệt dược, hoạt chất để thêm vào giỏ..."
                className="w-full h-10 px-3.5 rounded-lg border border-input-border bg-surface-low/40 text-sm outline-none focus:border-primary focus:bg-surface-lowest"
              />
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 max-h-56 overflow-y-auto pr-1">
                {filteredDrugs.map((d) => (
                  <button
                    key={d.drugId}
                    type="button"
                    disabled={d.totalAvailableStock <= 0}
                    onClick={() => addDrugToCart(d)}
                    className="p-2.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:bg-surface-low/50 text-left transition-colors flex items-center justify-between gap-2 cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
                  >
                    <div className="min-w-0">
                      <div className="flex items-center gap-1.5">
                        <span className="text-xs font-bold text-on-surface truncate">{d.drugName}</span>
                        {d.isPrescriptionOnly && <StatusBadge label="Rx" tone="danger" />}
                      </div>
                      <div className="text-[11px] text-outline truncate">{d.activeIngredient} • Tồn: {d.totalAvailableStock} {d.unit}</div>
                    </div>
                    <span className="font-mono-data text-xs font-bold text-primary shrink-0">{formatVnd(d.listPrice)}</span>
                  </button>
                ))}
              </div>
            </div>

            {/* Cart Table */}
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
              <div className="px-4 py-3 border-b border-surface-container flex items-center justify-between">
                <h3 className="font-headline text-sm font-bold">Giỏ hàng xuất kho FEFO ({cart.length} mặt hàng)</h3>
                {cart.length > 0 && (
                  <button type="button" onClick={() => setCart([])} className="text-xs text-error font-semibold hover:underline cursor-pointer">
                    Xóa giỏ
                  </button>
                )}
              </div>
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px] border-b border-border-hairline">
                    <th className="py-2.5 px-3">Thuốc</th>
                    <th className="py-2.5 px-3 text-right">Đơn giá</th>
                    <th className="py-2.5 px-3 text-center">Số lượng</th>
                    <th className="py-2.5 px-3 text-right">Thành tiền</th>
                    <th className="py-2.5 px-2" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {cart.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="py-10 text-center text-outline">
                        Chọn thuốc từ danh sách phía trên hoặc nạp từ Đơn thuốc Rx.
                      </td>
                    </tr>
                  ) : (
                    cart.map((c) => (
                      <tr key={c.drugId}>
                        <td className="py-2.5 px-3">
                          <div className="font-semibold text-on-surface">{c.drugName}</div>
                          <div className="text-[10px] text-outline">{c.activeIngredient} • Tồn: {c.maxStock}</div>
                        </td>
                        <td className="py-2.5 px-3 text-right font-mono-data">{formatVnd(c.unitPrice)}</td>
                        <td className="py-2.5 px-3">
                          <div className="inline-flex items-center justify-center gap-1 w-full">
                            <button
                              type="button"
                              onClick={() =>
                                setCart((p) =>
                                  p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: Math.max(1, x.quantity - 1) } : x))
                                )
                              }
                              className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer"
                            >
                              <Minus className="w-3 h-3" />
                            </button>
                            <input
                              type="number"
                              min={1}
                              value={c.quantity}
                              onChange={(e) => {
                                const q = Math.max(1, Number(e.target.value));
                                setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: q } : x)));
                              }}
                              className="w-12 h-6 text-center rounded border border-input-border font-mono-data font-bold"
                            />
                            <button
                              type="button"
                              onClick={() =>
                                setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: x.quantity + 1 } : x)))
                              }
                              className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer"
                            >
                              <Plus className="w-3 h-3" />
                            </button>
                          </div>
                        </td>
                        <td className="py-2.5 px-3 text-right font-mono-data font-bold text-primary">
                          {formatVnd(c.quantity * c.unitPrice)}
                        </td>
                        <td className="py-2.5 px-2 text-center">
                          <button
                            type="button"
                            onClick={() => setCart((p) => p.filter((x) => x.drugId !== c.drugId))}
                            className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                          >
                            <Trash2 className="w-3.5 h-3.5" />
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>

          {/* Right: Sticky Billing & Clinical Safety Panel */}
          <div className="lg:col-span-5 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 sticky top-20">
            <FormErrorBanner message={error} />

            {/* Clinical Safety Advisor Realtime Banner */}
            {safetyReport && safetyReport.hasWarnings && safetyReport.warnings.length > 0 && (
              <div className="space-y-2">
                {safetyReport.warnings.map((w, idx) => (
                  <div
                    key={idx}
                    className={cn(
                      'p-3 rounded-xl border text-xs flex items-start gap-2',
                      w.severity === 'Critical'
                        ? 'bg-error-container/60 border-rose-300 text-on-error-container'
                        : w.severity === 'Warning'
                          ? 'bg-warning-soft border-warning-border text-warning-text'
                          : 'bg-surface-low border-border-hairline text-on-surface-variant'
                    )}
                  >
                    {w.severity === 'Critical' ? (
                      <AlertOctagon className="w-4 h-4 shrink-0 mt-0.5 text-error" />
                    ) : (
                      <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5 text-warning" />
                    )}
                    <div>
                      <div className="font-bold">[{w.category}] {w.title}</div>
                      <div className="mt-0.5">{w.detail}</div>
                      {w.recommendation && <div className="mt-1 font-medium opacity-90">Khuyến nghị: {w.recommendation}</div>}
                    </div>
                  </div>
                ))}
              </div>
            )}

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Mã hóa đơn *</label>
                <input
                  type="text"
                  value={invoiceCode}
                  onChange={(e) => setInvoiceCode(e.target.value)}
                  className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Phương thức TT</label>
                <select
                  value={paymentMethod}
                  onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}
                  className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
                >
                  <option value="Cash">Tiền mặt</option>
                  <option value="BankTransfer">Chuyển khoản</option>
                  <option value="Card">Thẻ POS</option>
                </select>
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Khách hàng (Dị ứng &amp; Tích điểm)</label>
              <select
                value={customerId}
                onChange={(e) => {
                  setCustomerId(Number(e.target.value));
                  setPrescriptionId(0);
                }}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                <option value={0}>-- Khách vãng lai --</option>
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.customerCode} - {c.fullName} ({c.memberTier}) {c.allergyHistory ? `⚠ Dị ứng: ${c.allergyHistory}` : ''}
                  </option>
                ))}
              </select>
            </div>

            {customerId > 0 && (
              <div>
                <label className="block text-[11px] font-semibold mb-1">Đơn thuốc Rx Pending (còn hạn 5 ngày)</label>
                <select
                  value={prescriptionId}
                  onChange={(e) => handleSelectPrescription(Number(e.target.value))}
                  className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
                >
                  <option value={0}>-- Không gắn đơn Rx (Bán OTC) --</option>
                  {pendingRxList.map((rx) => (
                    <option key={rx.id} value={rx.id}>
                      {rx.prescriptionCode} — BS. {rx.prescribingDoctor}
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div>
              <label className="block text-[11px] font-semibold mb-1">Chiến lược Chiết khấu / CTKM (Live OCP)</label>
              <select
                value={strategyCode}
                onChange={(e) => setStrategyCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                {strategies.map((s) => (
                  <option key={s.code} value={s.code}>
                    {s.displayName} ({s.code})
                  </option>
                ))}
              </select>
            </div>

            {/* Totals Card */}
            <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1.5">
              <div className="flex justify-between text-xs text-on-surface-variant">
                <span>Tạm tính:</span>
                <span className="font-mono-data font-semibold">{formatVnd(subtotal)}</span>
              </div>
              <div className="flex justify-between text-xs text-tertiary">
                <span>Chiết khấu ({discountPreview?.strategyCode || strategyCode}):</span>
                <span className="font-mono-data font-semibold">-{formatVnd(discountAmount)}</span>
              </div>
              <div className="pt-1.5 border-t border-dashed border-emerald-300 flex items-baseline justify-between">
                <span className="text-xs font-bold text-on-surface uppercase">Tổng thanh toán:</span>
                <span className="font-mono-data text-[22px] font-bold text-primary">{formatVnd(finalTotal)}</span>
              </div>
              {estimatedPoints > 0 && (
                <div className="flex justify-between text-[11px] text-primary">
                  <span>Điểm tích lũy dự kiến (BR10):</span>
                  <span className="font-mono-data font-semibold">+{formatNumber(estimatedPoints)} điểm</span>
                </div>
              )}
            </div>

            {/* Quick Cash Tender Buttons */}
            {paymentMethod === 'Cash' && (
              <div className="space-y-2">
                <div className="flex items-center justify-between text-[11px] font-semibold text-on-surface-variant">
                  <span>Tiền khách đưa nhanh:</span>
                  <span className="font-mono-data text-primary">Thối lại: {formatVnd(changeAmount)}</span>
                </div>
                <div className="grid grid-cols-5 gap-1.5">
                  {QUICK_CASH_VALUES.map((val) => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => setCashTendered(val)}
                      className="h-7 rounded border border-input-border bg-surface-low text-[11px] font-mono-data font-semibold hover:border-primary cursor-pointer"
                    >
                      {(val / 1000).toLocaleString()}k
                    </button>
                  ))}
                  <button
                    type="button"
                    onClick={() => setCashTendered(finalTotal)}
                    className="h-7 rounded border border-primary/40 bg-secondary-fixed/50 text-[11px] font-semibold text-on-secondary-fixed cursor-pointer"
                  >
                    Vừa đủ
                  </button>
                </div>
              </div>
            )}

            <input
              type="text"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Ghi chú hóa đơn..."
              className="w-full h-9 px-2.5 rounded border border-input-border text-xs"
            />

            <button
              type="button"
              disabled={checkoutMutation.isPending || cart.length === 0}
              onClick={() => checkoutMutation.mutate()}
              className="w-full h-10 rounded-lg bg-primary hover:bg-primary-container text-white text-sm font-bold shadow-sm cursor-pointer disabled:opacity-50"
            >
              {checkoutMutation.isPending ? 'Đang xuất kho FEFO...' : 'Thanh toán & Xuất kho FEFO'}
            </button>
          </div>
        </div>
      ) : (
        <DataTable columns={historyCols} data={invoices} rowKey={(i) => i.id} loading={loadingInvoices} />
      )}

      {/* Printable Receipt Modal */}
      <Modal
        open={Boolean(completedReceipt)}
        onClose={() => setCompletedReceipt(null)}
        title="Hóa đơn Thanh toán Thành công"
        subtitle="Đã hoàn tất xuất kho FEFO và ghi nhận doanh thu."
        maxWidthClass="max-w-lg"
      >
        {completedReceipt && (
          <div className="space-y-4">
            <div id="pos-print-receipt" className="p-4 border border-border-hairline rounded-lg space-y-3 text-xs bg-white">
              <div className="text-center border-b border-dashed border-outline-variant pb-2">
                <div className="font-headline text-base font-bold text-primary">PHARMCARE PRO — NHÀ THUỐC GPP</div>
                <div className="text-[11px] text-outline">Chi nhánh Trung tâm - Hà Nội</div>
                <div className="font-mono-data font-bold mt-1">HÓA ĐƠN: {completedReceipt.invoice.invoiceCode}</div>
                <div className="text-[11px] text-outline">{formatDateTime(completedReceipt.invoice.documentDate)}</div>
              </div>

              <table className="w-full text-left text-xs">
                <thead>
                  <tr className="border-b border-surface-container text-outline">
                    <th className="py-1">Thuốc / Lô FEFO</th>
                    <th className="py-1 text-right">SL</th>
                    <th className="py-1 text-right">Thành tiền</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {completedReceipt.invoice.items.map((it, idx) => (
                    <tr key={idx}>
                      <td className="py-1.5">
                        <div className="font-semibold">{drugMap.get(it.drugId)?.drugName || `Thuốc #${it.drugId}`}</div>
                        <div className="font-mono-data text-[10px] text-outline">Lô #{it.batchId} • {formatVnd(it.historicalUnitPrice)}</div>
                      </td>
                      <td className="py-1.5 text-right font-mono-data">{formatNumber(it.quantity)}</td>
                      <td className="py-1.5 text-right font-mono-data font-bold">
                        {formatVnd(it.quantity * it.historicalUnitPrice)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>

              <div className="border-t border-dashed border-outline-variant pt-2 space-y-1">
                <div className="flex justify-between">
                  <span>Tạm tính:</span>
                  <span className="font-mono-data">{formatVnd(completedReceipt.invoice.subtotal)}</span>
                </div>
                <div className="flex justify-between text-tertiary">
                  <span>Chiết khấu:</span>
                  <span className="font-mono-data">-{formatVnd(completedReceipt.invoice.discountAmount)}</span>
                </div>
                <div className="flex justify-between font-bold text-sm">
                  <span>TỔNG CỘNG:</span>
                  <span className="font-mono-data text-primary">{formatVnd(completedReceipt.invoice.totalAmount)}</span>
                </div>
                {completedReceipt.pointsEarned > 0 && (
                  <div className="text-[11px] text-primary pt-1 flex items-center gap-1">
                    <CheckCircle2 className="w-3.5 h-3.5" />
                    <span>Khách hàng được cộng +{completedReceipt.pointsEarned} điểm (Hạng: {completedReceipt.currentTier})</span>
                  </div>
                )}
              </div>
            </div>

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => window.print()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <Printer className="w-4 h-4" /> In hóa đơn
              </button>
              <button
                type="button"
                onClick={() => setCompletedReceipt(null)}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
