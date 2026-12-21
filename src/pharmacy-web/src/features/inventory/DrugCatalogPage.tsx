import type { CSSProperties } from 'react';
import { Layers, Plus, RefreshCw, Search } from 'lucide-react';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { formatMultiLevelStock } from './useInventoryRules';
import { UnitConversionModal } from './catalog/UnitConversionModal';
import { DrugFormModal } from './catalog/DrugFormModal';
import { useDrugCatalog } from './catalog/useDrugCatalog';
import type { DrugSummaryDto, RxFilter } from './catalog/catalogTypes';

export function DrugCatalogPage() {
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

  const columns: DataTableColumn<DrugSummaryDto>[] = [
    {
      key: 'code',
      header: 'Mã thuốc',
      render: (r) => (
        <div>
          <div className="flex items-center gap-2">
            <span className="font-mono-data text-base font-bold text-primary">{r.drugCode}</span>
            <span
              className={cn(
                'px-2 py-0.5 rounded-md text-xs font-bold leading-none',
                r.isPrescriptionDrug ? 'bg-rose-100 text-rose-700' : 'bg-sky-100 text-sky-700'
              )}
            >
              {r.isPrescriptionDrug ? 'Kê đơn' : 'Không đơn'}
            </span>
          </div>
          {r.barcode && <div className="text-xs font-mono-data text-outline mt-0.5">{r.barcode}</div>}
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Tên thuốc & Hoạt chất',
      render: (r) => (
        <div>
          <div className="text-base font-semibold text-on-surface">{r.drugName}</div>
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
        const isBelowMin = r.totalAvailableStock <= r.minimumStockLevel;
        const multiLevel = formatMultiLevelStock(r.totalAvailableStock, r.unit, unitConversionsByDrug[r.drugId]);
        return (
          <div className="text-right">
            {multiLevel ? (
              <>
                <div className={cn('font-mono-data font-bold text-sm', isBelowMin ? 'text-error' : 'text-on-surface')}>
                  {multiLevel}
                </div>
                <div className="text-xs text-outline font-mono-data">
                  {formatNumber(r.totalAvailableStock)} / ĐM {formatNumber(r.minimumStockLevel)} {r.unit}
                </div>
              </>
            ) : (
              <span className={cn('font-mono-data text-sm font-bold', isBelowMin ? 'text-error' : 'text-on-surface')}>
                {formatNumber(r.totalAvailableStock)} / {formatNumber(r.minimumStockLevel)} {r.unit}
              </span>
            )}
          </div>
        );
      },
    },
    {
      key: 'price',
      header: 'Giá niêm yết',
      align: 'right',
      render: (r) => <span className="font-mono-data text-base font-semibold text-primary">{formatVnd(r.listPrice)}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => <StatusBadge label={r.isActive ? 'Đang dùng' : 'Đã khóa'} tone={r.isActive ? 'safe' : 'neutral'} />,
    },
    {
      key: 'actions',
      header: 'Quy đổi ĐVT',
      align: 'center',
      render: (r) => (
        <button
          type="button"
          title="Bảng quy đổi đơn vị (Hộp/Vỉ/Viên)"
          onClick={(e) => {
            e.stopPropagation();
            openUnitModalForDrug(r);
          }}
          className="inline-flex items-center justify-center w-8 h-8 rounded-lg border border-border-hairline bg-surface-lowest text-primary hover:bg-secondary-fixed/50 hover:border-primary/40 transition-colors cursor-pointer"
        >
          <Layers className="w-4 h-4" />
        </button>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Thuốc</h2>
        {canEdit && (
          <div className="flex flex-wrap items-center gap-2">
            <button type="button" onClick={startNew} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
              <Plus className="w-4 h-4" />
              <span>Thêm thuốc</span>
            </button>
          </div>
        )}
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã, tên thuốc, hoạt chất, mã vạch..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select value={rxFilter} onChange={(e) => setRxFilter(e.target.value as RxFilter)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
          <option value="all">Tất cả loại</option>
          <option value="rx">Thuốc kê đơn</option>
          <option value="otc">Thuốc không đơn</option>
        </select>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input type="checkbox" checked={onlyBelowMin} onChange={(e) => setOnlyBelowMin(e.target.checked)} />
          <span>Dưới định mức</span>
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
          onRowClick={selectRow}
          rowClassName={(r) =>
            cn(
              selectedId === r.drugId && formModalOpen && 'bg-secondary-fixed/25',
              r.totalAvailableStock <= r.minimumStockLevel && 'bg-amber-50/50'
            )
          }
        />
      </div>

      <DrugFormModal state={state} />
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
