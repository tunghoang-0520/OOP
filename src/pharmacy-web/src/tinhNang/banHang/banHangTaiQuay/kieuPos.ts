import type { HangKhachHang, TrangThaiChungTu, PhuongThucThanhToan } from '../../../thuVien/dinhDang';

export interface ThuocPosDto {
  idThuoc: number;
  maThuoc: string;
  maVach: string | null;
  tenThuoc: string;
  hoatChat: string;
  donViTinh: string;
  giaNiemYet: number;
  tongTonKhaDung: number;
  laThuocKeDon?: boolean;
}

export interface QuyTacGiaThueBanHangDto {
  bienLoiNhuanThuocKeDonPhanTram: number;
  bienLoiNhuanThuocOtcPhanTram: number;
  bienLoiNhuanTpcnPhanTram: number;
  bienLoiNhuanMyPhamPhanTram: number;
  choPhepNhanVienGiamGiaThuCong: boolean;
  thueVatThuocPhanTram: number;
  thueVatVtytMyPhamPhanTram: number;
  soNgayChoPhepDoiTra: number;
  yeuCauHoaDonGocKhiDoiTra: boolean;
  soTienTrenMotDiemTichLuy: number;
  giaTriQuyDoiMotDiem: number;
  phanTramDoiDiemToiDa: number;
}

export interface KhachHangPosDto {
  id: number;
  maKhachHang: string;
  hoTen: string;
  soDienThoai: string | null;
  hangKhachHang: HangKhachHang;
  diemTichLuy: number;
  dangHoatDong: boolean;
  ghiChuDiUng?: string | null;
  soCccd?: string | null;
  soTheBhyt?: string | null;
}

export interface KhuyenMaiPosDto {
  id: number;
  maKhuyenMai: string;
  tenChuongTrinh: string;
  loaiGiamGia: 'PhanTram' | 'SoTienCoDinh' | number;
  giaTriGiam: number;
  giamToiDa: number | null;
  donHangToiThieu: number;
  ngayBatDau: string;
  ngayKetThuc: string;
  dangHoatDong: boolean;
  phamViApDung?: 'ToanHoaDon' | 'TheoThuoc' | number;
  idThuocApDung?: number | null;
  hangKhachHangToiThieu?: HangKhachHang | number | null;
  gioiHanLuotDung?: number | null;
  soLuotDaDung?: number;
}

export interface XemTruocGiamGiaDto {
  maChienLuoc: string;
  tenHienThiChienLuoc: string;
  tamTinh: number;
  soTienGiam: number;
  tongThanhToan: number;
  diemDuKien: number;
}

export interface HoaDonPosDto {
  id: number;
  maHoaDon: string;
  ngayLap: string;
  idKhachHang: number | null;
  tamTinh: number;
  soTienGiam: number;
  tongThanhToan: number;
  phuongThucThanhToan: PhuongThucThanhToan;
  trangThai: TrangThaiChungTu;
  ghiChu: string | null;
  chiTiet: {
    idThuoc: number;
    idLoThuoc: number;
    soLuong: number;
    donGiaBanLichSu: number;
    giaVonLichSu: number;
  }[];
}

export interface KetQuaHoanTatBanHangDto {
  hoaDon: HoaDonPosDto;
  diemTichLuyNhanDuoc: number;
  hangTruocDo: HangKhachHang | null;
  hangHienTai: HangKhachHang | null;
}

export interface DongGioHangPos {
  idThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  hoatChat: string;
  donViTinh: string;
  donViCoSo?: string;
  idQuyDoiDonVi?: number | null;
  heSoQuyDoi?: number;
  donGia: number;
  giaCoSo?: number;
  soLuong: number;
  tonToiDa: number;
}

export interface DuLieuVietQrDto {
  chuoiQr: string;
  maBinNganHang: string;
  tenNganHang: string;
  soTaiKhoan: string;
  tenChuTaiKhoan: string;
  soTien: number;
  maHoaDon: string;
  noiDungChuyenKhoan: string;
}

export interface TuyChonChienLuocGiamGiaDto {
  ma: string;
  tenHienThi: string;
}

export interface TrangThaiHoaDonHoanTat {
  result: KetQuaHoanTatBanHangDto;
  customerName: string;
  customerPhone?: string;
}
