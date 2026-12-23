import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { CreditCard, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { cn } from '../../lib/cn';
import { addDays, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { KpiCard } from '../../components/ui/KpiCard';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { ProcurementDebtChart } from './components/ProcurementDebtChart';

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
    {
      key: 'paidRatio',
      header: 'Tỷ lệ thanh toán',
      align: 'right',
      render: (s) => {
        const totalBasis = s.totalPaidInPeriod + s.currentDebt;
        if (totalBasis <= 0) {
          return <span className="text-xs text-outline">—</span>;
        }
        const pct = Math.min(100, Math.round((s.totalPaidInPeriod / totalBasis) * 100));
        const barColor = pct >= 70 ? 'bg-emerald-500' : pct >= 30 ? 'bg-amber-500' : 'bg-rose-500';
        const textColor = pct >= 70 ? 'text-emerald-700' : pct >= 30 ? 'text-amber-700' : 'text-rose-700';
        return (
          <div className="flex flex-col items-end gap-1 min-w-[116px]">
            <span className={cn('font-mono-data text-xs font-bold', textColor)}>{pct}%</span>
            <div className="w-24 h-2 rounded-full bg-surface-container overflow-hidden">
              <div
                className={cn('h-full rounded-full transition-all duration-300', barColor)}
                style={{ width: `${Math.max(pct, s.totalPaidInPeriod > 0 ? 4 : 0)}%` }}
              />
            </div>
          </div>
        );
      },
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Nhập hàng
        </h2>
        <ExportFormatToolbar reportType="bc02" queryParams={{ fromDate, toDate }} />
      </div>

      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="flex flex-wrap items-center gap-2.5">
          <span className="font-semibold text-on-surface-variant">Từ ngày:</span>
          <DateInputVi value={fromDate} onChange={setFromDate} className="h-9 px-2.5 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
          <span className="font-semibold text-on-surface-variant">Đến ngày:</span>
          <DateInputVi value={toDate} onChange={setToDate} className="h-9 px-2.5 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        </div>
        <div className="inline-flex flex-wrap items-center gap-1.5">
          {[
            { label: '30 ngày', days: -30 },
            { label: '90 ngày', days: -90 },
            { label: '6 tháng', days: -180 },
            { label: '1 năm', days: -365 },
          ].map((preset) => (
            <button
              key={preset.label}
              type="button"
              onClick={() => {
                setFromDate(toIsoDateInput(addDays(new Date(), preset.days)));
                setToDate(toIsoDateInput(new Date()));
              }}
              className="h-7 px-2.5 rounded-full border border-border-hairline bg-surface-low text-[11px] font-semibold text-on-surface-variant hover:border-primary/50 hover:text-primary hover:bg-teal-50/50 cursor-pointer transition-colors"
            >
              {preset.label}
            </button>
          ))}
        </div>
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo nhập hàng. Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
            <KpiCard
              title="Phiếu nhập hoàn tất"
              valueText={formatNumber(bc02?.totalCompletedImports)}
              unitText="phiếu"
              badgeText={`${formatNumber(bc02?.supplierSummaries.length ?? 0)} NCC`}
              subText="Đã duyệt nhập kho trong kỳ"
              tone="primary"
              progressRatio={(bc02?.totalCompletedImports ?? 0) > 0 ? 0.78 : 0.1}
              icon={<PackageCheck className="w-4 h-4" />}
            />
            <KpiCard
              title="Tổng giá trị nhập kỳ"
              valueText={formatVnd(bc02?.totalImportAmount ?? 0)}
              badgeText="Bao gồm CK & VAT"
              subText="Từ các phiếu đã hoàn tất"
              tone="primaryDark"
              progressRatio={(bc02?.totalImportAmount ?? 0) > 0 ? 0.85 : 0.1}
              icon={<Wallet className="w-4 h-4" />}
            />
            <KpiCard
              title="Đã thanh toán trong kỳ"
              valueText={formatVnd(bc02?.totalDebtPaidInPeriod ?? 0)}
              badgeText="Trả ngay + PCN"
              subText="Đối trừ công nợ thực tế"
              tone="success"
              progressRatio={
                (bc02?.totalImportAmount ?? 0) > 0
                  ? (bc02?.totalDebtPaidInPeriod ?? 0) / (bc02?.totalImportAmount ?? 1)
                  : 0.1
              }
              icon={<CreditCard className="w-4 h-4" />}
            />
            <KpiCard
              title="Công nợ NCC hiện tại"
              valueText={formatVnd(bc02?.totalOutstandingDebt ?? 0)}
              badgeText={(bc02?.totalOutstandingDebt ?? 0) > 0 ? 'Cần thanh toán' : 'Đã tất toán'}
              subText="Tổng dư nợ phải trả lũy kế"
              tone={(bc02?.totalOutstandingDebt ?? 0) > 0 ? 'danger' : 'success'}
              progressRatio={(bc02?.totalOutstandingDebt ?? 0) > 0 ? 0.76 : 0.1}
              icon={<Wallet className="w-4 h-4" />}
            />
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '260ms' } as CSSProperties}>
            <ProcurementDebtChart suppliers={bc02?.supplierSummaries ?? []} loading={isLoading} />
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '300ms' } as CSSProperties}>
            <DataTable
              columns={cols}
              data={bc02?.supplierSummaries ?? []}
              rowKey={(s) => s.supplierId}
              loading={isLoading}
              renderFooter={(rows) => {
                const totalCnt = rows.reduce((sum, s) => sum + s.completedImportsInPeriod, 0);
                const totalImp = rows.reduce((sum, s) => sum + s.totalImportAmountInPeriod, 0);
                const totalPaid = rows.reduce((sum, s) => sum + s.totalPaidInPeriod, 0);
                const totalDebt = rows.reduce((sum, s) => sum + s.currentDebt, 0);
                return (
                  <tr>
                    <td colSpan={2} className="py-3 px-4 font-bold text-on-surface">
                      Tổng cộng ({rows.length} NCC)
                    </td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold">{formatNumber(totalCnt)}</td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">{formatVnd(totalImp)}</td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold text-tertiary whitespace-nowrap">{formatVnd(totalPaid)}</td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold text-error whitespace-nowrap">{formatVnd(totalDebt)}</td>
                    <td className="py-3 px-4 text-right text-xs text-outline">—</td>
                  </tr>
                );
              }}
            />
          </div>
        </>
      )}
    </div>
  );
}
