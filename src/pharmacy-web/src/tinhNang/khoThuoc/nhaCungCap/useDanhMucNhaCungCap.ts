import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPatchApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import type { NhaCungCapDto } from './kieuNhaCungCap';

export function useDanhMucNhaCungCap() {
  const { coVaiTro } = useXacThuc();
  const coQuyenSua = coVaiTro('QuanTriVien', 'ThuKho');
  const boNhoTruyVan = useQueryClient();

  const [tuKhoa, datTuKhoa] = useState('');
  const [baoGomNgungHoatDong, datBaoGomNgungHoatDong] = useState(false);
  const [dangMoHopThoaiBieuMau, datDangMoHopThoaiBieuMau] = useState(false);

  const [idDangChon, datIdDangChon] = useState<number | null>(null);
  const [maNhaCungCap, datMaNhaCungCap] = useState('');
  const [tenNhaCungCap, datTenNhaCungCap] = useState('');
  const [nguoiLienHe, datNguoiLienHe] = useState('');
  const [maSoThue, datMaSoThue] = useState('');
  const [soDienThoai, datSoDienThoai] = useState('');
  const [email, datEmail] = useState('');
  const [diaChi, datDiaChi] = useState('');
  const [dangHoatDongDangChon, datDangHoatDongDangChon] = useState(true);
  const [congNoDangChon, datCongNoDangChon] = useState(0);
  const [loiBieuMau, datLoiBieuMau] = useState<string | null>(null);

  const taoThamSoLoc = () => {
    const thamSo = new URLSearchParams();
    if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
    if (baoGomNgungHoatDong) thamSo.set('baoGomNgungHoatDong', 'true');
    return thamSo;
  };

  const { data: danhSachNhaCungCap = [], isLoading: dangTai } = useQuery({
    queryKey: ['catalog-suppliers', tuKhoa, baoGomNgungHoatDong],
    queryFn: () => {
      const thamSo = taoThamSoLoc();
      return layApi<NhaCungCapDto[]>(`/api/danh-muc/nha-cung-cap?${thamSo.toString()}`);
    },
  });

  const batDauThemMoi = () => {
    datIdDangChon(null);
    datMaNhaCungCap('');
    datTenNhaCungCap('');
    datNguoiLienHe('');
    datMaSoThue('');
    datSoDienThoai('');
    datEmail('');
    datDiaChi('');
    datDangHoatDongDangChon(true);
    datCongNoDangChon(0);
    datLoiBieuMau(null);
    datDangMoHopThoaiBieuMau(true);
  };

  const chonDong = (nhaCungCap: NhaCungCapDto) => {
    datIdDangChon(nhaCungCap.id);
    datMaNhaCungCap(nhaCungCap.maNhaCungCap);
    datTenNhaCungCap(nhaCungCap.tenNhaCungCap);
    datNguoiLienHe(nhaCungCap.nguoiLienHe || '');
    datMaSoThue(nhaCungCap.maSoThue || '');
    datSoDienThoai(nhaCungCap.soDienThoai || '');
    datEmail(nhaCungCap.email || '');
    datDiaChi(nhaCungCap.diaChi || '');
    datDangHoatDongDangChon(nhaCungCap.dangHoatDong);
    datCongNoDangChon(nhaCungCap.congNoHienTai);
    datLoiBieuMau(null);
    datDangMoHopThoaiBieuMau(true);
  };

  const thaoTacLuu = useMutation({
    mutationFn: async () => {
      if (!idDangChon && !maNhaCungCap.trim()) {
        throw new Error('Mã nhà cung cấp không được để trống.');
      }
      if (!tenNhaCungCap.trim()) throw new Error('Tên nhà cung cấp không được để trống.');

      const nhaCungCapHienTai = idDangChon ? danhSachNhaCungCap.find((muc) => muc.id === idDangChon) : undefined;
      const duLieuChung = {
        tenNhaCungCap: tenNhaCungCap.trim(),
        nguoiLienHe: nguoiLienHe.trim() || null,
        hanThanhToanNgay: nhaCungCapHienTai?.hanThanhToanNgay ?? 30,
        maSoThue: maSoThue.trim() || null,
        soDienThoai: soDienThoai.trim() || null,
        email: email.trim() || null,
        diaChi: diaChi.trim() || null,
      };

      if (idDangChon) {
        await guiPutApi(`/api/danh-muc/nha-cung-cap/${idDangChon}`, duLieuChung);
      } else {
        await guiPostApi('/api/danh-muc/nha-cung-cap', {
          maNhaCungCap: maNhaCungCap.trim(),
          ...duLieuChung,
        });
      }
    },
    onSuccess: () => {
      toast.success(idDangChon ? 'Cập nhật nhà cung cấp thành công.' : 'Thêm nhà cung cấp thành công.');
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      datDangMoHopThoaiBieuMau(false);
    },
    onError: (loi) =>
      datLoiBieuMau(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi lưu NCC.'),
  });

  const thaoTacDoiTrangThai = useMutation({
    mutationFn: (duLieu: { id: number; trangThaiTiepTheo: boolean }) =>
      guiPatchApi(`/api/danh-muc/nha-cung-cap/${duLieu.id}/trang-thai`, { dangHoatDong: duLieu.trangThaiTiepTheo }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhà cung cấp.');
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      datDangHoatDongDangChon((giaTriCu) => !giaTriCu);
    },
    onError: (loi) => toast.error(loi instanceof LoiApi ? loi.message : 'Không thể đổi trạng thái.'),
  });

  return {
    coQuyenSua,
    tuKhoa,
    datTuKhoa,
    baoGomNgungHoatDong,
    datBaoGomNgungHoatDong,
    dangMoHopThoaiBieuMau,
    datDangMoHopThoaiBieuMau,
    idDangChon,
    maNhaCungCap,
    datMaNhaCungCap,
    tenNhaCungCap,
    datTenNhaCungCap,
    nguoiLienHe,
    datNguoiLienHe,
    maSoThue,
    datMaSoThue,
    soDienThoai,
    datSoDienThoai,
    email,
    datEmail,
    diaChi,
    datDiaChi,
    dangHoatDongDangChon,
    congNoDangChon,
    loiBieuMau,
    datLoiBieuMau,
    danhSachNhaCungCap,
    dangTai,
    thaoTacLuu,
    thaoTacDoiTrangThai,
    batDauThemMoi,
    chonDong,
  };
}
