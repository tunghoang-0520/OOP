import { useMemo, type CSSProperties } from 'react';
import { AlertTriangle, ArrowRight, CheckCircle2, ClipboardCheck, PackageMinus, Printer, RefreshCw, Search, Wallet } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatDate, formatNumber, formatVnd } from '../../../lib/formatters';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { KpiCard } from '../../../components/ui/KpiCard';
import { NumberInput } from '../../../components/ui/NumberInput';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import type { useStockDisposal } from './useStockDisposal';

type DisposalState = ReturnType<typeof useStockDisposal>;

export function StockCountPanel({ state }: { state: DisposalState }) {
  const {
    countRefDate, setCountRefDate, countRows, setCountRows, evalResult,
    countSearch, setCountSearch, countFilter, setCountFilter,
    varianceRows, filteredCountRows,
    evaluateMutation, transferToDisposal, handlePrintStockCount,
  } = state;

  // Live pre-evaluation overview calculated strictly from loaded stock count rows
  const liveOverview = useMemo(() => {
    const refEnd = new Date(countRefDate).setHours(23, 59, 59, 999);
    const total = countRows.length;
    const matched = countRows.filter((r) => r.actualQuantity === r.bookQuantity).length;
    const varied = total - matched;
    const expired = countRows.filter((r) => new Date(r.expiryDate).getTime() <= refEnd).length;
    return { total, matched, varied, expired };
  }, [countRows, countRefDate]);

  return (
    <div key="count" className="space-y-4 animate-fade-slide-in">
      <div className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 shadow-clinical animate-intro-reveal">
        <div className="flex flex-wrap items-center gap-2.5 text-xs">
          <span className="font-semibold text-on-surface-variant">Ngày đối chiếu:</span>
          <DateInputVi value={countRefDate} onChange={setCountRefDate} />
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              value={countSearch}
              onChange={(e) => setCountSearch(e.target.value)}
              placeholder="Tìm mã lô hoặc tên thuốc..."
              className="h-9 pl-8 pr-3 w-56 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
          </div>
          <select
            value={countFilter}
            onChange={(e) => setCountFilter(e.target.value as 'all' | 'variance' | 'expired')}
            className="h-9 px-2.5 rounded-lg border border-input-border bg-surface-low/50 text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            <option value="all">Tất cả lô ({countRows.length})</option>
            <option value="variance">Có chênh lệch ({varianceRows.length})</option>
            <option value="expired">Đã hết hạn ({liveOverview.expired})</option>
          </select>
          {(countSearch || countFilter !== 'all') && (
            <button
              type="button"
              onClick={() => {
                setCountSearch('');
                setCountFilter('all');
              }}
              className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
            >
              <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
            </button>
          )}
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={evaluateMutation.isPending}
            onClick={() => evaluateMutation.mutate()}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
          >
            <ClipboardCheck className="w-4 h-4" />
            <span>Đối chiếu chênh lệch</span>
          </button>
          <button
            type="button"
            onClick={transferToDisposal}
            className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary cursor-pointer transition-all duration-200"
          >
            <span>Chuyển sang Biên bản Xuất hủy</span>
            <ArrowRight className="w-4 h-4 transition-transform duration-200 group-hover:translate-x-0.5" />
          </button>
          <button
            type="button"
            onClick={handlePrintStockCount}
            className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary cursor-pointer transition-all duration-200"
          >
            <Printer className="w-4 h-4 transition-transform duration-200 group-hover:scale-110" />
            <span>In biên bản kiểm kê</span>
          </button>
        </div>
      </div>

      {evalResult ? (
        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal">
          <KpiCard
            title="Đã kiểm"
            valueText={formatNumber(evalResult.totalCountedBatches)}
            unitText="lô"
            badgeText={`Khớp: ${evalResult.matchedBatchCount}`}
            tone="primary"
            progressRatio={evalResult.totalCountedBatches > 0 ? evalResult.matchedBatchCount / evalResult.totalCountedBatches : 0.1}
            icon={<ClipboardCheck className="w-4 h-4" />}
          />
          <KpiCard
            title="Lô lệch / hết hạn"
            valueText={formatNumber(evalResult.totalCountedBatches - evalResult.matchedBatchCount)}
            unitText="lô"
            badgeText="Cần xử lý"
            tone="danger"
            progressRatio={
              evalResult.totalCountedBatches > 0
                ? (evalResult.totalCountedBatches - evalResult.matchedBatchCount) / evalResult.totalCountedBatches
                : 0.1
            }
            icon={<AlertTriangle className="w-4 h-4" />}
          />
          <KpiCard
            title="ĐVT đề xuất hủy"
            valueText={formatNumber(evalResult.items.reduce((sum, i) => sum + i.suggestedDisposalQuantity, 0))}
            unitText="ĐVT"
            badgeText="Sẵn sàng chuyển BB"
            tone="warning"
            progressRatio={0.68}
            icon={<PackageMinus className="w-4 h-4" />}
          />
          <KpiCard
            title="Thiệt hại thiếu hụt"
            valueText={formatVnd(evalResult.totalShortageLossValue)}
            badgeText="Theo giá vốn lịch sử"
            tone={evalResult.totalShortageLossValue > 0 ? 'danger' : 'success'}
            progressRatio={evalResult.totalShortageLossValue > 0 ? 0.85 : 0.1}
            icon={<Wallet className="w-4 h-4" />}
          />
        </div>
      ) : (
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 animate-intro-reveal">
          <div className="rounded-xl bg-surface-lowest border border-border-hairline px-3.5 py-2.5 flex items-center justify-between shadow-xs">
            <div>
              <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Tổng lô theo dõi</div>
              <div className="font-mono-data text-lg font-bold text-on-surface">{formatNumber(liveOverview.total)}</div>
            </div>
            <div className="w-8 h-8 rounded-lg bg-teal-50 text-primary flex items-center justify-center">
              <ClipboardCheck className="w-4 h-4" />
            </div>
          </div>
          <div className="rounded-xl bg-surface-lowest border border-border-hairline px-3.5 py-2.5 flex items-center justify-between shadow-xs">
            <div>
              <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Khớp sổ sách</div>
              <div className="font-mono-data text-lg font-bold text-emerald-700">{formatNumber(liveOverview.matched)}</div>
            </div>
            <div className="w-8 h-8 rounded-lg bg-emerald-50 text-emerald-700 flex items-center justify-center">
              <CheckCircle2 className="w-4 h-4" />
            </div>
          </div>
          <div className="rounded-xl bg-surface-lowest border border-border-hairline px-3.5 py-2.5 flex items-center justify-between shadow-xs">
            <div>
              <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Đang lệch SL</div>
              <div className={cn('font-mono-data text-lg font-bold', liveOverview.varied > 0 ? 'text-amber-700' : 'text-on-surface')}>
                {formatNumber(liveOverview.varied)}
              </div>
            </div>
            <div className="w-8 h-8 rounded-lg bg-amber-50 text-amber-700 flex items-center justify-center">
              <PackageMinus className="w-4 h-4" />
            </div>
          </div>
          <div className="rounded-xl bg-surface-lowest border border-border-hairline px-3.5 py-2.5 flex items-center justify-between shadow-xs">
            <div>
              <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Lô đã hết hạn</div>
              <div className={cn('font-mono-data text-lg font-bold', liveOverview.expired > 0 ? 'text-error' : 'text-emerald-700')}>
                {formatNumber(liveOverview.expired)}
              </div>
            </div>
            <div className="w-8 h-8 rounded-lg bg-rose-50 text-error flex items-center justify-center">
              <AlertTriangle className="w-4 h-4" />
            </div>
          </div>
        </div>
      )}

      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
        <div className="max-h-[540px] overflow-auto custom-scroll">
          <table className="w-full text-left border-collapse text-xs">
            <thead className="sticky top-0 z-10 bg-surface-low border-b border-border-hairline shadow-xs">
              <tr className="text-outline uppercase text-[10.5px] font-bold tracking-wider">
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
                  <td colSpan={7} className="py-10 text-center text-outline">Không tìm thấy lô thuốc phù hợp với điều kiện lọc.</td>
                </tr>
              ) : (
                filteredCountRows.map((row) => {
                  const diff = row.actualQuantity - row.bookQuantity;
                  const isExpiredRow = new Date(row.expiryDate).getTime() <= new Date(countRefDate).setHours(23, 59, 59, 999);
                  return (
                    <tr
                      key={row.batchId}
                      className={cn(
                        'transition-colors hover:bg-teal-50/35',
                        diff < 0 && 'bg-rose-50/45 hover:bg-rose-50/70',
                        isExpiredRow && diff === 0 && 'bg-amber-50/40 hover:bg-amber-50/65'
                      )}
                    >
                      <td className="py-2.5 px-4 font-mono-data font-bold text-primary whitespace-nowrap">{row.batchNumber}</td>
                      <td className="py-2.5 px-4 font-medium text-on-surface">{row.drugName}</td>
                      <td className="py-2.5 px-4 font-mono-data whitespace-nowrap">
                        <div className="flex items-center gap-1.5">
                          <span>{formatDate(row.expiryDate)}</span>
                          {isExpiredRow && <StatusBadge label="Hết hạn" tone="danger" dot={false} />}
                        </div>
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
                      <td className="py-2.5 px-4 text-right whitespace-nowrap">
                        <span
                          className={cn(
                            'inline-flex items-center justify-center min-w-[44px] px-2 py-0.5 rounded-full font-mono-data text-[11px] font-bold',
                            diff < 0
                              ? 'bg-rose-100 text-rose-700'
                              : diff > 0
                                ? 'bg-emerald-100 text-emerald-700'
                                : 'bg-slate-100 text-slate-600'
                          )}
                        >
                          {diff > 0 ? `+${formatNumber(diff)}` : formatNumber(diff)}
                        </span>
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
                          className="w-full h-8 px-2.5 rounded-md border border-input-border bg-surface-lowest transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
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
