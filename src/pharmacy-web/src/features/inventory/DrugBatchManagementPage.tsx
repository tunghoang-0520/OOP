import { useEffect, useState, type CSSProperties } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { AlertTriangle, Boxes, Calendar, CheckCircle2, FileBarChart2, RefreshCw, Search, Wallet } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, toIsoDateInput, translateBatchStatus, type BatchStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge, type BadgeTone } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { cn } from '../../lib/cn';
import { formatMultiLevelStock, type DrugUnitConversionDto } from './useInventoryRules';
import { BatchFefoDetailModal } from './components/BatchFefoDetailModal';

interface BatchManagementItemDto {
  row: {
    batchId: number;
    drugId: number;
    drugCode: string;
    drugName: string;
    activeIngredient: string;
    unit: string;
    importReceiptId: number;
    importReceiptCode: string;
    importDate: string;
    supplierCode: string;
    supplierName: string;
    batchNumber: string;
    manufactureDate: string;
    expiryDate: string;
    initialQuantity: number;
    quantityOnHand: number;
    historicalCostPrice: number;
    listPrice: number;
    status: BatchStatus;
    minimumStockLevel: number;
  };
  daysRemaining: number;
  soldOrUsedQuantity: number;
  isNearExpiry: boolean;
  isExpired: boolean;
  stockValue: number;
  isLockedForSale?: boolean;
}

interface BatchManagementResultDto {
  referenceDate: string;
  warningDays: number;
  lockDays?: number;
  totalBatches: number;
  activeBatches: number;
  nearExpiryBatchCount: number;
  expiredBatchCount: number;
  totalUnitsInStock: number;
  totalStockCostValue: number;
  items: BatchManagementItemDto[];
}

export function DrugBatchManagementPage() {
  const { hasRole } = useAuth();
  const { refreshNow } = useAlertStream();
  const navigate = useNavigate();
  const canMarkExpired = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const [searchParams] = useSearchParams();

  const [keyword, setKeyword] = useState(searchParams.get('q') || '');
  const [referenceDate, setReferenceDate] = useState(toIsoDateInput(new Date()));
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [onlyInStock, setOnlyInStock] = useState(false);
  const [onlyNearOrExpired, setOnlyNearOrExpired] = useState(false);
  const [selectedBatch, setSelectedBatch] = useState<BatchManagementItemDto | null>(null);

  useEffect(() => {
    const q = searchParams.get('q');
    if (q !== null) setKeyword(q);
  }, [searchParams]);

  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['batches', referenceDate, keyword, statusFilter, onlyInStock, onlyNearOrExpired],
    queryFn: () => {
      const params = new URLSearchParams();
      params.set('referenceDate', referenceDate);
      if (keyword.trim()) params.set('keyword', keyword.trim());
      if (statusFilter) params.set('status', statusFilter);
      if (onlyInStock) params.set('onlyInStock', 'true');
      if (onlyNearOrExpired) params.set('onlyNearExpiryOrExpired', 'true');
      return apiGet<BatchManagementResultDto>(`/api/batches?${params.toString()}`);
    },
  });

  const { data: unitConversionsByDrug = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => apiGet<Record<number, DrugUnitConversionDto[]>>('/api/catalog/drugs/units'),
  });

  const queryError = isError
    ? error instanceof ApiError
      ? error.message
      : 'Không thể tải danh sách lô thuốc. Vui lòng thử lại sau.'
    : null;

  const markExpiredMutation = useMutation({
    mutationFn: () => apiPost<{ markedCount: number }>('/api/batches/mark-expired', { referenceDate }),
    onSuccess: (res) => {
      toast.success(`Đã quét và đánh dấu ${res.markedCount} lô hết hạn.`);
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      void refreshNow();
    },
    onError: (err) => toast.error(err instanceof ApiError ? err.message : 'Không thể đánh dấu lô hết hạn.'),
  });

  const columns: DataTableColumn<BatchManagementItemDto>[] = [
    {
      key: 'batch',
      header: 'Mã Lô',
      filterValue: (item) => `${item.row.batchNumber} ${item.row.importReceiptCode ?? ''}`.trim(),
      filterPlaceholder: 'Tìm mã lô, mã phiếu...',
      render: (item) => (
        <div>
          <span className="font-mono-data font-bold text-primary">{item.row.batchNumber}</span>
          <div className="font-mono-data text-[10px] text-outline">{item.row.importReceiptCode}</div>
        </div>
      ),
    },
    {
      key: 'drug',
      header: 'Tên Biệt Dược & Hoạt Chất',
      filterValue: (item) =>
        `${item.row.drugName} (${item.row.activeIngredient})`,
      filterPlaceholder: 'Tìm tên thuốc, hoạt chất...',
      render: (item) => (
        <div>
          <div className="font-semibold text-on-surface">{item.row.drugName}</div>
          <div className="text-[11px] text-outline">
            {item.row.activeIngredient}
          </div>
        </div>
      ),
    },
    {
      key: 'supplier',
      header: 'Nhà Cung Cấp',
      filterValue: (item) => item.row.supplierName,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (item) => <span className="text-xs text-on-surface-variant">{item.row.supplierName}</span>,
    },
    {
      key: 'qty',
      header: 'Tồn / Nhập',
      align: 'right',
      render: (item) => {
        const multiLevel = formatMultiLevelStock(
          item.row.quantityOnHand,
          item.row.unit,
          unitConversionsByDrug[item.row.drugId]
        );
        const stockRatio =
          item.row.initialQuantity > 0
            ? Math.max(0, Math.min(100, Math.round((item.row.quantityOnHand / item.row.initialQuantity) * 100)))
            : 0;
        const barColor =
          item.row.quantityOnHand <= 0
            ? 'bg-slate-400'
            : stockRatio > 40
              ? 'bg-emerald-500'
              : stockRatio >= 15
                ? 'bg-amber-500'
                : 'bg-rose-500';
        const pctColor =
          item.row.quantityOnHand <= 0
            ? 'text-outline'
            : stockRatio > 40
              ? 'text-emerald-700'
              : stockRatio >= 15
                ? 'text-amber-700'
                : 'text-rose-700';

        return (
          <div className="flex flex-col items-end gap-1 min-w-[128px]">
            {multiLevel ? (
              <div className="text-right">
                <div className="font-mono-data font-bold text-xs">{multiLevel}</div>
                <div className="text-[10px] text-outline font-mono-data">
                  ({formatNumber(item.row.quantityOnHand)} / {formatNumber(item.row.initialQuantity)} {item.row.unit})
                </div>
              </div>
            ) : (
              <span className="font-mono-data font-bold text-xs">
                {formatNumber(item.row.quantityOnHand)}{' '}
                <span className="font-normal text-outline">/ {formatNumber(item.row.initialQuantity)} {item.row.unit}</span>
              </span>
            )}
            <div className="flex items-center gap-1.5">
              <div className="w-20 h-1.5 rounded-full bg-surface-container overflow-hidden">
                <div
                  className={cn('h-full rounded-full transition-all duration-300', barColor)}
                  style={{ width: `${item.row.quantityOnHand > 0 ? Math.max(stockRatio, 4) : 0}%` }}
                />
              </div>
              <span className={cn('font-mono-data text-[10px] font-bold w-8 text-right', pctColor)}>
                {stockRatio}%
              </span>
            </div>
          </div>
        );
      },
    },
    {
      key: 'exp',
      header: 'Hạn Sử Dụng (EXP)',
      filterValue: (item) => formatDate(item.row.expiryDate),
      filterPlaceholder: 'Tìm ngày hết hạn (dd/MM/yyyy)...',
      render: (item) => {
        let label = translateBatchStatus(item.row.status);
        let tone: BadgeTone = 'safe';
        if (item.row.status === 'Disposed' || item.row.status === 'Depleted') {
          tone = 'neutral';
        } else if (item.isExpired || item.row.status === 'Expired') {
          label =
            item.daysRemaining < 0
              ? `Quá hạn ${formatNumber(Math.abs(item.daysRemaining))} ngày`
              : 'Hết hạn';
          tone = 'danger';
        } else if (item.isLockedForSale) {
          label = `Khóa bán · ${formatNumber(Math.max(0, item.daysRemaining))} ngày`;
          tone = 'danger';
        } else if (item.isNearExpiry) {
          label = `Cận hạn · ${formatNumber(Math.max(0, item.daysRemaining))} ngày`;
          tone = 'warning';
        } else {
          label = `Còn ${formatNumber(item.daysRemaining)} ngày`;
          tone = 'safe';
        }

        return (
          <div className="flex flex-col gap-1 items-start">
            <span className="font-mono-data text-xs font-semibold text-on-surface">
              {formatDate(item.row.expiryDate)}
            </span>
            <StatusBadge label={label} tone={tone} dot pulse={tone === 'danger'} />
          </div>
        );
      },
    },
    {
      key: 'cost',
      header: 'Giá Vốn / Giá Trị',
      align: 'right',
      render: (item) => (
        <div className="font-mono-data text-xs">
          <div className="text-outline">{formatVnd(item.row.historicalCostPrice)}</div>
          <div className="font-bold text-on-surface">{formatVnd(item.stockValue)}</div>
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Lô thuốc &amp; Hạn sử dụng (FEFO)</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Link
            to="/reports/inventory"
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary/50 hover:text-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-on-surface-variant transition-all duration-200"
          >
            <FileBarChart2 className="w-3.5 h-3.5" />
            <span>Báo cáo BC01</span>
          </Link>
          {canMarkExpired && (
            <button
              type="button"
              disabled={markExpiredMutation.isPending}
              onClick={() => markExpiredMutation.mutate()}
              className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-rose-200 bg-rose-50 hover:border-error hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-error transition-all duration-200 cursor-pointer disabled:opacity-45"
            >
              <AlertTriangle className="w-4 h-4" />
              <span>{markExpiredMutation.isPending ? 'Đang quét...' : 'Quét & Đánh dấu lô hết hạn'}</span>
            </button>
          )}
        </div>
      </div>

      {/* 4 Wave 1 KpiCards */}
      {!isError && (
        <div
          className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <KpiCard
            title="Tổng số lô"
            valueText={formatNumber(data?.totalBatches)}
            unitText="lô"
            badgeText={`${formatNumber(data?.activeBatches)} Đang bán`}
            subText="Nhấp dòng lô để xem chi tiết FEFO"
            tone="primary"
            progressRatio={
              (data?.totalBatches ?? 0) > 0
                ? (data?.activeBatches ?? 0) / (data?.totalBatches ?? 1)
                : 0.1
            }
            icon={<Boxes className="w-4 h-4" />}
          />
          <KpiCard
            title="Tổng ĐVT tồn"
            valueText={formatNumber(data?.totalUnitsInStock)}
            unitText="ĐVT"
            badgeText="Theo sổ lô FEFO"
            subText="Đơn vị cơ bản đang lưu kho"
            tone="success"
            progressRatio={(data?.totalUnitsInStock ?? 0) > 0 ? 0.78 : 0.1}
            icon={<CheckCircle2 className="w-4 h-4" />}
          />
          <KpiCard
            title="Cận date / Hết hạn"
            valueText={formatNumber((data?.nearExpiryBatchCount ?? 0) + (data?.expiredBatchCount ?? 0))}
            unitText="lô"
            badgeText={`${data?.expiredBatchCount ?? 0} hết hạn`}
            subText={`${data?.nearExpiryBatchCount ?? 0} lô cận hạn`}
            tone={
              (data?.expiredBatchCount ?? 0) > 0
                ? 'danger'
                : (data?.nearExpiryBatchCount ?? 0) > 0
                  ? 'warning'
                  : 'success'
            }
            progressRatio={
              (data?.totalBatches ?? 0) > 0
                ? ((data?.nearExpiryBatchCount ?? 0) + (data?.expiredBatchCount ?? 0)) / (data?.totalBatches ?? 1)
                : 0.1
            }
            icon={<Calendar className="w-4 h-4" />}
            onClick={() => setOnlyNearOrExpired((v) => !v)}
          />
          <KpiCard
            title="Tổng giá trị tồn vốn"
            valueText={formatVnd(data?.totalStockCostValue ?? 0)}
            badgeText="Giá vốn nhập"
            subText="Cập nhật theo ngày đối chiếu"
            tone="primaryDark"
            progressRatio={(data?.totalStockCostValue ?? 0) > 0 ? 0.85 : 0.1}
            icon={<Wallet className="w-4 h-4" />}
          />
        </div>
      )}

      {/* Filter Bar */}
      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '200ms' } as CSSProperties}
      >
        <div className="md:col-span-4 relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm số lô, tên thuốc, hoạt chất, NCC..."
            className="w-full h-9 pl-9 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <div className="md:col-span-2">
          <DateInputVi
            value={referenceDate}
            onChange={setReferenceDate}
            className="w-full"
          />
        </div>
        <select
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          className="md:col-span-2 h-9 px-2.5 rounded-lg border border-input-border bg-surface-low/50 text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="Active">Đang lưu hành</option>
          <option value="Expired">Hết hạn</option>
          <option value="Depleted">Hết tồn</option>
          <option value="Disposed">Đã xuất hủy</option>
        </select>
        <div className="md:col-span-4 flex flex-wrap items-center justify-between gap-2 text-xs font-medium text-on-surface-variant">
          <div className="flex flex-wrap items-center gap-3">
            <label className="inline-flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" checked={onlyInStock} onChange={(e) => setOnlyInStock(e.target.checked)} className="accent-primary" />
              <span>Còn tồn</span>
            </label>
            <label className="inline-flex items-center gap-1.5 cursor-pointer">
              <input type="checkbox" checked={onlyNearOrExpired} onChange={(e) => setOnlyNearOrExpired(e.target.checked)} className="accent-primary" />
              <span>Cận date / hết hạn</span>
            </label>
          </div>
          {(keyword || statusFilter || onlyInStock || onlyNearOrExpired) && (
            <button
              type="button"
              onClick={() => {
                setKeyword('');
                setStatusFilter('');
                setOnlyInStock(false);
                setOnlyNearOrExpired(false);
              }}
              className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
            >
              <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
            </button>
          )}
        </div>
      </div>

      {isError ? (
        <FormErrorBanner message={queryError} />
      ) : (
        <div className="animate-intro-reveal" style={{ '--stagger-delay': '260ms' } as CSSProperties}>
          <DataTable
            columns={columns}
            data={data?.items ?? []}
            rowKey={(i) => i.row.batchId}
            loading={isLoading}
            onRowClick={(item) => setSelectedBatch(item)}
            rowClassName={(i) =>
              cn(
                (i.isExpired || i.isLockedForSale) && i.row.status !== 'Disposed' && 'bg-rose-50/45',
                !i.isExpired && !i.isLockedForSale && i.isNearExpiry && 'bg-amber-50/45'
              )
            }
          />
        </div>
      )}

      <BatchFefoDetailModal
        open={selectedBatch !== null}
        onClose={() => setSelectedBatch(null)}
        item={selectedBatch}
        warningDays={data?.warningDays ?? 30}
        canDispose={canMarkExpired}
        onGoToDisposal={() => navigate('/disposals')}
        onGoToBc01={() => navigate('/reports/inventory')}
      />
    </div>
  );
}
