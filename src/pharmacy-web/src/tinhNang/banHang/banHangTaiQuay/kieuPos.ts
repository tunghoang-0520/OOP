import type { HangKhachHang, TrangThaiChungTu, PhuongThucThanhToan } from '../../../thuVien/dinhDang';

export interface DrugDto {
  idThuoc: number;
  maThuoc: string;
  maVach: string | null;
  tenThuoc: string;
  hoatChat: string;
  donViTinh: string;
  giaNiemYet: number;
  tongTonKhaDung: number;
}

export interface SalesPricingTaxRulesDto {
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

export interface CustomerDto {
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

export interface PromotionDto {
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
}

export interface DiscountPreviewDto {
  maChienLuoc: string;
  tenHienThiChienLuoc: string;
  tamTinh: number;
  soTienGiam: number;
  tongThanhToan: number;
  diemDuKien: number;
}

export interface InvoiceDto {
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

export interface CompleteSaleResultDto {
  hoaDon: InvoiceDto;
  diemTichLuyNhanDuoc: number;
  hangTruocDo: HangKhachHang | null;
  hangHienTai: HangKhachHang | null;
}

export interface CartLine {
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

export interface VietQrPayloadDto {
  chuoiQr: string;
  maBinNganHang: string;
  tenNganHang: string;
  soTaiKhoan: string;
  tenChuTaiKhoan: string;
  soTien: number;
  maHoaDon: string;
  noiDungChuyenKhoan: string;
}

export interface DiscountStrategyOptionDto {
  ma: string;
  tenHienThi: string;
}

export interface CompletedReceiptState {
  result: CompleteSaleResultDto;
  customerName: string;
  customerPhone?: string;
}
