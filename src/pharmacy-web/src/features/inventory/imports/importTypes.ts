import type { DocumentStatus } from '../../../lib/formatters';

export interface DrugDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
}

export interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
}

export interface ImportReceiptItemDto {
  drugId: number;
  batchNumber: string;
  manufactureDate: string;
  expiryDate: string;
  quantity: number;
  unitImportPrice: number;
}

export interface ImportReceiptDto {
  id: number;
  importReceiptCode: string;
  documentDate: string;
  supplierId: number;
  purchaseOrderId?: number | null;
  purchaseOrderCode?: string | null;
  status: DocumentStatus;
  notes: string | null;
  discountAmount?: number;
  vatPercent?: number;
  vatAmount?: number;
  paidAmount?: number;
  totalImportAmount?: number;
  items: ImportReceiptItemDto[];
}

export interface FromPurchaseOrderItem {
  drugId: number;
  remainingQuantity: number;
  estimatedUnitPrice: number;
}

export interface FromPurchaseOrderState {
  purchaseOrderId: number;
  orderCode: string;
  supplierId: number;
  notes?: string | null;
  items: FromPurchaseOrderItem[];
}

export type ImportExcelResponse =
  | ImportReceiptItemDto[]
  | { items?: ImportReceiptItemDto[]; message?: string };

export interface WorkingImportLine {
  drugId: number;
  batchNumber: string;
  manufactureDate: string;
  expiryDate: string;
  quantity: number;
  unitImportPrice: number;
}

export function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}
