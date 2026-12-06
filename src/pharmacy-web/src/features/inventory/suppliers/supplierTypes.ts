export interface SupplierGroupDto {
  id: number;
  groupCode: string;
  groupName: string;
  description: string | null;
  isActive: boolean;
}

export interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  supplierGroupId: number | null;
  contactPerson: string | null;
  paymentTermDays: number;
  taxCode: string | null;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  currentDebt: number;
  isActive: boolean;
}

export interface ImportSuppliersResponse {
  importedCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  errors?: Array<{ row?: number; supplierCode?: string; message?: string } | string>;
}

export const HIGH_DEBT_THRESHOLD = 50_000_000;
