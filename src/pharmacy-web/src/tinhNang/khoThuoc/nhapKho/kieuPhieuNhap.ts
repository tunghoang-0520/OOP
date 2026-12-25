import type { TrangThaiChungTu } from '../../../thuVien/dinhDang';

export interface ThuocNhapKhoDto {
  idThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  donViTinh: string;
}

export interface NhaCungCapNhapKhoDto {
  id: number;
  maNhaCungCap: string;
  tenNhaCungCap: string;
}

export interface ChiTietPhieuNhapDto {
  idThuoc: number;
  soLo: string;
  ngaySanXuat: string;
  hanSuDung: string;
  soLuong: number;
  donGiaNhap: number;
}

export interface PhieuNhapDto {
  id: number;
  maPhieuNhap: string;
  ngayLap: string;
  idNhaCungCap: number;
  trangThai: TrangThaiChungTu;
  ghiChu: string | null;
  soTienChietKhau?: number;
  phanTramVat?: number;
  soTienVat?: number;
  soTienDaThanhToan?: number;
  tongTienNhap?: number;
  danhSachChiTiet: ChiTietPhieuNhapDto[];
}

export interface DongNhapDangSoan {
  idThuoc: number;
  soLo: string;
  ngaySanXuat: string;
  hanSuDung: string;
  soLuong: number;
  donGiaNhap: number;
}

export function thoatKyTuHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}
