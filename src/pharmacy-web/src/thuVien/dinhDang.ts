export type VaiTroNguoiDung = 'QuanTriVien' | 'ThuKho' | 'DuocSi';
export type TrangThaiChungTu = 'Nhap' | 'HoanTat' | 'DaHuy';
export type TrangThaiLoThuoc = 'DangBan' | 'HetTon' | 'HetHan' | 'DaHuy';
export type HangKhachHang = 'CoBan' | 'Bac' | 'Vang' | 'VIP';
export type PhuongThucThanhToan = 'TienMat' | 'ChuyenKhoan';
export type LoaiGiamGiaKhuyenMai = 'PhanTram' | 'SoTienCoDinh';

export function dinhDangTienVnd(giaTri: number | null | undefined): string {
  const conSo = Number(giaTri ?? 0);
  return `${Math.round(conSo).toLocaleString('vi-VN')} đ`;
}

export function dinhDangSo(giaTri: number | null | undefined): string {
  const conSo = Number(giaTri ?? 0);
  return conSo.toLocaleString('vi-VN');
}

export function dinhDangNgay(giaTri: string | Date | null | undefined): string {
  if (!giaTri) return '—';
  const ngay = typeof giaTri === 'string' ? new Date(giaTri) : giaTri;
  if (Number.isNaN(ngay.getTime())) return '—';
  const chuoiNgay = String(ngay.getDate()).padStart(2, '0');
  const chuoiThang = String(ngay.getMonth() + 1).padStart(2, '0');
  const nam = ngay.getFullYear();
  return `${chuoiNgay}/${chuoiThang}/${nam}`;
}

export function dinhDangNgayGio(giaTri: string | Date | null | undefined): string {
  if (!giaTri) return '—';
  const ngay = typeof giaTri === 'string' ? new Date(giaTri) : giaTri;
  if (Number.isNaN(ngay.getTime())) return '—';
  const gio = String(ngay.getHours()).padStart(2, '0');
  const phut = String(ngay.getMinutes()).padStart(2, '0');
  return `${dinhDangNgay(ngay)} ${gio}:${phut}`;
}

export function chuyenSangONhapNgayIso(ngay: Date = new Date()): string {
  const nam = ngay.getFullYear();
  const thang = String(ngay.getMonth() + 1).padStart(2, '0');
  const ngayTrongThang = String(ngay.getDate()).padStart(2, '0');
  return `${nam}-${thang}-${ngayTrongThang}`;
}

export function congNgay(ngay: Date, soNgay: number): Date {
  const ngayTiepTheo = new Date(ngay);
  ngayTiepTheo.setDate(ngayTiepTheo.getDate() + soNgay);
  return ngayTiepTheo;
}

export function dichVaiTro(vaiTro?: VaiTroNguoiDung | null): string {
  switch (vaiTro) {
    case 'QuanTriVien':
      return 'Admin';
    case 'ThuKho':
      return 'Thủ kho GPP';
    case 'DuocSi':
      return 'Dược sĩ bán hàng';
    default:
      return 'Chưa xác thực';
  }
}

export function dichTrangThaiChungTu(trangThai: TrangThaiChungTu): string {
  switch (trangThai) {
    case 'Nhap':
      return 'Nháp';
    case 'HoanTat':
      return 'Hoàn tất';
    case 'DaHuy':
      return 'Đã hủy';
  }
}

export function dichTrangThaiLoThuoc(trangThai: TrangThaiLoThuoc): string {
  switch (trangThai) {
    case 'DangBan':
      return 'Đang lưu hành';
    case 'HetTon':
      return 'Hết tồn';
    case 'HetHan':
      return 'Hết hạn';
    case 'DaHuy':
      return 'Đã xuất hủy';
  }
}

export function dichPhuongThucThanhToan(phuongThuc: PhuongThucThanhToan): string {
  switch (phuongThuc) {
    case 'TienMat':
      return 'Tiền mặt';
    case 'ChuyenKhoan':
      return 'Chuyển khoản (VietQR)';
  }
}
