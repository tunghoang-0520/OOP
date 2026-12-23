import { useMemo } from 'react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { BarChart3, PieChart as PieChartIcon } from 'lucide-react';
import { formatNumber, formatVnd } from '../../../lib/formatters';

export interface StockExpiryBatchItem {
  row: {
    batchId: number;
    drugCode: string;
    drugName: string;
    unit: string;
    quantityOnHand: number;
  };
  daysRemaining: number;
  isNearExpiry: boolean;
  isExpired: boolean;
  stockValue: number;
}

export interface StockExpiryDrugSummary {
  drugCode: string;
  drugName: string;
  unit: string;
  batchCount: number;
  totalQuantity: number;
  totalStockValue: number;
}

interface StockExpiryChartsProps {
  items: StockExpiryBatchItem[];
  drugSummaries: StockExpiryDrugSummary[];
  loading?: boolean;
}

interface DonutDatum {
  key: 'safe' | 'near' | 'expired' | 'empty';
  name: string;
  count: number;
  value: number;
  color: string;
}

interface TopDrugDatum {
  drugCode: string;
  drugName: string;
  shortName: string;
  unit: string;
  totalQuantity: number;
  totalStockValue: number;
}

interface DonutTooltipProps {
  active?: boolean;
  payload?: Array<{ payload: DonutDatum }>;
  totalBatches: number;
}

interface BarTooltipProps {
  active?: boolean;
  payload?: Array<{ payload: TopDrugDatum }>;
}

const BAR_COLORS = [
  '#00685f',
  '#0b877d',
  '#0f766e',
  '#14b8a6',
  '#059669',
  '#10b981',
  '#34d399',
  '#64748b',
];

function formatCompactVnd(value: number): string {
  if (Math.abs(value) >= 1_000_000) {
    return `${(value / 1_000_000).toFixed(value >= 10_000_000 ? 0 : 1)}tr`;
  }
  if (Math.abs(value) >= 1_000) {
    return `${Math.round(value / 1_000)}k`;
  }
  return String(Math.round(value));
}

function truncateLabel(text: string, maxLen = 22): string {
  if (text.length <= maxLen) return text;
  return `${text.slice(0, maxLen - 1).trimEnd()}…`;
}

function DonutTooltip({ active, payload, totalBatches }: DonutTooltipProps) {
  if (!active || !payload || payload.length === 0) return null;
  const item = payload[0].payload;
  const pct = totalBatches > 0 ? ((item.count / totalBatches) * 100).toFixed(1) : '0.0';

  return (
    <div className="bg-surface-lowest border border-border-hairline rounded-xl shadow-clinical-lg px-3 py-2 text-xs space-y-1">
      <div className="flex items-center gap-1.5 font-bold text-on-surface">
        <span className="w-2.5 h-2.5 rounded-full shrink-0" style={{ backgroundColor: item.color }} />
        <span>{item.name}</span>
      </div>
      <div className="font-mono-data text-on-surface-variant">
        Số lô: <strong className="text-on-surface">{formatNumber(item.count)}</strong> ({pct}%)
      </div>
      <div className="font-mono-data text-on-surface-variant">
        Giá trị vốn: <strong className="text-primary">{formatVnd(item.value)}</strong>
      </div>
    </div>
  );
}

function TopDrugTooltip({ active, payload }: BarTooltipProps) {
  if (!active || !payload || payload.length === 0) return null;
  const item = payload[0].payload;

  return (
    <div className="bg-surface-lowest border border-border-hairline rounded-xl shadow-clinical-lg px-3 py-2 text-xs space-y-1 max-w-[260px]">
      <div className="font-bold text-on-surface leading-snug">{item.drugName}</div>
      <div className="font-mono-data text-[11px] text-outline">{item.drugCode}</div>
      <div className="pt-0.5 space-y-0.5 font-mono-data text-on-surface-variant">
        <div>
          Tồn kho: <strong className="text-on-surface">{formatNumber(item.totalQuantity)}</strong>{' '}
          <span className="font-sans">{item.unit}</span>
        </div>
        <div>
          Giá trị vốn: <strong className="text-primary">{formatVnd(item.totalStockValue)}</strong>
        </div>
      </div>
    </div>
  );
}

export function StockExpiryCharts({ items, drugSummaries, loading = false }: StockExpiryChartsProps) {
  const donutStats = useMemo<DonutDatum[]>(() => {
    const groups: DonutDatum[] = [
      { key: 'safe', name: 'An toàn', count: 0, value: 0, color: '#059669' },
      { key: 'near', name: 'Cận hạn', count: 0, value: 0, color: '#d97706' },
      { key: 'expired', name: 'Quá hạn', count: 0, value: 0, color: '#dc2626' },
      { key: 'empty', name: 'Hết tồn', count: 0, value: 0, color: '#64748b' },
    ];

    for (const item of items) {
      let target: DonutDatum;
      if (item.isExpired || item.daysRemaining < 0) {
        target = groups[2];
      } else if (item.row.quantityOnHand <= 0) {
        target = groups[3];
      } else if (item.isNearExpiry) {
        target = groups[1];
      } else {
        target = groups[0];
      }
      target.count += 1;
      target.value += item.stockValue;
    }

    return groups;
  }, [items]);

  const activeDonutData = useMemo(
    () => donutStats.filter((d) => d.count > 0),
    [donutStats]
  );

  const totalBatches = items.length;

  const topDrugs = useMemo<TopDrugDatum[]>(() => {
    return [...drugSummaries]
      .sort((a, b) => b.totalStockValue - a.totalStockValue)
      .slice(0, 8)
      .map((d) => ({
        drugCode: d.drugCode,
        drugName: d.drugName,
        shortName: truncateLabel(d.drugName),
        unit: d.unit,
        totalQuantity: d.totalQuantity,
        totalStockValue: d.totalStockValue,
      }));
  }, [drugSummaries]);

  if (loading) {
    return (
      <div className="grid grid-cols-1 xl:grid-cols-12 gap-4">
        <div className="xl:col-span-5 card-elevated p-4 space-y-3">
          <div className="h-4 w-44 rounded skeleton-shimmer" />
          <div className="h-[230px] rounded-xl skeleton-shimmer" />
        </div>
        <div className="xl:col-span-7 card-elevated p-4 space-y-3">
          <div className="h-4 w-60 rounded skeleton-shimmer" />
          <div className="h-[260px] rounded-xl skeleton-shimmer" />
        </div>
      </div>
    );
  }

  return (
    <div className="grid grid-cols-1 xl:grid-cols-12 gap-4">
      {/* Batch status donut chart */}
      <div className="xl:col-span-5 card-elevated p-4 flex flex-col min-w-0">
        <div className="flex items-center justify-between gap-2 mb-3">
          <div className="flex items-center gap-2 min-w-0">
            <span className="w-8 h-8 rounded-xl bg-teal-50 text-primary ring-1 ring-teal-200/70 flex items-center justify-center shrink-0">
              <PieChartIcon className="w-4 h-4" />
            </span>
            <div className="min-w-0">
              <h3 className="text-sm font-bold text-on-surface leading-tight truncate">
                Phân bố số lô theo tình trạng
              </h3>
              <p className="text-[11px] text-outline">Tổng {formatNumber(totalBatches)} lô đang theo dõi</p>
            </div>
          </div>
        </div>

        {activeDonutData.length === 0 ? (
          <div className="h-[230px] flex items-center justify-center text-xs text-outline">
            Không có dữ liệu lô thuốc để vẽ biểu đồ.
          </div>
        ) : (
          <div className="w-full h-[230px] min-w-0 relative">
            <ResponsiveContainer width="100%" height="100%" minWidth={0} debounce={50}>
              <PieChart>
                <Pie
                  data={activeDonutData}
                  dataKey="count"
                  nameKey="name"
                  cx="50%"
                  cy="50%"
                  innerRadius={62}
                  outerRadius={90}
                  paddingAngle={2}
                  stroke="#ffffff"
                  strokeWidth={2}
                >
                  {activeDonutData.map((entry) => (
                    <Cell key={entry.key} fill={entry.color} />
                  ))}
                </Pie>
                <Tooltip content={<DonutTooltip totalBatches={totalBatches} />} />
              </PieChart>
            </ResponsiveContainer>
            <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
              <span className="font-mono-data text-2xl font-bold text-on-surface leading-none">
                {formatNumber(totalBatches)}
              </span>
              <span className="text-[11px] font-medium text-outline mt-1">Tổng lô</span>
            </div>
          </div>
        )}

        <div className="grid grid-cols-2 gap-2 mt-3 pt-3 border-t border-border-hairline/70">
          {donutStats.map((stat) => {
            const pct = totalBatches > 0 ? Math.round((stat.count / totalBatches) * 100) : 0;
            return (
              <div
                key={stat.key}
                className="flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg bg-surface-low/60 border border-border-hairline/60"
              >
                <div className="flex items-center gap-1.5 min-w-0">
                  <span
                    className="w-2.5 h-2.5 rounded-full shrink-0"
                    style={{ backgroundColor: stat.color }}
                  />
                  <span className="text-[11px] font-semibold text-on-surface-variant truncate">
                    {stat.name}
                  </span>
                </div>
                <span className="font-mono-data text-[11px] font-bold text-on-surface shrink-0">
                  {formatNumber(stat.count)} ({pct}%)
                </span>
              </div>
            );
          })}
        </div>
      </div>

      {/* Top 8 drugs by stock value horizontal bar chart */}
      <div className="xl:col-span-7 card-elevated p-4 flex flex-col min-w-0">
        <div className="flex items-center justify-between gap-2 mb-3">
          <div className="flex items-center gap-2 min-w-0">
            <span className="w-8 h-8 rounded-xl bg-emerald-50 text-tertiary ring-1 ring-emerald-200/70 flex items-center justify-center shrink-0">
              <BarChart3 className="w-4 h-4" />
            </span>
            <div className="min-w-0">
              <h3 className="text-sm font-bold text-on-surface leading-tight truncate">
                Top 8 thuốc có giá trị vốn tồn cao nhất
              </h3>
              <p className="text-[11px] text-outline">Tính theo giá vốn lịch sử từng lô hiện tồn</p>
            </div>
          </div>
        </div>

        {topDrugs.length === 0 ? (
          <div className="h-[260px] flex items-center justify-center text-xs text-outline">
            Không có dữ liệu thuốc để xếp hạng.
          </div>
        ) : (
          <div className="w-full h-[260px] min-w-0">
            <ResponsiveContainer width="100%" height="100%" minWidth={0} debounce={50}>
              <BarChart
                data={topDrugs}
                layout="vertical"
                margin={{ top: 4, right: 20, left: 8, bottom: 4 }}
              >
                <CartesianGrid strokeDasharray="3 3" stroke="#e3ecf3" horizontal={false} />
                <XAxis
                  type="number"
                  tickFormatter={formatCompactVnd}
                  tick={{ fontSize: 11, fill: '#64748b' }}
                  axisLine={{ stroke: '#dce5ef' }}
                  tickLine={false}
                />
                <YAxis
                  type="category"
                  dataKey="shortName"
                  width={150}
                  tick={{ fontSize: 11, fill: '#334155' }}
                  axisLine={false}
                  tickLine={false}
                />
                <Tooltip content={<TopDrugTooltip />} cursor={{ fill: 'rgba(0, 104, 95, 0.06)' }} />
                <Bar dataKey="totalStockValue" radius={[0, 6, 6, 0]} maxBarSize={22}>
                  {topDrugs.map((entry, idx) => (
                    <Cell key={entry.drugCode} fill={BAR_COLORS[idx % BAR_COLORS.length]} />
                  ))}
                </Bar>
              </BarChart>
            </ResponsiveContainer>
          </div>
        )}
      </div>
    </div>
  );
}
