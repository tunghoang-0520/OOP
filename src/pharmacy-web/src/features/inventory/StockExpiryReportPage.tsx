import { useEffect, useMemo, useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Boxes, Calendar, Layers, List, PackageCheck, RefreshCw, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { cn } from '../../lib/cn';
import { formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useInventoryRules } from './useInventoryRules';
import { StockExpiryCharts } from './components/StockExpiryCharts';
import { BatchExpiryBreakdownPanel } from './components/BatchExpiryBreakdownPanel';

interface Bc01Result {
  referenceDate: string;
  warningDays: number;
  totalBatches: number;
  nearExpiryBatchCount: number;
  expiredBatchCount: number;
  totalUnitsInStock: number;
  totalStockCostValue: number;
  items: {
    row: {
      batchId: number;
      drugCode: string;
      drugName: string;
      unit: string;
      batchNumber: string;
      manufactureDate: string;
      expiryDate: string;
      quantityOnHand: number;
      historicalCostPrice: number;
    };
    daysRemaining: number;
    isNearExpiry: boolean;
    isExpired: boolean;
    stockValue: number;
  }[];
}

type Bc01ViewMode = 'drug' | 'batch';
type RiskLevel = 'expired' | 'near' | 'safe';

interface DrugSummaryRow {
  drugCode: string;
  drugName: string;
  unit: string;
  batchCount: number;
  totalQuantity: number;
  totalStockValue: number;
  earliestExpiryDate: string;
  minDaysRemaining: number;
  highestRisk: RiskLevel;
}

interface ExpiryBucket {
  key: 'expired' | 'd30' | 'd60' | 'd90' | 'safe';
  label: string;
  count: number;
  value: number;
  accentClass: string;
  dotClass: string;
}

export function StockExpiryReportPage() {
  const { rules } = useInventoryRules();
  const [refDate, setRefDate] = useState(toIsoDateInput(new Date()));
  const [warningDays, setWarningDays] = useState<number>(rules.nearExpiryWarningDays || 30);
  const [hasUserChangedWarningDays, setHasUserChangedWarningDays] = useState(false);
  const [onlyNearOrExpired, setOnlyNearOrExpired] = useState(false);
  const [viewMode, setViewMode] = useState<Bc01ViewMode>('drug');

  useEffect(() => {
    if (!hasUserChangedWarningDays && rules.nearExpiryWarningDays > 0) {
      setWarningDays(rules.nearExpiryWarningDays);
    }
  }, [rules.nearExpiryWarningDays, hasUserChangedWarningDays]);

  const { data: bc01, isLoading, isError, error } = useQuery({
    queryKey: ['report-bc01', refDate, warningDays, onlyNearOrExpired],
    queryFn: () => {
      const p = new URLSearchParams({
        referenceDate: refDate,
        warningDays: String(warningDays),
        onlyNearOrExpired: String(onlyNearOrExpired),
      });
      return apiGet<Bc01Result>(`/api/reports/bc01?${p.toString()}`);
    },
  });

  const expiryBuckets = useMemo<ExpiryBucket[]>(() => {
    const items = bc01?.items ?? [];
    const buckets: ExpiryBucket[] = [
      { key: 'expired', label: 'Đã hết hạn', count: 0, value: 0, accentClass: 'border-rose-200/80 bg-rose-50/45 text-error', dotClass: 'bg-error' },
      { key: 'd30', label: '≤ 30 ngày', count: 0, value: 0, accentClass: 'border-orange-200/80 bg-orange-50/45 text-orange-700', dotClass: 'bg-orange-500' },
      { key: 'd60', label: '31–60 ngày', count: 0, value: 0, accentClass: 'border-amber-200/80 bg-amber-50/45 text-amber-700', dotClass: 'bg-amber-500' },
      { key: 'd90', label: '61–90 ngày', count: 0, value: 0, accentClass: 'border-sky-200/80 bg-sky-50/45 text-sky-700', dotClass: 'bg-sky-500' },
      { key: 'safe', label: 'An toàn > 90 ngày', count: 0, value: 0, accentClass: 'border-emerald-200/80 bg-emerald-50/45 text-emerald-700', dotClass: 'bg-emerald-500' },
    ];

    for (const item of items) {
      let target: ExpiryBucket;
      if (item.isExpired || item.daysRemaining < 0) {
        target = buckets[0];
      } else if (item.daysRemaining <= 30) {
        target = buckets[1];
      } else if (item.daysRemaining <= 60) {
        target = buckets[2];
      } else if (item.daysRemaining <= 90) {
        target = buckets[3];
      } else {
        target = buckets[4];
      }
      target.count += 1;
      target.value += item.stockValue;
    }

    return buckets;
  }, [bc01?.items]);

  const drugSummaries = useMemo<DrugSummaryRow[]>(() => {
    const items = bc01?.items ?? [];
    const map = new Map<string, DrugSummaryRow>();

    for (const item of items) {
      const risk: RiskLevel = item.isExpired ? 'expired' : item.isNearExpiry ? 'near' : 'safe';
      const existing = map.get(item.row.drugCode);
      if (!existing) {
        map.set(item.row.drugCode, {
          drugCode: item.row.drugCode,
          drugName: item.row.drugName,
          unit: item.row.unit,
          batchCount: 1,
          totalQuantity: item.row.quantityOnHand,
          totalStockValue: item.stockValue,
          earliestExpiryDate: item.row.expiryDate,
          minDaysRemaining: item.daysRemaining,
          highestRisk: risk,
        });
      } else {
        existing.batchCount += 1;
        existing.totalQuantity += item.row.quantityOnHand;
        existing.totalStockValue += item.stockValue;
        if (item.daysRemaining < existing.minDaysRemaining) {
          existing.minDaysRemaining = item.daysRemaining;
          existing.earliestExpiryDate = item.row.expiryDate;
        }
        if (risk === 'expired' || (risk === 'near' && existing.highestRisk === 'safe')) {
          existing.highestRisk = risk;
        }
      }
    }

    return Array.from(map.values()).sort((a, b) => a.minDaysRemaining - b.minDaysRemaining);
  }, [bc01?.items]);

  const drugCols: DataTableColumn<DrugSummaryRow>[] = [
    {
      key: 'drug',
      header: 'Thuốc',
      filterValue: (d) => `${d.drugName} ${d.drugCode}`,
      filterPlaceholder: 'Tìm tên thuốc, mã thuốc...',
      render: (d) => (
        <div>
          <div className="font-semibold text-on-surface">{d.drugName}</div>
          <div className="text-[11px] text-outline font-mono-data">{d.drugCode}</div>
        </div>
      ),
    },
    {
      key: 'batches',
      header: 'Số lô đang tồn',
      align: 'right',
      render: (d) => <span className="font-mono-data font-semibold">{formatNumber(d.batchCount)} lô</span>,
    },
    {
      key: 'qty',
      header: 'Tổng SL tồn',
      align: 'right',
      render: (d) => (
        <span className="font-mono-data font-bold">
          {formatNumber(d.totalQuantity)} <span className="font-sans text-[11px] font-medium text-outline">{d.unit}</span>
        </span>
      ),
    },
    {
      key: 'earliestExp',
      header: 'HSD gần nhất',
      render: (d) => (
        <div className="flex flex-col">
          <span className="font-mono-data text-xs font-semibold">{formatDate(d.earliestExpiryDate)}</span>
          <span className={cn(
            'font-mono-data text-[11px]',
            d.minDaysRemaining < 0 ? 'text-error font-semibold' : d.highestRisk === 'near' ? 'text-amber-700' : 'text-outline'
          )}>
            {d.minDaysRemaining < 0 ? `Quá hạn ${Math.abs(d.minDaysRemaining)} ngày` : `Còn ${d.minDaysRemaining} ngày`}
          </span>
        </div>
      ),
    },
    {
      key: 'val',
      header: 'Tổng giá trị vốn tồn',
      align: 'right',
      render: (d) => <span className="font-mono-data font-bold text-primary">{formatVnd(d.totalStockValue)}</span>,
    },
    {
      key: 'status',
      header: 'Mức cảnh báo cao nhất',
      render: (d) => (
        <StatusBadge
          label={d.highestRisk === 'expired' ? 'Hết hạn' : d.highestRisk === 'near' ? 'Cận date' : 'An toàn'}
          tone={d.highestRisk === 'expired' ? 'danger' : d.highestRisk === 'near' ? 'warning' : 'safe'}
          dot
        />
      ),
    },
  ];

  const batchCols: DataTableColumn<Bc01Result['items'][number]>[] = [
    { key: 'batch', header: 'Số Lô', render: (i) => <span className="font-mono-data font-bold text-primary">{i.row.batchNumber}</span> },
    {
      key: 'drug',
      header: 'Thuốc',
      render: (i) => (
        <div>
          <div className="font-semibold">{i.row.drugName}</div>
          <div className="text-[11px] text-outline">{i.row.drugCode}</div>
        </div>
      ),
    },
    { key: 'exp', header: 'HSD', render: (i) => <span className="font-mono-data text-xs">{formatDate(i.row.expiryDate)}</span> },
    { key: 'rem', header: 'Còn lại', align: 'right', render: (i) => <span className="font-mono-data">{i.daysRemaining} ngày</span> },
    { key: 'qty', header: 'SL Tồn', align: 'right', render: (i) => <span className="font-mono-data font-bold">{formatNumber(i.row.quantityOnHand)} {i.row.unit}</span> },
    { key: 'val', header: 'Giá trị tồn', align: 'right', render: (i) => <span className="font-mono-data font-bold">{formatVnd(i.stockValue)}</span> },
    {
      key: 'status',
      header: 'Cảnh báo',
      render: (i) => (
        <StatusBadge
          label={i.isExpired ? 'Hết hạn' : i.isNearExpiry ? 'Cận date' : 'An toàn'}
          tone={i.isExpired ? 'danger' : i.isNearExpiry ? 'warning' : 'safe'}
          dot
        />
      ),
    },
  ];

  const hasCustomWarningOption = ![30, 60, 90].includes(warningDays);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Tồn kho (BC01)
        </h2>
        <ExportFormatToolbar
          reportType="bc01"
          queryParams={{ referenceDate: refDate, warningDays, onlyNearOrExpired }}
        />
      </div>

      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="flex flex-wrap items-center gap-3">
          <label className="inline-flex items-center gap-1.5">
            <span className="font-semibold text-on-surface-variant">Mốc kiểm tra:</span>
            <DateInputVi value={refDate} onChange={setRefDate} className="h-9 px-2.5 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
          </label>
          <div className="inline-flex items-center gap-1.5">
            <span className="font-semibold text-on-surface-variant">Ngưỡng cận date:</span>
            <div className="inline-flex items-center p-0.5 rounded-lg bg-surface-low border border-border-hairline">
              {[30, 60, 90].map((days) => (
                <button
                  key={days}
                  type="button"
                  onClick={() => {
                    setHasUserChangedWarningDays(true);
                    setWarningDays(days);
                  }}
                  className={cn(
                    'h-7 px-2.5 rounded-md text-xs font-semibold transition-all cursor-pointer',
                    warningDays === days
                      ? 'bg-primary text-white shadow-xs'
                      : 'text-on-surface-variant hover:text-primary'
                  )}
                >
                  {days} ngày
                </button>
              ))}
            </div>
            {hasCustomWarningOption && (
              <span className="px-2 py-1 rounded-md bg-teal-50 border border-teal-200 text-primary font-semibold">
                Tùy chỉnh: {warningDays} ngày
              </span>
            )}
          </div>
          <label className="inline-flex items-center gap-1.5 cursor-pointer text-on-surface-variant font-medium">
            <input type="checkbox" checked={onlyNearOrExpired} onChange={(e) => setOnlyNearOrExpired(e.target.checked)} className="accent-primary" />
            <span>Chỉ lô cận date / hết hạn</span>
          </label>
        </div>
        {onlyNearOrExpired && (
          <button
            type="button"
            onClick={() => setOnlyNearOrExpired(false)}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        )}
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo tồn kho. Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
            <KpiCard
              title="Tổng số lô theo dõi"
              valueText={formatNumber(bc01?.totalBatches)}
              unitText="lô"
              badgeText={`Mốc: ${warningDays} ngày`}
              subText={`${formatNumber(drugSummaries.length)} mặt hàng thuốc`}
              tone="primary"
              progressRatio={(bc01?.totalBatches ?? 0) > 0 ? 0.8 : 0.1}
              icon={<Boxes className="w-4 h-4" />}
            />
            <KpiCard
              title="Tổng đơn vị tồn"
              valueText={formatNumber(bc01?.totalUnitsInStock)}
              unitText="ĐVT"
              badgeText="Tồn khả dụng"
              subText="Tính theo đơn vị cơ bản"
              tone="success"
              progressRatio={(bc01?.totalUnitsInStock ?? 0) > 0 ? 0.82 : 0.1}
              icon={<PackageCheck className="w-4 h-4" />}
            />
            <KpiCard
              title="Lô cận hạn / quá hạn"
              valueText={formatNumber((bc01?.nearExpiryBatchCount ?? 0) + (bc01?.expiredBatchCount ?? 0))}
              unitText="lô"
              badgeText={`Quá hạn: ${bc01?.expiredBatchCount ?? 0}`}
              subText={`Cận hạn: ${bc01?.nearExpiryBatchCount ?? 0} lô`}
              tone={
                (bc01?.expiredBatchCount ?? 0) > 0
                  ? 'danger'
                  : (bc01?.nearExpiryBatchCount ?? 0) > 0
                    ? 'warning'
                    : 'success'
              }
              progressRatio={
                (bc01?.totalBatches ?? 0) > 0
                  ? ((bc01?.nearExpiryBatchCount ?? 0) + (bc01?.expiredBatchCount ?? 0)) / (bc01?.totalBatches ?? 1)
                  : 0.1
              }
              icon={<Calendar className="w-4 h-4" />}
              onClick={() => setOnlyNearOrExpired((v) => !v)}
            />
            <KpiCard
              title="Tổng giá trị vốn tồn kho"
              valueText={formatVnd(bc01?.totalStockCostValue ?? 0)}
              badgeText="Giá vốn lịch sử"
              subText="Khớp sổ kho FEFO"
              tone="primaryDark"
              progressRatio={(bc01?.totalStockCostValue ?? 0) > 0 ? 0.85 : 0.1}
              icon={<Wallet className="w-4 h-4" />}
            />
          </div>

          {/* Expiry Risk Breakdown Strip */}
          <div
            className="bg-surface-low p-3 rounded-xl border border-border-hairline shadow-clinical animate-intro-reveal"
            style={{ '--stagger-delay': '260ms' } as CSSProperties}
          >
            <div className="text-[11px] font-semibold uppercase text-outline mb-2">
              Phân bổ rủi ro hạn dùng
            </div>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-2">
              {expiryBuckets.map((bucket) => (
                <div
                  key={bucket.key}
                  className={cn(
                    'rounded-lg border px-3 py-2 flex flex-col gap-0.5 transition-colors',
                    bucket.accentClass
                  )}
                >
                  <div className="flex items-center gap-1.5 text-[11px] font-semibold">
                    <span className={cn('w-2 h-2 rounded-full shrink-0', bucket.dotClass)} />
                    <span className="truncate">{bucket.label}</span>
                  </div>
                  <div className="font-mono-data text-sm font-bold text-on-surface">
                    {formatNumber(bucket.count)} <span className="font-sans text-[11px] font-medium text-outline">lô</span>
                  </div>
                  <div className="font-mono-data text-[11px] font-medium text-on-surface-variant">
                    {formatVnd(bucket.value)}
                  </div>
                </div>
              ))}
            </div>
          </div>

          {/* Recharts Visualizations */}
          <div className="animate-intro-reveal" style={{ '--stagger-delay': '270ms' } as CSSProperties}>
            <StockExpiryCharts
              items={bc01?.items ?? []}
              drugSummaries={drugSummaries}
              loading={isLoading}
            />
          </div>

          {/* 5-Horizon GPP Expiry Risk Breakdown */}
          <div className="animate-intro-reveal" style={{ '--stagger-delay': '275ms' } as CSSProperties}>
            <BatchExpiryBreakdownPanel
              items={bc01?.items ?? []}
              activeWarningDays={warningDays}
              onSelectWarningDays={(days) => {
                setHasUserChangedWarningDays(true);
                setWarningDays(days);
              }}
            />
          </div>

          {/* 2-Mode View Switcher */}
          <div
            className="flex flex-wrap items-center justify-between gap-2 animate-intro-reveal"
            style={{ '--stagger-delay': '280ms' } as CSSProperties}
          >
            <div className="inline-flex items-center p-1 rounded-lg bg-surface-low border border-border-hairline">
              <button
                type="button"
                onClick={() => setViewMode('drug')}
                className={cn(
                  'inline-flex items-center gap-1.5 h-8 px-3 rounded-md text-xs font-semibold transition-all duration-150 cursor-pointer',
                  viewMode === 'drug'
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-on-surface-variant hover:text-on-surface'
                )}
              >
                <Layers className="w-3.5 h-3.5" />
                <span>Tổng hợp theo Thuốc</span>
                <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-low text-outline">
                  {formatNumber(drugSummaries.length)}
                </span>
              </button>
              <button
                type="button"
                onClick={() => setViewMode('batch')}
                className={cn(
                  'inline-flex items-center gap-1.5 h-8 px-3 rounded-md text-xs font-semibold transition-all duration-150 cursor-pointer',
                  viewMode === 'batch'
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-on-surface-variant hover:text-on-surface'
                )}
              >
                <List className="w-3.5 h-3.5" />
                <span>Chi tiết theo Lô</span>
                <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-low text-outline">
                  {formatNumber(bc01?.items.length ?? 0)}
                </span>
              </button>
            </div>
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '300ms' } as CSSProperties}>
            {viewMode === 'drug' ? (
              <DataTable
                columns={drugCols}
                data={drugSummaries}
                rowKey={(d) => d.drugCode}
                loading={isLoading}
              />
            ) : (
              <DataTable
                columns={batchCols}
                data={bc01?.items ?? []}
                rowKey={(i) => i.row.batchId}
                loading={isLoading}
              />
            )}
          </div>
        </>
      )}
    </div>
  );
}
