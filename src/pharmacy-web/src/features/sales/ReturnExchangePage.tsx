import { type CSSProperties, useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocation } from 'react-router-dom';
import { Ban, RotateCcw } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import {
  formatDateTime,
  formatVnd,
  translateDocumentStatus,
  type DocumentStatus,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';

interface EligibleInvoiceDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  totalAmount: number;
}

interface ReturnableLineDto {
  drugId: number;
  batchId: number;
  purchasedQuantity: number;
  alreadyReturnedQuantity: number;
  remainingReturnableQuantity: number;
  historicalUnitPrice: number;
  effectiveRefundUnitPrice: number;
  drugName: string | null;
  storageCondition: string;
  isReturnable: boolean;
}

interface ReturnReceiptDto {
  id: number;
  returnDocumentCode: string;
  originalInvoiceId: number;
  customerId: number | null;
  documentDate: string;
  reason: string;
  totalRefundAmount: number;
  status: DocumentStatus;
}

interface DraftReturnLine {
  drugId: number;
  batchId: number;
  returnedQuantity: number;
  historicalUnitPrice: number;
  restockToInventory: boolean;
}

export function ReturnExchangePage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const { refreshNow } = useAlertStream();
  const qc = useQueryClient();
  const location = useLocation();

  const [returnCode, setReturnCode] = useState(`PDT-${Date.now().toString().slice(-6)}`);
  const [invoiceKeyword, setInvoiceKeyword] = useState('');
  const [selectedInvoiceId, setSelectedInvoiceId] = useState<number>(0);

  useEffect(() => {
    const state = location.state as { originalInvoiceId?: number } | null;
    if (state?.originalInvoiceId && state.originalInvoiceId > 0) {
      setSelectedInvoiceId(state.originalInvoiceId);
    }
  }, [location.state]);
  const [reason, setReason] = useState('Khách trả hàng trong hạn 7 ngày');
  const [draftLines, setDraftLines] = useState<DraftReturnLine[]>([]);
  const [error, setError] = useState<string | null>(null);

  const { data: eligibleInvoices = [] } = useQuery({
    queryKey: ['returns-eligible-invoices', invoiceKeyword.trim()],
    queryFn: () => {
      const q = invoiceKeyword.trim();
      const url = q ? `/api/returns/eligible-invoices?keyword=${encodeURIComponent(q)}` : '/api/returns/eligible-invoices';
      return apiGet<EligibleInvoiceDto[]>(url);
    },
  });

  const { data: returnableLines = [] } = useQuery({
    queryKey: ['returns-lines', selectedInvoiceId],
    enabled: selectedInvoiceId > 0,
    queryFn: () => apiGet<ReturnableLineDto[]>(`/api/returns/invoices/${selectedInvoiceId}/returnable-lines`),
  });

  const { data: history = [], isLoading } = useQuery({
    queryKey: ['returns-history'],
    queryFn: () => apiGet<ReturnReceiptDto[]>('/api/returns'),
  });

  const totalRefund = useMemo(
    () => draftLines.reduce((sum, l) => sum + l.returnedQuantity * l.historicalUnitPrice, 0),
    [draftLines]
  );

  const submitMutation = useMutation({
    mutationFn: async () => {
      if (!returnCode.trim()) throw new Error('Mã phiếu trả hàng không được để trống.');
      if (!selectedInvoiceId) throw new Error('Vui lòng chọn hóa đơn gốc hợp lệ (≤ 7 ngày).');
      if (!reason.trim()) throw new Error('Lý do trả hàng không được để trống.');
      if (draftLines.length === 0) throw new Error('Vui lòng chọn ít nhất 1 dòng thuốc cần trả.');

      return apiPost<{ returnDocument: ReturnReceiptDto }>('/api/returns', {
        returnDocumentCode: returnCode.trim(),
        originalInvoiceId: selectedInvoiceId,
        reason: reason.trim(),
        items: draftLines.map((l) => ({
          drugId: l.drugId,
          batchId: l.batchId,
          returnedQuantity: l.returnedQuantity,
          restockToInventory: l.restockToInventory,
        })),
        notes: null,
      });
    },
    onSuccess: (result) => {
      toast.success(`Hoàn tất phiếu trả hàng ${result.returnDocument.returnDocumentCode}!`);
      qc.invalidateQueries({ queryKey: ['returns-history'] });
      qc.invalidateQueries({ queryKey: ['returns-lines'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      refreshNow();
      setReturnCode(`PDT-${Date.now().toString().slice(-6)}`);
      setDraftLines([]);
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lập phiếu trả hàng.'),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => {
      const r = window.prompt('Nhập lý do hủy phiếu trả hàng (Admin ≤ 24h):');
      if (!r || !r.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost(`/api/returns/${id}/cancel`, { reason: r.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu trả hàng và trừ ngược tồn kho lô.');
      qc.invalidateQueries({ queryKey: ['returns-history'] });
      refreshNow();
    },
    onError: (e) => {
      if (e instanceof Error && e.message === 'CANCELLED_PROMPT') return;
      toast.error(e instanceof ApiError ? e.message : 'Không thể hủy phiếu trả hàng.');
    },
  });

  const columns: DataTableColumn<ReturnReceiptDto>[] = [
    { key: 'code', header: 'Mã Phiếu', render: (r) => <span className="font-mono-data font-bold text-primary">{r.returnDocumentCode}</span> },
    { key: 'date', header: 'Ngày lập', render: (r) => <span className="font-mono-data text-xs">{formatDateTime(r.documentDate)}</span> },
    { key: 'refund', header: 'Tiền hoàn', align: 'right', render: (r) => <span className="font-mono-data font-bold text-error">{formatVnd(r.totalRefundAmount)}</span> },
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
          <button type="button" onClick={() => cancelMutation.mutate(r.id)} className="inline-flex items-center gap-1 px-2 py-1 rounded bg-rose-50 text-error text-xs font-semibold cursor-pointer">
            <Ban className="w-3.5 h-3.5" /> Hủy
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Trả hàng</h2>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div
          className="lg:col-span-6 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2">
              <RotateCcw className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold text-on-surface">Lập phiếu</h3>
            </div>
            <span className="font-mono-data text-sm font-bold text-error">Hoàn: {formatVnd(totalRefund)}</span>
          </div>

          <div className="p-4 space-y-3.5">
          <FormErrorBanner message={error} />

          <div className="space-y-3">
            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Mã phiếu *</label>
              <input type="text" value={returnCode} onChange={(e) => setReturnCode(e.target.value)} className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hóa đơn gốc *</label>
            <input
              type="text"
              value={invoiceKeyword}
              onChange={(e) => setInvoiceKeyword(e.target.value)}
              placeholder="Tìm mã hóa đơn hoặc SĐT..."
              className="w-full h-9 px-3 mb-2 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
            <select
              value={selectedInvoiceId}
              onChange={(e) => {
                setSelectedInvoiceId(Number(e.target.value));
                setDraftLines([]);
              }}
              className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            >
              <option value={0}>-- Chọn hóa đơn gốc ({eligibleInvoices.length} hóa đơn) --</option>
              {eligibleInvoices.map((inv) => (
                <option key={inv.id} value={inv.id}>
                  {inv.invoiceCode} ({formatDateTime(inv.documentDate)}) — {formatVnd(inv.totalAmount)}
                </option>
              ))}
            </select>
          </div>

          {returnableLines.length > 0 && (
            <div className="border border-border-hairline rounded-lg overflow-hidden">
              <table className="w-full text-left text-xs">
                <thead>
                  <tr className="bg-surface-low text-on-surface-variant text-[11px] font-bold uppercase">
                    <th className="py-2 px-2.5">Thuốc / Lô</th>
                    <th className="py-2 px-2.5 text-right">Còn được trả</th>
                    <th className="py-2 px-2.5 text-right">SL Trả</th>
                    <th className="py-2 px-2.5">Tình trạng hàng</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {returnableLines.map((line) => {
                    const existing = draftLines.find((d) => d.drugId === line.drugId && d.batchId === line.batchId);
                    const refundPrice = line.effectiveRefundUnitPrice > 0 ? line.effectiveRefundUnitPrice : line.historicalUnitPrice;
                    const isBlocked = !line.isReturnable;
                    return (
                      <tr key={`${line.drugId}-${line.batchId}`} className={isBlocked ? 'bg-rose-50/40 opacity-75' : undefined}>
                        <td className="py-2 px-2.5">
                          <div className="font-semibold flex items-center gap-1.5 flex-wrap">
                            <span>{line.drugName || `Thuốc #${line.drugId}`}</span>
                            {isBlocked && (
                              <StatusBadge label={`Cấm trả • ${line.storageCondition}`} tone="danger" />
                            )}
                          </div>
                          <div className="font-mono-data text-[10px] text-outline">
                            Lô #{line.batchId} • Hoàn thực tế: {formatVnd(refundPrice)}
                            {refundPrice !== line.historicalUnitPrice && (
                              <span className="ml-1 line-through opacity-70">{formatVnd(line.historicalUnitPrice)}</span>
                            )}
                          </div>
                        </td>
                        <td className="py-2 px-2.5 text-right font-mono-data font-bold">{line.remainingReturnableQuantity}</td>
                        <td className="py-2 px-2.5 text-right">
                          <input
                            type="number"
                            min={0}
                            max={line.remainingReturnableQuantity}
                            disabled={isBlocked}
                            value={existing?.returnedQuantity ?? 0}
                            onChange={(e) => {
                              const qty = Math.min(line.remainingReturnableQuantity, Math.max(0, Number(e.target.value)));
                              setDraftLines((prev) => {
                                const rest = prev.filter((x) => !(x.drugId === line.drugId && x.batchId === line.batchId));
                                if (qty <= 0) return rest;
                                return [
                                  ...rest,
                                  {
                                    drugId: line.drugId,
                                    batchId: line.batchId,
                                    returnedQuantity: qty,
                                    historicalUnitPrice: refundPrice,
                                    restockToInventory: existing?.restockToInventory ?? true,
                                  },
                                ];
                              });
                            }}
                            className="w-16 h-7 px-1.5 text-right rounded border border-input-border font-mono-data disabled:bg-surface-low"
                          />
                        </td>
                        <td className="py-2 px-2.5">
                          <select
                            disabled={!existing || isBlocked}
                            value={existing?.restockToInventory ?? true ? 'intact' : 'defective'}
                            onChange={(e) => {
                              const restock = e.target.value === 'intact';
                              setDraftLines((prev) =>
                                prev.map((x) =>
                                  x.drugId === line.drugId && x.batchId === line.batchId
                                    ? { ...x, restockToInventory: restock }
                                    : x
                                )
                              );
                            }}
                            className="h-7 px-1.5 rounded border border-input-border text-[11px] bg-surface-lowest disabled:opacity-50"
                          >
                            <option value="intact">Nguyên vẹn (Hoàn lô)</option>
                            <option value="defective">Lỗi / Hư hỏng (Chờ hủy)</option>
                          </select>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}

          <div>
            <label className="block text-xs font-semibold mb-1.5 text-on-surface">Lý do *</label>
            <input type="text" value={reason} onChange={(e) => setReason(e.target.value)} className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
          </div>

          <div className="flex flex-wrap gap-2">
            <button
              type="button"
              disabled={submitMutation.isPending}
              onClick={() => submitMutation.mutate()}
              className="flex-1 h-9 rounded-lg btn-primary-gradient btn-shine text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              Hoàn tất
            </button>
          </div>
          </div>
        </div>

        <div className="lg:col-span-6 animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
          <DataTable columns={columns} data={history} rowKey={(r) => r.id} loading={isLoading} />
        </div>
      </div>
    </div>
  );
}
