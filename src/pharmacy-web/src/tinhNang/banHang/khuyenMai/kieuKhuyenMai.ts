import type { LoaiGiamGiaKhuyenMai } from '../../../thuVien/dinhDang';

export interface PromotionDto {
  id: number;
  maKhuyenMai: string;
  tenChuongTrinh: string;
  loaiGiamGia: LoaiGiamGiaKhuyenMai;
  giaTriGiam: number;
  giamToiDa: number | null;
  donHangToiThieu: number;
  ngayBatDau: string;
  ngayKetThuc: string;
  dangHoatDong: boolean;
  moTa: string | null;
  gioiHanLuotDung?: number | null;
  soLuotDaDung?: number;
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

export type { PromotionDto as KhuyenMaiDto };
