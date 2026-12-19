import type { CSSProperties } from 'react';
import { FolderTree, Plus, RefreshCw, Search } from 'lucide-react';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { formatMultiLevelStock } from './useInventoryRules';
import { CategoryManagerModal } from './catalog/CategoryManagerModal';
import { UnitConversionModal } from './catalog/UnitConversionModal';
import { DrugFormModal } from './catalog/DrugFormModal';
import { useDrugCatalog } from './catalog/useDrugCatalog';
import type { DrugSummaryDto, RxFilter } from './catalog/catalogTypes';

export function DrugCatalogPage() {
  const state = useDrugCatalog();
  const {
    canEdit, rules,
    keyword, setKeyword, categoryId, setCategoryId, rxFilter, setRxFilter,
    onlyBelowMin, setOnlyBelowMin, includeInactive, setIncludeInactive,
    selectedId, drugName, unit, listPrice,
    formModalOpen, catModalOpen, setCatModalOpen,
    unitModalOpen, setUnitModalOpen,
    categories, categoryNameMap, drugs, isLoading, unitConversionsByDrug,
    startNew, selectRow,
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
      render: (r) => {
        const groupName = categoryNameMap.get(r.drugGroupId) || r.groupName;
        return (
          <div>
            <div className="text-base font-semibold text-on-surface">{r.drugName}</div>
            <div className="text-xs text-outline mt-0.5">
              {r.activeIngredient}
              {groupName ? ` • ${groupName}` : ''}
              {r.registrationNumber ? ` • SĐK: ${r.registrationNumber}` : ''}
            </div>
          </div>
        );
      },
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
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Thuốc</h2>
        {canEdit && (
          <div className="flex flex-wrap items-center gap-2">
            <button type="button" onClick={() => setCatModalOpen(true)} className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200 cursor-pointer">
              <FolderTree className="w-4 h-4 text-primary" />
              <span>Nhóm thuốc</span>
            </button>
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
        <select value={categoryId} onChange={(e) => setCategoryId(e.target.value)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
          <option value="">Tất cả nhóm thuốc</option>
          {categories.map((c) => <option key={c.id} value={c.id}>{c.groupName}</option>)}
        </select>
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
        {(keyword || categoryId || rxFilter !== 'all' || onlyBelowMin || includeInactive) && (
          <button
            type="button"
            onClick={() => { setKeyword(''); setCategoryId(''); setRxFilter('all'); setOnlyBelowMin(false); setIncludeInactive(false); }}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        )}
      </div>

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
      <CategoryManagerModal open={catModalOpen} onClose={() => setCatModalOpen(false)} categories={categories} />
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
