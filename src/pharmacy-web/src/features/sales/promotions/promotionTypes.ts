import type { PromotionDiscountType } from '../../../lib/formatters';

export interface PromotionDto {
  id: number;
  promotionCode: string;
  programName: string;
  discountType: PromotionDiscountType;
  discountValue: number;
  maxDiscountAmount: number | null;
  minOrderAmount: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
  description: string | null;
  usageLimit?: number | null;
  usedCount?: number;
}

export interface PresetOption {
  label: string;
  value: string;
}

export function formatMoneyInput(raw: string): string {
  const digits = raw.replace(/\D/g, '');
  if (!digits) return '';
  return Number(digits).toLocaleString('vi-VN');
}

export function parseMoneyDigits(raw: string): string {
  return raw.replace(/\D/g, '');
}

export function isoToDdMmYyyy(iso: string): string {
  if (!iso || !/^\d{4}-\d{2}-\d{2}$/.test(iso)) return '';
  const [y, m, d] = iso.split('-');
  return `${d}/${m}/${y}`;
}

export function ddMmYyyyToIso(display: string): string | null {
  const match = display.trim().match(/^(\d{2})\/(\d{2})\/(\d{4})$/);
  if (!match) return null;
  const day = Number(match[1]);
  const month = Number(match[2]);
  const year = Number(match[3]);
  if (month < 1 || month > 12 || day < 1 || day > 31 || year < 1900 || year > 2100) return null;
  const dt = new Date(year, month - 1, day);
  if (dt.getFullYear() !== year || dt.getMonth() !== month - 1 || dt.getDate() !== day) return null;
  return `${match[3]}-${match[2]}-${match[1]}`;
}

export function formatDateMask(raw: string): string {
  const digits = raw.replace(/\D/g, '').slice(0, 8);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

export const PERCENT_PRESETS: PresetOption[] = [
  { label: '5%', value: '5' },
  { label: '10%', value: '10' },
  { label: '15%', value: '15' },
  { label: '20%', value: '20' },
  { label: '25%', value: '25' },
  { label: '30%', value: '30' },
  { label: '50%', value: '50' },
];

export const FIXED_AMOUNT_PRESETS: PresetOption[] = [
  { label: '10.000 đ', value: '10000' },
  { label: '20.000 đ', value: '20000' },
  { label: '30.000 đ', value: '30000' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
];

export const MAX_DISCOUNT_PRESETS: PresetOption[] = [
  { label: 'Không giới hạn', value: '' },
  { label: '20.000 đ', value: '20000' },
  { label: '30.000 đ', value: '30000' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
  { label: '500.000 đ', value: '500000' },
];

export const MIN_ORDER_PRESETS: PresetOption[] = [
  { label: '0 đ', value: '0' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
  { label: '300.000 đ', value: '300000' },
  { label: '500.000 đ', value: '500000' },
  { label: '1.000.000 đ', value: '1000000' },
];

export const USAGE_LIMIT_PRESETS: PresetOption[] = [
  { label: 'Không giới hạn', value: '' },
  { label: '50 lượt', value: '50' },
  { label: '100 lượt', value: '100' },
  { label: '200 lượt', value: '200' },
  { label: '500 lượt', value: '500' },
  { label: '1.000 lượt', value: '1000' },
];
