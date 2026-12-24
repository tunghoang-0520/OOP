import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { dichVaiTro, type VaiTroNguoiDung } from '../../../thuVien/dinhDang';
import {
  KHOA_TRUY_VAN_MA_TRAN_PHAN_QUYEN,
  useMaTranPhanQuyen,
  type AnhChupMaTranPhanQuyenDto,
  type CapNhatMucMaTranPhanQuyen,
} from '../useMaTranPhanQuyen';
import {
  kiemTraDongMaTranDaSua,
  type BanDoNhapMaTran,
  type PhanQuyenNguoiDungDto,
  type TabPhanQuyen,
  type TomTatVaiTro,
  type TruongVaiTroMaTran,
} from './kieuPhanQuyen';

/** Quản lý trạng thái, truy vấn và cập nhật phân quyền người dùng cùng ma trận RBAC. */
export function useQuanLyPhanQuyen() {
  const khachTruyVan = useQueryClient();

  const [tabHoatDong, setTabHoatDong] = useState<TabPhanQuyen>('assign');
  const [tuKhoa, setTuKhoa] = useState('');
  const [boLocVaiTro, setBoLocVaiTro] = useState('');
  const [vaiTroNhap, setVaiTroNhap] = useState<Record<number, VaiTroNguoiDung>>({});
  const [idNguoiDungDangLuu, setIdNguoiDungDangLuu] = useState<number | null>(null);
  const [thongBaoLoi, setThongBaoLoi] = useState<string | null>(null);

  const [banNhapMaTran, setBanNhapMaTran] = useState<BanDoNhapMaTran>({});
  const [loiMaTran, setLoiMaTran] = useState<string | null>(null);

  const { data: danhSachNguoiDung = [], isLoading: dangTai } = useQuery({
    queryKey: ['users', 'permissions', tuKhoa, boLocVaiTro],
    queryFn: () => {
      const thamSo = new URLSearchParams();
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      if (boLocVaiTro) thamSo.set('vaiTro', boLocVaiTro);
      return layApi<PhanQuyenNguoiDungDto[]>(`/api/nguoi-dung?${thamSo.toString()}`);
    },
  });

  const { data: anhChupMaTran, isLoading: dangTaiMaTran } = useMaTranPhanQuyen();

  const danhSachNhanVien = useMemo(
    () => danhSachNguoiDung.filter((nguoiDung) => nguoiDung.vaiTro !== 'QuanTriVien'),
    [danhSachNguoiDung]
  );

  const tomTatVaiTro = useMemo<TomTatVaiTro>(() => {
    const soThuKho = danhSachNhanVien.filter((nhanVien) => nhanVien.vaiTro === 'ThuKho').length;
    const soDuocSi = danhSachNhanVien.filter((nhanVien) => nhanVien.vaiTro === 'DuocSi').length;
    return {
      tong: danhSachNhanVien.length,
      soThuKho,
      soDuocSi,
    };
  }, [danhSachNhanVien]);

  const cacDongMaTran = anhChupMaTran?.cacMuc ?? [];

  const cacDongMaTranHieuLuc = useMemo(() => {
    return cacDongMaTran.map((dong) => {
      const banVa = banNhapMaTran[dong.maChucNang];
      if (!banVa) return dong;
      return {
        ...dong,
        quyenQuanTriVien:
          banVa.quyenQuanTriVien !== undefined ? banVa.quyenQuanTriVien : dong.quyenQuanTriVien,
        quyenThuKho: banVa.quyenThuKho !== undefined ? banVa.quyenThuKho : dong.quyenThuKho,
        quyenDuocSi: banVa.quyenDuocSi !== undefined ? banVa.quyenDuocSi : dong.quyenDuocSi,
      };
    });
  }, [cacDongMaTran, banNhapMaTran]);

  const soDongChuaLuu = useMemo(() => {
    return cacDongMaTranHieuLuc.filter((dong, chiSo) =>
      kiemTraDongMaTranDaSua(dong, cacDongMaTran[chiSo])
    ).length;
  }, [cacDongMaTranHieuLuc, cacDongMaTran]);

  const dotBienDoiVaiTro = useMutation({
    mutationFn: async ({
      idNguoiDung,
      vaiTro,
    }: {
      idNguoiDung: number;
      vaiTro: VaiTroNguoiDung;
    }) => {
      setIdNguoiDungDangLuu(idNguoiDung);
      setThongBaoLoi(null);
      return guiPutApi<PhanQuyenNguoiDungDto>(`/api/nguoi-dung/${idNguoiDung}/vai-tro`, {
        vaiTro,
      });
    },
    onSuccess: (daCapNhat) => {
      toast.success(
        `Đã cập nhật vai trò cho ${daCapNhat.hoTen} thành ${dichVaiTro(daCapNhat.vaiTro)}.`
      );
      setVaiTroNhap((truoc) => {
        const tiepTheo = { ...truoc };
        delete tiepTheo[daCapNhat.id];
        return tiepTheo;
      });
      khachTruyVan.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (loi) => {
      const thongDiep =
        loi instanceof LoiApi || loi instanceof Error
          ? loi.message
          : 'Không thể cập nhật phân quyền.';
      setThongBaoLoi(thongDiep);
      toast.error(thongDiep);
    },
    onSettled: () => {
      setIdNguoiDungDangLuu(null);
    },
  });

  const dotBienLuuMaTran = useMutation({
    mutationFn: async (cacMuc: CapNhatMucMaTranPhanQuyen[]) => {
      setLoiMaTran(null);
      return guiPutApi<AnhChupMaTranPhanQuyenDto>('/api/phan-quyen', { cacMuc });
    },
    onSuccess: (anhChup) => {
      khachTruyVan.setQueryData(KHOA_TRUY_VAN_MA_TRAN_PHAN_QUYEN, anhChup);
      setBanNhapMaTran({});
      toast.success('Đã lưu ma trận phân quyền và áp dụng ngay cho toàn hệ thống.');
    },
    onError: (loi) => {
      const thongDiep =
        loi instanceof LoiApi || loi instanceof Error
          ? loi.message
          : 'Không thể lưu ma trận phân quyền.';
      setLoiMaTran(thongDiep);
      toast.error(thongDiep);
    },
  });

  const dotBienKhoiPhucMaTran = useMutation({
    mutationFn: async () => {
      setLoiMaTran(null);
      return guiPostApi<AnhChupMaTranPhanQuyenDto>('/api/phan-quyen/khoi-phuc', {});
    },
    onSuccess: (anhChup) => {
      khachTruyVan.setQueryData(KHOA_TRUY_VAN_MA_TRAN_PHAN_QUYEN, anhChup);
      setBanNhapMaTran({});
      toast.success('Đã khôi phục ma trận phân quyền về mặc định.');
    },
    onError: (loi) => {
      const thongDiep =
        loi instanceof LoiApi || loi instanceof Error
          ? loi.message
          : 'Không thể khôi phục ma trận phân quyền.';
      setLoiMaTran(thongDiep);
      toast.error(thongDiep);
    },
  });

  const xuLyDoiVaiTroNhap = (idNguoiDung: number, vaiTro: VaiTroNguoiDung) => {
    setVaiTroNhap((truoc) => ({ ...truoc, [idNguoiDung]: vaiTro }));
  };

  const xuLyLuuVaiTroNguoiDung = (idNguoiDung: number, vaiTro: VaiTroNguoiDung) => {
    dotBienDoiVaiTro.mutate({ idNguoiDung, vaiTro });
  };

  const xuLyDoiO = (
    maChucNang: string,
    truong: TruongVaiTroMaTran,
    giaTriMoi: string | null
  ) => {
    setBanNhapMaTran((truoc) => ({
      ...truoc,
      [maChucNang]: {
        ...truoc[maChucNang],
        [truong]: giaTriMoi,
      },
    }));
  };

  const xuLyHuyBanNhapMaTran = () => {
    setBanNhapMaTran({});
    setLoiMaTran(null);
  };

  const xuLyLuuMaTran = () => {
    const taiTrong: CapNhatMucMaTranPhanQuyen[] = cacDongMaTranHieuLuc.map((dong) => ({
      maChucNang: dong.maChucNang,
      quyenQuanTriVien: dong.quyenQuanTriVien,
      quyenThuKho: dong.quyenThuKho,
      quyenDuocSi: dong.quyenDuocSi,
    }));
    dotBienLuuMaTran.mutate(taiTrong);
  };

  const xuLyKhoiPhucMaTran = () => {
    if (!window.confirm('Khôi phục toàn bộ ma trận phân quyền về cấu hình mặc định ban đầu?')) {
      return;
    }
    dotBienKhoiPhucMaTran.mutate();
  };

  const dangBanMaTran = dotBienLuuMaTran.isPending || dotBienKhoiPhucMaTran.isPending;

  return {
    tabHoatDong,
    setTabHoatDong,
    tuKhoa,
    setTuKhoa,
    boLocVaiTro,
    setBoLocVaiTro,
    vaiTroNhap,
    idNguoiDungDangLuu,
    dangDoiVaiTro: dotBienDoiVaiTro.isPending,
    thongBaoLoi,
    danhSachNhanVien,
    dangTai,
    tomTatVaiTro,
    xuLyDoiVaiTroNhap,
    xuLyLuuVaiTroNguoiDung,
    anhChupMaTran,
    cacDongMaTran,
    cacDongMaTranHieuLuc,
    soDongChuaLuu,
    dangTaiMaTran,
    dangBanMaTran,
    dangLuuMaTran: dotBienLuuMaTran.isPending,
    dangKhoiPhucMaTran: dotBienKhoiPhucMaTran.isPending,
    loiMaTran,
    xuLyDoiO,
    xuLyHuyBanNhapMaTran,
    xuLyLuuMaTran,
    xuLyKhoiPhucMaTran,
  };
}
