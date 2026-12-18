import { ScanBarcode, Search } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { formatMultiLevelStock, type DrugUnitConversionDto } from '../../inventory/useInventoryRules';
import { BarcodeScannerPanel } from '../BarcodeScannerPanel';
import type { DrugDto } from './posTypes';

interface PosDrugSearchPanelProps {
  addMode: 'barcode' | 'search';
  onAddModeChange: (mode: 'barcode' | 'search') => void;
  drugSearch: string;
  onDrugSearchChange: (val: string) => void;
  drugs: DrugDto[];
  filteredDrugs: DrugDto[];
  cartQuantities: Map<number, number>;
  unitConversionsByDrug: Record<number, DrugUnitConversionDto[]>;
  onAddDrug: (drug: DrugDto) => void;
}

export function PosDrugSearchPanel({
  addMode,
  onAddModeChange,
  drugSearch,
  onDrugSearchChange,
  drugs,
  filteredDrugs,
  cartQuantities,
  unitConversionsByDrug,
  onAddDrug,
}: PosDrugSearchPanelProps) {
  return (
    <div className="lg:col-span-7 space-y-4">
      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 space-y-3">
        <div className="grid grid-cols-2 gap-1.5 p-1 rounded-xl bg-surface-low border border-border-hairline">
          <button
            type="button"
            onClick={() => onAddModeChange('barcode')}
            className={cn(
              'h-9 px-2.5 rounded-lg text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-colors',
              addMode === 'barcode' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-lowest/60'
            )}
          >
            <ScanBarcode className="w-4 h-4 shrink-0" />
            <span className="truncate">Quét mã vạch</span>
          </button>
          <button
            type="button"
            onClick={() => onAddModeChange('search')}
            className={cn(
              'h-9 px-2.5 rounded-lg text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-colors',
              addMode === 'search' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-lowest/60'
            )}
          >
            <Search className="w-4 h-4 shrink-0" />
            <span className="truncate">Tra cứu</span>
          </button>
        </div>

        {addMode === 'barcode' && (
          <BarcodeScannerPanel drugs={drugs} cartQuantities={cartQuantities} onAddDrug={onAddDrug} />
        )}

        {addMode === 'search' && (
          <>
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
            <div className="grid grid-cols-1 gap-2 max-h-[480px] overflow-y-auto pr-1">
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
          </>
        )}
      </div>
    </div>
  );
}
