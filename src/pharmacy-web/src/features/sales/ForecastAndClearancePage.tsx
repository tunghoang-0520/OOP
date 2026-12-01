import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { AlertTriangle, Boxes, Calendar, TrendingUp, Wallet } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { cn } from '../../lib/cn';

interface SmartForecastSummaryDto {
  urgentCount: number;
  reorderSoonCount: number;
  stableCount: number;
  totalSuggestedUnits: number;
  suggestions: {
    drugCode: string;
    drugName: string;
    unit: string;
    currentStockQuantity: number;
    minimumStockLevel: number;
    periodSoldQuantity: number;
    avgDailySales: number;
    daysOfSupply: number;
    suggestedReorderQty: number;
    priority: 'Urgent' | 'ReorderSoon' | 'Stable';
    reason: string;
  }[];
}

interface ClearanceReportDto {
  referenceDate: string;
  warningDays: number;
  batchCount: number;
  totalAtRiskCapital: number;
  totalProjectedRevenue: number;
  projectedRecoveryRatePercent: number;
  items: {
    drugCode: string;
    drugName: string;
    batchNumber: string;
    expiryDate: string;
    daysRemaining: number;
    quantityOnHand: number;
    historicalCostPrice: number;
    listPrice: number;
    clearancePrice: number;
    atRiskCapital: number;
    projectedRevenue: number;
    recommendation: string;
  }[];
}

export function ForecastAndClearancePage() {
  const [tab, setTab] = useState<'forecast' | 'clearance'>('forecast');

  // Tab 1: Forecast
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));
  const [coverDays, setCoverDays] = useState(30);

  // Tab 2: Clearance
  const [refDate, setRefDate] = useState(toIsoDateInput(new Date()));
  const [warnDays, setWarnDays] = useState(30);

  const { data: forecast, isLoading: l1, isError: isError1, error: error1 } = useQuery({
    queryKey: ['report-forecast', fromDate, toDate, coverDays],
    queryFn: () =>
      apiGet<SmartForecastSummaryDto>(
        `/api/reports/forecast?fromDate=${fromDate}&toDate=${toDate}&targetCoverDays=${coverDays}`
      ),
  });

  const { data: clearance, isLoading: l2, isError: isError2, error: error2 } = useQuery({
    queryKey: ['report-clearance', refDate, warnDays],
    queryFn: () =>
      apiGet<ClearanceReportDto>(`/api/reports/clearance?referenceDate=${refDate}&warningDays=${warnDays}`),
  });

  const getQueryError = (err: unknown, fallback: string) =>
    err instanceof ApiError ? err.message : fallback;

  const forecastChartData = (forecast?.suggestions ?? []).slice(0, 8).map((s) => ({
    name: s.drugCode,
    current: s.currentStockQuantity,
    suggested: s.suggestedReorderQty,
  }));

  const forecastCols: DataTableColumn<SmartForecastSummaryDto['suggestions'][number]>[] = [
    { key: 'code', header: 'Mã', render: (s) => <span className="font-mono-data font-bold text-primary">{s.drugCode}</span> },
    { key: 'name', header: 'Tên thuốc', render: (s) => <span className="font-semibold">{s.drugName}</span> },
    { key: 'stock', header: 'Tồn / ĐM', align: 'right', render: (s) => <span className="font-mono-data">{formatNumber(s.currentStockQuantity)} / {formatNumber(s.minimumStockLevel)}</span> },
    { key: 'dos', header: 'DaysOfSupply', align: 'right', render: (s) => <span className="font-mono-data font-bold">{s.daysOfSupply.toFixed(1)} ngày</span> },
    { key: 're', header: 'Đề xuất nhập', align: 'right', render: (s) => <span className="font-mono-data font-bold text-primary">{formatNumber(s.suggestedReorderQty)}</span> },
    {
      key: 'prio',
      header: 'Mức ưu tiên',
      render: (s) => (
        <StatusBadge
          label={s.priority === 'Urgent' ? 'Khẩn cấp' : s.priority === 'ReorderSoon' ? 'Sắp cần' : 'Ổn định'}
          tone={s.priority === 'Urgent' ? 'danger' : s.priority === 'ReorderSoon' ? 'warning' : 'safe'}
          dot
        />
      ),
    },
  ];

  const clearanceCols: DataTableColumn<ClearanceReportDto['items'][number]>[] = [
    { key: 'batch', header: 'Số Lô', render: (c) => <span className="font-mono-data font-bold text-primary">{c.batchNumber}</span> },
    { key: 'drug', header: 'Tên thuốc', render: (c) => <span className="font-semibold">{c.drugName}</span> },
    { key: 'exp', header: 'HSD (Còn)', render: (c) => <span className="font-mono-data text-xs">{formatDate(c.expiryDate)} ({c.daysRemaining}n)</span> },
    { key: 'qty', header: 'Tồn', align: 'right', render: (c) => <span className="font-mono-data font-bold">{formatNumber(c.quantityOnHand)}</span> },
    { key: 'price', header: 'Giá gốc → Xả (-10%)', align: 'right', render: (c) => <span className="font-mono-data text-xs">{formatVnd(c.listPrice)} → <strong className="text-primary">{formatVnd(c.clearancePrice)}</strong></span> },
    { key: 'rev', header: 'Thu hồi dự kiến', align: 'right', render: (c) => <span className="font-mono-data font-bold text-tertiary">{formatVnd(c.projectedRevenue)}</span> },
    { key: 'rec', header: 'Khuyến nghị BR12', render: (c) => <span className="text-xs text-on-surface-variant">{c.recommendation}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Dự báo Nhập hàng &amp; Kịch bản Xả kho Cận date</h2>
          <p className="text-xs text-outline">Tính toán DaysOfSupply thông minh &amp; kịch bản cứu vốn BR12 -10% (BFD 5.4 — Admin &amp; Thủ kho)</p>
        </div>
        <ExportFormatToolbar
          reportType={tab}
          queryParams={
            tab === 'forecast'
              ? { fromDate, toDate, targetCoverDays: coverDays }
              : { referenceDate: refDate, warningDays: warnDays }
          }
        />
      </div>

      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button type="button" onClick={() => setTab('forecast')} className={cn('px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer', tab === 'forecast' ? 'bg-primary text-white' : 'text-on-surface-variant')}>
          1. Dự báo Nhập hàng Thông minh (DaysOfSupply)
        </button>
        <button type="button" onClick={() => setTab('clearance')} className={cn('px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer', tab === 'clearance' ? 'bg-primary text-white' : 'text-on-surface-variant')}>
          2. Kịch bản Xả kho Cận date (BR12 -10%)
        </button>
      </div>

      {tab === 'forecast' ? (
        <div className="space-y-4">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
            <span>Kỳ tiêu thụ:</span>
            <input type="date" value={fromDate} onChange={(e) => setFromDate(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
            <span>→</span>
            <input type="date" value={toDate} onChange={(e) => setToDate(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
            <span>Số ngày phủ hàng:</span>
            <input type="number" min={7} max={90} value={coverDays} onChange={(e) => setCoverDays(Number(e.target.value))} className="w-20 h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
          </div>

          {isError1 ? (
            <FormErrorBanner
              message={getQueryError(error1, 'Không thể tải dữ liệu dự báo nhập hàng. Vui lòng thử lại sau.')}
            />
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                <KpiCard title="Khẩn cấp nhập" valueText={formatNumber(forecast?.urgentCount)} unitText="thuốc" tone="danger" icon={<AlertTriangle className="w-4 h-4" />} />
                <KpiCard title="Sắp cần nhập" valueText={formatNumber(forecast?.reorderSoonCount)} unitText="thuốc" tone="warning" icon={<Calendar className="w-4 h-4" />} />
                <KpiCard title="Tồn ổn định" valueText={formatNumber(forecast?.stableCount)} unitText="thuốc" tone="success" icon={<Boxes className="w-4 h-4" />} />
                <KpiCard title="Tổng ĐVT đề xuất" valueText={formatNumber(forecast?.totalSuggestedUnits)} unitText="ĐVT" tone="primary" icon={<TrendingUp className="w-4 h-4" />} />
              </div>

              {forecastChartData.length > 0 && (
                <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 h-60">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={forecastChartData}>
                      <CartesianGrid strokeDasharray="3 3" stroke="#e5eeff" />
                      <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                      <YAxis tick={{ fontSize: 11 }} />
                      <Tooltip />
                      <Legend wrapperStyle={{ fontSize: 12 }} />
                      <Bar dataKey="current" name="Tồn hiện tại" fill="#6d7a77" radius={[4, 4, 0, 0]} />
                      <Bar dataKey="suggested" name="Đề xuất nhập thêm" fill="#00685f" radius={[4, 4, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}

              <DataTable columns={forecastCols} data={forecast?.suggestions ?? []} rowKey={(s) => s.drugCode} loading={l1} />
            </>
          )}
        </div>
      ) : (
        <div className="space-y-4">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
            <span>Mốc kiểm tra:</span>
            <input type="date" value={refDate} onChange={(e) => setRefDate(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
            <span>Ngưỡng cận date (ngày):</span>
            <input type="number" min={1} max={180} value={warnDays} onChange={(e) => setWarnDays(Number(e.target.value))} className="w-20 h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
          </div>

          {isError2 ? (
            <FormErrorBanner
              message={getQueryError(error2, 'Không thể tải kịch bản xả kho cận date. Vui lòng thử lại sau.')}
            />
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                <KpiCard title="Lô cận date / hết hạn" valueText={formatNumber(clearance?.batchCount)} unitText="lô" tone="warning" icon={<Boxes className="w-4 h-4" />} />
                <KpiCard title="Vốn rủi ro" valueText={formatNumber(clearance?.totalAtRiskCapital)} unitText="đ" tone="danger" icon={<Wallet className="w-4 h-4" />} />
                <KpiCard title="Doanh thu xả dự kiến" valueText={formatNumber(clearance?.totalProjectedRevenue)} unitText="đ" tone="primary" icon={<TrendingUp className="w-4 h-4" />} />
                <KpiCard title="Tỷ lệ thu hồi vốn" valueText={`${clearance?.projectedRecoveryRatePercent ?? 0}%`} tone="success" icon={<TrendingUp className="w-4 h-4" />} />
              </div>

              <DataTable columns={clearanceCols} data={clearance?.items ?? []} rowKey={(c) => c.batchNumber} loading={l2} />
            </>
          )}
        </div>
      )}
    </div>
  );
}
