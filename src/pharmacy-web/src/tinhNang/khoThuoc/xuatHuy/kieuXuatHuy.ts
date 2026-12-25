import type { TrangThaiChungTu } from '../../../thuVien/dinhDang';

export type LoaiXuatHuy = 'HetHanHoacHuHong' | 'ThuHoiBoYTe' | 'SuDungNoiBo';

export const TUY_CHON_LOAI_XUAT_HUY: {
  value: LoaiXuatHuy;
  code: number;
  label: string;
  tone: 'danger' | 'warning' | 'mint';
}[] = [
  { value: 'HetHanHoacHuHong', code: 1, label: 'Xuất hủy hỏng/hết hạn', tone: 'danger' },
  { value: 'ThuHoiBoYTe', code: 2, label: 'Thu hồi theo BYT', tone: 'warning' },
  { value: 'SuDungNoiBo', code: 3, label: 'Xuất dùng nội bộ', tone: 'mint' },
];

export function chuanHoaLoaiXuatHuy(value?: LoaiXuatHuy | number | string | null): LoaiXuatHuy {
  if (value === 2 || value === '2' || value === 'ThuHoiBoYTe' || value === 'MinistryRecall') return 'ThuHoiBoYTe';
  if (value === 3 || value === '3' || value === 'SuDungNoiBo' || value === 'InternalUse') return 'SuDungNoiBo';
  return 'HetHanHoacHuHong';
}

export function layThongTinLoaiXuatHuy(value?: LoaiXuatHuy | number | string | null) {
  const normalized = chuanHoaLoaiXuatHuy(value);
  return TUY_CHON_LOAI_XUAT_HUY.find((o) => o.value === normalized) ?? TUY_CHON_LOAI_XUAT_HUY[0];
}

export function thoatKyTuHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function sinhMaDieuChinhKiemKe(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `KKDC-${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}-${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}`;
}

export interface LoCoTheXuatHuyDto {
  idLoThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  donViTinh?: string;
  soLo: string;
  hanSuDung: string;
  soLuongTon: number;
  giaVonLichSu: number;
}

export interface DongKiemKeKho {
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

export interface KetQuaDanhGiaKiemKeDto {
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

export interface PhieuXuatHuyDto {
  id: number;
  maPhieuXuatHuy: string;
  ngayLap: string;
  loaiXuatHuy?: LoaiXuatHuy | number;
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

export interface DongPhieuXuatHuy {
  idLoThuoc: number;
  soLuongXuatHuy: number;
  giaVonLichSu: number;
}
