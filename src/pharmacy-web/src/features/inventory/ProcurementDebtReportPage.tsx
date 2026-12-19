import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { CreditCard, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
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
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Nhập hàng theo kỳ &amp; Công nợ NCC (BC02)
        </h2>
        <ExportFormatToolbar reportType="bc02" queryParams={{ fromDate, toDate }} />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <span className="font-semibold text-on-surface-variant">Từ ngày:</span>
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <span className="font-semibold text-on-surface-variant">Đến ngày:</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo nhập hàng & công nợ NCC (BC02). Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Phiếu nhập hoàn tất</div>
                <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <PackageCheck className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{formatNumber(bc02?.totalCompletedImports)} <span className="font-sans text-xs font-medium text-outline">phiếu</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng nhập trong kỳ</div>
                <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{formatNumber(bc02?.totalImportAmount)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '180ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Đã thanh toán kỳ</div>
                <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <CreditCard className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{formatNumber(bc02?.totalDebtPaidInPeriod)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '240ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Công nợ hiện tại</div>
                <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-error mt-1">{formatNumber(bc02?.totalOutstandingDebt)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '280ms' } as CSSProperties}>
            <DataTable columns={cols} data={bc02?.supplierSummaries ?? []} rowKey={(s) => s.supplierId} loading={isLoading} />
          </div>
        </>
      )}
    </div>
  );
}
