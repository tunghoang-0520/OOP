import { useQuery } from '@tanstack/react-query';
import { layApi } from '../../thuVien/khachHangApi';
import { dinhDangSo } from '../../thuVien/dinhDang';

export interface QuyTacKhoHoatDongDto {
  danhSachDonViChuan: string[];
  dinhMucTonToiThieuMacDinh: number;
  chienLuocXuatKhoMacDinh: 'FEFO' | 'FIFO' | string;
  soNgayCanhBaoCanHan: number;
  soNgayKhoaCanHan: number;
  choPhepQuanTriMoKhoaCanHan: boolean;
}

export interface QuyDoiDonViThuocDto {
  id: number;
  idThuoc: number;
  tenDonVi: string;
  heSoQuyDoi: number;
  giaBan: number;
  laDonViCoSo: boolean;
  thuTuHienThi: number;
}

export const QUY_TAC_KHO_MAC_DINH: QuyTacKhoHoatDongDto = {
  danhSachDonViChuan: ['Hộp', 'Vỉ', 'Viên', 'Chai', 'Tuýp', 'Gói', 'Ống', 'Lọ'],
  dinhMucTonToiThieuMacDinh: 20,
  chienLuocXuatKhoMacDinh: 'FEFO',
  soNgayCanhBaoCanHan: 30,
  soNgayKhoaCanHan: 0,
  choPhepQuanTriMoKhoaCanHan: true,
};

export function useQuyTacKho() {
  const truyVan = useQuery({
    queryKey: ['inventory-rules'],
    queryFn: () => layApi<QuyTacKhoHoatDongDto>('/api/danh-muc/quy-tac-kho'),
    staleTime: 60_000,
  });

  return {
    ...truyVan,
    quyTac: truyVan.data ?? QUY_TAC_KHO_MAC_DINH,
  };
}

export function dinhDangTonDaCap(
  soLuongDonViCoSo: number,
  donViCoSo: string,
  danhSachQuyDoi?: QuyDoiDonViThuocDto[] | null
): string | null {
  if (!danhSachQuyDoi || danhSachQuyDoi.length === 0) return null;
  const cacDonViLon = danhSachQuyDoi
    .filter((donVi) => !donVi.laDonViCoSo && donVi.heSoQuyDoi > 1)
    .sort((a, b) => b.heSoQuyDoi - a.heSoQuyDoi);

  if (cacDonViLon.length === 0) return null;

  let conLai = Math.max(0, Math.floor(soLuongDonViCoSo));
  const cacPhan: string[] = [];

  for (const donVi of cacDonViLon) {
    const soDonVi = Math.floor(conLai / donVi.heSoQuyDoi);
    if (soDonVi > 0) {
      cacPhan.push(`${dinhDangSo(soDonVi)} ${donVi.tenDonVi}`);
      conLai %= donVi.heSoQuyDoi;
    }
  }

  if (conLai > 0 || cacPhan.length === 0) {
    cacPhan.push(`${dinhDangSo(conLai)} ${donViCoSo}`);
  }

  return cacPhan.join(' • ');
}
