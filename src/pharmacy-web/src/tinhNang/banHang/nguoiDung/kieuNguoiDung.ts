import type { VaiTroNguoiDung } from '../../../thuVien/dinhDang';

export interface NguoiDungDto {
  id: number;
  maNguoiDung: string;
  tenDangNhap: string;
  hoTen: string;
  vaiTro: VaiTroNguoiDung;
  soDienThoai: string | null;
  email: string | null;
  diaChi: string | null;
  bangCap: string | null;
  duongDanAnhBangCap: string | null;
  dangHoatDong: boolean;
}
