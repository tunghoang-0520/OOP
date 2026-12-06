export interface CatalogDrugOption {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
}

export interface MatchedPrescriptionItemDto {
  extractedName: string;
  extractedDosage: string | null;
  quantity: number;
  usageInstructions: string | null;
  matchedDrugId: number | null;
  matchedDrugCode: string | null;
  matchedDrugName: string | null;
  matchedActiveIngredient: string | null;
  matchedUnit: string | null;
  matchedListPrice: number | null;
  availableStock: number | null;
  matchConfidence: string;
  matchReason: string | null;
  extractedQuantity?: number;
  extractedUnit?: string | null;
  conversionNote?: string | null;
}

export interface PrescriptionScanResultDto {
  sourceMode: string;
  prescribingDoctor: string | null;
  medicalFacility: string | null;
  diagnosis: string | null;
  items: MatchedPrescriptionItemDto[];
  isDemoFallback: boolean;
  warningMessage: string | null;
}

export interface EditableScanRow {
  key: string;
  extractedName: string;
  extractedDosage: string | null;
  usageInstructions: string | null;
  selectedDrugId: number;
  quantity: number;
  selected: boolean;
  matchConfidence: string;
  matchReason: string | null;
  extractedQuantity: number;
  extractedUnit: string | null;
  conversionNote: string | null;
}

export interface ScannedCartItem {
  drug: CatalogDrugOption;
  quantity: number;
}

export type CaptureTab = 'upload' | 'camera';

export const PRESCRIPTION_UNIT_OPTIONS = [
  'Viên',
  'Vỉ',
  'Hộp',
  'Gói',
  'Chai',
  'Lọ',
  'Tuýp',
  'Ống',
] as const;

function normalizeUnitKey(raw?: string | null): string | null {
  if (!raw) return null;
  const norm = raw
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'd')
    .toLowerCase()
    .trim();
  if (!norm) return null;
  if (norm === 'v' || norm === 'vien' || norm.startsWith('vien ')) return 'vien';
  if (norm === 'vi' || norm.startsWith('vi ')) return 'vi';
  if (norm === 'h' || norm === 'hop' || norm === 'box' || norm.startsWith('hop ')) return 'hop';
  return norm;
}

// Quy đổi số lượng kê trên đơn sang đơn vị bán của thuốc trong kho
export function convertQtyForDrug(
  extractedQty: number,
  extractedUnit: string | null,
  drug: CatalogDrugOption | undefined
): { quantity: number; conversionNote: string | null } {
  if (!drug || !extractedUnit || !drug.unit) {
    return { quantity: extractedQty, conversionNote: null };
  }
  const src = normalizeUnitKey(extractedUnit);
  const dst = normalizeUnitKey(drug.unit);
  if (!src || !dst || src === dst) {
    return { quantity: extractedQty, conversionNote: null };
  }

  const grid = drug.drugName.match(
    /(?<!\d)(\d{1,3})\s*(?:vỉ|vi)?\s*[xX×]\s*(\d{1,3})\s*(?:viên|vien|v)?(?!\d)/i
  );
  const blistersPerBox = grid ? Number(grid[1]) : 0;
  const tabletsPerBlister = grid ? Number(grid[2]) : 0;
  const tabletMatch = !grid ? drug.drugName.match(/\b(\d{1,4})\s*(?:v|viên|vien)\b/i) : null;
  const tabletsPerBox = grid
    ? blistersPerBox * tabletsPerBlister
    : tabletMatch
      ? Number(tabletMatch[1])
      : 0;

  if (src === 'vien' && dst === 'hop' && tabletsPerBox > 0) {
    const boxes = Math.max(1, Math.ceil(extractedQty / tabletsPerBox));
    return {
      quantity: boxes,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${boxes} ${drug.unit} (${tabletsPerBox} viên/hộp)`,
    };
  }
  if (src === 'vi' && dst === 'hop' && blistersPerBox > 0) {
    const boxes = Math.max(1, Math.ceil(extractedQty / blistersPerBox));
    return {
      quantity: boxes,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${boxes} ${drug.unit} (${blistersPerBox} vỉ/hộp)`,
    };
  }
  if (src === 'vien' && dst === 'vi' && tabletsPerBlister > 0) {
    const blisters = Math.max(1, Math.ceil(extractedQty / tabletsPerBlister));
    return {
      quantity: blisters,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${blisters} ${drug.unit} (${tabletsPerBlister} viên/vỉ)`,
    };
  }
  if (src === 'hop' && dst === 'vi' && blistersPerBox > 0) {
    const blisters = extractedQty * blistersPerBox;
    return {
      quantity: blisters,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${blisters} ${drug.unit} (${blistersPerBox} vỉ/hộp)`,
    };
  }
  if (src === 'hop' && dst === 'vien' && tabletsPerBox > 0) {
    const tablets = extractedQty * tabletsPerBox;
    return {
      quantity: tablets,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${tablets} ${drug.unit} (${tabletsPerBox} viên/hộp)`,
    };
  }
  if (src === 'vi' && dst === 'vien' && tabletsPerBlister > 0) {
    const tablets = extractedQty * tabletsPerBlister;
    return {
      quantity: tablets,
      conversionNote: `Quy đổi: ${extractedQty} ${extractedUnit} → ${tablets} ${drug.unit} (${tabletsPerBlister} viên/vỉ)`,
    };
  }

  return {
    quantity: extractedQty,
    conversionNote: `Đơn kê ${extractedQty} ${extractedUnit}, kho bán theo ${drug.unit} (vui lòng kiểm tra SL).`,
  };
}
