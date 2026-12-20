import { Search } from 'lucide-react';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { formatMultiLevelStock, type DrugUnitConversionDto } from '../../inventory/useInventoryRules';
import type { DrugDto } from './posTypes';

interface PosDrugSearchPanelProps {
  drugSearch: string;
  onDrugSearchChange: (val: string) => void;
  filteredDrugs: DrugDto[];
  unitConversionsByDrug: Record<number, DrugUnitConversionDto[]>;
  onAddDrug: (drug: DrugDto) => void;
}

export function PosDrugSearchPanel({
  drugSearch,
  onDrugSearchChange,
  filteredDrugs,
  unitConversionsByDrug,
  onAddDrug,
}: PosDrugSearchPanelProps) {
  return (
    <div className="lg:col-span-7 space-y-4">
      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 space-y-3">
        <div className="relative">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={drugSearch}
            onChange={(e) => onDrugSearchChange(e.target.value)}
            placeholder="Tìm nhanh thuốc theo tên biệt dược, hoạt chất, mã thuốc hoặc mã vạch..."
            className="w-full h-10 pl-9 pr-3.5 rounded-lg border border-input-border bg-surface-low/40 text-sm outline-none focus:border-primary focus:bg-surface-lowest"
          />
        </div>
        <div className="grid grid-cols-1 gap-2 max-h-[520px] overflow-y-auto pr-1">
          {filteredDrugs.map((d) => (
            <button
              key={d.drugId}
              type="button"
              disabled={d.totalAvailableStock <= 0}
              onClick={() => onAddDrug(d)}
              className="p-2.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:bg-surface-low/50 text-left transition-colors flex items-center justify-between gap-2 cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
            >
              <div className="min-w-0">
                <div className="flex items-center gap-1.5">
                  <span className="text-xs font-bold text-on-surface truncate">{d.drugName}</span>
                  {d.barcode && (
                    <span className="text-[10px] font-mono-data px-1.5 py-0.2 rounded bg-surface-low text-outline border border-border-hairline shrink-0">
                      {d.barcode}
                    </span>
                  )}
                </div>
                <div className="text-[11px] text-outline truncate">
                  {d.activeIngredient} • Tồn:{' '}
                  {formatMultiLevelStock(d.totalAvailableStock, d.unit, unitConversionsByDrug[d.drugId]) ??
                    `${formatNumber(d.totalAvailableStock)} ${d.unit}`}
                </div>
              </div>
              <span className="font-mono-data text-xs font-bold text-primary shrink-0">{formatVnd(d.listPrice)}</span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
