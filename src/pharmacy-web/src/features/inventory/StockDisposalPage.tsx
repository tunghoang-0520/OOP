import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowRight, CheckCircle, ClipboardCheck, Plus, Save, ShieldAlert, Trash2, XCircle } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, toIsoDateInput, translateDocumentStatus, type DocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface DisposableBatchDto {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  quantityOnHand: number;
  historicalCostPrice: number;
}

interface StockCountRow {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  bookQuantity: number;
  actualQuantity: number;
  historicalCostPrice: number;
  note: string;
}

interface StockCountEvaluationDto {
  totalCountedBatches: number;
  matchedBatchCount: number;
  shortageBatchCount: number;
  surplusBatchCount: number;
  expiredBatchCount: number;
  totalShortageUnits: number;
  totalShortageLossValue: number;
  items: {
    batchId: number;
    drugCode: string;
    drugName: string;
    batchNumber: string;
    expiryDate: string;
    bookQuantity: number;
    actualQuantity: number;
    varianceQuantity: number;
    historicalCostPrice: number;
    shortageLossValue: number;
    isExpired: boolean;
    suggestedDisposalQuantity: number;
    statusLabel: string;
    note: string | null;
  }[];
}

interface DisposalReceiptDto {
  id: number;
  disposalReceiptCode: string;
  documentDate: string;
  disposalReason: string;
  status: DocumentStatus;
  notes: string | null;
  items: {
    batchId: number;
    disposedQuantity: number;
    historicalCostPrice: number;
  }[];
}

export function StockDisposalPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<'count' | 'disposal'>('count');

  // Tab 1: Stock Count
  const [countRefDate, setCountRefDate] = useState(toIsoDateInput(new Date()));
  const [countRows, setCountRows] = useState<StockCountRow[]>([]);
  const [evalResult, setEvalResult] = useState<StockCountEvaluationDto | null>(null);

  // Tab 2: Disposal Master-Detail
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [disposalCode, setDisposalCode] = useState(`PXH-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [reason, setReason] = useState('Thuốc hết hạn / hư hỏng theo kiểm kê');
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<{ batchId: number; disposedQuantity: number; historicalCostPrice: number }[]>([]);
  const [addBatchId, setAddBatchId] = useState<number>(0);
  const [addQty, setAddQty] = useState<number>(1);
  const [error, setError] = useState<string | null>(null);

  const { data: batches = [] } = useQuery({
    queryKey: ['disposable-batches'],
    queryFn: () => apiGet<DisposableBatchDto[]>('/api/disposals/disposable-batches'),
  });

  const { data: disposals = [], isLoading: loadingDisposals } = useQuery({
    queryKey: ['disposals'],
    queryFn: () => apiGet<DisposalReceiptDto[]>('/api/disposals'),
  });

  useEffect(() => {
    if (batches.length > 0 && countRows.length === 0) {
      setCountRows(
        batches.map((b) => ({
          batchId: b.batchId,
          drugCode: b.drugCode,
          drugName: b.drugName,
          batchNumber: b.batchNumber,
          expiryDate: b.expiryDate,
          bookQuantity: b.quantityOnHand,
          actualQuantity: b.quantityOnHand,
          historicalCostPrice: b.historicalCostPrice,
          note: '',
        }))
      );
    }
  }, [batches, countRows.length]);

  const batchMap = useMemo(() => new Map(batches.map((b) => [b.batchId, b])), [batches]);
  const totalLoss = useMemo(
    () => lines.reduce((sum, l) => sum + l.disposedQuantity * l.historicalCostPrice, 0),
    [lines]
  );

  const evaluateMutation = useMutation({
    mutationFn: () =>
      apiPost<StockCountEvaluationDto>('/api/disposals/stock-count/evaluate', {
        referenceDate: countRefDate,
        lines: countRows.map((r) => ({
          batchId: r.batchId,
          actualQuantity: r.actualQuantity,
          note: r.note || null,
        })),
      }),
    onSuccess: (res) => {
      setEvalResult(res);
      const anomalyCount = res.totalCountedBatches - res.matchedBatchCount;
      toast.success(`Đã đối chiếu ${res.totalCountedBatches} lô: ${anomalyCount} lô lệch / hết hạn.`);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Lỗi đối chiếu kiểm kê.'),
  });

  const transferToDisposal = () => {
    if (!evalResult) {
      toast.warning('Vui lòng bấm "Đối chiếu chênh lệch" trước khi chuyển sang biên bản xuất hủy.');
      return;
    }
    const candidates = evalResult.items.filter((i) => i.suggestedDisposalQuantity > 0);
    if (candidates.length === 0) {
      toast.info('Không có lô nào hết hạn hoặc thiếu hụt cần lập biên bản xuất hủy.');
      return;
    }
    setSelectedId(null);
    setCurrentStatus('Draft');
    setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setReason(`Xuất hủy theo kết quả kiểm kê ngày ${formatDate(countRefDate)}`);
    setLines(
      candidates.map((c) => ({
        batchId: c.batchId,
        disposedQuantity: c.suggestedDisposalQuantity,
        historicalCostPrice: batchMap.get(c.batchId)?.historicalCostPrice ?? 0,
      }))
    );
    setActiveTab('disposal');
    toast.success(`Đã nạp ${candidates.length} lô cần hủy sang Tab Biên bản Xuất hủy.`);
  };

  const startNewDisposal = () => {
    setSelectedId(null);
    setCurrentStatus('Draft');
    setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date()));
    setReason('Thuốc hết hạn / hư hỏng');
    setNotes('');
    setLines([]);
    setError(null);
  };

  const selectDisposal = (d: DisposalReceiptDto) => {
    setSelectedId(d.id);
    setCurrentStatus(d.status);
    setDisposalCode(d.disposalReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(d.documentDate)));
    setReason(d.disposalReason);
    setNotes(d.notes || '');
    setLines(d.items.map((i) => ({ ...i })));
    setError(null);
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!disposalCode.trim()) throw new Error('Mã biên bản không được để trống.');
      if (!reason.trim()) throw new Error('Lý do xuất hủy không được để trống.');
      if (lines.length === 0) throw new Error('Biên bản phải có ít nhất 1 lô thuốc.');

      const payload = {
        disposalReceiptCode: disposalCode.trim(),
        documentDate,
        disposalReason: reason.trim(),
        notes: notes.trim() || null,
        items: lines,
      };
      if (selectedId) {
        await apiPut(`/api/disposals/${selectedId}`, payload);
        return selectedId;
      } else {
        const res = await apiPost<{ id: number }>('/api/disposals', payload);
        return res.id;
      }
    },
    onSuccess: (id) => {
      toast.success('Đã lưu biên bản xuất hủy nháp.');
      setSelectedId(id);
      qc.invalidateQueries({ queryKey: ['disposals'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu biên bản.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) throw new Error('Vui lòng lưu nháp trước khi duyệt.');
      await apiPost(`/api/disposals/${selectedId}/approve`);
    },
    onSuccess: () => {
      toast.success('Admin đã duyệt xuất hủy! Đã trừ tồn kho lô tương ứng.');
      setCurrentStatus('Completed');
      qc.invalidateQueries({ queryKey: ['disposals'] });
      qc.invalidateQueries({ queryKey: ['disposable-batches'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi duyệt xuất hủy.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      await apiPost(`/api/disposals/${selectedId}/cancel`, { reason: 'Hủy bản nháp' });
    },
    onSuccess: () => {
      toast.success('Đã hủy biên bản nháp.');
      setCurrentStatus('Cancelled');
      qc.invalidateQueries({ queryKey: ['disposals'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy nháp.'),
  });

  const disposalColumns: DataTableColumn<DisposalReceiptDto>[] = [
    {
      key: 'code',
      header: 'Mã Biên Bản',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.disposalReceiptCode}</span>,
    },
    {
      key: 'date',
      header: 'Ngày lập',
      render: (r) => <span className="font-mono-data text-xs">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'loss',
      header: 'Thiệt hại',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold text-error">
          {formatVnd(r.items.reduce((sum, i) => sum + i.disposedQuantity * i.historicalCostPrice, 0))}
        </span>
      ),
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
  ];

  const isEditable = currentStatus === 'Draft';

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc [Master-Detail #2]</h2>
        <p className="text-xs text-outline">Quy trình 2 bước: Kiểm kê chênh lệch theo lô → Lập biên bản xuất hủy trình Admin phê duyệt (BFD 3.3, BR04)</p>
      </div>

      {/* 2 Tabs */}
      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button
          type="button"
          onClick={() => setActiveTab('count')}
          className={cn(
            'inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors',
            activeTab === 'count' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>1. Kiểm kê Tồn kho theo Lô</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('disposal')}
          className={cn(
            'inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors',
            activeTab === 'disposal' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          <Trash2 className="w-4 h-4" />
          <span>2. Biên bản Xuất hủy (Admin duyệt)</span>
        </button>
      </div>

      {activeTab === 'count' ? (
        <div className="space-y-4">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2 text-xs">
              <span className="font-semibold">Ngày đối chiếu:</span>
              <input
                type="date"
                value={countRefDate}
                onChange={(e) => setCountRefDate(e.target.value)}
                className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data"
              />
            </div>
            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={evaluateMutation.isPending}
                onClick={() => evaluateMutation.mutate()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
              >
                <ClipboardCheck className="w-4 h-4" />
                <span>Đối chiếu chênh lệch</span>
              </button>
              <button
                type="button"
                onClick={transferToDisposal}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-secondary-container text-on-secondary-container text-xs font-semibold hover:bg-secondary hover:text-white cursor-pointer"
              >
                <span>Chuyển sang Biên bản Xuất hủy</span>
                <ArrowRight className="w-4 h-4" />
              </button>
            </div>
          </div>

          {evalResult && (
            <div className="p-3.5 rounded-xl bg-surface-lowest border border-border-hairline flex flex-wrap gap-6 text-xs">
              <span>Đã kiểm: <strong>{evalResult.totalCountedBatches} lô</strong></span>
              <span>Lô lệch / hết hạn: <strong className="text-error">{evalResult.totalCountedBatches - evalResult.matchedBatchCount} lô</strong></span>
              <span>ĐVT đề xuất hủy: <strong className="font-mono-data">{formatNumber(evalResult.items.reduce((sum, i) => sum + i.suggestedDisposalQuantity, 0))}</strong></span>
              <span>Thiệt hại thiếu hụt: <strong className="font-mono-data text-error">{formatVnd(evalResult.totalShortageLossValue)}</strong></span>
            </div>
          )}

          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[11px] border-b border-border-hairline">
                  <th className="py-3 px-4">Mã Lô</th>
                  <th className="py-3 px-4">Tên Thuốc</th>
                  <th className="py-3 px-4">HSD</th>
                  <th className="py-3 px-4 text-right">Tồn Sổ Sách</th>
                  <th className="py-3 px-4 text-right">SL Thực Tế</th>
                  <th className="py-3 px-4 text-right">Chênh Lệch</th>
                  <th className="py-3 px-4">Ghi chú kiểm kê</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {countRows.map((row, idx) => {
                  const diff = row.actualQuantity - row.bookQuantity;
                  return (
                    <tr key={row.batchId} className={cn(diff < 0 && 'bg-rose-50/40')}>
                      <td className="py-2.5 px-4 font-mono-data font-bold text-primary">{row.batchNumber}</td>
                      <td className="py-2.5 px-4 font-medium">{row.drugName}</td>
                      <td className="py-2.5 px-4 font-mono-data">{formatDate(row.expiryDate)}</td>
                      <td className="py-2.5 px-4 text-right font-mono-data font-bold">{formatNumber(row.bookQuantity)}</td>
                      <td className="py-2.5 px-4 text-right">
                        <input
                          type="number"
                          min={0}
                          value={row.actualQuantity}
                          onChange={(e) => {
                            const val = Math.max(0, Number(e.target.value));
                            setCountRows((prev) => prev.map((r, i) => (i === idx ? { ...r, actualQuantity: val } : r)));
                          }}
                          className="w-24 h-8 px-2 text-right rounded border border-input-border font-mono-data"
                        />
                      </td>
                      <td className={cn('py-2.5 px-4 text-right font-mono-data font-bold', diff < 0 ? 'text-error' : diff > 0 ? 'text-tertiary' : 'text-outline')}>
                        {diff > 0 ? `+${diff}` : diff}
                      </td>
                      <td className="py-2.5 px-4">
                        <input
                          type="text"
                          value={row.note}
                          onChange={(e) => {
                            const val = e.target.value;
                            setCountRows((prev) => prev.map((r, i) => (i === idx ? { ...r, note: val } : r)));
                          }}
                          placeholder="Ghi chú..."
                          className="w-full h-8 px-2 rounded border border-input-border"
                        />
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
          <div className="lg:col-span-5 space-y-3">
            <div className="flex justify-end">
              <button
                type="button"
                onClick={startNewDisposal}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <Plus className="w-3.5 h-3.5" /> Lập biên bản mới
              </button>
            </div>
            <DataTable
              columns={disposalColumns}
              data={disposals}
              rowKey={(r) => r.id}
              loading={loadingDisposals}
              onRowClick={selectDisposal}
              rowClassName={(r) => (selectedId === r.id ? 'bg-secondary-fixed/25' : '')}
            />
          </div>

          <div className="lg:col-span-7 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
            <div className="flex items-center justify-between border-b border-surface-container pb-3">
              <div className="flex items-center gap-2">
                <h3 className="font-headline text-sm font-bold">
                  {selectedId ? `Biên bản #${selectedId}` : 'Biên bản xuất hủy mới'}
                </h3>
                <StatusBadge
                  label={translateDocumentStatus(currentStatus)}
                  tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'}
                />
              </div>
              <span className="font-mono-data text-base font-bold text-error">
                Thiệt hại: {formatVnd(totalLoss)}
              </span>
            </div>

            {!isAdmin && (
              <div className="flex items-center gap-2 p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs font-medium">
                <ShieldAlert className="w-4 h-4 shrink-0" />
                <span>Quy tắc BR04: Thủ kho chỉ lập &amp; lưu nháp biên bản; quyền <strong>Duyệt xuất hủy</strong> chỉ dành cho Admin.</span>
              </div>
            )}

            <FormErrorBanner message={error} />

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Mã biên bản *</label>
                <input
                  type="text"
                  disabled={!isEditable}
                  value={disposalCode}
                  onChange={(e) => setDisposalCode(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Ngày lập</label>
                <input
                  type="date"
                  disabled={!isEditable}
                  value={documentDate}
                  onChange={(e) => setDocumentDate(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Lý do xuất hủy *</label>
              <input
                type="text"
                disabled={!isEditable}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
              />
            </div>

            {isEditable && (
              <div className="grid grid-cols-12 gap-2 p-3 rounded-lg bg-surface-low border border-border-hairline items-center">
                <select
                  value={addBatchId}
                  onChange={(e) => setAddBatchId(Number(e.target.value))}
                  className="col-span-7 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                >
                  <option value={0}>-- Chọn lô thuốc cần hủy --</option>
                  {batches.map((b) => (
                    <option key={b.batchId} value={b.batchId}>
                      {b.batchNumber} — {b.drugName} (Tồn: {b.quantityOnHand})
                    </option>
                  ))}
                </select>
                <input
                  type="number"
                  min={1}
                  value={addQty}
                  onChange={(e) => setAddQty(Math.max(1, Number(e.target.value)))}
                  className="col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <button
                  type="button"
                  onClick={() => {
                    const b = batchMap.get(addBatchId);
                    if (!b) return;
                    if (lines.some((l) => l.batchId === b.batchId)) return;
                    setLines((prev) => [
                      ...prev,
                      { batchId: b.batchId, disposedQuantity: addQty, historicalCostPrice: b.historicalCostPrice },
                    ]);
                  }}
                  className="col-span-3 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
                >
                  + Thêm lô
                </button>
              </div>
            )}

            <div className="border border-border-hairline rounded-lg overflow-hidden">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px]">
                    <th className="py-2 px-3">Lô thuốc</th>
                    <th className="py-2 px-3 text-right">SL Hủy</th>
                    <th className="py-2 px-3 text-right">Giá vốn</th>
                    <th className="py-2 px-3 text-right">Thiệt hại</th>
                    {isEditable && <th className="py-2 px-2" />}
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {lines.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="py-5 text-center text-outline">Chưa có lô thuốc nào.</td>
                    </tr>
                  ) : (
                    lines.map((l, idx) => {
                      const b = batchMap.get(l.batchId);
                      return (
                        <tr key={`${l.batchId}-${idx}`}>
                          <td className="py-2 px-3">
                            <span className="font-mono-data font-bold text-primary mr-1.5">{b?.batchNumber || `#${l.batchId}`}</span>
                            <span>{b?.drugName}</span>
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(l.disposedQuantity)}</td>
                          <td className="py-2 px-3 text-right font-mono-data">{formatVnd(l.historicalCostPrice)}</td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold text-error">
                            {formatVnd(l.disposedQuantity * l.historicalCostPrice)}
                          </td>
                          {isEditable && (
                            <td className="py-2 px-2 text-center">
                              <button
                                type="button"
                                onClick={() => setLines((p) => p.filter((_, i) => i !== idx))}
                                className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                              >
                                <Trash2 className="w-3.5 h-3.5" />
                              </button>
                            </td>
                          )}
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>

            <div className="flex flex-wrap gap-2">
              {isEditable && (
                <>
                  <button
                    type="button"
                    disabled={saveDraftMutation.isPending}
                    onClick={() => saveDraftMutation.mutate()}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer"
                  >
                    <Save className="w-3.5 h-3.5 text-primary" />
                    <span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
                  </button>
                  {selectedId && (
                    <>
                      <button
                        type="button"
                        disabled={!isAdmin || approveMutation.isPending}
                        onClick={() => approveMutation.mutate()}
                        className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
                      >
                        <CheckCircle className="w-3.5 h-3.5" />
                        <span>Duyệt xuất hủy (Admin)</span>
                      </button>
                      <button
                        type="button"
                        onClick={() => cancelMutation.mutate()}
                        className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold cursor-pointer"
                      >
                        <XCircle className="w-3.5 h-3.5" />
                        <span>Hủy nháp</span>
                      </button>
                    </>
                  )}
                </>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
