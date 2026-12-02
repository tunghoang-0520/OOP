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

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  currentDebt: number;
  isActive: boolean;
}

interface CustomerDebtPaymentDto {
  id: number;
  paymentCode: string;
  customerId: number;
  paymentDate: string;
  paymentAmount: number;
  paymentMethod: PaymentMethod;
  referenceNumber: string | null;
  status: DocumentStatus;
  notes: string | null;
}

const MAX_CANCEL_HOURS = 24;

function isWithinCancelWindow(paymentDate: string): boolean {
  const createdMs = new Date(paymentDate).getTime();
  if (Number.isNaN(createdMs)) return false;
  const elapsedHours = (Date.now() - createdMs) / (1000 * 60 * 60);
  return elapsedHours <= MAX_CANCEL_HOURS;
}

export function CustomerDebtPaymentPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [customerId, setCustomerId] = useState<number>(0);
  const [paymentCode, setPaymentCode] = useState(`PTN-${Date.now().toString().slice(-6)}`);
  const [paymentAmount, setPaymentAmount] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [referenceNumber, setReferenceNumber] = useState('');
  const [notes, setNotes] = useState('');
  const [paymentDate, setPaymentDate] = useState(toIsoDateInput(new Date()));
  const [error, setError] = useState<string | null>(null);

  const { data: customers = [] } = useQuery({
    queryKey: ['customers', '', false],
    queryFn: () => apiGet<CustomerDto[]>('/api/customers'),
  });

  const { data: payments = [], isLoading } = useQuery({
    queryKey: ['customer-debt-payments'],
    queryFn: () => apiGet<CustomerDebtPaymentDto[]>('/api/customer-debt-payments'),
  });

  const debtors = customers.filter((c) => c.currentDebt > 0);
  const selectedCustomer = debtors.find((c) => c.id === customerId);
  const customerNameMap = new Map(customers.map((c) => [c.id, c.fullName]));

  const payMutation = useMutation({
    mutationFn: async () => {
      const amt = Number(paymentAmount);
      if (!customerId) throw new Error('Vui lòng chọn khách hàng cần thu nợ.');
      if (!paymentCode.trim()) throw new Error('Mã phiếu thu không được để trống.');
      if (Number.isNaN(amt) || amt <= 0) throw new Error('Số tiền thu phải lớn hơn 0.');
      if (selectedCustomer && amt > selectedCustomer.currentDebt) {
        throw new Error(`Số tiền thu vượt quá dư nợ hiện tại (${formatVnd(selectedCustomer.currentDebt)}).`);
      }

      return apiPost<CustomerDebtPaymentDto>('/api/customer-debt-payments', {
        paymentCode: paymentCode.trim(),
        customerId,
        paymentAmount: amt,
        paymentMethod,
        referenceNumber: referenceNumber.trim() || null,
        notes: notes.trim() || null,
        paymentDate,
      });
    },
    onSuccess: () => {
      toast.success('Thu công nợ khách hàng thành công.');
      setPaymentCode(`PTN-${Date.now().toString().slice(-6)}`);
      setCustomerId(0);
      setPaymentAmount('');
      setReferenceNumber('');
      setNotes('');
      qc.invalidateQueries({ queryKey: ['customer-debt-payments'] });
      qc.invalidateQueries({ queryKey: ['customers'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err) => setError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi thu công nợ khách hàng.'),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => {
      const reason = window.prompt('Nhập lý do hủy phiếu thu công nợ (Admin ≤ 24h):');
      if (!reason || !reason.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost(`/api/customer-debt-payments/${id}/cancel`, { reason: reason.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu thu và hoàn lại công nợ khách hàng.');
      qc.invalidateQueries({ queryKey: ['customer-debt-payments'] });
      qc.invalidateQueries({ queryKey: ['customers'] });
    },
    onError: (err) => {
      if (err instanceof Error && err.message === 'CANCELLED_PROMPT') return;
      toast.error(err instanceof ApiError ? err.message : 'Không thể hủy phiếu thu công nợ.');
    },
  });

  const columns: DataTableColumn<CustomerDebtPaymentDto>[] = [
    {
      key: 'code',
      header: 'Mã Phiếu Thu',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.paymentCode}</span>,
    },
    {
      key: 'customer',
      header: 'Khách hàng',
      render: (r) => <span className="font-medium">{customerNameMap.get(r.customerId) || `KH #${r.customerId}`}</span>,
    },
    {
      key: 'date',
      header: 'Ngày thu',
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
      header: 'Số tiền thu',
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
        isAdmin && r.status === 'Completed' && isWithinCancelWindow(r.paymentDate) ? (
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
        <h2 className="font-headline text-xl font-bold text-on-surface">Thu Công nợ Khách hàng</h2>
        <p className="text-xs text-outline">Lập phiếu thu công nợ khách hàng (chặn vượt dư nợ, Admin hủy trong 24h)</p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center gap-2 border-b border-surface-container pb-3">
            <CreditCard className="w-4 h-4 text-primary" />
            <h3 className="font-headline text-sm font-bold text-on-surface">Lập phiếu thu công nợ</h3>
          </div>

          <FormErrorBanner message={error} />

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Khách hàng *</label>
            <select
              value={customerId}
              onChange={(e) => setCustomerId(Number(e.target.value))}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
            >
              <option value={0}>-- Chọn khách hàng còn dư nợ --</option>
              {debtors.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.fullName} (Nợ: {formatVnd(c.currentDebt)})
                </option>
              ))}
            </select>
          </div>

          {selectedCustomer && (
            <div className="p-3 rounded-lg bg-surface-low border border-border-hairline flex items-center justify-between">
              <span className="text-xs text-on-surface-variant">Dư nợ hiện tại:</span>
              <span className="font-mono-data text-sm font-bold text-error">{formatVnd(selectedCustomer.currentDebt)}</span>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu thu *</label>
              <input
                type="text"
                value={paymentCode}
                onChange={(e) => setPaymentCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày thu</label>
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
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số tiền thu (đ) *</label>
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
                <option value="Cash">Tiền mặt</option>
                <option value="BankTransfer">Chuyển khoản</option>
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
            {payMutation.isPending ? 'Đang xử lý...' : 'Xác nhận Thu Công nợ'}
          </button>
        </div>

        <div className="lg:col-span-8">
          <DataTable columns={columns} data={payments} rowKey={(r) => r.id} loading={isLoading} />
        </div>
      </div>
    </div>
  );
}
