import type { DocumentStatus } from '../../../lib/formatters';

export type DisposalType = 'ExpiredOrDamaged' | 'MinistryRecall' | 'InternalUse';

export const DISPOSAL_TYPE_OPTIONS: {
  value: DisposalType;
  code: number;
  label: string;
  tone: 'danger' | 'warning' | 'mint';
}[] = [
  { value: 'ExpiredOrDamaged', code: 1, label: 'Xuất hủy hỏng/hết hạn', tone: 'danger' },
  { value: 'MinistryRecall', code: 2, label: 'Thu hồi theo BYT', tone: 'warning' },
  { value: 'InternalUse', code: 3, label: 'Xuất dùng nội bộ', tone: 'mint' },
];

export function normalizeDisposalType(value?: DisposalType | number | string | null): DisposalType {
  if (value === 2 || value === '2' || value === 'MinistryRecall') return 'MinistryRecall';
  if (value === 3 || value === '3' || value === 'InternalUse') return 'InternalUse';
  return 'ExpiredOrDamaged';
}

export function getDisposalTypeMeta(value?: DisposalType | number | string | null) {
  const normalized = normalizeDisposalType(value);
  return DISPOSAL_TYPE_OPTIONS.find((o) => o.value === normalized) ?? DISPOSAL_TYPE_OPTIONS[0];
}

export function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function generateAdjustmentCode(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `KKDC-${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}-${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}`;
}

export interface DisposableBatchDto {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  quantityOnHand: number;
  historicalCostPrice: number;
}

export interface StockCountRow {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  bookQuantity: number;
  actualQuantity: number;
  historicalCostPrice: number;
  note: string;
}

export interface StockCountEvaluationDto {
  totalCountedBatches: number;
  matchedBatchCount: number;
  shortageBatchCount: number;
  surplusBatchCount: number;
  expiredBatchCount: number;
  totalShortageUnits: number;
  totalShortageLossValue: number;
  items: {
    batchId: number;
    drugCode: string;
    drugName: string;
    batchNumber: string;
    expiryDate: string;
    bookQuantity: number;
    actualQuantity: number;
    varianceQuantity: number;
    historicalCostPrice: number;
    shortageLossValue: number;
    isExpired: boolean;
    suggestedDisposalQuantity: number;
    statusLabel: string;
    note: string | null;
  }[];
}

export interface DisposalReceiptDto {
  id: number;
  disposalReceiptCode: string;
  documentDate: string;
  disposalType?: DisposalType | number;
  disposalReason: string;
  status: DocumentStatus;
  notes: string | null;
  createdByUserId?: number | null;
  createdByUserName?: string | null;
  approvedByUserName?: string | null;
  items: {
    batchId: number;
    disposedQuantity: number;
    historicalCostPrice: number;
  }[];
}

export interface DisposalLineItem {
  batchId: number;
  disposedQuantity: number;
  historicalCostPrice: number;
}
