import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { xoaApi, layApi, guiPatchApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { congNgay, chuyenSangONhapNgayIso, type LoaiGiamGiaKhuyenMai } from '../../../thuVien/dinhDang';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import type { KhuyenMaiDto } from './kieuKhuyenMai';

export function useDanhMucKhuyenMai() {
  const { coVaiTro } = useXacThuc();
  const isAdmin = coVaiTro('QuanTriVien');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);
  const [copiedCode, setCopiedCode] = useState<string | null>(null);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [promotionCode, setPromotionCode] = useState('');
  const [programName, setProgramName] = useState('');
  const [discountType, setDiscountType] = useState<LoaiGiamGiaKhuyenMai>('PhanTram');
  const [discountValue, setDiscountValue] = useState('10');
  const [maxDiscountAmount, setMaxDiscountAmount] = useState('');
  const [minOrderAmount, setMinOrderAmount] = useState('0');
  const [startDate, setStartDate] = useState(chuyenSangONhapNgayIso(new Date()));
  const [endDate, setEndDate] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), 30)));
  const [description, setDescription] = useState('');
  const [usageLimit, setUsageLimit] = useState<string>('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: promotions = [], isLoading } = useQuery({
    queryKey: ['promotions', keyword, statusFilter],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('tuKhoa', keyword.trim());
      if (statusFilter === 'active') p.set('dangHoatDong', 'true');
      if (statusFilter === 'inactive') p.set('dangHoatDong', 'false');
      return layApi<KhuyenMaiDto[]>(`/api/khuyen-mai?${p.toString()}`);
    },
  });

  const selectedPromo = useMemo(
    () => (selectedId ? promotions.find((p) => p.id === selectedId) ?? null : null),
    [promotions, selectedId]
  );

  const startNew = () => {
    setSelectedId(null);
    setPromotionCode('');
    setProgramName('');
    setDiscountType('PhanTram');
    setDiscountValue('10');
    setMaxDiscountAmount('');
    setMinOrderAmount('0');
    setStartDate(chuyenSangONhapNgayIso(new Date()));
    setEndDate(chuyenSangONhapNgayIso(congNgay(new Date(), 30)));
    setDescription('');
    setUsageLimit('');
    setSelectedIsActive(true);
    setError(null);
    setFormModalOpen(true);
  };

  const selectPromo = (p: KhuyenMaiDto) => {
    setSelectedId(p.id);
    setPromotionCode(p.maKhuyenMai);
    setProgramName(p.tenChuongTrinh);
    setDiscountType(p.loaiGiamGia);
    setDiscountValue(String(p.giaTriGiam));
    setMaxDiscountAmount(p.giamToiDa ? String(p.giamToiDa) : '');
    setMinOrderAmount(String(p.donHangToiThieu));
    setStartDate(chuyenSangONhapNgayIso(new Date(p.ngayBatDau)));
    setEndDate(chuyenSangONhapNgayIso(new Date(p.ngayKetThuc)));
    setDescription(p.moTa || '');
    setUsageLimit(p.gioiHanLuotDung != null ? String(p.gioiHanLuotDung) : '');
    setSelectedIsActive(p.dangHoatDong);
    setError(null);
    setFormModalOpen(true);
  };

  const copyPromoCode = async (code: string) => {
    if (!code.trim()) return;
    try {
      await navigator.clipboard.writeText(code.trim());
      setCopiedCode(code.trim());
      toast.success(`Đã sao chép mã "${code.trim()}"`);
      setTimeout(() => setCopiedCode((prev) => (prev === code.trim() ? null : prev)), 1800);
    } catch {
      toast.error('Không thể sao chép mã khuyến mãi.');
    }
  };

  const generatePromoCode = () => {
    const suffix = Math.random().toString(36).substring(2, 8).toUpperCase();
    setPromotionCode(`KM-${suffix}`);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !promotionCode.trim()) throw new Error('Mã khuyến mãi không được để trống.');
      if (!programName.trim()) throw new Error('Tên chương trình không được để trống.');

      const numericDiscount = Number(discountValue);
      if (Number.isNaN(numericDiscount) || numericDiscount <= 0) {
        throw new Error('Giá trị giảm phải lớn hơn 0.');
      }
      if (discountType === 'PhanTram' && numericDiscount > 100) {
        throw new Error('Tỷ lệ giảm theo phần trăm phải nằm trong khoảng (0, 100]%.');
      }

      const parsedMaxDiscount =
        discountType === 'PhanTram' && maxDiscountAmount.trim()
          ? Number(maxDiscountAmount.trim())
          : null;
      if (parsedMaxDiscount !== null && (Number.isNaN(parsedMaxDiscount) || parsedMaxDiscount <= 0)) {
        throw new Error('Mức giảm tối đa phải lớn hơn 0.');
      }

      const parsedMinOrder = Number(minOrderAmount || 0);
      if (Number.isNaN(parsedMinOrder) || parsedMinOrder < 0) {
        throw new Error('Đơn tối thiểu không được âm.');
      }

      if (!startDate || !endDate || endDate < startDate) {
        throw new Error('Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.');
      }

      let parsedUsageLimit: number | null = null;
      if (usageLimit.trim()) {
        const num = Number(usageLimit.trim());
        if (!Number.isInteger(num) || num <= 0) {
          throw new Error('Giới hạn lượt dùng phải là số nguyên dương.');
        }
        parsedUsageLimit = num;
      }

      const payload = {
        maKhuyenMai: promotionCode.trim().toUpperCase(),
        tenChuongTrinh: programName.trim(),
        loaiGiamGia: discountType,
        giaTriGiam: numericDiscount,
        giamToiDa: parsedMaxDiscount,
        donHangToiThieu: parsedMinOrder,
        ngayBatDau: startDate,
        ngayKetThuc: endDate,
        moTa: description.trim() || null,
        phamViApDung: selectedId ? (selectedPromo?.phamViApDung ?? 'ToanHoaDon') : 'ToanHoaDon',
        idThuocApDung: selectedId ? (selectedPromo?.idThuocApDung ?? null) : null,
        hangKhachHangToiThieu: selectedId ? (selectedPromo?.hangKhachHangToiThieu ?? null) : null,
        gioiHanLuotDung: parsedUsageLimit,
      };

      if (selectedId) {
        await guiPutApi(`/api/khuyen-mai/${selectedId}`, payload);
      } else {
        await guiPostApi('/api/khuyen-mai', payload);
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật khuyến mãi thành công.' : 'Tạo chương trình khuyến mãi thành công.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setFormModalOpen(false);
    },
    onError: (e) =>
      setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi lưu khuyến mãi.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      guiPatchApi(`/api/khuyen-mai/${d.id}/trang-thai`, { dangHoatDong: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khuyến mãi.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof LoiApi ? e.message : 'Không thể đổi trạng thái.'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => xoaApi(`/api/khuyen-mai/${id}`),
    onSuccess: () => {
      toast.success('Đã xóa chương trình khuyến mãi.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setDeleteModalOpen(false);
      setFormModalOpen(false);
      setSelectedId(null);
    },
    onError: (e) => {
      setDeleteModalOpen(false);
      const msg = e instanceof LoiApi || e instanceof Error ? e.message : 'Không thể xóa khuyến mãi.';
      setError(msg);
      toast.error(msg);
    },
  });

  return {
    isAdmin,
    keyword,
    setKeyword,
    statusFilter,
    setStatusFilter,
    deleteModalOpen,
    setDeleteModalOpen,
    formModalOpen,
    setFormModalOpen,
    copiedCode,
    selectedId,
    selectedPromo,
    promotionCode,
    setPromotionCode,
    programName,
    setProgramName,
    discountType,
    setDiscountType,
    discountValue,
    setDiscountValue,
    maxDiscountAmount,
    setMaxDiscountAmount,
    minOrderAmount,
    setMinOrderAmount,
    startDate,
    setStartDate,
    endDate,
    setEndDate,
    description,
    setDescription,
    usageLimit,
    setUsageLimit,
    selectedIsActive,
    error,
    promotions,
    isLoading,
    saveMutation,
    toggleMutation,
    deleteMutation,
    startNew,
    selectPromo,
    copyPromoCode,
    generatePromoCode,
    // Vietnamese aliases
    laQuanTriVien: isAdmin,
    tuKhoa: keyword,
    setTuKhoa: setKeyword,
    locTrangThai: statusFilter,
    setLocTrangThai: setStatusFilter,
    dangMoHopThoaiXoa: deleteModalOpen,
    setDangMoHopThoaiXoa: setDeleteModalOpen,
    dangMoHopThoaiBieuMau: formModalOpen,
    setDangMoHopThoaiBieuMau: setFormModalOpen,
    maDaSaoChep: copiedCode,
    idDangChon: selectedId,
    khuyenMaiDangChon: selectedPromo,
    maKhuyenMai: promotionCode,
    setMaKhuyenMai: setPromotionCode,
    tenChuongTrinh: programName,
    setTenChuongTrinh: setProgramName,
    loaiGiamGia: discountType,
    setLoaiGiamGia: setDiscountType,
    giaTriGiam: discountValue,
    setGiaTriGiam: setDiscountValue,
    giamToiDa: maxDiscountAmount,
    setGiamToiDa: setMaxDiscountAmount,
    donHangToiThieu: minOrderAmount,
    setDonHangToiThieu: setMinOrderAmount,
    ngayBatDau: startDate,
    setNgayBatDau: setStartDate,
    ngayKetThuc: endDate,
    setNgayKetThuc: setEndDate,
    moTa: description,
    setMoTa: setDescription,
    gioiHanLuotDung: usageLimit,
    setGioiHanLuotDung: setUsageLimit,
    trangThaiHoatDongDangChon: selectedIsActive,
    loiBieuMau: error,
    danhSachKhuyenMai: promotions,
    dangTai: isLoading,
    thaoTacLuu: saveMutation,
    thaoTacDoiTrangThai: toggleMutation,
    thaoTacXoa: deleteMutation,
    batDauTaoMoi: startNew,
    chonKhuyenMai: selectPromo,
    saoChepMaKhuyenMai: copyPromoCode,
    tuSinhMaKhuyenMai: generatePromoCode,
  };
}
