import { toIsoDateInput } from '../../../lib/formatters';

export interface WorkShiftDetailDto {
  id: number;
  shiftCode: string;
  openedByUserId: number;
  openedByUserName: string;
  openedAt: string;
  openingCash: number;
  closedByUserId: number | null;
  closedByUserName: string | null;
  closedAt: string | null;
  status: 'Open' | 'Closed' | number;
  openNotes: string | null;
  closeNotes: string | null;
  completedInvoiceCount: number;
  cancelledInvoiceCount: number;
  cashSalesTotal: number;
  bankTransferSalesTotal: number;
  returnReceiptCount: number;
  cashRefundTotal: number;
  expectedCash: number;
  actualClosingCash: number | null;
  cashVariance: number | null;
}

export interface CurrentWorkShiftResponse {
  hasOpenShift: boolean;
  shift: WorkShiftDetailDto | null;
}

/** Returns true when a shift status represents an open shift (string or enum value). */
export function isShiftOpen(status: WorkShiftDetailDto['status']): boolean {
  return status === 'Open' || status === 1;
}

/** Returns the default history filter start date (30 days prior to today) as YYYY-MM-DD. */
export function getDefaultShiftFromDate(): string {
  const date = new Date();
  date.setDate(date.getDate() - 30);
  return toIsoDateInput(date);
}

/** Returns the text color class for a cash variance amount in the history table. */
export function getCashVarianceToneClass(variance: number): string {
  if (variance === 0) return 'text-emerald-700';
  return variance > 0 ? 'text-sky-700' : 'text-rose-700';
}

/** Returns the banner classes for a cash variance preview in the close-shift modal. */
export function getCashVarianceBannerClass(variance: number): string {
  if (variance === 0) return 'bg-emerald-50 text-emerald-800 border border-emerald-200';
  return variance > 0
    ? 'bg-sky-50 text-sky-800 border border-sky-200'
    : 'bg-rose-50 text-rose-800 border border-rose-200';
}
