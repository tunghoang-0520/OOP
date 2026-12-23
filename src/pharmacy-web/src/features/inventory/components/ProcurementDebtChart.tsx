import { useMemo } from 'react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { BarChart3 } from 'lucide-react';
import { formatVnd } from '../../../lib/formatters';

export interface SupplierDebtChartRow {
  supplierId: number;
  supplierCode: string;
  supplierName: string;
  completedImportsInPeriod: number;
  totalImportAmountInPeriod: number;
  currentDebt: number;
  totalPaidInPeriod: number;
}

interface ProcurementDebtChartProps {
  suppliers: SupplierDebtChartRow[];
  loading?: boolean;
}

interface ChartTooltipProps {
  active?: boolean;
  payload?: Array<{ payload: SupplierDebtChartRow }>;
}

function formatCompactVnd(value: number): string {
  if (Math.abs(value) >= 1_000_000) {
    return `${(value / 1_000_000).toFixed(value >= 10_000_000 ? 0 : 1)}tr`;
  }
  if (Math.abs(value) >= 1_000) {
    return `${Math.round(value / 1_000)}k`;
  }
  return String(Math.round(value));
}

function SupplierTooltip({ active, payload }: ChartTooltipProps) {
  if (!active || !payload || payload.length === 0) return null;
  const s = payload[0].payload;
  const totalBasis = s.totalPaidInPeriod + s.currentDebt;
  const paidPct = totalBasis > 0 ? Math.round((s.totalPaidInPeriod / totalBasis) * 100) : 0;

  return (
    <div className="bg-surface-lowest border border-border-hairline rounded-xl shadow-clinical-lg px-3.5 py-2.5 text-xs space-y-1.5 max-w-[280px]">
      <div>
        <div className="font-bold text-on-surface leading-snug">{s.supplierName}</div>
        <div className="font-mono-data text-[11px] text-outline">{s.supplierCode}</div>
      </div>
      <div className="space-y-1 pt-1 border-t border-border-hairline/70 font-mono-data">
        <div className="flex items-center justify-between gap-4">
          <span className="inline-flex items-center gap-1.5 font-sans text-on-surface-variant">
            <span className="w-2 h-2 rounded-full bg-[#00685f]" />
            Tổng nhập kỳ
          </span>
          <strong className="text-on-surface">{formatVnd(s.totalImportAmountInPeriod)}</strong>
        </div>
        <div className="flex items-center justify-between gap-4">
          <span className="inline-flex items-center gap-1.5 font-sans text-on-surface-variant">
            <span className="w-2 h-2 rounded-full bg-[#059669]" />
            Đã thanh toán
          </span>
          <strong className="text-emerald-700">{formatVnd(s.totalPaidInPeriod)}</strong>
        </div>
        <div className="flex items-center justify-between gap-4">
          <span className="inline-flex items-center gap-1.5 font-sans text-on-surface-variant">
            <span className="w-2 h-2 rounded-full bg-[#dc2626]" />
            Công nợ hiện tại
          </span>
          <strong className="text-rose-700">{formatVnd(s.currentDebt)}</strong>
        </div>
        {totalBasis > 0 && (
          <div className="pt-1 border-t border-border-hairline/60 flex items-center justify-between gap-4 text-[11px]">
            <span className="font-sans text-outline">Tỷ lệ đã thanh toán</span>
            <strong className="text-primary">{paidPct}%</strong>
          </div>
        )}
      </div>
    </div>
  );
}

export function ProcurementDebtChart({ suppliers, loading = false }: ProcurementDebtChartProps) {
  const chartData = useMemo(
    () =>
      suppliers.filter(
        (s) => s.totalImportAmountInPeriod > 0 || s.totalPaidInPeriod > 0 || s.currentDebt > 0
      ),
    [suppliers]
  );

  if (loading) {
    return (
      <div className="card-elevated p-4 space-y-3">
        <div className="h-4 w-64 rounded skeleton-shimmer" />
        <div className="h-[280px] rounded-xl skeleton-shimmer" />
      </div>
    );
  }

  return (
    <div className="card-elevated p-4 min-w-0">
      <div className="flex flex-wrap items-center justify-between gap-2 mb-3">
        <div className="flex items-center gap-2 min-w-0">
          <span className="w-8 h-8 rounded-xl bg-teal-50 text-primary ring-1 ring-teal-200/70 flex items-center justify-center shrink-0">
            <BarChart3 className="w-4 h-4" />
          </span>
          <div className="min-w-0">
            <h3 className="text-sm font-bold text-on-surface leading-tight truncate">
              So sánh Nhập hàng – Đã thanh toán – Công nợ theo NCC
            </h3>
            <p className="text-[11px] text-outline">Chỉ tính phiếu nhập và phiếu chi đã hoàn tất</p>
          </div>
        </div>
      </div>

      {chartData.length === 0 ? (
        <div className="h-[260px] flex items-center justify-center text-xs text-outline">
          Chưa phát sinh số liệu nhập hàng hoặc công nợ trong kỳ đã chọn.
        </div>
      ) : (
        <div className="w-full h-[280px] min-w-0">
          <ResponsiveContainer width="100%" height="100%" minWidth={0} debounce={50}>
            <BarChart
              data={chartData}
              margin={{ top: 8, right: 16, left: 8, bottom: 4 }}
              barGap={4}
            >
              <CartesianGrid strokeDasharray="3 3" stroke="#e3ecf3" vertical={false} />
              <XAxis
                dataKey="supplierCode"
                tick={{ fontSize: 11, fill: '#334155', fontWeight: 600 }}
                axisLine={{ stroke: '#dce5ef' }}
                tickLine={false}
              />
              <YAxis
                tickFormatter={formatCompactVnd}
                tick={{ fontSize: 11, fill: '#64748b' }}
                axisLine={false}
                tickLine={false}
              />
              <Tooltip content={<SupplierTooltip />} cursor={{ fill: 'rgba(0, 104, 95, 0.05)' }} />
              <Legend
                iconType="circle"
                iconSize={8}
                wrapperStyle={{ fontSize: '12px', paddingTop: '8px' }}
              />
              <Bar
                dataKey="totalImportAmountInPeriod"
                name="Tổng nhập kỳ"
                fill="#00685f"
                radius={[5, 5, 0, 0]}
                maxBarSize={28}
              />
              <Bar
                dataKey="totalPaidInPeriod"
                name="Đã thanh toán kỳ"
                fill="#059669"
                radius={[5, 5, 0, 0]}
                maxBarSize={28}
              />
              <Bar
                dataKey="currentDebt"
                name="Công nợ hiện tại"
                fill="#dc2626"
                radius={[5, 5, 0, 0]}
                maxBarSize={28}
              />
            </BarChart>
          </ResponsiveContainer>
        </div>
      )}
    </div>
  );
}
