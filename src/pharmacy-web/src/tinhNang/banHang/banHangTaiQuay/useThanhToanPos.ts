import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPostApi, LoiApi } from '../../../thuVien/khachHangApi';
import { dinhDangTienVnd, chuyenSangONhapNgayIso, type HangKhachHang, type PhuongThucThanhToan } from '../../../thuVien/dinhDang';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../../nguCanh/NguCanhCanhBao';
import { useHoSoNhaThuoc } from '../../heThong/useHoSoNhaThuoc';
import { useQuyTacKho, type QuyDoiDonViThuocDto } from '../../khoThuoc/useQuyTacKho';
import type {
  DongGioHangPos,
  TrangThaiHoaDonHoanTat,
  KetQuaHoanTatBanHangDto,
  KhachHangPosDto,
  XemTruocGiamGiaDto,
  TuyChonChienLuocGiamGiaDto,
  ThuocPosDto,
  KhuyenMaiPosDto,
  QuyTacGiaThueBanHangDto,
  DuLieuVietQrDto,
} from './kieuPos';

const THU_TU_HANG_KHACH_HANG: Record<string, number> = {
  CoBan: 1,
  Bac: 2,
  Vang: 3,
  VIP: 4,
  '1': 1,
  '2': 2,
  '3': 3,
  '4': 4,
};

function layThuTuHangKhachHang(hang: HangKhachHang | number | null | undefined): number {
  if (hang == null) return 0;
  return THU_TU_HANG_KHACH_HANG[String(hang)] ?? 0;
}

function dichHangKhachHangToiThieu(hang: HangKhachHang | number | null | undefined): string {
  switch (layThuTuHangKhachHang(hang)) {
    case 1:
      return 'Thường';
    case 2:
      return 'Bạc';
    case 3:
      return 'Vàng';
    case 4:
      return 'VIP';
    default:
      return '';
  }
}

function laPhamViTheoThuoc(phamVi: KhuyenMaiPosDto['phamViApDung']): boolean {
  return phamVi === 'TheoThuoc' || phamVi === 2;
}

function sinhMaHoaDon(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  const rand = Math.floor(1000 + Math.random() * 9000);
  return `HD-${String(now.getFullYear()).slice(-2)}${pad(now.getMonth() + 1)}${pad(now.getDate())}-${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}-${rand}`;
}

export function useThanhToanPos() {
  const { nguoiDung, coVaiTro } = useXacThuc();
  const isAdmin = coVaiTro('QuanTriVien');
  const { lamMoiNgay } = useLuongCanhBao();
  const { hoSo: pharmacyProfile } = useHoSoNhaThuoc();
  const { quyTac: inventoryRules } = useQuyTacKho();
  const qc = useQueryClient();

  const [drugSearch, setDrugSearch] = useState('');
  const [invoiceCode, setInvoiceCode] = useState(() => sinhMaHoaDon());

  const [phoneInput, setPhoneInput] = useState('');
  const [matchedCustomer, setMatchedCustomer] = useState<KhachHangPosDto | null>(null);
  const [phoneLookupStatus, setPhoneLookupStatus] = useState<'idle' | 'searching' | 'found' | 'not_found' | 'error'>('idle');
  const [phoneLookupError, setPhoneLookupError] = useState<string | null>(null);
  const [newCustomerName, setNewCustomerName] = useState('');
  const [creatingCustomer, setCreatingCustomer] = useState(false);

  const [discountMode, setDiscountMode] = useState<'policy' | 'promo' | 'points'>('promo');
  const [selectedPolicyCode, setSelectedPolicyCode] = useState('NONE');
  const [redeemPointsInput, setRedeemPointsInput] = useState('');
  const [promoCodeInput, setPromoCodeInput] = useState('');
  const [appliedPromo, setAppliedPromo] = useState<KhuyenMaiPosDto | null>(null);
  const [manualPromoOverride, setManualPromoOverride] = useState(false);
  const [promoError, setPromoError] = useState<string | null>(null);
  const [checkingPromo, setCheckingPromo] = useState(false);

  const [paymentMethod, setPaymentMethod] = useState<PhuongThucThanhToan>('TienMat');
  const [notes, setNotes] = useState('');
  const [overrideNearExpiryLock, setOverrideNearExpiryLock] = useState(false);

  const [cart, setCart] = useState<DongGioHangPos[]>(() => {
    try {
      const saved = sessionStorage.getItem('pos_checkout_cart_v1');
      if (!saved) return [];
      const parsed = JSON.parse(saved);
      return Array.isArray(parsed) ? parsed.filter((x) => typeof x?.idThuoc === 'number') : [];
    } catch {
      return [];
    }
  });

  useEffect(() => {
    try {
      sessionStorage.setItem('pos_checkout_cart_v1', JSON.stringify(cart));
    } catch (err) {
      // Bỏ qua lỗi tràn sessionStorage
      console.warn('Không thể lưu giỏ hàng vào sessionStorage:', err);
    }
  }, [cart]);

  const [error, setError] = useState<string | null>(null);
  const [completedReceipt, setCompletedReceipt] = useState<TrangThaiHoaDonHoanTat | null>(null);

  const customerId = matchedCustomer?.id ?? 0;

  const { data: discountStrategies = [] } = useQuery({
    queryKey: ['pos-discount-strategies'],
    queryFn: async () => {
      try {
        return await layApi<TuyChonChienLuocGiamGiaDto[]>('/api/ban-hang/chien-luoc-giam-gia');
      } catch {
        return [];
      }
    },
  });

  const staticStrategies = useMemo(
    () => discountStrategies.filter((s) => !s.ma.toUpperCase().startsWith('KM:')),
    [discountStrategies]
  );

  const strategyCode = useMemo(() => {
    if (discountMode === 'policy') return selectedPolicyCode || 'NONE';
    if (discountMode === 'promo') return appliedPromo?.maKhuyenMai ? `KM:${appliedPromo.maKhuyenMai}` : 'NONE';
    return 'NONE';
  }, [discountMode, selectedPolicyCode, appliedPromo]);

  const { data: drugs = [] } = useQuery({
    queryKey: ['pos-drugs'],
    queryFn: () => layApi<ThuocPosDto[]>('/api/danh-muc/thuoc'),
  });

  const { data: unitConversionsByDrug = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => layApi<Record<number, QuyDoiDonViThuocDto[]>>('/api/danh-muc/thuoc/quy-doi-don-vi'),
  });

  const { data: salesRules } = useQuery({
    queryKey: ['pos-sales-rules'],
    queryFn: () => layApi<QuyTacGiaThueBanHangDto>('/api/ban-hang/quy-tac-ban-hang'),
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.idThuoc, d])), [drugs]);

  useEffect(() => {
    if (drugMap.size === 0) return;
    setCart((prev) => {
      let changed = false;
      const next = prev.map((item) => {
        const latestDrug = drugMap.get(item.idThuoc);
        if (!latestDrug || item.tonToiDa === latestDrug.tongTonKhaDung) return item;
        changed = true;
        const rate = item.heSoQuyDoi ?? 1;
        const maxQty = Math.max(0, Math.floor(latestDrug.tongTonKhaDung / rate));
        const nextQty = maxQty > 0 ? Math.min(item.soLuong, maxQty) : item.soLuong;
        return { ...item, tonToiDa: latestDrug.tongTonKhaDung, soLuong: nextQty };
      });
      return changed ? next : prev;
    });
  }, [drugMap]);

  const filteredDrugs = useMemo(() => {
    const q = drugSearch.trim().toLowerCase();
    if (!q) return drugs.slice(0, 12);
    return drugs
      .filter((d) =>
        d.maThuoc.toLowerCase().includes(q) ||
        (d.maVach ? d.maVach.toLowerCase().includes(q) : false) ||
        d.tenThuoc.toLowerCase().includes(q) ||
        d.hoatChat.toLowerCase().includes(q))
      .slice(0, 12);
  }, [drugs, drugSearch]);

  const subtotal = useMemo(() => cart.reduce((s, l) => s + l.soLuong * l.donGia, 0), [cart]);

  const { data: effectivePromotions = [] } = useQuery({
    queryKey: ['pos-effective-promotions'],
    queryFn: async () => {
      try { return await layApi<KhuyenMaiPosDto[]>('/api/khuyen-mai/hieu-luc'); }
      catch { return []; }
    },
  });

  useEffect(() => {
    if (discountMode !== 'promo' || manualPromoOverride) return;
    if (subtotal <= 0) {
      if (appliedPromo) { setAppliedPromo(null); setPromoCodeInput(''); }
      return;
    }

    const customerTierRank = layThuTuHangKhachHang(matchedCustomer?.hangKhachHang);
    let bestPromo: KhuyenMaiPosDto | null = null;
    let bestDiscount = 0;

    for (const p of effectivePromotions) {
      if (!p.dangHoatDong || subtotal < p.donHangToiThieu) continue;
      if (p.gioiHanLuotDung != null && (p.soLuotDaDung ?? 0) >= p.gioiHanLuotDung) continue;

      const minTierRank = layThuTuHangKhachHang(p.hangKhachHangToiThieu);
      if (minTierRank > 0 && customerTierRank < minTierRank) continue;

      let eligibleSubtotal = subtotal;
      if (laPhamViTheoThuoc(p.phamViApDung)) {
        eligibleSubtotal = cart.reduce((sum, c) => {
          const drug = drugMap.get(c.idThuoc);
          if (c.idThuoc !== p.idThuocApDung || drug?.laThuocKeDon) return sum;
          return sum + c.soLuong * c.donGia;
        }, 0);
        if (eligibleSubtotal <= 0) continue;
      }

      const isPercent = p.loaiGiamGia === 'PhanTram' || p.loaiGiamGia === 1;
      let est = isPercent ? Math.round((eligibleSubtotal * p.giaTriGiam) / 100) : Math.round(p.giaTriGiam);
      if (isPercent && p.giamToiDa != null && p.giamToiDa > 0) est = Math.min(est, p.giamToiDa);
      est = Math.min(eligibleSubtotal, Math.max(0, est));
      if (est > bestDiscount) { bestDiscount = est; bestPromo = p; }
    }

    if (bestPromo?.maKhuyenMai !== appliedPromo?.maKhuyenMai) {
      setAppliedPromo(bestPromo);
      setPromoCodeInput(bestPromo?.maKhuyenMai ?? '');
      setPromoError(null);
    }
  }, [discountMode, manualPromoOverride, subtotal, effectivePromotions, appliedPromo, matchedCustomer, cart, drugMap]);

  const previewItems = useMemo(
    () => cart.map((c) => ({ idThuoc: c.idThuoc, soLuong: c.soLuong, donGia: c.donGia })),
    [cart]
  );

  const { data: discountPreview } = useQuery({
    queryKey: ['pos-preview-discount', subtotal, strategyCode, customerId, previewItems],
    queryFn: () => guiPostApi<XemTruocGiamGiaDto>('/api/ban-hang/xem-truoc-giam-gia', {
      tamTinh: subtotal, maChienLuoc: strategyCode, idKhachHang: customerId > 0 ? customerId : null, danhSachMatHang: previewItems,
    }),
    enabled: subtotal > 0,
  });

  const effectivePointValue = salesRules?.giaTriQuyDoiMotDiem ?? 1000;
  const effectiveMaxRedeemPercent = salesRules?.phanTramDoiDiemToiDa ?? 50;
  const effectiveEarnPerPoint = salesRules?.soTienTrenMotDiemTichLuy ?? 10000;

  const maxRedeemableAmount = useMemo(() => Math.floor((subtotal * effectiveMaxRedeemPercent) / 100), [subtotal, effectiveMaxRedeemPercent]);
  const maxRedeemablePoints = useMemo(() => {
    if (!matchedCustomer || subtotal <= 0 || effectivePointValue <= 0) return 0;
    return Math.max(0, Math.min(matchedCustomer.diemTichLuy, Math.floor(maxRedeemableAmount / effectivePointValue)));
  }, [matchedCustomer, subtotal, maxRedeemableAmount, effectivePointValue]);

  const parsedRedeemPoints = useMemo(() => {
    if (discountMode !== 'points' || !matchedCustomer) return 0;
    return Math.max(0, Math.min(Math.floor(Number(redeemPointsInput) || 0), maxRedeemablePoints));
  }, [discountMode, matchedCustomer, redeemPointsInput, maxRedeemablePoints]);

  const discountAmount = useMemo(() => {
    if (subtotal <= 0) return 0;
    return discountMode === 'points' ? parsedRedeemPoints * effectivePointValue : (discountPreview?.soTienGiam ?? 0);
  }, [subtotal, discountMode, parsedRedeemPoints, effectivePointValue, discountPreview]);

  const finalTotal = Math.max(0, subtotal - discountAmount);
  const estimatedPoints = subtotal > 0 && customerId > 0
    ? (discountMode !== 'points' ? (discountPreview?.diemDuKien ?? 0) : Math.floor(finalTotal / effectiveEarnPerPoint))
    : 0;

  const includedVatAmount = useMemo(() => {
    if (subtotal <= 0 || finalTotal <= 0) return 0;
    const drugVat = salesRules?.thueVatThuocPhanTram ?? 5;
    const discountRatio = finalTotal / subtotal;
    return cart.reduce((sum, line) => {
      const linePayable = line.soLuong * line.donGia * discountRatio;
      return sum + (linePayable * drugVat) / (100 + drugVat);
    }, 0);
  }, [cart, subtotal, finalTotal, salesRules]);

  const { data: inlineVietQr, isLoading: loadingInlineQr, error: inlineQrError } = useQuery({
    queryKey: ['pos-inline-vietqr', invoiceCode.trim(), Math.round(finalTotal)],
    queryFn: () => guiPostApi<DuLieuVietQrDto>('/api/vietqr/tao-ma', { maHoaDon: invoiceCode.trim(), soTien: Math.round(finalTotal) }),
    enabled: paymentMethod === 'ChuyenKhoan' && Boolean(invoiceCode.trim()) && finalTotal > 0,
    retry: false,
  });

  const copyText = async (value: string, label: string) => {
    try { await navigator.clipboard.writeText(value); toast.success(`Đã sao chép ${label}.`); }
    catch { toast.error('Không thể sao chép vào clipboard.'); }
  };

  const addDrugToCart = (d: ThuocPosDto) => {
    setError(null);
    const existing = cart.find((l) => l.idThuoc === d.idThuoc);
    if (d.tongTonKhaDung <= 0) {
      toast.warning(`Thuốc "${d.tenThuoc}" đã hết tồn kho khả dụng.`);
      return;
    }
    if (existing) {
      const rate = existing.heSoQuyDoi ?? 1;
      const maxQty = Math.max(1, Math.floor(d.tongTonKhaDung / rate));
      if (existing.soLuong >= maxQty) {
        toast.warning(`Thuốc "${d.tenThuoc}" đã đạt tối đa tồn kho (${maxQty} ${existing.donViTinh}).`);
        return;
      }
      setCart((prev) =>
        prev.map((l) =>
          l.idThuoc === d.idThuoc ? { ...l, soLuong: Math.min(l.soLuong + 1, maxQty) } : l
        )
      );
      return;
    }
    setCart((prev) => [
      ...prev,
      {
        idThuoc: d.idThuoc,
        maThuoc: d.maThuoc,
        tenThuoc: d.tenThuoc,
        hoatChat: d.hoatChat,
        donViTinh: d.donViTinh,
        donGia: d.giaNiemYet,
        soLuong: 1,
        tonToiDa: d.tongTonKhaDung,
      },
    ]);
  };

  const clearCustomerSelection = () => {
    setPhoneInput('');
    setMatchedCustomer(null);
    setPhoneLookupStatus('idle');
    setPhoneLookupError(null);
    setNewCustomerName('');
    setRedeemPointsInput('');
    setDiscountMode((prev) => (prev === 'points' ? 'promo' : prev));
  };

  const lookupCustomerByPhone = async (rawPhone?: string) => {
    const trimmed = (rawPhone ?? phoneInput).trim();
    if (!trimmed) { clearCustomerSelection(); return; }
    const digitCount = (trimmed.match(/\d/g) || []).length;
    if (!/^[0-9+\-\s]{8,15}$/.test(trimmed) || digitCount < 8 || digitCount > 15) {
      setMatchedCustomer(null); setPhoneLookupStatus('error'); setPhoneLookupError('Số điện thoại không hợp lệ (cần 8–15 chữ số).');
      return;
    }
    setPhoneLookupStatus('searching'); setPhoneLookupError(null);
    try {
      const found = await layApi<KhachHangPosDto>(`/api/khach-hang/theo-so-dien-thoai?soDienThoai=${encodeURIComponent(trimmed)}`);
      setMatchedCustomer(found); setPhoneLookupStatus('found'); setNewCustomerName('');
    } catch (e) {
      setMatchedCustomer(null);
      if (e instanceof LoiApi && e.trangThai === 404) { setPhoneLookupStatus('not_found'); setPhoneLookupError(null); }
      else { setPhoneLookupStatus('error'); setPhoneLookupError(e instanceof Error ? e.message : 'Không thể tra cứu số điện thoại.'); }
    }
  };

  const quickCreateCustomer = async (): Promise<KhachHangPosDto> => {
    const trimmedPhone = phoneInput.trim();
    const trimmedName = newCustomerName.trim();
    if (!trimmedPhone) throw new Error('Vui lòng nhập số điện thoại.');
    if (!trimmedName) throw new Error('Vui lòng nhập họ tên khách hàng mới.');
    setCreatingCustomer(true); setPhoneLookupError(null);
    try {
      const created = await guiPostApi<KhachHangPosDto>('/api/khach-hang/tao-nhanh', { soDienThoai: trimmedPhone, hoTen: trimmedName });
      setMatchedCustomer(created); setPhoneLookupStatus('found'); setNewCustomerName('');
      toast.success(`Đã tạo khách hàng mới: ${created.hoTen} (${created.maKhachHang})`);
      return created;
    } catch (e) {
      setPhoneLookupError(e instanceof LoiApi || e instanceof Error ? e.message : 'Không thể tạo khách hàng mới.');
      throw e;
    } finally { setCreatingCustomer(false); }
  };

  const clearPromoCode = (isManual = true) => {
    if (isManual) setManualPromoOverride(true);
    setPromoCodeInput(''); setAppliedPromo(null); setPromoError(null);
  };

  const applyPromoCode = async () => {
    setManualPromoOverride(true);
    const code = promoCodeInput.trim().toUpperCase().replace(/^KM:/, '');
    if (!code) { clearPromoCode(true); return; }
    setCheckingPromo(true); setPromoError(null);
    try {
      const promo = await layApi<KhuyenMaiPosDto>(`/api/khuyen-mai/theo-ma?ma=${encodeURIComponent(code)}`);
      if (!promo.dangHoatDong) { setAppliedPromo(null); setPromoError(`Mã giảm giá '${promo.maKhuyenMai}' đang tạm khóa.`); return; }
      if (promo.gioiHanLuotDung != null && (promo.soLuotDaDung ?? 0) >= promo.gioiHanLuotDung) {
        setAppliedPromo(null); setPromoError(`Mã giảm giá '${promo.maKhuyenMai}' đã hết lượt sử dụng.`); return;
      }
      const today = chuyenSangONhapNgayIso(new Date());
      if (today < promo.ngayBatDau.slice(0, 10) || today > promo.ngayKetThuc.slice(0, 10)) {
        setAppliedPromo(null); setPromoError(`Mã giảm giá '${promo.maKhuyenMai}' đã hết hạn hoặc chưa đến ngày áp dụng.`); return;
      }
      const minTierRank = layThuTuHangKhachHang(promo.hangKhachHangToiThieu);
      if (minTierRank > 0 && layThuTuHangKhachHang(matchedCustomer?.hangKhachHang) < minTierRank) {
        const tierLabel = dichHangKhachHangToiThieu(promo.hangKhachHangToiThieu);
        setAppliedPromo(null);
        setPromoError(`Mã '${promo.maKhuyenMai}' chỉ áp dụng cho khách hàng hạng ${tierLabel} trở lên.`);
        return;
      }
      if (laPhamViTheoThuoc(promo.phamViApDung)) {
        const hasEligibleDrug = cart.some(
          (c) => c.idThuoc === promo.idThuocApDung && !drugMap.get(c.idThuoc)?.laThuocKeDon
        );
        if (!hasEligibleDrug) {
          setAppliedPromo(null);
          setPromoError(`Mã '${promo.maKhuyenMai}' không áp dụng cho các mặt hàng hiện có trong giỏ.`);
          return;
        }
      }
      if (subtotal > 0 && subtotal < promo.donHangToiThieu) {
        setAppliedPromo(null); setPromoError(`Mã '${promo.maKhuyenMai}' yêu cầu đơn tối thiểu ${dinhDangTienVnd(promo.donHangToiThieu)}.`); return;
      }
      setPromoCodeInput(promo.maKhuyenMai); setAppliedPromo(promo);
      toast.success(`Đã áp dụng mã giảm giá ${promo.maKhuyenMai} — ${promo.tenChuongTrinh}`);
    } catch (e) {
      setAppliedPromo(null);
      setPromoError(e instanceof LoiApi && e.trangThai === 404 ? `Không tìm thấy mã giảm giá '${code}'.` : (e instanceof Error ? e.message : 'Không thể kiểm tra mã giảm giá.'));
    } finally { setCheckingPromo(false); }
  };

  const checkoutMutation = useMutation({
    mutationFn: async (): Promise<TrangThaiHoaDonHoanTat> => {
      if (!invoiceCode.trim()) throw new Error('Mã hóa đơn không được để trống.');
      if (cart.length === 0) throw new Error('Giỏ hàng đang trống.');
      let resolvedCustomer = matchedCustomer;
      if (!resolvedCustomer && phoneInput.trim()) {
        if (phoneLookupStatus === 'not_found') resolvedCustomer = await quickCreateCustomer();
        else throw new Error('Vui lòng tra cứu số điện thoại khách hàng trước khi thanh toán.');
      }
      const customerName = resolvedCustomer?.hoTen || 'Khách lẻ';
      const customerPhone = resolvedCustomer?.soDienThoai || undefined;
      const result = await guiPostApi<KetQuaHoanTatBanHangDto>('/api/ban-hang/hoa-don', {
        maHoaDon: invoiceCode.trim(),
        danhSachMatHang: cart.map((c) => {
          const drugListPrice = drugMap.get(c.idThuoc)?.giaNiemYet;
          return {
            idThuoc: c.idThuoc, soLuong: c.soLuong, idQuyDoiDonVi: c.idQuyDoiDonVi ?? null, heSoQuyDoi: c.heSoQuyDoi ?? 1,
            donGiaGhiDe: c.idQuyDoiDonVi || (drugListPrice !== undefined && c.donGia !== drugListPrice) ? c.donGia : null,
          };
        }),
        idKhachHang: resolvedCustomer ? resolvedCustomer.id : null,
        maChienLuocGiamGia: strategyCode, phuongThucThanhToan: paymentMethod, ghiChu: notes.trim() || null,
        boQuaKhoaCanHan: isAdmin && overrideNearExpiryLock,
        soDiemQuyDoi: discountMode === 'points' ? parsedRedeemPoints : 0, soTienGiamThuCong: 0,
      });
      return { result, customerName, customerPhone };
    },
    onSuccess: (payload) => {
      toast.success(`Thanh toán thành công hóa đơn ${payload.result.hoaDon.maHoaDon}!`);
      setCompletedReceipt(payload);
      setCart([]);
      setNotes('');
      setDiscountMode('promo');
      setSelectedPolicyCode('NONE');
      setRedeemPointsInput('');
      setOverrideNearExpiryLock(false);
      setManualPromoOverride(false);
      clearCustomerSelection();
      clearPromoCode(false);
      setInvoiceCode(sinhMaHoaDon());
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      lamMoiNgay();
    },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi thanh toán.'),
  });

  return {
    isAdmin, cashierName: nguoiDung?.hoTen, pharmacyProfile, inventoryRules,
    drugSearch, setDrugSearch, invoiceCode,
    phoneInput, setPhoneInput, matchedCustomer, setMatchedCustomer, phoneLookupStatus, setPhoneLookupStatus,
    phoneLookupError, newCustomerName, setNewCustomerName, creatingCustomer,
    discountMode, setDiscountMode, staticStrategies, selectedPolicyCode, setSelectedPolicyCode,
    redeemPointsInput, setRedeemPointsInput,
    promoCodeInput, setPromoCodeInput, appliedPromo, manualPromoOverride, setManualPromoOverride, promoError, checkingPromo,
    effectivePromotionsCount: effectivePromotions.length,
    paymentMethod, setPaymentMethod, overrideNearExpiryLock, setOverrideNearExpiryLock,
    cart, setCart, error, setError,
    completedReceipt, setCompletedReceipt,
    drugs, unitConversionsByDrug, salesRules,
    drugMap, filteredDrugs,
    subtotal, effectivePointValue, effectiveMaxRedeemPercent, maxRedeemablePoints, parsedRedeemPoints,
    discountAmount, finalTotal, estimatedPoints, includedVatAmount,
    inlineVietQr, loadingInlineQr, inlineQrError,
    copyText, addDrugToCart, clearCustomerSelection, lookupCustomerByPhone,
    quickCreateCustomer, clearPromoCode, applyPromoCode, checkoutMutation,
  };
}
