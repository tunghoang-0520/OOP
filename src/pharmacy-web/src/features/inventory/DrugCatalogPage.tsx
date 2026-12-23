import { useMemo, useState, type CSSProperties } from 'react';
import { useNavigate } from 'react-router-dom';
import { AlertTriangle, ArrowUpCircle, Eye, Layers, PackageCheck, Pill, Plus, RefreshCw, Search, ShieldAlert } from 'lucide-react';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { formatMultiLevelStock, type DrugUnitConversionDto } from './useInventoryRules';
import { UnitConversionModal } from './catalog/UnitConversionModal';
import { DrugFormModal } from './catalog/DrugFormModal';
import { useDrugCatalog } from './catalog/useDrugCatalog';
import { DrugDetailModal } from './components/DrugDetailModal';
import type { DrugSummaryDto, RxFilter } from './catalog/catalogTypes';

/** Build a compact visual conversion preview string such as "1 Hộp = 10 Vỉ = 100 Viên". */
function formatConversionChainPreview(conversions?: DrugUnitConversionDto[]): string | null {
  if (!conversions || conversions.length < 2) return null;
  const sorted = [...conversions]
    .filter((u) => u.conversionFactor >= 1 && u.unitName.trim())
    .sort((a, b) => b.conversionFactor - a.conversionFactor);
  if (sorted.length < 2) return null;

  const largest = sorted[0];
  const parts = sorted.map((u, idx) => {
    if (idx === 0) return `1 ${u.unitName}`;
    if (largest.conversionFactor % u.conversionFactor === 0) {
      return `${largest.conversionFactor / u.conversionFactor} ${u.unitName}`;
    }
    return `1 ${u.unitName} (${u.conversionFactor})`;
  });
  return parts.join(' = ');
}

export function DrugCatalogPage() {
  const navigate = useNavigate();
  const [inspectDrug, setInspectDrug] = useState<DrugSummaryDto | null>(null);
  const state = useDrugCatalog();
  const {
    canEdit, rules,
    keyword, setKeyword, rxFilter, setRxFilter,
    onlyBelowMin, setOnlyBelowMin, includeInactive, setIncludeInactive,
    selectedId, drugName, unit, listPrice,
    formModalOpen,
    unitModalOpen, setUnitModalOpen,
    drugs, isLoading, isError, queryError, unitConversionsByDrug,
    startNew, selectRow, openUnitModalForDrug,
  } = state;

  // Derive catalog KPIs strictly from the loaded drug list
  const summary = useMemo(() => {
    const total = drugs.length;
    const activeCount = drugs.filter((d) => d.isActive).length;
    const rxCount = drugs.filter((d) => d.isPrescriptionDrug).length;
    const otcCount = total - rxCount;
    const belowMinCount = drugs.filter((d) => d.totalAvailableStock <= d.minimumStockLevel).length;
    const overMaxCount = drugs.filter(
      (d) =>
        d.totalAvailableStock > d.minimumStockLevel &&
        d.maximumStockLevel != null &&
        d.maximumStockLevel > 0 &&
        d.totalAvailableStock > d.maximumStockLevel
    ).length;
    return { total, activeCount, rxCount, otcCount, belowMinCount, overMaxCount };
  }, [drugs]);

  const columns: DataTableColumn<DrugSummaryDto>[] = [
    {
      key: 'code',
      header: 'Mã thuốc',
      render: (r) => (
        <div>
          <div className="flex flex-wrap items-center gap-1.5">
            <span className="font-mono-data text-sm font-bold text-primary">{r.drugCode}</span>
            <span
              className={cn(
                'inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-bold leading-none border',
                r.isPrescriptionDrug
                  ? 'bg-rose-50 text-rose-700 border-rose-200'
                  : 'bg-sky-50 text-sky-700 border-sky-200'
              )}
            >
              {r.isPrescriptionDrug ? 'Rx (Kê đơn)' : 'OTC'}
            </span>
          </div>
          {r.barcode && <div className="text-[11px] font-mono-data text-outline mt-0.5">{r.barcode}</div>}
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Tên thuốc & Hoạt chất',
      render: (r) => (
        <div>
          <div className="text-sm font-semibold text-on-surface">{r.drugName}</div>
          <div className="text-xs text-outline mt-0.5">
            {r.activeIngredient}
            {r.registrationNumber ? ` • SĐK: ${r.registrationNumber}` : ''}
          </div>
        </div>
      ),
    },
    {
      key: 'stock',
      header: 'Tồn / Định mức',
      align: 'right',
      render: (r) => {
        const isOut = r.totalAvailableStock <= 0;
        const isBelowMin = r.totalAvailableStock <= r.minimumStockLevel;
        const isOverMax =
          !isBelowMin &&
          r.maximumStockLevel != null &&
          r.maximumStockLevel > 0 &&
          r.totalAvailableStock > r.maximumStockLevel;
        const multiLevel = formatMultiLevelStock(r.totalAvailableStock, r.unit, unitConversionsByDrug[r.drugId]);
        return (
          <div className="text-right space-y-1">
            {multiLevel ? (
              <>
                <div className={cn('font-mono-data font-bold text-sm', isBelowMin ? 'text-error' : isOverMax ? 'text-amber-700' : 'text-on-surface')}>
                  {multiLevel}
                </div>
                <div className="text-[11px] text-outline font-mono-data">
                  {formatNumber(r.totalAvailableStock)} {r.unit} • Min: {formatNumber(r.minimumStockLevel)}
                  {r.maximumStockLevel != null && r.maximumStockLevel > 0 ? ` / Max: ${formatNumber(r.maximumStockLevel)}` : ''}
                </div>
              </>
            ) : (
              <div className={cn('font-mono-data text-sm font-bold', isBelowMin ? 'text-error' : isOverMax ? 'text-amber-700' : 'text-on-surface')}>
                {formatNumber(r.totalAvailableStock)} {r.unit}
                <div className="text-[11px] font-normal text-outline">
                  Min: {formatNumber(r.minimumStockLevel)}
                  {r.maximumStockLevel != null && r.maximumStockLevel > 0 ? ` / Max: ${formatNumber(r.maximumStockLevel)}` : ''}
                </div>
              </div>
            )}
            <div className="flex justify-end">
              {isBelowMin ? (
                <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded-md bg-rose-50 border border-rose-200 text-rose-700 text-[10px] font-bold">
                  <AlertTriangle className="w-3 h-3" /> {isOut ? 'Hết tồn' : 'Dưới Min'}
                </span>
              ) : isOverMax ? (
                <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded-md bg-amber-50 border border-amber-200 text-amber-800 text-[10px] font-bold">
                  <ArrowUpCircle className="w-3 h-3" /> Vượt Max
                </span>
              ) : (
                <span className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded-md bg-emerald-50 border border-emerald-200/80 text-emerald-700 text-[10px] font-semibold">
                  Trong định mức
                </span>
              )}
            </div>
          </div>
        );
      },
    },
    {
      key: 'price',
      header: 'Giá niêm yết',
      align: 'right',
      render: (r) => (
        <div className="text-right">
          <span className="font-mono-data text-sm font-bold text-primary">{formatVnd(r.listPrice)}</span>
          <div className="text-[11px] text-outline">/ {r.unit}</div>
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => <StatusBadge label={r.isActive ? 'Đang dùng' : 'Đã khóa'} tone={r.isActive ? 'safe' : 'neutral'} />,
    },
    {
      key: 'actions',
      header: 'Quy đổi ĐVT / Chi tiết',
      align: 'center',
      render: (r) => {
        const preview = formatConversionChainPreview(unitConversionsByDrug[r.drugId]);
        return (
          <div className="inline-flex items-center gap-1.5">
            <button
              type="button"
              title="Xem hồ sơ chi tiết thuốc"
              onClick={(e) => {
                e.stopPropagation();
                setInspectDrug(r);
              }}
              className="inline-flex items-center justify-center w-8 h-8 rounded-lg border border-border-hairline bg-surface-lowest text-on-surface-variant hover:text-primary hover:border-primary/40 hover:bg-secondary-fixed/40 transition-colors cursor-pointer"
            >
              <Eye className="w-3.5 h-3.5" />
            </button>
            <button
              type="button"
              title="Bảng quy đổi đơn vị (Hộp/Vỉ/Viên)"
              onClick={(e) => {
                e.stopPropagation();
                openUnitModalForDrug(r);
              }}
              className={cn(
                'inline-flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg border text-[11px] font-semibold transition-colors cursor-pointer max-w-[175px]',
                preview
                  ? 'border-teal-200 bg-teal-50/70 text-primary hover:bg-teal-100/70'
                  : 'border-border-hairline bg-surface-lowest text-outline hover:text-primary hover:border-primary/40 hover:bg-secondary-fixed/40'
              )}
            >
              <Layers className="w-3.5 h-3.5 shrink-0" />
              <span className="truncate">{preview ?? 'Cấu hình ĐVT'}</span>
            </button>
          </div>
        );
      },
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Thuốc</h2>
          <p className="text-xs text-outline mt-0.5">
            Quản lý phân loại Rx / OTC, định mức tồn kho Min–Max và chuỗi quy đổi đơn vị tính đa cấp
          </p>
        </div>
        {canEdit && (
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={startNew}
              className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm thuốc</span>
            </button>
          </div>
        )}
      </div>

      <div
        className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <KpiCard
          title="Tổng danh mục thuốc"
          valueText={formatNumber(summary.total)}
          unitText="mặt hàng"
          badgeText={`Đang dùng: ${summary.activeCount}`}
          tone="primary"
          progressRatio={summary.total > 0 ? summary.activeCount / summary.total : 0.1}
          icon={<Pill className="w-4 h-4" />}
        />
        <KpiCard
          title="Phân loại Rx / OTC"
          valueText={`${formatNumber(summary.rxCount)} Rx`}
          badgeText={`OTC: ${formatNumber(summary.otcCount)}`}
          subText="Thuốc kê đơn cần giám sát GPP"
          tone="primaryDark"
          progressRatio={summary.total > 0 ? summary.rxCount / summary.total : 0.1}
          icon={<ShieldAlert className="w-4 h-4" />}
        />
        <KpiCard
          title="Cảnh báo dưới Min"
          valueText={formatNumber(summary.belowMinCount)}
          unitText="thuốc"
          badgeText={summary.belowMinCount > 0 ? 'Cần nhập bổ sung' : 'An toàn'}
          subText={summary.belowMinCount > 0 ? 'Nhấp để lọc danh sách dưới Min' : 'Không có thuốc dưới Min'}
          tone={summary.belowMinCount > 0 ? 'danger' : 'success'}
          progressRatio={summary.total > 0 ? summary.belowMinCount / summary.total : 0.1}
          icon={<AlertTriangle className="w-4 h-4" />}
          onClick={summary.belowMinCount > 0 ? () => setOnlyBelowMin((v) => !v) : undefined}
        />
        <KpiCard
          title="Vượt định mức Max"
          valueText={formatNumber(summary.overMaxCount)}
          unitText="thuốc"
          badgeText={summary.overMaxCount > 0 ? 'Tồn cao hơn Max' : 'Cân đối'}
          subText="Cần theo dõi vòng quay kho"
          tone={summary.overMaxCount > 0 ? 'warning' : 'success'}
          progressRatio={summary.total > 0 ? summary.overMaxCount / summary.total : 0.1}
          icon={summary.overMaxCount > 0 ? <ArrowUpCircle className="w-4 h-4" /> : <PackageCheck className="w-4 h-4" />}
        />
      </div>

      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã, tên thuốc, hoạt chất, mã vạch..."
            className="w-full h-9 pl-9 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={rxFilter}
          onChange={(e) => setRxFilter(e.target.value as RxFilter)}
          className="h-9 px-3 rounded-lg border border-input-border bg-surface-low/50 text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="all">Tất cả loại (Rx &amp; OTC)</option>
          <option value="rx">Rx (Kê đơn)</option>
          <option value="otc">OTC (Không đơn)</option>
        </select>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input type="checkbox" checked={onlyBelowMin} onChange={(e) => setOnlyBelowMin(e.target.checked)} />
          <span>Dưới Min</span>
        </label>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Đã khóa</span>
        </label>
        {(keyword || rxFilter !== 'all' || onlyBelowMin || includeInactive) && (
          <button
            type="button"
            onClick={() => { setKeyword(''); setRxFilter('all'); setOnlyBelowMin(false); setIncludeInactive(false); }}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        )}
      </div>

      {isError && (
        <FormErrorBanner
          message={queryError instanceof Error ? queryError.message : 'Không thể tải danh mục thuốc.'}
        />
      )}

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={drugs}
          rowKey={(r) => r.drugId}
          loading={isLoading}
          onRowClick={(r) => (canEdit ? selectRow(r) : setInspectDrug(r))}
          rowClassName={(r) => {
            const isBelowMin = r.totalAvailableStock <= r.minimumStockLevel;
            const isOverMax =
              !isBelowMin &&
              r.maximumStockLevel != null &&
              r.maximumStockLevel > 0 &&
              r.totalAvailableStock > r.maximumStockLevel;
            return cn(
              selectedId === r.drugId && formModalOpen && 'bg-secondary-fixed/25',
              isBelowMin && 'bg-amber-50/45',
              isOverMax && 'bg-sky-50/30'
            );
          }}
        />
      </div>

      <DrugFormModal state={state} />
      <DrugDetailModal
        open={inspectDrug !== null}
        onClose={() => setInspectDrug(null)}
        drug={inspectDrug}
        conversions={inspectDrug ? (unitConversionsByDrug[inspectDrug.drugId] ?? []) : []}
        canEdit={canEdit}
        onEdit={(drug) => selectRow(drug)}
        onOpenUnitModal={(drug) => openUnitModalForDrug(drug)}
        onNavigateBatches={() => navigate('/batches')}
      />
      {selectedId && (
        <UnitConversionModal
          open={unitModalOpen}
          onClose={() => setUnitModalOpen(false)}
          drugId={selectedId}
          drugName={drugName}
          baseUnit={unit}
          basePrice={Number(listPrice) || 0}
          standardUnits={rules.standardUnits}
          canEdit={canEdit}
        />
      )}
    </div>
  );
}
