export interface DrugSummaryDto {
  drugId: number;
  drugCode: string;
  barcode: string | null;
  drugName: string;
  shortName: string | null;
  drugGroupId: number;
  groupName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
  pendingReceiveQuantity?: number;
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

export interface ImportDrugsResponse {
  createdCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  totalRows?: number;
  errors?: string[];
  message?: string;
}

export interface NationalDrugReferenceDto {
  nationalDrugCode: string;
  registrationNumber: string;
  drugName: string;
  shortName: string;
  activeIngredient: string;
  dosageForm: string;
  concentration: string;
  manufacturer: string;
  countryOfOrigin: string;
  isPrescriptionDrug: boolean;
  unit: string;
  listPrice: number;
}

export type FormTab = 'general' | 'gpp' | 'warehouse';
export type RxFilter = 'all' | 'rx' | 'otc';
