import { useEffect, useMemo, useState, type CSSProperties } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Ban, Building2, CheckCircle2, CreditCard, Plus, Printer, Receipt, RefreshCw, Search, Wallet } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { formatDateTime, formatNumber, formatVnd, toIsoDateInput, translateDocumentStatus, translatePaymentMethod, type DocumentStatus, type PaymentMethod } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { Modal } from '../../components/ui/Modal';
import { NumberInput } from '../../components/ui/NumberInput';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useAuth } from '../../context/AuthContext';
import { printDebtPaymentVoucher } from './components/debtPaymentPrint';

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  taxCode?: string | null;
  phoneNumber?: string | null;
  address?: string | null;
  contactPerson?: string | null;
  currentDebt: number;
  isActive: boolean;
}

interface DebtPaymentDto {
  id: number;
  paymentCode: string;
  supplierId: number;
  paymentDate: string;
  paymentAmount: number;
  paymentMethod: PaymentMethod;
  referenceNumber: string | null;
  status: DocumentStatus;
  notes: string | null;
}

export function SupplierDebtPaymentPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();
  const [searchParams, setSearchParams] = useSearchParams();

  const [filterKeyword, setFilterKeyword] = useState('');
  const [filterSupplierId, setFilterSupplierId] = useState<string>('');
  const [filterStatus, setFilterStatus] = useState<string>('');
  const [detailModalOpen, setDetailModalOpen] = useState(false);
  const [selectedPayment, setSelectedPayment] = useState<DebtPaymentDto | null>(null);

  const [supplierId, setSupplierId] = useState<number>(0);
  const [paymentCode, setPaymentCode] = useState(`PCN-${Date.now().toString().slice(-6)}`);
  const [paymentAmount, setPaymentAmount] = useState<number>(0);
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('BankTransfer');
  const [referenceNumber, setReferenceNumber] = useState('');
  const [notes, setNotes] = useState('');
  const [paymentDate, setPaymentDate] = useState(toIsoDateInput(new Date()));
  const [error, setError] = useState<string | null>(null);

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers', '', false],
    queryFn: () => apiGet<SupplierDto[]>('/api/catalog/suppliers'),
  });

  useEffect(() => {
    const param = searchParams.get('supplierId');
    if (!param || suppliers.length === 0) return;
    const targetId = Number(param);
    const target = suppliers.find((s) => s.id === targetId);
    if (target && target.currentDebt > 0) {
      setSelectedPayment(null);
      setSupplierId(target.id);
      setPaymentCode(`PCN-${Date.now().toString().slice(-6)}`);
      setPaymentAmount(target.currentDebt);
      setPaymentMethod('BankTransfer');
      setReferenceNumber('');
      setNotes('');
      setPaymentDate(toIsoDateInput(new Date()));
      setError(null);
      setDetailModalOpen(true);
    }
    setSearchParams({}, { replace: true });
  }, [searchParams, suppliers, setSearchParams]);

  const { data: payments = [], isLoading } = useQuery({
    queryKey: ['debt-payments'],
    queryFn: () => apiGet<DebtPaymentDto[]>('/api/debt-payments'),
  });

  const selectedSupplier = suppliers.find((s) => s.id === supplierId);
  const supplierNameMap = useMemo(
    () => new Map(suppliers.map((s) => [s.id, s.supplierName])),
    [suppliers]
  );

  const filteredPayments = useMemo(() => {
    const q = filterKeyword.trim().toLowerCase();
    return payments.filter((p) => {
      if (filterSupplierId && p.supplierId !== Number(filterSupplierId)) return false;
      if (filterStatus && p.status !== filterStatus) return false;
      if (!q) return true;
      const supName = (supplierNameMap.get(p.supplierId) || '').toLowerCase();
      return (
        p.paymentCode.toLowerCase().includes(q) ||
        supName.includes(q) ||
        (p.referenceNumber || '').toLowerCase().includes(q)
      );
    });
  }, [payments, filterKeyword, filterSupplierId, filterStatus, supplierNameMap]);

  // Compute summary metrics from already-loaded suppliers and filtered payments
  const summary = useMemo(() => {
    const totalOutstandingDebt = suppliers.reduce((sum, s) => sum + s.currentDebt, 0);
    const suppliersWithDebtCount = suppliers.filter((s) => s.currentDebt > 0).length;
    const completedPayments = filteredPayments.filter((p) => p.status === 'Completed');
    const completedTotal = completedPayments.reduce((sum, p) => sum + p.paymentAmount, 0);
    const cancelledCount = filteredPayments.filter((p) => p.status === 'Cancelled').length;
    return {
      totalOutstandingDebt,
      suppliersWithDebtCount,
      completedTotal,
      completedCount: completedPayments.length,
      cancelledCount,
    };
  }, [suppliers, filteredPayments]);

  const hasActiveFilter = Boolean(filterKeyword || filterSupplierId || filterStatus);

  const startNewPayment = () => {
    setSelectedPayment(null);
    setSupplierId(0);
    setPaymentCode(`PCN-${Date.now().toString().slice(-6)}`);
    setPaymentAmount(0);
    setPaymentMethod('BankTransfer');
    setReferenceNumber('');
    setNotes('');
    setPaymentDate(toIsoDateInput(new Date()));
    setError(null);
    setDetailModalOpen(true);
  };

  const payMutation = useMutation({
    mutationFn: async () => {
      const amt = Number(paymentAmount);
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (!paymentCode.trim()) throw new Error('Mã phiếu chi không được để trống.');
      if (Number.isNaN(amt) || amt <= 0) throw new Error('Số tiền chi trả phải lớn hơn 0.');
      if (selectedSupplier && amt > selectedSupplier.currentDebt) {
        throw new Error(`Số tiền chi vượt quá dư nợ hiện tại (${formatVnd(selectedSupplier.currentDebt)}).`);
      }

      return apiPost<DebtPaymentDto>('/api/debt-payments', {
        paymentCode: paymentCode.trim(),
        supplierId,
        paymentAmount: amt,
        paymentMethod,
        referenceNumber: referenceNumber.trim() || null,
        notes: notes.trim() || null,
        paymentDate,
      });
    },
    onSuccess: () => {
      toast.success('Thanh toán công nợ NCC thành công.');
      setPaymentCode(`PCN-${Date.now().toString().slice(-6)}`);
      setPaymentAmount(0);
      setReferenceNumber('');
      setNotes('');
      setDetailModalOpen(false);
      qc.invalidateQueries({ queryKey: ['debt-payments'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers-all'] });
      qc.invalidateQueries({ queryKey: ['report-bc02'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err) => setError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi thanh toán công nợ.'),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => {
      const reason = window.prompt('Nhập lý do hủy phiếu thanh toán công nợ (Admin ≤ 24h):');
      if (!reason || !reason.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost(`/api/debt-payments/${id}/cancel`, { reason: reason.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu thanh toán và hoàn lại công nợ NCC.');
      setDetailModalOpen(false);
      qc.invalidateQueries({ queryKey: ['debt-payments'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers-all'] });
      qc.invalidateQueries({ queryKey: ['report-bc02'] });
    },
    onError: (err) => {
      if (err instanceof Error && err.message === 'CANCELLED_PROMPT') return;
      toast.error(err instanceof ApiError ? err.message : 'Không thể hủy phiếu thanh toán.');
    },
  });

  const columns: DataTableColumn<DebtPaymentDto>[] = [
    {
      key: 'code',
      header: 'Mã Phiếu Chi',
      filterValue: (r) => r.paymentCode,
      filterPlaceholder: 'Tìm mã phiếu chi...',
      render: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.paymentCode}</span>,
    },
    {
      key: 'supplier',
      header: 'Nhà cung cấp',
      filterValue: (r) => supplierNameMap.get(r.supplierId) || `NCC #${r.supplierId}`,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => <span className="font-medium text-xs text-on-surface">{supplierNameMap.get(r.supplierId) || `NCC #${r.supplierId}`}</span>,
    },
    {
      key: 'date',
      header: 'Ngày thanh toán',
      filterValue: (r) => formatDateTime(r.paymentDate),
      filterPlaceholder: 'Tìm ngày thanh toán...',
      render: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{formatDateTime(r.paymentDate)}</span>,
    },
    {
      key: 'method',
      header: 'Hình thức / Tham chiếu',
      filterValue: (r) => `${translatePaymentMethod(r.paymentMethod)} ${r.referenceNumber ?? ''}`.trim(),
      filterPlaceholder: 'Tìm hình thức, UNC...',
      render: (r) => (
        <div className="text-xs">
          <div>{translatePaymentMethod(r.paymentMethod)}</div>
          {r.referenceNumber && <div className="font-mono-data text-[11px] text-outline">{r.referenceNumber}</div>}
        </div>
      ),
    },
    {
      key: 'amount',
      header: 'Số tiền chi (VNĐ)',
      align: 'right',
      render: (r) => <span className="font-mono-data font-bold text-on-surface whitespace-nowrap">{formatNumber(r.paymentAmount)}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      filterValue: (r) => translateDocumentStatus(r.status),
      filterPlaceholder: 'Tìm trạng thái...',
      render: (r) => (
        <StatusBadge
          label={translateDocumentStatus(r.status)}
          tone={r.status === 'Completed' ? 'safe' : r.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (r) => (
        <div className="inline-flex items-center gap-1.5">
          <button
            type="button"
            title="In phiếu chi công nợ"
            onClick={(e) => {
              e.stopPropagation();
              const matched = suppliers.find((s) => s.id === r.supplierId) ?? null;
              printDebtPaymentVoucher(r, matched);
            }}
            className="inline-flex items-center gap-1 px-2 py-1 rounded-md border border-border-hairline bg-surface-lowest text-on-surface text-xs font-semibold hover:border-primary hover:text-primary cursor-pointer transition-colors"
          >
            <Printer className="w-3.5 h-3.5" /> In
          </button>
          {isAdmin && r.status === 'Completed' && (
            <button
              type="button"
              onClick={(e) => {
                e.stopPropagation();
                cancelMutation.mutate(r.id);
              }}
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer transition-colors"
            >
              <Ban className="w-3.5 h-3.5" /> Hủy
            </button>
          )}
        </div>
      ),
    },
  ];

  const remainingAfterPayment = selectedSupplier ? selectedSupplier.currentDebt - paymentAmount : 0;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Thanh toán Công nợ Nhà cung cấp</h2>
          <p className="text-xs text-outline mt-0.5">
            Lập phiếu chi thanh toán công nợ NCC (PCN) và theo dõi lịch sử đối trừ
          </p>
        </div>
        <button
          type="button"
          onClick={startNewPayment}
          className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
        >
          <Plus className="w-4 h-4" /> Lập phiếu thanh toán
        </button>
      </div>

      <div
        className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <KpiCard
          title="Tổng dư nợ NCC hiện tại"
          valueText={formatVnd(summary.totalOutstandingDebt)}
          badgeText={summary.totalOutstandingDebt > 0 ? 'Chờ thanh toán' : 'Đã sạch nợ'}
          subText="Toàn bộ nhà cung cấp"
          tone={summary.totalOutstandingDebt > 0 ? 'danger' : 'success'}
          progressRatio={summary.totalOutstandingDebt > 0 ? 0.78 : 0.1}
          icon={<Wallet className="w-4 h-4" />}
        />
        <KpiCard
          title="NCC đang có công nợ"
          valueText={formatNumber(summary.suppliersWithDebtCount)}
          unitText={`/ ${suppliers.length} NCC`}
          badgeText={`${suppliers.length - summary.suppliersWithDebtCount} NCC không nợ`}
          tone={summary.suppliersWithDebtCount > 0 ? 'warning' : 'success'}
          progressRatio={suppliers.length > 0 ? summary.suppliersWithDebtCount / suppliers.length : 0.1}
          icon={<Building2 className="w-4 h-4" />}
        />
        <KpiCard
          title="Tổng đã chi (Hoàn tất)"
          valueText={formatVnd(summary.completedTotal)}
          badgeText={`${summary.completedCount} phiếu`}
          subText="Theo bộ lọc hiện tại"
          tone="success"
          progressRatio={summary.completedTotal > 0 ? 0.85 : 0.1}
          icon={<CheckCircle2 className="w-4 h-4" />}
        />
        <KpiCard
          title="Số phiếu chi"
          valueText={formatNumber(filteredPayments.length)}
          unitText="phiếu"
          badgeText={`Hoàn tất: ${summary.completedCount}`}
          subText={`Đã hủy: ${summary.cancelledCount}`}
          tone="primary"
          progressRatio={filteredPayments.length > 0 ? summary.completedCount / filteredPayments.length : 0.1}
          icon={<Receipt className="w-4 h-4" />}
        />
      </div>

      {/* Filters */}
      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline shadow-clinical space-y-2.5 animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="flex items-center justify-between gap-2">
          <span className="text-[11px] font-bold uppercase tracking-wider text-outline">Bộ lọc phiếu chi</span>
          <div className="flex items-center gap-3">
            {hasActiveFilter && (
              <button
                type="button"
                onClick={() => {
                  setFilterKeyword('');
                  setFilterSupplierId('');
                  setFilterStatus('');
                }}
                className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
              >
                <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
              </button>
            )}
            <span className="text-[11px] text-outline hidden sm:inline">
              Nhấp vào một phiếu chi để xem chi tiết
            </span>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2.5">
          <div className="relative flex-1 min-w-[220px] max-w-xs">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              value={filterKeyword}
              onChange={(e) => setFilterKeyword(e.target.value)}
              placeholder="Tìm mã phiếu chi, NCC, UNC..."
              className="w-full h-9 pl-8 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
          </div>
          <select
            value={filterSupplierId}
            onChange={(e) => setFilterSupplierId(e.target.value)}
            className="h-9 px-3 rounded-lg border border-input-border bg-surface-low/50 text-xs max-w-[240px] cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            <option value="">Tất cả nhà cung cấp</option>
            {suppliers.map((s) => (
              <option key={s.id} value={s.id}>
                {s.supplierName}
              </option>
            ))}
          </select>
          <select
            value={filterStatus}
            onChange={(e) => setFilterStatus(e.target.value)}
            className="h-9 px-3 rounded-lg border border-input-border bg-surface-low/50 text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            <option value="">Tất cả trạng thái</option>
            <option value="Completed">Hoàn tất</option>
            <option value="Cancelled">Đã hủy</option>
          </select>
        </div>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
      <DataTable
        columns={columns}
        data={filteredPayments}
        rowKey={(r) => r.id}
        loading={isLoading}
        onRowClick={(r) => {
          setSelectedPayment(r);
          setError(null);
          setDetailModalOpen(true);
        }}
        rowClassName={(r) => (selectedPayment?.id === r.id && detailModalOpen ? 'bg-secondary-fixed/25' : '')}
        pageSize={12}
        renderFooter={(rows) => {
          const completed = rows.filter((r) => r.status === 'Completed');
          const total = completed.reduce((sum, r) => sum + r.paymentAmount, 0);
          return (
            <tr>
              <td colSpan={4} className="py-3 px-4 font-bold text-on-surface">
                Tổng tiền chi (Trạng thái Hoàn tất: {completed.length} phiếu)
              </td>
              <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                {formatNumber(total)}
              </td>
              <td colSpan={2} className="py-3 px-4 text-xs text-outline">VNĐ</td>
            </tr>
          );
        }}
      />
      </div>

      <Modal
        open={detailModalOpen}
        onClose={() => setDetailModalOpen(false)}
        title={selectedPayment ? `Chi tiết Phiếu chi ${selectedPayment.paymentCode}` : 'Lập phiếu thanh toán công nợ'}
        maxWidthClass="max-w-xl"
      >
        {selectedPayment ? (
          <div className="space-y-4">
            <div className="rounded-xl bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest border border-teal-200/70 p-4 flex items-center justify-between gap-3">
              <div className="flex items-start gap-2.5">
                <div className="w-9 h-9 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
                  <CreditCard className="w-4 h-4" />
                </div>
                <div>
                  <div className="font-mono-data text-sm font-bold text-primary">{selectedPayment.paymentCode}</div>
                  <div className="mt-1">
                    <StatusBadge
                      label={translateDocumentStatus(selectedPayment.status)}
                      tone={selectedPayment.status === 'Completed' ? 'safe' : selectedPayment.status === 'Cancelled' ? 'danger' : 'mint'}
                    />
                  </div>
                </div>
              </div>
              <div className="text-right">
                <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Số tiền chi</div>
                <div className="font-mono-data text-xl font-bold text-primary leading-tight">
                  {formatVnd(selectedPayment.paymentAmount)}
                </div>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3 text-xs bg-surface-low p-4 rounded-xl border border-border-hairline">
              <div className="col-span-2">
                <span className="text-outline block text-[11px] mb-0.5">Nhà cung cấp</span>
                <span className="font-semibold text-on-surface text-sm">
                  {supplierNameMap.get(selectedPayment.supplierId) || `NCC #${selectedPayment.supplierId}`}
                </span>
              </div>
              <div>
                <span className="text-outline block text-[11px] mb-0.5">Ngày thanh toán</span>
                <span className="font-mono-data font-semibold text-on-surface">{formatDateTime(selectedPayment.paymentDate)}</span>
              </div>
              <div>
                <span className="text-outline block text-[11px] mb-0.5">Hình thức</span>
                <span className="font-medium text-on-surface">{translatePaymentMethod(selectedPayment.paymentMethod)}</span>
              </div>
              <div className="col-span-2">
                <span className="text-outline block text-[11px] mb-0.5">Số UNC / Tham chiếu</span>
                <span className="font-mono-data text-on-surface">{selectedPayment.referenceNumber || '—'}</span>
              </div>
              {selectedPayment.notes && (
                <div className="col-span-2 pt-2 border-t border-surface-container">
                  <span className="text-outline block text-[11px] mb-0.5">Ghi chú</span>
                  <span className="text-on-surface">{selectedPayment.notes}</span>
                </div>
              )}
            </div>

            <div className="flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-border-hairline">
              <button
                type="button"
                onClick={() => {
                  const matched = suppliers.find((s) => s.id === selectedPayment.supplierId) ?? null;
                  printDebtPaymentVoucher(selectedPayment, matched);
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-primary/40 bg-teal-50/70 text-primary text-xs font-semibold hover:bg-teal-100/70 cursor-pointer transition-colors"
              >
                <Printer className="w-3.5 h-3.5" /> In phiếu chi
              </button>
              {isAdmin && selectedPayment.status === 'Completed' && (
                <button
                  type="button"
                  disabled={cancelMutation.isPending}
                  onClick={() => {
                    cancelMutation.mutate(selectedPayment.id);
                  }}
                  className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50 transition-colors"
                >
                  <Ban className="w-3.5 h-3.5" /> Hủy phiếu (Admin, 24h)
                </button>
              )}
            </div>
          </div>
        ) : (
          <div className="space-y-3.5">
            <FormErrorBanner message={error} />

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhà cung cấp *</label>
              <select
                value={supplierId}
                onChange={(e) => setSupplierId(Number(e.target.value))}
                className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              >
                <option value={0}>-- Chọn nhà cung cấp --</option>
                {suppliers.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.supplierName} (Nợ: {formatVnd(s.currentDebt)})
                  </option>
                ))}
              </select>
            </div>

            {selectedSupplier && (
              <div className="p-3.5 rounded-xl bg-teal-50/40 border border-teal-200/80 space-y-2 text-xs">
                <div className="flex items-center justify-between gap-2">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-outline">Đối trừ công nợ trực tiếp</span>
                  {selectedSupplier.currentDebt > 0 && (
                    <button
                      type="button"
                      onClick={() => setPaymentAmount(selectedSupplier.currentDebt)}
                      className="px-2 py-0.5 rounded-md bg-white border border-teal-300 text-[11px] font-semibold text-primary hover:bg-teal-50 cursor-pointer transition-colors"
                    >
                      Trả hết dư nợ
                    </button>
                  )}
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-on-surface-variant">Dư nợ hiện tại:</span>
                  <span className="font-mono-data font-bold text-error">{formatVnd(selectedSupplier.currentDebt)}</span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-on-surface-variant">Thanh toán đợt này:</span>
                  <span className="font-mono-data font-bold text-primary">-{formatVnd(Math.max(0, paymentAmount))}</span>
                </div>
                <div className="flex items-center justify-between border-t border-dashed border-teal-200 pt-1.5">
                  <span className="font-semibold text-on-surface">Dư nợ còn lại sau chi:</span>
                  {remainingAfterPayment < 0 ? (
                    <span className="text-[11px] font-bold text-error">Vượt dư nợ ({formatVnd(Math.abs(remainingAfterPayment))})</span>
                  ) : (
                    <span className="font-mono-data font-bold text-emerald-700">{formatVnd(remainingAfterPayment)}</span>
                  )}
                </div>
              </div>
            )}

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu chi *</label>
                <input
                  type="text"
                  value={paymentCode}
                  onChange={(e) => setPaymentCode(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày chi</label>
                <DateInputVi
                  value={paymentDate}
                  onChange={setPaymentDate}
                  className="w-full"
                />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số tiền chi (đ) *</label>
                <NumberInput
                  min={0}
                  value={paymentAmount}
                  onValueChange={(val) => setPaymentAmount(Math.max(0, val))}
                  className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Phương thức</label>
                <select
                  value={paymentMethod}
                  onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}
                  className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                >
                  <option value="BankTransfer">Chuyển khoản</option>
                  <option value="Cash">Tiền mặt</option>
                </select>
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số UNC / Tham chiếu</label>
              <input
                type="text"
                value={referenceNumber}
                onChange={(e) => setReferenceNumber(e.target.value)}
                className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ghi chú</label>
              <textarea
                rows={2}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                className="w-full p-2.5 rounded-lg border border-input-border text-xs focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>

            <button
              type="button"
              disabled={payMutation.isPending}
              onClick={() => {
                setError(null);
                payMutation.mutate();
              }}
              className="btn-primary-gradient btn-shine w-full h-9 rounded-lg text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
            >
              {payMutation.isPending ? 'Đang xử lý...' : 'Xác nhận Thanh toán Công nợ'}
            </button>
          </div>
        )}
      </Modal>
    </div>
  );
}
