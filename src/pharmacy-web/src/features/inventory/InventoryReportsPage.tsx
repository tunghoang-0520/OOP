import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Boxes, Calendar, CreditCard, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { cn } from '../../lib/cn';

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

export function InventoryReportsPage({ initialTab = 'bc01' }: { initialTab?: 'bc01' | 'bc02' }) {
  const [tab, setTab] = useState<'bc01' | 'bc02'>(initialTab);

  useEffect(() => {
    setTab(initialTab);
  }, [initialTab]);

  // BC01 params
  const [refDate, setRefDate] = useState(toIsoDateInput(new Date()));
  const [warningDays, setWarningDays] = useState(30);
  const [onlyNearOrExpired, setOnlyNearOrExpired] = useState(false);

  // BC02 params
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));

  const { data: bc01, isLoading: loadingBc01, isError: isErrorBc01, error: errorBc01 } = useQuery({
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

  const { data: bc02, isLoading: loadingBc02, isError: isErrorBc02, error: errorBc02 } = useQuery({
    queryKey: ['report-bc02', fromDate, toDate],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      return apiGet<Bc02Result>(`/api/reports/bc02?${p.toString()}`);
    },
  });

  const getQueryError = (err: unknown, fallback: string) =>
    err instanceof ApiError ? err.message : fallback;

  const bc01Cols: DataTableColumn<Bc01Result['items'][number]>[] = [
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
    {
      key: 'rem',
      header: 'Còn lại',
      align: 'right',
      render: (i) => <span className="font-mono-data">{i.daysRemaining} ngày</span>,
    },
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

  const bc02Cols: DataTableColumn<Bc02Result['supplierSummaries'][number]>[] = [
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
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Phân hệ Kho (BC01 &amp; BC02)</h2>
          <p className="text-xs text-outline">Tồn kho theo lô &amp; cận date (BFD 5.2) • Nhập hàng &amp; Công nợ NCC (BFD 5.3)</p>
        </div>
        <ExportFormatToolbar
          reportType={tab}
          queryParams={
            tab === 'bc01'
              ? { referenceDate: refDate, warningDays, onlyNearOrExpired }
              : { fromDate, toDate }
          }
        />
      </div>

      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button
          type="button"
          onClick={() => setTab('bc01')}
          className={cn(
            'px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer',
            tab === 'bc01' ? 'bg-primary text-white' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          BC01 — Tồn kho theo Lô &amp; Cận date
        </button>
        <button
          type="button"
          onClick={() => setTab('bc02')}
          className={cn(
            'px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer',
            tab === 'bc02' ? 'bg-primary text-white' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          BC02 — Nhập hàng theo kỳ &amp; Công nợ NCC
        </button>
      </div>

      {tab === 'bc01' ? (
        <div className="space-y-4">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
            <label className="inline-flex items-center gap-1.5">
              <span>Mốc kiểm tra:</span>
              <input
                type="date"
                value={refDate}
                onChange={(e) => setRefDate(e.target.value)}
                className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data"
              />
            </label>
            <label className="inline-flex items-center gap-1.5">
              <span>Ngưỡng cận date:</span>
              <select
                value={warningDays}
                onChange={(e) => setWarningDays(Number(e.target.value))}
                className="h-8 px-2 rounded border border-input-border bg-surface-lowest"
              >
                <option value={30}>30 ngày</option>
                <option value={60}>60 ngày</option>
                <option value={90}>90 ngày</option>
              </select>
            </label>
            <label className="inline-flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" checked={onlyNearOrExpired} onChange={(e) => setOnlyNearOrExpired(e.target.checked)} />
              <span>Chỉ hiện lô cận date / hết hạn</span>
            </label>
          </div>

          {isErrorBc01 ? (
            <FormErrorBanner
              message={getQueryError(errorBc01, 'Không thể tải báo cáo tồn kho theo lô (BC01). Vui lòng thử lại sau.')}
            />
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                <KpiCard title="Tổng số lô" valueText={formatNumber(bc01?.totalBatches)} unitText="lô" tone="primary" icon={<Boxes className="w-4 h-4" />} />
                <KpiCard title="Tổng ĐVT tồn" valueText={formatNumber(bc01?.totalUnitsInStock)} unitText="ĐVT" tone="success" icon={<PackageCheck className="w-4 h-4" />} />
                <KpiCard title="Lô cận date / hết hạn" valueText={`${bc01?.nearExpiryBatchCount ?? 0} / ${bc01?.expiredBatchCount ?? 0}`} tone="danger" icon={<Calendar className="w-4 h-4" />} />
                <KpiCard title="Tổng giá trị tồn" valueText={formatNumber(bc01?.totalStockCostValue)} unitText="đ" tone="primaryDark" icon={<Wallet className="w-4 h-4" />} />
              </div>

              <DataTable columns={bc01Cols} data={bc01?.items ?? []} rowKey={(i) => i.row.batchId} loading={loadingBc01} />
            </>
          )}
        </div>
      ) : (
        <div className="space-y-4">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
            <span>Từ ngày:</span>
            <input
              type="date"
              value={fromDate}
              onChange={(e) => setFromDate(e.target.value)}
              className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data"
            />
            <span>Đến ngày:</span>
            <input
              type="date"
              value={toDate}
              onChange={(e) => setToDate(e.target.value)}
              className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data"
            />
          </div>

          {isErrorBc02 ? (
            <FormErrorBanner
              message={getQueryError(errorBc02, 'Không thể tải báo cáo nhập hàng & công nợ NCC (BC02). Vui lòng thử lại sau.')}
            />
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                <KpiCard title="Phiếu nhập hoàn tất" valueText={formatNumber(bc02?.totalCompletedImports)} unitText="phiếu" tone="primary" icon={<PackageCheck className="w-4 h-4" />} />
                <KpiCard title="Tổng nhập trong kỳ" valueText={formatNumber(bc02?.totalImportAmount)} unitText="đ" tone="primaryDark" icon={<Wallet className="w-4 h-4" />} />
                <KpiCard title="Đã thanh toán kỳ" valueText={formatNumber(bc02?.totalDebtPaidInPeriod)} unitText="đ" tone="success" icon={<CreditCard className="w-4 h-4" />} />
                <KpiCard title="Công nợ hiện tại" valueText={formatNumber(bc02?.totalOutstandingDebt)} unitText="đ" tone="danger" icon={<Wallet className="w-4 h-4" />} />
              </div>

              <DataTable columns={bc02Cols} data={bc02?.supplierSummaries ?? []} rowKey={(s) => s.supplierId} loading={loadingBc02} />
            </>
          )}
        </div>
      )}
    </div>
  );
}
