import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Boxes, Calendar, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';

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
      groupName: string;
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

export function StockExpiryReportPage() {
  const [refDate, setRefDate] = useState(toIsoDateInput(new Date()));
  const [warningDays, setWarningDays] = useState(30);
  const [onlyNearOrExpired, setOnlyNearOrExpired] = useState(false);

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

  const cols: DataTableColumn<Bc01Result['items'][number]>[] = [
    { key: 'batch', header: 'Số Lô', render: (i) => <span className="font-mono-data font-bold text-primary">{i.row.batchNumber}</span> },
    {
      key: 'drug',
      header: 'Thuốc & Nhóm',
      render: (i) => (
        <div>
          <div className="font-semibold">{i.row.drugName}</div>
          <div className="text-[11px] text-outline">{i.row.drugCode} • {i.row.groupName}</div>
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

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Tồn kho theo Lô &amp; Cận date (BC01)
        </h2>
        <ExportFormatToolbar
          reportType="bc01"
          queryParams={{ referenceDate: refDate, warningDays, onlyNearOrExpired }}
        />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <label className="inline-flex items-center gap-1.5">
          <span className="font-semibold text-on-surface-variant">Mốc kiểm tra:</span>
          <DateInputVi value={refDate} onChange={setRefDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        </label>
        <label className="inline-flex items-center gap-1.5">
          <span className="font-semibold text-on-surface-variant">Ngưỡng cận date:</span>
          <select
            value={warningDays}
            onChange={(e) => setWarningDays(Number(e.target.value))}
            className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            <option value={30}>30 ngày</option>
            <option value={60}>60 ngày</option>
            <option value={90}>90 ngày</option>
          </select>
        </label>
        <label className="inline-flex items-center gap-1.5 cursor-pointer text-on-surface-variant">
          <input type="checkbox" checked={onlyNearOrExpired} onChange={(e) => setOnlyNearOrExpired(e.target.checked)} className="accent-primary" />
          <span>Chỉ hiện lô cận date / hết hạn</span>
        </label>
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo tồn kho theo lô (BC01). Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng số lô</div>
                <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Boxes className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{formatNumber(bc01?.totalBatches)} <span className="font-sans text-xs font-medium text-outline">lô</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng ĐVT tồn</div>
                <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <PackageCheck className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{formatNumber(bc01?.totalUnitsInStock)} <span className="font-sans text-xs font-medium text-outline">ĐVT</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '180ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Lô cận date / hết hạn</div>
                <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Calendar className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-error mt-1">{bc01?.nearExpiryBatchCount ?? 0} / {bc01?.expiredBatchCount ?? 0}</div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '240ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng giá trị tồn</div>
                <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{formatNumber(bc01?.totalStockCostValue)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '280ms' } as CSSProperties}>
            <DataTable columns={cols} data={bc01?.items ?? []} rowKey={(i) => i.row.batchId} loading={isLoading} />
          </div>
        </>
      )}
    </div>
  );
}
