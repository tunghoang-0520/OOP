import type { DocumentStatus, PaymentMethod } from '../../../lib/formatters';

export interface InvoiceManagementSummaryDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  customerName: string;
  customerPhone: string | null;
  shiftId: number | null;
  shiftCode: string | null;
  createdByUserId: number;
  createdByUserName: string;
  paymentMethod: PaymentMethod;
  discountStrategyCode: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  earnedPoints: number;
  status: DocumentStatus;
  cancelReason: string | null;
  cancelledByUserName: string | null;
  cancelledAt: string | null;
  notes: string | null;
  itemCount: number;
}

export interface InvoiceManagementLineDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
  batchId: number;
  quantity: number;
  historicalUnitPrice: number;
  historicalCostPrice: number;
  lineTotal: number;
}

export interface InvoiceManagementDetailDto {
  header: InvoiceManagementSummaryDto;
  items: InvoiceManagementLineDto[];
}
