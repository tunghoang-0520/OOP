import type { TrangThaiChungTu, PhuongThucThanhToan } from '../../../thuVien/dinhDang';

export interface TomTatQuanLyHoaDonDto {
  id: number;
  maHoaDon: string;
  ngayLap: string;
  idKhachHang: number | null;
  tenKhachHang: string;
  soDienThoaiKhachHang: string | null;
  idNguoiLap: number;
  tenNguoiLap: string;
  phuongThucThanhToan: PhuongThucThanhToan;
  maChienLuocGiamGia: string;
  tamTinh: number;
  soTienGiam: number;
  tongThanhToan: number;
  diemTichLuyNhanDuoc: number;
  trangThai: TrangThaiChungTu;
  lyDoHuy: string | null;
  tenNguoiHuy: string | null;
  thoiDiemHuy: string | null;
  ghiChu: string | null;
  soDongChiTiet: number;
}

export interface DongQuanLyHoaDonDto {
  idThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  donViTinh: string;
  idLoThuoc: number;
  soLuong: number;
  donGiaBanLichSu: number;
  giaVonLichSu: number;
  thanhTien: number;
}

export interface ChiTietQuanLyHoaDonDto {
  tieuDe: TomTatQuanLyHoaDonDto;
  chiTiet: DongQuanLyHoaDonDto[];
}
