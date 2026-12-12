import type { BatchStatus, DocumentStatus } from '../../../lib/formatters';

export interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  phone?: string | null;
  phoneNumber?: string | null;
  address?: string | null;
  currentDebt: number;
  isActive: boolean;
}

export interface BatchRowDto {
  batchId: number;
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
  supplierCode: string;
  supplierName: string;
  batchNumber: string;
  expiryDate: string;
  quantityOnHand: number;
  historicalCostPrice: number;
  status: BatchStatus;
}

export interface BatchManagementItemDto {
  row: BatchRowDto;
}

export interface BatchManagementResultDto {
  items: BatchManagementItemDto[];
}

export interface SupplierReturnItemDto {
  id?: number;
  drugBatchId?: number;
  batchId?: number;
  batchNumber?: string;
  drugCode?: string;
  drugName?: string;
  unit?: string;
  quantity: number;
  unitReturnPrice: number;
  lineTotal?: number;
}

export interface SupplierReturnReceiptDto {
  id: number;
  returnCode: string;
  documentDate: string;
  supplierId: number;
  supplierName?: string | null;
  totalReturnAmount: number;
  reason: string;
  notes: string | null;
  status: DocumentStatus;
  items: SupplierReturnItemDto[];
}

export interface ReturnLineDraft {
  batchId: number;
  quantity: number;
  unitReturnPrice: number;
}

export function generateReturnCode(): string {
  return `THNCC-${Date.now().toString().slice(-6)}`;
}
