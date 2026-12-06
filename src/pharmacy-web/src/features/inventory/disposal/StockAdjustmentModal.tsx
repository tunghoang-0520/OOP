import { Scale, X } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatNumber } from '../../../lib/formatters';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import type { useStockDisposal } from './useStockDisposal';

type DisposalState = ReturnType<typeof useStockDisposal>;

export function StockAdjustmentModal({ state }: { state: DisposalState }) {
  const {
    showAdjustModal, setShowAdjustModal, adjCode, setAdjCode, adjDate, setAdjDate,
    adjReason, setAdjReason, adjNotes, setAdjNotes, varianceRows, adjustStockMutation,
  } = state;

  if (!showAdjustModal) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/45 p-4">
      <div className="w-full max-w-2xl rounded-xl bg-surface-lowest border border-border-hairline shadow-xl overflow-hidden">
        <div className="flex items-center justify-between px-5 py-3.5 border-b border-surface-container bg-surface-low">
          <div className="flex items-center gap-2">
            <Scale className="w-4 h-4 text-amber-600" />
            <h3 className="font-headline text-sm font-bold text-on-surface">
              Xác nhận Cân bằng kho theo thực tế ({varianceRows.length} lô lệch)
            </h3>
          </div>
          <button type="button" onClick={() => setShowAdjustModal(false)} className="p-1 rounded hover:bg-surface-container text-on-surface-variant cursor-pointer">
            <X className="w-4 h-4" />
          </button>
        </div>

        <div className="p-5 space-y-4 max-h-[75vh] overflow-y-auto">
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã phiếu điều chỉnh *</label>
              <input type="text" value={adjCode} onChange={(e) => setAdjCode(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày điều chỉnh *</label>
              <DateInputVi value={adjDate} onChange={setAdjDate} className="w-full" />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Lý do cân bằng kho *</label>
            <input type="text" value={adjReason} onChange={(e) => setAdjReason(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs" />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Ghi chú</label>
            <input type="text" value={adjNotes} onChange={(e) => setAdjNotes(e.target.value)} placeholder="Ghi chú thêm (tùy chọn)..." className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs" />
          </div>

          <div className="border border-border-hairline rounded-lg overflow-hidden">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[10px]">
                  <th className="py-2 px-3">Mã lô</th>
                  <th className="py-2 px-3">Tên thuốc</th>
                  <th className="py-2 px-3 text-right">Sổ sách</th>
                  <th className="py-2 px-3 text-right">Thực tế</th>
                  <th className="py-2 px-3 text-right">Chênh lệch</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {varianceRows.map((r) => {
                  const diff = r.actualQuantity - r.bookQuantity;
                  return (
                    <tr key={r.batchId}>
                      <td className="py-2 px-3 font-mono-data font-bold text-primary">{r.batchNumber}</td>
                      <td className="py-2 px-3">{r.drugName}</td>
                      <td className="py-2 px-3 text-right font-mono-data">{formatNumber(r.bookQuantity)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(r.actualQuantity)}</td>
                      <td className={cn('py-2 px-3 text-right font-mono-data font-bold', diff < 0 ? 'text-error' : 'text-tertiary')}>
                        {diff > 0 ? `+${formatNumber(diff)}` : formatNumber(diff)}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>

        <div className="flex items-center justify-end gap-2 px-5 py-3.5 border-t border-surface-container bg-surface-low">
          <button type="button" onClick={() => setShowAdjustModal(false)} className="h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-container cursor-pointer">
            Hủy
          </button>
          <button type="button" disabled={adjustStockMutation.isPending} onClick={() => adjustStockMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold cursor-pointer disabled:opacity-50">
            <Scale className="w-3.5 h-3.5" />
            <span>{adjustStockMutation.isPending ? 'Đang cân bằng...' : 'Xác nhận cân bằng kho'}</span>
          </button>
        </div>
      </div>
    </div>
  );
}
