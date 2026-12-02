import { useQuery } from '@tanstack/react-query';
import { apiGet } from '../../lib/apiClient';
import { formatNumber } from '../../lib/formatters';

export interface InventoryRulesRuntimeDto {
  standardUnits: string[];
  doseRoundingMode: 'ROUND_UP' | 'ROUND_NEAREST' | 'NONE' | string;
  defaultMinStockThreshold: number;
  defaultMaxStockThreshold: number;
  defaultStockOutStrategy: 'FEFO' | 'FIFO' | string;
  nearExpiryWarningDays: number;
  nearExpiryLockDays: number;
  allowAdminOverrideNearExpiryLock: boolean;
}

export interface DrugUnitConversionDto {
  id: number;
  drugId: number;
  unitName: string;
  conversionFactor: number;
  sellingPrice: number;
  barcode: string | null;
  isBaseUnit: boolean;
  sortOrder: number;
}

export const DEFAULT_INVENTORY_RULES: InventoryRulesRuntimeDto = {
  standardUnits: ['Hộp', 'Vỉ', 'Viên', 'Chai', 'Tuýp', 'Gói', 'Ống', 'Lọ'],
  doseRoundingMode: 'ROUND_UP',
  defaultMinStockThreshold: 20,
  defaultMaxStockThreshold: 500,
  defaultStockOutStrategy: 'FEFO',
  nearExpiryWarningDays: 30,
  nearExpiryLockDays: 0,
  allowAdminOverrideNearExpiryLock: true,
};

export function useInventoryRules() {
  const query = useQuery({
    queryKey: ['inventory-rules'],
    queryFn: () => apiGet<InventoryRulesRuntimeDto>('/api/catalog/inventory-rules'),
    staleTime: 60_000,
  });

  return {
    ...query,
    rules: query.data ?? DEFAULT_INVENTORY_RULES,
  };
}

export function roundDoseToBaseUnits(rawBaseQty: number, mode: string): number {
  if (rawBaseQty <= 0) return 1;
  switch ((mode || 'ROUND_UP').toUpperCase()) {
    case 'ROUND_NEAREST':
      return Math.max(1, Math.round(rawBaseQty));
    case 'NONE':
      return Math.max(1, rawBaseQty);
    default:
      return Math.max(1, Math.ceil(rawBaseQty));
  }
}

export function formatMultiLevelStock(
  quantityInBase: number,
  baseUnit: string,
  conversions?: DrugUnitConversionDto[] | null
): string | null {
  if (!conversions || conversions.length === 0) return null;
  const higherUnits = conversions
    .filter((u) => !u.isBaseUnit && u.conversionFactor > 1)
    .sort((a, b) => b.conversionFactor - a.conversionFactor);

  if (higherUnits.length === 0) return null;

  let remaining = Math.max(0, Math.floor(quantityInBase));
  const parts: string[] = [];

  for (const unit of higherUnits) {
    const count = Math.floor(remaining / unit.conversionFactor);
    if (count > 0) {
      parts.push(`${formatNumber(count)} ${unit.unitName}`);
      remaining %= unit.conversionFactor;
    }
  }

  if (remaining > 0 || parts.length === 0) {
    parts.push(`${formatNumber(remaining)} ${baseUnit}`);
  }

  return parts.join(' • ');
}
