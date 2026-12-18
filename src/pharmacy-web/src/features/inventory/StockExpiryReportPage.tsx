import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Boxes, Calendar, PackageCheck, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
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
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Tồn kho theo Lô &amp; Cận date (BC01)
        </h2>
        <ExportFormatToolbar
          reportType="bc01"
          queryParams={{ referenceDate: refDate, warningDays, onlyNearOrExpired }}
        />
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
        <label className="inline-flex items-center gap-1.5">
          <span>Mốc kiểm tra:</span>
          <DateInputVi value={refDate} onChange={setRefDate} className="h-8 px-2 rounded" />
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

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo tồn kho theo lô (BC01). Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <KpiCard title="Tổng số lô" valueText={formatNumber(bc01?.totalBatches)} unitText="lô" tone="primary" icon={<Boxes className="w-4 h-4" />} />
            <KpiCard title="Tổng ĐVT tồn" valueText={formatNumber(bc01?.totalUnitsInStock)} unitText="ĐVT" tone="success" icon={<PackageCheck className="w-4 h-4" />} />
            <KpiCard title="Lô cận date / hết hạn" valueText={`${bc01?.nearExpiryBatchCount ?? 0} / ${bc01?.expiredBatchCount ?? 0}`} tone="danger" icon={<Calendar className="w-4 h-4" />} />
            <KpiCard title="Tổng giá trị tồn" valueText={formatNumber(bc01?.totalStockCostValue)} unitText="đ" tone="primaryDark" icon={<Wallet className="w-4 h-4" />} />
          </div>

          <DataTable columns={cols} data={bc01?.items ?? []} rowKey={(i) => i.row.batchId} loading={isLoading} />
        </>
      )}
    </div>
  );
}
