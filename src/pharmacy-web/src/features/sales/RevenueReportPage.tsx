import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useAlertStream } from '../../context/AlertStreamContext';

interface RevenueReportRow {
  date: string;
  createdByUserId: number;
  userCode: string;
  staffName: string;
  invoiceCount: number;
  totalSubtotal: number;
  totalDiscount: number;
  totalReturnRefund: number;
  netRevenue: number;
  totalCogs: number;
  grossProfit: number;
}

export function RevenueReportPage() {
  const { metrics } = useAlertStream();
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));

  const { data: bc03 = [], isLoading, isError, error } = useQuery({
    queryKey: ['report-bc03', fromDate, toDate],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      return apiGet<RevenueReportRow[]>(`/api/reports/bc03?${p.toString()}`);
    },
  });

  const chartData = bc03.slice(0, 12).map((r) => ({
    name: `${formatDate(r.date)} (${r.userCode})`,
    netRevenue: r.netRevenue,
    grossProfit: r.grossProfit,
  }));

  const cols: DataTableColumn<RevenueReportRow>[] = [
    { key: 'date', header: 'Ngày', render: (r) => <span className="font-mono-data text-xs">{formatDate(r.date)}</span> },
    { key: 'staff', header: 'Nhân viên', render: (r) => <span className="font-medium">{r.staffName} ({r.userCode})</span> },
    { key: 'cnt', header: 'Số HĐ', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.invoiceCount)}</span> },
    { key: 'ret', header: 'Hoàn trả', align: 'right', render: (r) => <span className="font-mono-data text-error">{formatVnd(r.totalReturnRefund)}</span> },
    { key: 'net', header: 'Doanh thu thuần', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.netRevenue)}</span> },
    { key: 'prof', header: 'Lợi nhuận gộp', align: 'right', render: (r) => <span className="font-mono-data font-bold text-tertiary">{formatVnd(r.grossProfit)}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Doanh thu theo ca (BC03)</h2>
        <ExportFormatToolbar reportType="bc03" queryParams={{ fromDate, toDate }} />
      </div>

      {metrics && (
        <div className="p-3 rounded-xl bg-surface-low border border-border-hairline flex flex-wrap items-center justify-between gap-3 text-xs">
          <span className="font-semibold text-primary">Phiên Observer thời gian thực (DashboardMetricsObserver):</span>
          <div className="flex flex-wrap gap-4 font-mono-data">
            <span>HĐ hoàn tất: <strong>{metrics.completedInvoiceCount}</strong></span>
            <span>HĐ hủy: <strong className="text-error">{metrics.cancelledInvoiceCount}</strong></span>
            <span>Doanh thu phiên: <strong className="text-primary">{formatVnd(metrics.netSessionRevenue)}</strong></span>
          </div>
        </div>
      )}

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
        <span>đến</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo doanh thu theo ca (BC03). Vui lòng thử lại sau.'}
        />
      ) : (
        <div className="space-y-4">
          {chartData.length > 0 && (
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 h-64">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#e5eeff" />
                  <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                  <YAxis tick={{ fontSize: 11 }} />
                  <Tooltip formatter={(v: number) => formatVnd(v)} />
                  <Legend wrapperStyle={{ fontSize: 12 }} />
                  <Bar dataKey="netRevenue" name="Doanh thu thuần" fill="#00685f" radius={[4, 4, 0, 0]} />
                  <Bar dataKey="grossProfit" name="Lợi nhuận gộp" fill="#008378" radius={[4, 4, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
          <DataTable columns={cols} data={bc03} rowKey={(r, i) => `${r.date}-${r.userCode}-${i}`} loading={isLoading} />
        </div>
      )}
    </div>
  );
}
