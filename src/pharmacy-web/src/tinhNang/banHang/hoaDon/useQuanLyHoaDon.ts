import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { layApi, guiPostApi, LoiApi } from '../../../thuVien/khachHangApi';
import { congNgay, chuyenSangONhapNgayIso } from '../../../thuVien/dinhDang';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../../nguCanh/NguCanhCanhBao';
import { useHoSoNhaThuoc } from '../../heThong/useHoSoNhaThuoc';
import type {
  ChiTietQuanLyHoaDonDto,
  TomTatQuanLyHoaDonDto,
} from './kieuHoaDon';

export function useQuanLyHoaDon() {
  const { coVaiTro } = useXacThuc();
  const { lamMoiNgay } = useLuongCanhBao();
  const { hoSo: hoSoNhaThuoc } = useHoSoNhaThuoc();
  const dieuHuong = useNavigate();
  const boDemTruyVan = useQueryClient();

  const laQuanTriVien = coVaiTro('QuanTriVien');

  const [tuNgay, setTuNgay] = useState(() => chuyenSangONhapNgayIso(congNgay(new Date(), -30)));
  const [denNgay, setDenNgay] = useState(() => chuyenSangONhapNgayIso(new Date()));
  const [locTrangThai, setLocTrangThai] = useState<string>('');
  const [locThanhToan, setLocThanhToan] = useState<string>('');
  const [tuKhoa, setTuKhoa] = useState('');

  const [idHoaDonChiTiet, setIdHoaDonChiTiet] = useState<number | null>(null);
  const [idHoaDonIn, setIdHoaDonIn] = useState<number | null>(null);
  const [hoaDonCanHuy, setHoaDonCanHuy] = useState<TomTatQuanLyHoaDonDto | null>(null);
  const [lyDoHuy, setLyDoHuy] = useState('');
  const [loiHuy, setLoiHuy] = useState<string | null>(null);

  const { data: danhSachHoaDon = [], isLoading: dangTai } = useQuery({
    queryKey: ['invoices-management', tuNgay, denNgay, locTrangThai, locThanhToan, tuKhoa],
    queryFn: () => {
      const thamSo = new URLSearchParams();
      if (tuNgay) thamSo.set('tuNgay', tuNgay);
      if (denNgay) thamSo.set('denNgay', denNgay);
      if (locTrangThai) thamSo.set('trangThai', locTrangThai);
      if (locThanhToan) thamSo.set('phuongThucThanhToan', locThanhToan);
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      return layApi<TomTatQuanLyHoaDonDto[]>(
        `/api/ban-hang/hoa-don/quan-ly?${thamSo.toString()}`
      );
    },
  });

  const idChiTietDangMo = idHoaDonChiTiet ?? idHoaDonIn;
  const { data: chiTietHoaDon, isLoading: dangTaiChiTiet } = useQuery({
    queryKey: ['invoice-management-detail', idChiTietDangMo],
    enabled: idChiTietDangMo !== null,
    queryFn: () =>
      layApi<ChiTietQuanLyHoaDonDto>(`/api/ban-hang/hoa-don/${idChiTietDangMo}/chi-tiet`),
  });

  const thaoTacHuy = useMutation({
    mutationFn: () => {
      if (!hoaDonCanHuy) throw new Error('Không tìm thấy hóa đơn cần hủy.');
      return guiPostApi(`/api/ban-hang/hoa-don/${hoaDonCanHuy.id}/huy`, {
        lyDo: lyDoHuy.trim(),
      });
    },
    onSuccess: () => {
      toast.success('Đã hủy hóa đơn và hoàn tồn kho FEFO.');
      setHoaDonCanHuy(null);
      setLyDoHuy('');
      setLoiHuy(null);
      boDemTruyVan.invalidateQueries({ queryKey: ['invoices-management'] });
      boDemTruyVan.invalidateQueries({ queryKey: ['invoice-management-detail'] });
      boDemTruyVan.invalidateQueries({ queryKey: ['pos-drugs'] });
      lamMoiNgay();
    },
    onError: (loi) => {
      setLoiHuy(
        loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Không thể hủy hóa đơn.'
      );
    },
  });

  const chiSoKpi = useMemo(() => {
    const daHoanTat = danhSachHoaDon.filter((hoaDon) => hoaDon.trangThai === 'HoanTat');
    const daHuy = danhSachHoaDon.filter((hoaDon) => hoaDon.trangThai === 'DaHuy');
    const tongDoanhThu = daHoanTat.reduce((tong, hoaDon) => tong + hoaDon.tongThanhToan, 0);
    return {
      tongSo: danhSachHoaDon.length,
      soHoanTat: daHoanTat.length,
      soDaHuy: daHuy.length,
      tongDoanhThu,
    };
  }, [danhSachHoaDon]);

  const moHopThoaiHuy = (hoaDon: TomTatQuanLyHoaDonDto) => {
    setLoiHuy(null);
    setLyDoHuy('');
    setHoaDonCanHuy(hoaDon);
  };

  const xacNhanHuy = () => {
    if (!lyDoHuy.trim()) {
      setLoiHuy('Vui lòng nhập lý do hủy hóa đơn.');
      return;
    }
    setLoiHuy(null);
    thaoTacHuy.mutate();
  };

  return {
    dieuHuong,
    laQuanTriVien,
    hoSoNhaThuoc,
    tuNgay,
    setTuNgay,
    denNgay,
    setDenNgay,
    locTrangThai,
    setLocTrangThai,
    locThanhToan,
    setLocThanhToan,
    tuKhoa,
    setTuKhoa,
    idHoaDonChiTiet,
    setIdHoaDonChiTiet,
    idHoaDonIn,
    setIdHoaDonIn,
    hoaDonCanHuy,
    setHoaDonCanHuy,
    lyDoHuy,
    setLyDoHuy,
    loiHuy,
    danhSachHoaDon,
    dangTai,
    chiTietHoaDon,
    dangTaiChiTiet,
    thaoTacHuy,
    chiSoKpi,
    moHopThoaiHuy,
    xacNhanHuy,
  };
}
