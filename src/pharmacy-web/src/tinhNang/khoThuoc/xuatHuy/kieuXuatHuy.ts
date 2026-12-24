import type { TrangThaiChungTu } from '../../../thuVien/dinhDang';

export type DisposalType = 'HetHanHoacHuHong' | 'ThuHoiBoYTe' | 'SuDungNoiBo';

export const DISPOSAL_TYPE_OPTIONS: {
  value: DisposalType;
  code: number;
  label: string;
  tone: 'danger' | 'warning' | 'mint';
}[] = [
  { value: 'HetHanHoacHuHong', code: 1, label: 'Xuất hủy hỏng/hết hạn', tone: 'danger' },
  { value: 'ThuHoiBoYTe', code: 2, label: 'Thu hồi theo BYT', tone: 'warning' },
  { value: 'SuDungNoiBo', code: 3, label: 'Xuất dùng nội bộ', tone: 'mint' },
];

export function normalizeDisposalType(value?: DisposalType | number | string | null): DisposalType {
  if (value === 2 || value === '2' || value === 'ThuHoiBoYTe' || value === 'MinistryRecall') return 'ThuHoiBoYTe';
  if (value === 3 || value === '3' || value === 'SuDungNoiBo' || value === 'InternalUse') return 'SuDungNoiBo';
  return 'HetHanHoacHuHong';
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
  idLoThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  soLo: string;
  hanSuDung: string;
  soLuongTon: number;
  giaVonLichSu: number;
}

export interface StockCountRow {
  idLoThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  soLo: string;
  hanSuDung: string;
  soLuongSoSach: number;
  soLuongThucTe: number;
  giaVonLichSu: number;
  ghiChu: string;
}

export interface StockCountEvaluationDto {
  ngayThamChieu?: string;
  tongSoLoKiemKe: number;
  soLoKhopSoSach: number;
  soLoThieuHut: number;
  soLoThua: number;
  soLoHetHan: number;
  tongDonViThieuHut: number;
  tongGiaTriThietHaiThieu: number;
  danhSachMuc: {
    idLoThuoc: number;
    maThuoc: string;
    tenThuoc: string;
    soLo: string;
    hanSuDung: string;
    soLuongSoSach: number;
    soLuongThucTe: number;
    soLuongChenhLech: number;
    giaVonLichSu: number;
    giaTriThietHaiThieu: number;
    daHetHan: boolean;
    soLuongDeXuatXuatHuy: number;
    nhanTrangThai: string;
    ghiChu: string | null;
  }[];
}

export interface DisposalReceiptDto {
  id: number;
  maPhieuXuatHuy: string;
  ngayLap: string;
  loaiXuatHuy?: DisposalType | number;
  lyDoXuatHuy: string;
  trangThai: TrangThaiChungTu;
  ghiChu: string | null;
  idNguoiLap?: number | null;
  idNguoiDuyet?: number | null;
  danhSachChiTiet: {
    idLoThuoc: number;
    soLuongXuatHuy: number;
    giaVonLichSu: number;
  }[];
}

export interface DisposalLineItem {
  idLoThuoc: number;
  soLuongXuatHuy: number;
  giaVonLichSu: number;
}
