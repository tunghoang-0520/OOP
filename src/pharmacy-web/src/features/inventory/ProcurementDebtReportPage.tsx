import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { CreditCard, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';

interface Bc02Result {
  fromDate: string;
  toDate: string;
  totalCompletedImports: number;
  totalImportAmount: number;
  totalOutstandingDebt: number;
  totalDebtPaidInPeriod: number;
  supplierSummaries: {
    supplierId: number;
    supplierCode: string;
    supplierName: string;
    completedImportsInPeriod: number;
    totalImportAmountInPeriod: number;
    currentDebt: number;
    totalPaidInPeriod: number;
  }[];
}

export function ProcurementDebtReportPage() {
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));

  const { data: bc02, isLoading, isError, error } = useQuery({
    queryKey: ['report-bc02', fromDate, toDate],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      return apiGet<Bc02Result>(`/api/reports/bc02?${p.toString()}`);
    },
  });

  const cols: DataTableColumn<Bc02Result['supplierSummaries'][number]>[] = [
    { key: 'code', header: 'Mã NCC', render: (s) => <span className="font-mono-data font-bold text-primary">{s.supplierCode}</span> },
    { key: 'name', header: 'Nhà cung cấp', render: (s) => <span className="font-semibold">{s.supplierName}</span> },
    { key: 'cnt', header: 'Số phiếu nhập', align: 'right', render: (s) => <span className="font-mono-data">{formatNumber(s.completedImportsInPeriod)}</span> },
    { key: 'imp', header: 'Tổng nhập kỳ', align: 'right', render: (s) => <span className="font-mono-data font-bold">{formatVnd(s.totalImportAmountInPeriod)}</span> },
    { key: 'paid', header: 'Đã thanh toán kỳ', align: 'right', render: (s) => <span className="font-mono-data text-tertiary font-bold">{formatVnd(s.totalPaidInPeriod)}</span> },
    { key: 'debt', header: 'Công nợ hiện tại', align: 'right', render: (s) => <span className="font-mono-data text-error font-bold">{formatVnd(s.currentDebt)}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Nhập hàng theo kỳ &amp; Công nợ NCC (BC02)
        </h2>
        <ExportFormatToolbar reportType="bc02" queryParams={{ fromDate, toDate }} />
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
        <span>Từ ngày:</span>
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-8 px-2 rounded" />
        <span>Đến ngày:</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-8 px-2 rounded" />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo nhập hàng & công nợ NCC (BC02). Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <KpiCard title="Phiếu nhập hoàn tất" valueText={formatNumber(bc02?.totalCompletedImports)} unitText="phiếu" tone="primary" icon={<PackageCheck className="w-4 h-4" />} />
            <KpiCard title="Tổng nhập trong kỳ" valueText={formatNumber(bc02?.totalImportAmount)} unitText="đ" tone="primaryDark" icon={<Wallet className="w-4 h-4" />} />
            <KpiCard title="Đã thanh toán kỳ" valueText={formatNumber(bc02?.totalDebtPaidInPeriod)} unitText="đ" tone="success" icon={<CreditCard className="w-4 h-4" />} />
            <KpiCard title="Công nợ hiện tại" valueText={formatNumber(bc02?.totalOutstandingDebt)} unitText="đ" tone="danger" icon={<Wallet className="w-4 h-4" />} />
          </div>

          <DataTable columns={cols} data={bc02?.supplierSummaries ?? []} rowKey={(s) => s.supplierId} loading={isLoading} />
        </>
      )}
    </div>
  );
}
