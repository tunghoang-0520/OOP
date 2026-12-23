import { useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import { AlertOctagon, AlertTriangle, ArrowRight, Clock, ShieldCheck, Timer } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatNumber, formatVnd } from '../../../lib/formatters';

export interface ExpiryBreakdownItem {
  row: {
    batchId: number;
    quantityOnHand: number;
  };
  daysRemaining: number;
  isExpired: boolean;
  stockValue: number;
}

export interface BatchExpiryBreakdownPanelProps {
  items: ExpiryBreakdownItem[];
  activeWarningDays: number;
  onSelectWarningDays: (days: number) => void;
}

interface HorizonBucket {
  key: 'expired' | 'critical' | 'warning' | 'watch' | 'safe';
  title: string;
  rangeLabel: string;
  guidance: string;
  batchCount: number;
  unitCount: number;
  costValue: number;
  icon: React.ReactNode;
  barClass: string;
  cardClass: string;
  badgeClass: string;
  thresholdDays?: number;
}

/**
 * Compute and render the 5 GPP expiry risk horizons purely from already-loaded BC01 report rows.
 */
export function BatchExpiryBreakdownPanel({
  items,
  activeWarningDays,
  onSelectWarningDays,
}: BatchExpiryBreakdownPanelProps) {
  const navigate = useNavigate();

  const { buckets, totalCostValue } = useMemo(() => {
    const result: HorizonBucket[] = [
      {
        key: 'expired',
        title: 'Đã quá hạn',
        rangeLabel: '≤ 0 ngày',
        guidance: 'Khóa bán ngay & lập phiếu xuất hủy (PXH)',
        batchCount: 0,
        unitCount: 0,
        costValue: 0,
        icon: <AlertOctagon className="w-4 h-4 text-error" />,
        barClass: 'bg-rose-500',
        cardClass: 'border-rose-200/80 bg-rose-50/40',
        badgeClass: 'bg-rose-100 text-rose-700',
      },
      {
        key: 'critical',
        title: 'Cận hạn khẩn cấp',
        rangeLabel: '1–30 ngày',
        guidance: 'Ưu tiên xuất FEFO tối đa trong tháng',
        batchCount: 0,
        unitCount: 0,
        costValue: 0,
        icon: <AlertTriangle className="w-4 h-4 text-orange-600" />,
        barClass: 'bg-orange-500',
        cardClass: 'border-orange-200/80 bg-orange-50/40',
        badgeClass: 'bg-orange-100 text-orange-700',
        thresholdDays: 30,
      },
      {
        key: 'warning',
        title: 'Cảnh báo sớm',
        rangeLabel: '31–60 ngày',
        guidance: 'Đẩy mạnh luân chuyển FEFO & rà soát khuyến mãi',
        batchCount: 0,
        unitCount: 0,
        costValue: 0,
        icon: <Timer className="w-4 h-4 text-amber-600" />,
        barClass: 'bg-amber-500',
        cardClass: 'border-amber-200/80 bg-amber-50/40',
        badgeClass: 'bg-amber-100 text-amber-800',
        thresholdDays: 60,
      },
      {
        key: 'watch',
        title: 'Theo dõi định kỳ',
        rangeLabel: '61–90 ngày',
        guidance: 'Giám sát tốc độ bán & hạn chế nhập trùng lô',
        batchCount: 0,
        unitCount: 0,
        costValue: 0,
        icon: <Clock className="w-4 h-4 text-sky-600" />,
        barClass: 'bg-sky-500',
        cardClass: 'border-sky-200/80 bg-sky-50/40',
        badgeClass: 'bg-sky-100 text-sky-700',
        thresholdDays: 90,
      },
      {
        key: 'safe',
        title: 'An toàn GPP',
        rangeLabel: '> 90 ngày',
        guidance: 'Đạt chuẩn hạn dùng bảo quản dài hạn',
        batchCount: 0,
        unitCount: 0,
        costValue: 0,
        icon: <ShieldCheck className="w-4 h-4 text-emerald-600" />,
        barClass: 'bg-emerald-500',
        cardClass: 'border-emerald-200/80 bg-emerald-50/40',
        badgeClass: 'bg-emerald-100 text-emerald-700',
      },
    ];

    let totalValue = 0;

    for (const item of items) {
      let bucket: HorizonBucket;
      if (item.isExpired || item.daysRemaining <= 0) {
        bucket = result[0];
      } else if (item.daysRemaining <= 30) {
        bucket = result[1];
      } else if (item.daysRemaining <= 60) {
        bucket = result[2];
      } else if (item.daysRemaining <= 90) {
        bucket = result[3];
      } else {
        bucket = result[4];
      }

      bucket.batchCount += 1;
      bucket.unitCount += item.row.quantityOnHand;
      bucket.costValue += item.stockValue;
      totalValue += item.stockValue;
    }

    return { buckets: result, totalCostValue: totalValue };
  }, [items]);

  if (items.length === 0) return null;

  return (
    <div className="bg-surface-lowest rounded-xl border border-border-hairline p-4 shadow-clinical space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h3 className="text-sm font-bold text-on-surface">
            Phân tích rủi ro hạn dùng theo 5 mốc GPP
          </h3>
          <p className="text-xs text-outline mt-0.5">
            Tỷ trọng vốn tồn kho theo từng khung thời gian còn lại để chủ động điều phối FEFO và xuất hủy
          </p>
        </div>
        <span className="font-mono-data text-xs font-semibold text-on-surface-variant bg-surface-low px-2.5 py-1 rounded-lg border border-border-hairline">
          Tổng vốn phân tích: {formatVnd(totalCostValue)}
        </span>
      </div>

      {/* Stacked proportion bar */}
      {totalCostValue > 0 && (
        <div className="h-3 rounded-full overflow-hidden flex bg-surface-container border border-border-hairline">
          {buckets.map((b) => {
            const share = (b.costValue / totalCostValue) * 100;
            if (share <= 0) return null;
            return (
              <div
                key={b.key}
                title={`${b.title} (${b.rangeLabel}): ${formatVnd(b.costValue)} (${share.toFixed(1)}%)`}
                className={cn('h-full transition-all duration-300', b.barClass)}
                style={{ width: `${share}%` }}
              />
            );
          })}
        </div>
      )}

      {/* Horizon detail rows */}
      <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-5 gap-2.5">
        {buckets.map((bucket) => {
          const sharePercent = totalCostValue > 0 ? (bucket.costValue / totalCostValue) * 100 : 0;
          const isThresholdActive = bucket.thresholdDays != null && activeWarningDays === bucket.thresholdDays;

          return (
            <div
              key={bucket.key}
              className={cn(
                'rounded-xl border p-3 flex flex-col justify-between gap-2.5 transition-all',
                bucket.cardClass,
                isThresholdActive && 'ring-2 ring-primary/35',
              )}
            >
              <div className="space-y-1.5">
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-center gap-1.5 min-w-0">
                    {bucket.icon}
                    <span className="text-xs font-bold text-on-surface truncate">{bucket.title}</span>
                  </div>
                  <span className={cn('px-1.5 py-0.5 rounded text-[10px] font-mono-data font-bold shrink-0', bucket.badgeClass)}>
                    {bucket.rangeLabel}
                  </span>
                </div>

                <div className="flex items-baseline justify-between gap-2">
                  <span className="font-mono-data text-base font-bold text-on-surface">
                    {formatNumber(bucket.batchCount)} <span className="font-sans text-[11px] font-medium text-outline">lô</span>
                  </span>
                  <span className="font-mono-data text-[11px] font-semibold text-on-surface-variant">
                    {formatNumber(bucket.unitCount)} ĐVT
                  </span>
                </div>

                <div className="space-y-1">
                  <div className="flex items-center justify-between text-[11px]">
                    <span className="font-mono-data font-bold text-on-surface">{formatVnd(bucket.costValue)}</span>
                    <span className="font-mono-data text-outline">{sharePercent.toFixed(1)}%</span>
                  </div>
                  <div className="h-1.5 rounded-full bg-white/80 overflow-hidden">
                    <div
                      className={cn('h-full rounded-full transition-all duration-300', bucket.barClass)}
                      style={{ width: `${Math.min(100, sharePercent)}%` }}
                    />
                  </div>
                </div>

                <p className="text-[11px] text-on-surface-variant leading-snug">{bucket.guidance}</p>
              </div>

              {bucket.key === 'expired' ? (
                <button
                  type="button"
                  onClick={() => navigate('/disposals')}
                  className="w-full inline-flex items-center justify-center gap-1 h-7 px-2 rounded-lg bg-white border border-rose-200 text-[11px] font-semibold text-error hover:bg-rose-50 transition-colors cursor-pointer"
                >
                  <span>Lập phiếu xuất hủy</span>
                  <ArrowRight className="w-3 h-3" />
                </button>
              ) : bucket.thresholdDays != null ? (
                <button
                  type="button"
                  onClick={() => onSelectWarningDays(bucket.thresholdDays as number)}
                  className={cn(
                    'w-full inline-flex items-center justify-center gap-1 h-7 px-2 rounded-lg border text-[11px] font-semibold transition-colors cursor-pointer',
                    isThresholdActive
                      ? 'bg-primary text-white border-primary'
                      : 'bg-white text-on-surface border-border-hairline hover:border-primary hover:text-primary',
                  )}
                >
                  <span>{isThresholdActive ? `Đang dùng mốc ${bucket.thresholdDays} ngày` : `Đặt mốc ${bucket.thresholdDays} ngày`}</span>
                </button>
              ) : (
                <div className="h-7 px-2 rounded-lg bg-white/60 border border-emerald-200/70 flex items-center justify-center text-[11px] font-semibold text-emerald-700">
                  Vận hành ổn định
                </div>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
