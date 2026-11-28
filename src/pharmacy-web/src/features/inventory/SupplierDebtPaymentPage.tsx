import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Ban, CreditCard } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { formatDateTime, formatVnd, toIsoDateInput, translateDocumentStatus, translatePaymentMethod, type DocumentStatus, type PaymentMethod } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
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

  const [supplierId, setSupplierId] = useState<number>(0);
  const [paymentCode, setPaymentCode] = useState(`PCN-${Date.now().toString().slice(-6)}`);
  const [paymentAmount, setPaymentAmount] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('BankTransfer');
  const [referenceNumber, setReferenceNumber] = useState('');
  const [notes, setNotes] = useState('');
  const [paymentDate, setPaymentDate] = useState(toIsoDateInput(new Date()));
  const [error, setError] = useState<string | null>(null);

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers', '', false],
    queryFn: () => apiGet<SupplierDto[]>('/api/catalog/suppliers'),
  });

  const { data: payments = [], isLoading } = useQuery({
    queryKey: ['debt-payments'],
    queryFn: () => apiGet<DebtPaymentDto[]>('/api/debt-payments'),
  });

  const selectedSupplier = suppliers.find((s) => s.id === supplierId);
  const supplierNameMap = new Map(suppliers.map((s) => [s.id, s.supplierName]));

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
      setPaymentAmount('');
      setReferenceNumber('');
      setNotes('');
      qc.invalidateQueries({ queryKey: ['debt-payments'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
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
      qc.invalidateQueries({ queryKey: ['debt-payments'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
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
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.paymentCode}</span>,
    },
    {
      key: 'supplier',
      header: 'Nhà cung cấp',
      render: (r) => <span className="font-medium">{supplierNameMap.get(r.supplierId) || `NCC #${r.supplierId}`}</span>,
    },
    {
      key: 'date',
      header: 'Ngày thanh toán',
      render: (r) => <span className="font-mono-data text-xs">{formatDateTime(r.paymentDate)}</span>,
    },
    {
      key: 'method',
      header: 'Hình thức / Tham chiếu',
      render: (r) => (
        <div className="text-xs">
          <div>{translatePaymentMethod(r.paymentMethod)}</div>
          {r.referenceNumber && <div className="font-mono-data text-[11px] text-outline">{r.referenceNumber}</div>}
        </div>
      ),
    },
    {
      key: 'amount',
      header: 'Số tiền chi',
      align: 'right',
      render: (r) => <span className="font-mono-data font-bold text-on-surface">{formatVnd(r.paymentAmount)}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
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
      render: (r) =>
        isAdmin && r.status === 'Completed' ? (
          <button
            type="button"
            onClick={() => cancelMutation.mutate(r.id)}
            className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer"
          >
            <Ban className="w-3.5 h-3.5" /> Hủy
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Thanh toán Công nợ Nhà cung cấp</h2>
        <p className="text-xs text-outline">Lập phiếu chi trả nợ NCC theo quy tắc BR13 (chặn vượt dư nợ, Admin hủy trong 24h) (BFD 3.4)</p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center gap-2 border-b border-surface-container pb-3">
            <CreditCard className="w-4 h-4 text-primary" />
            <h3 className="font-headline text-sm font-bold text-on-surface">Lập phiếu thanh toán công nợ</h3>
          </div>

          <FormErrorBanner message={error} />

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhà cung cấp *</label>
            <select
              value={supplierId}
              onChange={(e) => setSupplierId(Number(e.target.value))}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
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
            <div className="p-3 rounded-lg bg-surface-low border border-border-hairline flex items-center justify-between">
              <span className="text-xs text-on-surface-variant">Dư nợ hiện tại:</span>
              <span className="font-mono-data text-sm font-bold text-error">{formatVnd(selectedSupplier.currentDebt)}</span>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu chi *</label>
              <input
                type="text"
                value={paymentCode}
                onChange={(e) => setPaymentCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày chi</label>
              <input
                type="date"
                value={paymentDate}
                onChange={(e) => setPaymentDate(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số tiền chi (đ) *</label>
              <input
                type="number"
                min={0}
                value={paymentAmount}
                onChange={(e) => setPaymentAmount(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Phương thức</label>
              <select
                value={paymentMethod}
                onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
              >
                <option value="BankTransfer">Chuyển khoản</option>
                <option value="Cash">Tiền mặt</option>
                <option value="Card">Thẻ</option>
              </select>
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số UNC / Tham chiếu</label>
            <input
              type="text"
              value={referenceNumber}
              onChange={(e) => setReferenceNumber(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ghi chú</label>
            <textarea
              rows={2}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              className="w-full p-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          <button
            type="button"
            disabled={payMutation.isPending}
            onClick={() => {
              setError(null);
              payMutation.mutate();
            }}
            className="w-full h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
          >
            {payMutation.isPending ? 'Đang xử lý...' : 'Xác nhận Thanh toán Công nợ'}
          </button>
        </div>

        <div className="lg:col-span-8">
          <DataTable columns={columns} data={payments} rowKey={(r) => r.id} loading={isLoading} />
        </div>
      </div>
    </div>
  );
}
