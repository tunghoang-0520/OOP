export interface DrugSummaryDto {
  drugId: number;
  drugCode: string;
  barcode: string | null;
  drugName: string;
  shortName: string | null;
  drugGroupId: number;
  groupName?: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
  minimumStockLevel: number;
  maximumStockLevel?: number | null;
  isActive: boolean;
  isReturnable?: boolean;
  storageCondition?: string | null;
  storageLocation: string | null;
  nationalDrugCode: string | null;
  registrationNumber: string | null;
  dosageForm: string | null;
  concentration: string | null;
  manufacturer: string | null;
  countryOfOrigin: string | null;
  isPrescriptionDrug: boolean;
}

/** Sinh mã vạch EAN-13 hợp lệ (tiền tố 893 Việt Nam + 9 chữ số ngẫu nhiên + 1 chữ số kiểm tra). */
export function generateEan13Barcode(): string {
  let body = '';
  for (let i = 0; i < 9; i += 1) {
    body += Math.floor(Math.random() * 10).toString();
  }
  const first12 = `893${body}`;

  let sum = 0;
  for (let i = 0; i < 12; i += 1) {
    const digit = Number(first12[i]);
    sum += i % 2 === 0 ? digit : digit * 3;
  }
  const checkDigit = (10 - (sum % 10)) % 10;
  return `${first12}${checkDigit}`;
}

export type FormTab = 'general' | 'gpp';
export type RxFilter = 'all' | 'rx' | 'otc';
