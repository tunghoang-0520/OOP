import { AlertTriangle, CheckCircle, Printer, Save, Search, ShieldAlert, Trash2, XCircle } from 'lucide-react';
import { toast } from 'sonner';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { NumberInput } from '../../../components/ui/NumberInput';
import { DISPOSAL_TYPE_OPTIONS, getDisposalTypeMeta, type DisposalType } from './disposalTypes';
import type { useStockDisposal } from './useStockDisposal';

type DisposalState = ReturnType<typeof useStockDisposal>;

export function DisposalDraftModal({ state }: { state: DisposalState }) {
  const {
    user, isAdmin, selectedId, selectedDisposalRecord, currentStatus, disposalCode, setDisposalCode,
    documentDate, setDocumentDate, disposalType, setDisposalType, reason, setReason,
    notes, setNotes, lines, setLines, addBatchId, setAddBatchId, addQty, setAddQty, error,
    batchSearch, setBatchSearch, batchDropdownOpen, setBatchDropdownOpen,
    disposalModalOpen, setDisposalModalOpen, batches, batchMap,
    expiredSuggestedBatches, filteredDisposalBatches, totalLoss,
    handlePrintDisposal, saveDraftMutation, approveMutation, cancelMutation,
  } = state;

  const isEditable = currentStatus === 'Draft';
  const isSelfCreatedDraft =
    isEditable &&
    selectedId !== null &&
    selectedDisposalRecord?.createdByUserId != null &&
    user?.userId != null &&
    selectedDisposalRecord.createdByUserId === user.userId;

  return (
    <Modal
      open={disposalModalOpen}
      onClose={() => setDisposalModalOpen(false)}
      title={selectedId ? `Chi tiết Biên bản ${disposalCode}` : 'Lập Biên bản Xuất hủy mới'}
      maxWidthClass="max-w-4xl"
    >
      <div className="space-y-4">
        <div className="flex items-center justify-between border-b border-surface-container pb-3">
          <div className="flex flex-wrap items-center gap-2">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Biên bản #${selectedId}` : 'Biên bản xuất hủy mới'}</h3>
            <StatusBadge label={translateDocumentStatus(currentStatus)} tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'} />
            <StatusBadge label={getDisposalTypeMeta(disposalType).label} tone={getDisposalTypeMeta(disposalType).tone} />
          </div>
          <span className="font-mono-data text-base font-bold text-error">Thiệt hại: {formatVnd(totalLoss)}</span>
        </div>

        {!isAdmin && (
          <div className="flex items-center gap-2 p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs font-medium">
            <ShieldAlert className="w-4 h-4 shrink-0" />
            <span>Quy tắc BR04: Thủ kho chỉ lập &amp; lưu nháp biên bản; quyền <strong>Duyệt xuất hủy</strong> chỉ dành cho Admin.</span>
          </div>
        )}

        {isAdmin && isSelfCreatedDraft && (
          <div className="flex items-center gap-2 p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs font-medium">
            <ShieldAlert className="w-4 h-4 shrink-0" />
            <span>Quy tắc kiểm soát kép BR04: Tài khoản lập phiếu không được tự duyệt — cần Thủ kho lập để Admin duyệt.</span>
          </div>
        )}

        <FormErrorBanner message={error} />

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label className="block text-[11px] font-semibold mb-1">Mã biên bản *</label>
            <input type="text" disabled={!isEditable} value={disposalCode} onChange={(e) => setDisposalCode(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Ngày lập</label>
            <DateInputVi disabled={!isEditable} value={documentDate} onChange={setDocumentDate} className="w-full" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Loại xuất *</label>
            <select disabled={!isEditable} value={disposalType} onChange={(e) => setDisposalType(e.target.value as DisposalType)} className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs disabled:bg-surface-low">
              {DISPOSAL_TYPE_OPTIONS.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
            </select>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label className="block text-[11px] font-semibold mb-1">Lý do xuất hủy *</label>
            <input type="text" disabled={!isEditable} value={reason} onChange={(e) => setReason(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Ghi chú</label>
            <input type="text" disabled={!isEditable} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="Ghi chú thêm (tùy chọn)..." className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low" />
          </div>
        </div>

        {isEditable && expiredSuggestedBatches.length > 0 && (
          <div className="p-3 rounded-lg bg-rose-50/80 border border-rose-200 space-y-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-1.5 text-xs font-semibold text-rose-800">
                <AlertTriangle className="w-4 h-4 text-rose-600 shrink-0" />
                <span>Đề xuất xuất hủy: phát hiện {expiredSuggestedBatches.length} lô đã hết hạn còn tồn kho</span>
              </div>
              <button
                type="button"
                onClick={() => {
                  setLines((prev) => [...prev, ...expiredSuggestedBatches.map((b) => ({ batchId: b.batchId, disposedQuantity: b.quantityOnHand, historicalCostPrice: b.historicalCostPrice }))]);
                  toast.success(`Đã thêm ${expiredSuggestedBatches.length} lô hết hạn vào biên bản.`);
                }}
                className="h-7 px-2.5 rounded bg-rose-600 hover:bg-rose-700 text-white text-[11px] font-semibold cursor-pointer"
              >
                + Thêm tất cả ({expiredSuggestedBatches.length} lô)
              </button>
            </div>
            <div className="flex flex-wrap gap-1.5">
              {expiredSuggestedBatches.slice(0, 8).map((b) => (
                <button
                  key={b.batchId}
                  type="button"
                  onClick={() => setLines((prev) => [...prev, { batchId: b.batchId, disposedQuantity: b.quantityOnHand, historicalCostPrice: b.historicalCostPrice }])}
                  className="px-2 py-1 rounded bg-white border border-rose-200 hover:border-rose-400 text-[11px] text-rose-900 font-medium cursor-pointer"
                >
                  <span className="font-mono-data font-bold">{b.batchNumber}</span> • {b.drugName} (HSD: {formatDate(b.expiryDate)}, Tồn: {formatNumber(b.quantityOnHand)}) +
                </button>
              ))}
            </div>
          </div>
        )}

        {isEditable && (
          <div className="grid grid-cols-12 gap-2 p-3 rounded-lg bg-surface-low border border-border-hairline items-center">
            <div className="col-span-7 relative">
              <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input
                type="text"
                value={batchSearch}
                onFocus={() => setBatchDropdownOpen(true)}
                onBlur={() => setTimeout(() => setBatchDropdownOpen(false), 180)}
                onChange={(e) => { setBatchSearch(e.target.value); setAddBatchId(0); setBatchDropdownOpen(true); }}
                placeholder="Gõ mã lô hoặc tên thuốc để tìm & chọn..."
                className="w-full h-8 pl-8 pr-2.5 rounded border border-input-border bg-surface-lowest text-xs"
              />
              {batchDropdownOpen && (
                <div className="absolute left-0 right-0 top-9 z-30 max-h-56 overflow-y-auto rounded-lg border border-border-hairline bg-surface-lowest shadow-clinical-lg divide-y divide-surface-container">
                  {filteredDisposalBatches.length === 0 ? (
                    <div className="p-2.5 text-xs text-outline text-center">Không tìm thấy lô thuốc phù hợp.</div>
                  ) : (
                    filteredDisposalBatches.map((b) => {
                      const isExp = new Date(b.expiryDate).getTime() <= new Date().setHours(23, 59, 59, 999);
                      return (
                        <button
                          key={b.batchId}
                          type="button"
                          onMouseDown={(e) => {
                            e.preventDefault(); setAddBatchId(b.batchId);
                            setBatchSearch(`${b.batchNumber} — ${b.drugName} (Tồn: ${b.quantityOnHand})`);
                            setAddQty(isExp ? b.quantityOnHand : 1); setBatchDropdownOpen(false);
                          }}
                          className="w-full text-left px-3 py-2 hover:bg-surface-low text-xs flex items-center justify-between gap-2 cursor-pointer"
                        >
                          <div className="truncate"><span className="font-mono-data font-bold text-primary">{b.batchNumber}</span> — {b.drugName}</div>
                          <div className="shrink-0 text-[11px] font-mono-data text-outline">
                            Tồn: <strong>{b.quantityOnHand}</strong> • HSD: {formatDate(b.expiryDate)}
                            {isExp && <span className="ml-1 text-rose-600 font-bold">(Hết hạn)</span>}
                          </div>
                        </button>
                      );
                    })
                  )}
                </div>
              )}
            </div>
            <NumberInput min={1} fallbackValue={1} value={addQty} onValueChange={(val) => setAddQty(Math.max(1, val))} className="col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
            <button
              type="button"
              onClick={() => {
                let target = batchMap.get(addBatchId);
                if (!target && batchSearch.trim()) {
                  const q = batchSearch.trim().toLowerCase();
                  target = batches.find((b) => b.batchNumber.toLowerCase() === q || `${b.batchNumber} — ${b.drugName}`.toLowerCase().startsWith(q));
                }
                if (!target) { toast.warning('Vui lòng chọn hoặc gõ đúng mã lô thuốc cần hủy.'); return; }
                if (lines.some((l) => l.batchId === target!.batchId)) return;
                setLines((prev) => [...prev, { batchId: target!.batchId, disposedQuantity: addQty, historicalCostPrice: target!.historicalCostPrice }]);
                setAddBatchId(0); setBatchSearch(''); setAddQty(1);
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
                <tr><td colSpan={5} className="py-5 text-center text-outline">Chưa có lô thuốc nào.</td></tr>
              ) : (
                lines.map((l, idx) => {
                  const b = batchMap.get(l.batchId);
                  return (
                    <tr key={`${l.batchId}-${idx}`}>
                      <td className="py-2 px-3"><span className="font-mono-data font-bold text-primary mr-1.5">{b?.batchNumber || `#${l.batchId}`}</span><span>{b?.drugName}</span></td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(l.disposedQuantity)}</td>
                      <td className="py-2 px-3 text-right font-mono-data">{formatVnd(l.historicalCostPrice)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold text-error">{formatVnd(l.disposedQuantity * l.historicalCostPrice)}</td>
                      {isEditable && (
                        <td className="py-2 px-2 text-center">
                          <button type="button" onClick={() => setLines((p) => p.filter((_, i) => i !== idx))} className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"><Trash2 className="w-3.5 h-3.5" /></button>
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
              <button type="button" disabled={saveDraftMutation.isPending} onClick={() => saveDraftMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer">
                <Save className="w-3.5 h-3.5 text-primary" /><span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
              </button>
              {selectedId && (
                <>
                  <button type="button" disabled={!isAdmin || isSelfCreatedDraft || approveMutation.isPending} onClick={() => approveMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed">
                    <CheckCircle className="w-3.5 h-3.5" /><span>Duyệt xuất hủy (Admin)</span>
                  </button>
                  <button type="button" onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold cursor-pointer">
                    <XCircle className="w-3.5 h-3.5" /><span>Hủy nháp</span>
                  </button>
                </>
              )}
            </>
          )}
          {(selectedId !== null || lines.length > 0) && (
            <button type="button" onClick={handlePrintDisposal} className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer ml-auto">
              <Printer className="w-3.5 h-3.5 text-primary" /><span>In biên bản xuất</span>
            </button>
          )}
        </div>
      </div>
    </Modal>
  );
}
