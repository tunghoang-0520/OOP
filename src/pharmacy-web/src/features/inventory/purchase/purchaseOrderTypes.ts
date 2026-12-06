import type { BadgeTone } from '../../../components/ui/StatusBadge';

export type PurchaseOrderStatus =
  | 'Draft'
  | 'Approved'
  | 'PartiallyReceived'
  | 'Completed'
  | 'Cancelled';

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

export interface PurchaseOrderItemDto {
  id?: number;
  drugId: number;
  drugCode?: string;
  drugName?: string;
  unit?: string;
  orderedQuantity: number;
  receivedQuantity: number;
  remainingQuantity?: number;
  estimatedUnitPrice: number;
  lineTotal?: number;
}

export interface PurchaseOrderDto {
  id: number;
  orderCode: string;
  documentDate: string;
  expectedDeliveryDate: string | null;
  supplierId: number;
  supplierName?: string;
  orderStatus: PurchaseOrderStatus;
  notes: string | null;
  totalEstimatedAmount?: number;
  items: PurchaseOrderItemDto[];
}

export interface SuggestedPurchasePriceDto {
  drugId: number;
  suggestedPrice: number;
  source: 'LastSupplierImport' | 'LastImport' | 'LatestBatch' | 'None';
}

export interface WorkingPurchaseOrderLine {
  drugId: number;
  orderedQuantity: number;
  receivedQuantity: number;
  estimatedUnitPrice: number;
}

const ORDER_STATUS_META: Record<
  PurchaseOrderStatus,
  { label: string; tone: BadgeTone }
> = {
  Draft: { label: 'Nháp', tone: 'mint' },
  Approved: { label: 'Đã duyệt (Đang đặt)', tone: 'primary' },
  PartiallyReceived: { label: 'Nhập một phần', tone: 'warning' },
  Completed: { label: 'Hoàn thành', tone: 'safe' },
  Cancelled: { label: 'Đã hủy', tone: 'danger' },
};

export function getStatusMeta(status: PurchaseOrderStatus) {
  return ORDER_STATUS_META[status] ?? { label: status, tone: 'neutral' as BadgeTone };
}
