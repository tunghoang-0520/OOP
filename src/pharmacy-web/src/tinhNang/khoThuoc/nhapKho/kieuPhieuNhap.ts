import type { DocumentStatus } from '../../../lib/formatters';

export interface DrugDto {
  idThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  donViTinh: string;
}

export interface SupplierDto {
  id: number;
  maNhaCungCap: string;
  tenNhaCungCap: string;
}

export interface ImportReceiptItemDto {
  idThuoc: number;
  soLo: string;
  ngaySanXuat: string;
  hanSuDung: string;
  soLuong: number;
  donGiaNhap: number;
}

export interface ImportReceiptDto {
  id: number;
  maPhieuNhap: string;
  ngayLap: string;
  idNhaCungCap: number;
  trangThai: DocumentStatus;
  ghiChu: string | null;
  soTienChietKhau?: number;
  phanTramVat?: number;
  soTienVat?: number;
  soTienDaThanhToan?: number;
  tongTienNhap?: number;
  danhSachChiTiet: ImportReceiptItemDto[];
}

export interface WorkingImportLine {
  idThuoc: number;
  soLo: string;
  ngaySanXuat: string;
  hanSuDung: string;
  soLuong: number;
  donGiaNhap: number;
}

export function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}
