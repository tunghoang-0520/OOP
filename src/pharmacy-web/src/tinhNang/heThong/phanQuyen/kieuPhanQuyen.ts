import type { VaiTroNguoiDung } from '../../../thuVien/dinhDang';
import type { MucMaTranPhanQuyenDto } from '../useMaTranPhanQuyen';

export interface PhanQuyenNguoiDungDto {
  id: number;
  maNguoiDung: string;
  tenDangNhap: string;
  hoTen: string;
  vaiTro: VaiTroNguoiDung;
  dangHoatDong: boolean;
}

export type TabPhanQuyen = 'assign' | 'matrix';
export type TruongVaiTroMaTran = 'quyenQuanTriVien' | 'quyenThuKho' | 'quyenDuocSi';

export type BanDoNhapMaTran = Record<
  string,
  Partial<Pick<MucMaTranPhanQuyenDto, TruongVaiTroMaTran>>
>;

export interface TomTatVaiTro {
  tong: number;
  soThuKho: number;
  soDuocSi: number;
}

export const TUY_CHON_MUC_TRUY_CAP: string[] = ['Toàn quyền', 'Xem'];

/** Chuẩn hóa nhãn quyền cũ hoặc mô tả dài về hai tùy chọn chọn nhanh. */
export function chuyenVeTuyChonQuyenDonGian(giaTri: string): string {
  if (!giaTri) return '';
  if (giaTri === 'Toàn quyền' || giaTri === 'Xem') return giaTri;
  return giaTri.toLowerCase().startsWith('xem') ? 'Xem' : 'Toàn quyền';
}

/** Kiểm tra xem một dòng trong ma trận có thay đổi so với dữ liệu gốc hay không. */
export function kiemTraDongMaTranDaSua(
  dong: MucMaTranPhanQuyenDto,
  dongGoc: MucMaTranPhanQuyenDto | undefined
): boolean {
  if (!dongGoc) return false;
  return (
    (dong.quyenQuanTriVien ?? '') !== (dongGoc.quyenQuanTriVien ?? '') ||
    (dong.quyenThuKho ?? '') !== (dongGoc.quyenThuKho ?? '') ||
    (dong.quyenDuocSi ?? '') !== (dongGoc.quyenDuocSi ?? '')
  );
}

/** Loại bỏ phần chú thích trong ngoặc đơn của tên chức năng hiển thị trên bảng ma trận. */
export function dinhDangTenChucNangMaTran(tenChucNang: string): string {
  return tenChucNang.replace(/\s*\([^)]*\)/g, '').trim();
}

/** Trả về lớp Tailwind cho ô chọn quyền có thể chỉnh sửa trong bảng ma trận. */
export function layLopOChonQuyenMaTran(daThayDoi: boolean, giaTriChuanHoa: string): string {
  const lopCoBan =
    'h-8 w-full min-w-[155px] px-2 rounded-md border text-[11px] font-medium transition-all duration-150 cursor-pointer focus:outline-none focus:ring-2 focus:ring-primary/20';

  if (daThayDoi) {
    return `${lopCoBan} border-amber-400 bg-amber-50/70 text-amber-900 ring-1 ring-amber-300 shadow-xs`;
  }
  if (giaTriChuanHoa) {
    return `${lopCoBan} border-emerald-200 bg-emerald-50/60 text-emerald-800 hover:border-emerald-400`;
  }
  return `${lopCoBan} border-border-hairline bg-surface-low text-outline hover:border-primary/40`;
}
