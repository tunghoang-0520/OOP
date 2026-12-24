import { useQuery } from '@tanstack/react-query';
import { layApi } from '../../thuVien/khachHangApi';
import type { VaiTroNguoiDung } from '../../thuVien/dinhDang';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';

export interface MucMaTranPhanQuyenDto {
  maChucNang: string;
  tenNhom: string;
  tenChucNang: string;
  duongDan: string | null;
  quyenQuanTriVien: string | null;
  quyenThuKho: string | null;
  quyenDuocSi: string | null;
  khoaQuanTriVien: boolean;
}

export interface AnhChupMaTranPhanQuyenDto {
  cacMuc: MucMaTranPhanQuyenDto[];
  capNhatLanCuoiLuc: string | null;
  tenNguoiCapNhatCuoi: string | null;
}

export interface CapNhatMucMaTranPhanQuyen {
  maChucNang: string;
  quyenQuanTriVien: string | null;
  quyenThuKho: string | null;
  quyenDuocSi: string | null;
}

export const KHOA_TRUY_VAN_MA_TRAN_PHAN_QUYEN = ['rbac-matrix'] as const;

export function useMaTranPhanQuyen() {
  const { nguoiDung } = useXacThuc();
  return useQuery({
    queryKey: KHOA_TRUY_VAN_MA_TRAN_PHAN_QUYEN,
    queryFn: () => layApi<AnhChupMaTranPhanQuyenDto>('/api/phan-quyen'),
    enabled: Boolean(nguoiDung),
    staleTime: 60_000,
  });
}

export function layVaiTroChoPhepTuMaTran(
  cacMuc: MucMaTranPhanQuyenDto[] | undefined,
  maChucNang: string | undefined,
  vaiTroDuPhong?: VaiTroNguoiDung[]
): VaiTroNguoiDung[] | undefined {
  if (!maChucNang || !cacMuc || cacMuc.length === 0) {
    return vaiTroDuPhong;
  }

  const muc = cacMuc.find((phanTu) => phanTu.maChucNang === maChucNang);
  if (!muc) {
    return vaiTroDuPhong;
  }

  const cacVaiTro: VaiTroNguoiDung[] = [];
  if (muc.quyenQuanTriVien && muc.quyenQuanTriVien.trim().length > 0) cacVaiTro.push('QuanTriVien');
  if (muc.quyenThuKho && muc.quyenThuKho.trim().length > 0) cacVaiTro.push('ThuKho');
  if (muc.quyenDuocSi && muc.quyenDuocSi.trim().length > 0) cacVaiTro.push('DuocSi');
  return cacVaiTro;
}
