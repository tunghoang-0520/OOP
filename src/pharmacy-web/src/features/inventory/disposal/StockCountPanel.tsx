import type { CSSProperties } from 'react';
import { AlertTriangle, ArrowRight, ClipboardCheck, PackageMinus, Printer, Scale, Search, Wallet } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatDate, formatNumber, formatVnd } from '../../../lib/formatters';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { NumberInput } from '../../../components/ui/NumberInput';
import type { useStockDisposal } from './useStockDisposal';

type DisposalState = ReturnType<typeof useStockDisposal>;

export function StockCountPanel({ state }: { state: DisposalState }) {
  const {
    countRefDate, setCountRefDate, countRows, setCountRows, evalResult,
    countSearch, setCountSearch, countFilter, setCountFilter,
    varianceRows, filteredCountRows,
    evaluateMutation, adjustStockMutation, openAdjustModal, transferToDisposal, handlePrintStockCount,
  } = state;

  return (
    <div key="count" className="space-y-4 animate-fade-slide-in">
      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 shadow-clinical animate-intro-reveal">
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <span className="font-semibold text-on-surface-variant">Ngày đối chiếu:</span>
          <DateInputVi value={countRefDate} onChange={setCountRefDate} />
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              value={countSearch}
              onChange={(e) => setCountSearch(e.target.value)}
              placeholder="Tìm mã lô hoặc tên thuốc..."
              className="h-9 pl-8 pr-3 w-56 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
          </div>
          <select
            value={countFilter}
            onChange={(e) => setCountFilter(e.target.value as 'all' | 'variance' | 'expired')}
            className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            <option value="all">Tất cả lô ({countRows.length})</option>
            <option value="variance">Có chênh lệch ({varianceRows.length})</option>
            <option value="expired">Đã hết hạn</option>
          </select>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button type="button" disabled={evaluateMutation.isPending} onClick={() => evaluateMutation.mutate()} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
            <ClipboardCheck className="w-4 h-4" />
            <span>Đối chiếu chênh lệch</span>
          </button>
          <button type="button" disabled={varianceRows.length === 0 || adjustStockMutation.isPending} onClick={openAdjustModal} className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-amber-600 text-white text-xs font-semibold hover:bg-amber-700 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 disabled:cursor-not-allowed">
            <Scale className="w-4 h-4" />
            <span>Cân bằng kho theo thực tế{varianceRows.length > 0 ? ` (${varianceRows.length})` : ''}</span>
          </button>
          <button type="button" onClick={transferToDisposal} className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary cursor-pointer transition-all duration-200">
            <span>Chuyển sang Biên bản Xuất hủy</span>
            <ArrowRight className="w-4 h-4 transition-transform duration-200 group-hover:translate-x-0.5" />
          </button>
          <button type="button" onClick={handlePrintStockCount} className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary cursor-pointer transition-all duration-200">
            <Printer className="w-4 h-4 transition-transform duration-200 group-hover:scale-110" />
            <span>In biên bản kiểm kê</span>
          </button>
        </div>
      </div>

      {evalResult && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
            <div className="flex items-center justify-between">
              <div className="text-[11px] font-semibold text-outline uppercase">Đã kiểm</div>
              <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <ClipboardCheck className="w-3.5 h-3.5" />
              </div>
            </div>
            <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{evalResult.totalCountedBatches} <span className="font-sans text-xs font-medium text-outline">lô</span></div>
          </div>
          <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
            <div className="flex items-center justify-between">
              <div className="text-[11px] font-semibold text-outline uppercase">Lô lệch / hết hạn</div>
              <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <AlertTriangle className="w-3.5 h-3.5" />
              </div>
            </div>
            <div className="font-mono-data text-2xl font-bold text-error mt-1">{evalResult.totalCountedBatches - evalResult.matchedBatchCount} <span className="font-sans text-xs font-medium text-outline">lô</span></div>
          </div>
          <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-amber-400/60 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '180ms' } as CSSProperties}>
            <div className="flex items-center justify-between">
              <div className="text-[11px] font-semibold text-outline uppercase">ĐVT đề xuất hủy</div>
              <div className="w-7 h-7 rounded-lg bg-amber-500/10 text-amber-700 flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <PackageMinus className="w-3.5 h-3.5" />
              </div>
            </div>
            <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{formatNumber(evalResult.items.reduce((sum, i) => sum + i.suggestedDisposalQuantity, 0))}</div>
          </div>
          <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '240ms' } as CSSProperties}>
            <div className="flex items-center justify-between">
              <div className="text-[11px] font-semibold text-outline uppercase">Thiệt hại thiếu hụt</div>
              <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <Wallet className="w-3.5 h-3.5" />
              </div>
            </div>
            <div className="font-mono-data text-2xl font-bold text-error mt-1">{formatVnd(evalResult.totalShortageLossValue)}</div>
          </div>
        </div>
      )}

      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
        <div className="overflow-x-auto">
        <table className="w-full text-left border-collapse text-xs">
          <thead>
            <tr className="bg-surface-low text-outline uppercase text-[11px] font-bold border-b border-border-hairline">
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
            {filteredCountRows.length === 0 ? (
              <tr>
                <td colSpan={7} className="py-8 text-center text-outline">Không tìm thấy lô thuốc phù hợp với điều kiện lọc.</td>
              </tr>
            ) : (
              filteredCountRows.map((row) => {
                const diff = row.actualQuantity - row.bookQuantity;
                const isExpiredRow = new Date(row.expiryDate).getTime() <= new Date(countRefDate).setHours(23, 59, 59, 999);
                return (
                  <tr key={row.batchId} className={cn(diff < 0 && 'bg-rose-50/40', isExpiredRow && diff === 0 && 'bg-amber-50/35')}>
                    <td className="py-2.5 px-4 font-mono-data font-bold text-primary whitespace-nowrap">{row.batchNumber}</td>
                    <td className="py-2.5 px-4 font-medium">{row.drugName}</td>
                    <td className="py-2.5 px-4 font-mono-data whitespace-nowrap">
                      <span>{formatDate(row.expiryDate)}</span>
                      {isExpiredRow && <span className="ml-1.5 px-1.5 py-0.5 rounded bg-rose-100 text-rose-700 text-[10px] font-bold">Hết hạn</span>}
                    </td>
                    <td className="py-2.5 px-4 text-right font-mono-data font-bold">{formatNumber(row.bookQuantity)}</td>
                    <td className="py-2.5 px-4 text-right">
                      <NumberInput
                        min={0}
                        value={row.actualQuantity}
                        onValueChange={(val) => {
                          const safeVal = Math.max(0, val);
                          setCountRows((prev) => prev.map((r) => (r.batchId === row.batchId ? { ...r, actualQuantity: safeVal } : r)));
                        }}
                        className="w-24 h-8 px-2 text-right rounded-md border border-input-border bg-surface-lowest font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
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
                          setCountRows((prev) => prev.map((r) => (r.batchId === row.batchId ? { ...r, note: val } : r)));
                        }}
                        placeholder="Ghi chú..."
                        className="w-full h-8 px-2 rounded-md border border-input-border bg-surface-lowest transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                      />
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
        </div>
      </div>
    </div>
  );
}
