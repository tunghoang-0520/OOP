import { type ChangeEvent, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import {
  xoaApi,
  layApi,
  guiPostApi,
  guiPostFormApi,
  guiPutApi,
  LoiApi,
} from '../../../thuVien/khachHangApi';
import type { VaiTroNguoiDung } from '../../../thuVien/dinhDang';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import type { NguoiDungDto } from './kieuNguoiDung';

export function useQuanLyNguoiDung() {
  const { nguoiDung: nguoiDungHienTai } = useXacThuc();
  const boDemTruyVan = useQueryClient();

  const [tuKhoa, setTuKhoa] = useState('');
  const [idDangChon, setIdDangChon] = useState<number | null>(null);
  const [dangTaoMoi, setDangTaoMoi] = useState(false);
  const [tenDangNhap, setTenDangNhap] = useState('');
  const [matKhau, setMatKhau] = useState('');
  const [hienMatKhau, setHienMatKhau] = useState(false);
  const [vaiTro, setVaiTro] = useState<VaiTroNguoiDung>('DuocSi');
  const [hoTen, setHoTen] = useState('');
  const [soDienThoai, setSoDienThoai] = useState('');
  const [email, setEmail] = useState('');
  const [diaChi, setDiaChi] = useState('');
  const [bangCap, setBangCap] = useState('');
  const [duongDanAnhBangCap, setDuongDanAnhBangCap] = useState<string | null>(null);
  const [anhXemTruoc, setAnhXemTruoc] = useState<{ url: string; tieuDe: string } | null>(null);
  const [loiBieuMau, setLoiBieuMau] = useState<string | null>(null);
  const thamChieuOChonTepBangCap = useRef<HTMLInputElement>(null);

  const [nguoiCanDatLaiMk, setNguoiCanDatLaiMk] = useState<NguoiDungDto | null>(null);
  const [matKhauDatLaiMoi, setMatKhauDatLaiMoi] = useState('');
  const [nguoiCanXoa, setNguoiCanXoa] = useState<NguoiDungDto | null>(null);

  const { data: danhSachNguoiDung = [], isLoading: dangTai } = useQuery({
    queryKey: ['users', tuKhoa],
    queryFn: () => {
      const thamSo = new URLSearchParams();
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      return layApi<NguoiDungDto[]>(`/api/nguoi-dung?${thamSo.toString()}`);
    },
  });

  const dongKhung = () => {
    setDangTaoMoi(false);
    setIdDangChon(null);
    setLoiBieuMau(null);
  };

  const batDauTaoMoi = () => {
    setDangTaoMoi(true);
    setIdDangChon(null);
    setTenDangNhap('');
    setMatKhau('');
    setHienMatKhau(false);
    setVaiTro('DuocSi');
    setHoTen('');
    setSoDienThoai('');
    setEmail('');
    setDiaChi('');
    setBangCap('');
    setDuongDanAnhBangCap(null);
    setLoiBieuMau(null);
  };

  const chonNguoiDung = (nguoi: NguoiDungDto) => {
    setDangTaoMoi(false);
    setIdDangChon(nguoi.id);
    setTenDangNhap(nguoi.tenDangNhap);
    setMatKhau('');
    setHienMatKhau(false);
    setVaiTro(nguoi.vaiTro);
    setHoTen(nguoi.hoTen);
    setSoDienThoai(nguoi.soDienThoai || '');
    setEmail(nguoi.email || '');
    setDiaChi(nguoi.diaChi || '');
    setBangCap(nguoi.bangCap || '');
    setDuongDanAnhBangCap(nguoi.duongDanAnhBangCap || null);
    setLoiBieuMau(null);
  };

  const thaoTacTaiAnhBangCap = useMutation({
    mutationFn: (tep: File) => {
      const duLieuBieuMau = new FormData();
      duLieuBieuMau.append('file', tep);
      return guiPostFormApi<{ duongDanAnh: string }>('/api/nguoi-dung/anh-bang-cap', duLieuBieuMau);
    },
    onSuccess: (phanHoi) => {
      setDuongDanAnhBangCap(phanHoi.duongDanAnh);
      toast.success('Đã tải ảnh bằng cấp / chứng chỉ lên.');
    },
    onError: (loi) => {
      const thongBao =
        loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Không thể tải ảnh lên.';
      setLoiBieuMau(thongBao);
      toast.error(thongBao);
    },
  });

  const xuLyChonTepBangCap = (suKien: ChangeEvent<HTMLInputElement>) => {
    const tep = suKien.target.files?.[0];
    suKien.target.value = '';
    if (!tep) return;
    if (!tep.type.startsWith('image/')) {
      toast.error('Vui lòng chọn tệp hình ảnh (PNG, JPG, JPEG, WEBP).');
      return;
    }
    if (tep.size > 5 * 1024 * 1024) {
      toast.error('Kích thước ảnh không được vượt quá 5 MB.');
      return;
    }
    setLoiBieuMau(null);
    thaoTacTaiAnhBangCap.mutate(tep);
  };

  const thaoTacLuu = useMutation({
    mutationFn: async () => {
      if (!hoTen.trim()) throw new Error('Họ tên không được để trống.');
      const duLieuBangCap = {
        bangCap: bangCap.trim() || null,
        duongDanAnhBangCap: duongDanAnhBangCap || null,
      };
      if (idDangChon) {
        await guiPutApi(`/api/nguoi-dung/${idDangChon}`, {
          hoTen: hoTen.trim(),
          vaiTro: vaiTro !== 'QuanTriVien' ? vaiTro : undefined,
          soDienThoai: soDienThoai.trim() || null,
          email: email.trim() || null,
          diaChi: diaChi.trim() || null,
          ...duLieuBangCap,
        });
      } else {
        if (!tenDangNhap.trim() || matKhau.length < 6) {
          throw new Error('Tên đăng nhập và Mật khẩu (≥ 6 ký tự) là bắt buộc.');
        }
        await guiPostApi('/api/nguoi-dung', {
          tenDangNhap: tenDangNhap.trim(),
          matKhau,
          hoTen: hoTen.trim(),
          vaiTro,
          soDienThoai: soDienThoai.trim() || null,
          email: email.trim() || null,
          diaChi: diaChi.trim() || null,
          ...duLieuBangCap,
        });
      }
    },
    onSuccess: () => {
      toast.success(idDangChon ? 'Cập nhật tài khoản thành công.' : 'Tạo tài khoản mới thành công.');
      boDemTruyVan.invalidateQueries({ queryKey: ['users'] });
      if (!idDangChon) dongKhung();
    },
    onError: (loi) =>
      setLoiBieuMau(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi lưu tài khoản.'),
  });

  const thaoTacDoiKhoa = useMutation({
    mutationFn: (nguoi: NguoiDungDto) =>
      guiPostApi(`/api/nguoi-dung/${nguoi.id}/${nguoi.dangHoatDong ? 'khoa' : 'mo-khoa'}`),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái tài khoản.');
      boDemTruyVan.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (loi) => toast.error(loi instanceof LoiApi ? loi.message : 'Không thể khóa/mở tài khoản.'),
  });

  const thaoTacDatLaiMk = useMutation({
    mutationFn: () => {
      if (!nguoiCanDatLaiMk) throw new Error('Không có tài khoản.');
      if (matKhauDatLaiMoi.length < 6) throw new Error('Mật khẩu mới phải ≥ 6 ký tự.');
      return guiPostApi(`/api/nguoi-dung/${nguoiCanDatLaiMk.id}/dat-lai-mat-khau`, {
        matKhauMoi: matKhauDatLaiMoi,
      });
    },
    onSuccess: () => {
      toast.success(`Đã đặt lại mật khẩu cho ${nguoiCanDatLaiMk?.tenDangNhap}.`);
      setNguoiCanDatLaiMk(null);
      setMatKhauDatLaiMoi('');
    },
    onError: (loi) =>
      toast.error(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi đặt lại mật khẩu.'),
  });

  const thaoTacXoa = useMutation({
    mutationFn: (nguoi: NguoiDungDto) => xoaApi(`/api/nguoi-dung/${nguoi.id}`),
    onSuccess: (_duLieu, nguoi) => {
      toast.success(`Đã xóa tài khoản ${nguoi.tenDangNhap}.`);
      boDemTruyVan.invalidateQueries({ queryKey: ['users'] });
      if (idDangChon === nguoi.id) setIdDangChon(null);
      setNguoiCanXoa(null);
    },
    onError: (loi) => {
      setNguoiCanXoa(null);
      toast.error(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Không thể xóa tài khoản.');
    },
  });

  return {
    nguoiDungHienTai,
    tuKhoa,
    setTuKhoa,
    idDangChon,
    dangTaoMoi,
    tenDangNhap,
    setTenDangNhap,
    matKhau,
    setMatKhau,
    hienMatKhau,
    setHienMatKhau,
    vaiTro,
    setVaiTro,
    hoTen,
    setHoTen,
    soDienThoai,
    setSoDienThoai,
    email,
    setEmail,
    bangCap,
    setBangCap,
    duongDanAnhBangCap,
    setDuongDanAnhBangCap,
    anhXemTruoc,
    setAnhXemTruoc,
    loiBieuMau,
    setLoiBieuMau,
    thamChieuOChonTepBangCap,
    nguoiCanDatLaiMk,
    setNguoiCanDatLaiMk,
    matKhauDatLaiMoi,
    setMatKhauDatLaiMoi,
    nguoiCanXoa,
    setNguoiCanXoa,
    danhSachNguoiDung,
    dangTai,
    thaoTacTaiAnhBangCap,
    thaoTacLuu,
    thaoTacDoiKhoa,
    thaoTacDatLaiMk,
    thaoTacXoa,
    dongKhung,
    batDauTaoMoi,
    chonNguoiDung,
    xuLyChonTepBangCap,
  };
}
