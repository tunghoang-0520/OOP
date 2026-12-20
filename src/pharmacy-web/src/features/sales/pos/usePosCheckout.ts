import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../../lib/apiClient';
import { formatVnd, toIsoDateInput, type PaymentMethod } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import { useAlertStream } from '../../../context/AlertStreamContext';
import { usePharmacyProfile } from '../../system/usePharmacyProfile';
import { useInventoryRules, type DrugUnitConversionDto } from '../../inventory/useInventoryRules';
import type { CurrentWorkShiftResponse } from '../ShiftManagementPage';
import type {
  CartLine,
  CompletedReceiptState,
  CompleteSaleResultDto,
  CustomerDto,
  DiscountPreviewDto,
  DiscountStrategyOptionDto,
  DrugDto,
  PromotionDto,
  SalesPricingTaxRulesDto,
  VietQrPayloadDto,
} from './posTypes';

export function usePosCheckout() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const { refreshNow } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { rules: inventoryRules } = useInventoryRules();
  const qc = useQueryClient();
  const navigate = useNavigate();

  const [drugSearch, setDrugSearch] = useState('');
  const [invoiceCode, setInvoiceCode] = useState(`HD-${Date.now().toString().slice(-6)}`);

  const [phoneInput, setPhoneInput] = useState('');
  const [matchedCustomer, setMatchedCustomer] = useState<CustomerDto | null>(null);
  const [phoneLookupStatus, setPhoneLookupStatus] = useState<'idle' | 'searching' | 'found' | 'not_found' | 'error'>('idle');
  const [phoneLookupError, setPhoneLookupError] = useState<string | null>(null);
  const [newCustomerName, setNewCustomerName] = useState('');
  const [creatingCustomer, setCreatingCustomer] = useState(false);

  const [discountMode, setDiscountMode] = useState<'policy' | 'promo' | 'points'>('promo');
  const [selectedPolicyCode, setSelectedPolicyCode] = useState('NONE');
  const [redeemPointsInput, setRedeemPointsInput] = useState('');
  const [promoCodeInput, setPromoCodeInput] = useState('');
  const [appliedPromo, setAppliedPromo] = useState<PromotionDto | null>(null);
  const [manualPromoOverride, setManualPromoOverride] = useState(false);
  const [promoError, setPromoError] = useState<string | null>(null);
  const [checkingPromo, setCheckingPromo] = useState(false);

  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [notes, setNotes] = useState('');
  const [overrideNearExpiryLock, setOverrideNearExpiryLock] = useState(false);

  const [cart, setCart] = useState<CartLine[]>(() => {
    try {
      const saved = sessionStorage.getItem('pos_checkout_cart_v1');
      if (!saved) return [];
      const parsed = JSON.parse(saved);
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  });

  useEffect(() => {
    try {
      sessionStorage.setItem('pos_checkout_cart_v1', JSON.stringify(cart));
    } catch {
      // Bỏ qua lỗi tràn sessionStorage
    }
  }, [cart]);

  const [error, setError] = useState<string | null>(null);
  const [completedReceipt, setCompletedReceipt] = useState<CompletedReceiptState | null>(null);
  const [quickOpenShiftModal, setQuickOpenShiftModal] = useState(false);

  const customerId = matchedCustomer?.id ?? 0;

  const { data: discountStrategies = [] } = useQuery({
    queryKey: ['pos-discount-strategies'],
    queryFn: async () => {
      try {
        return await apiGet<DiscountStrategyOptionDto[]>('/api/sales/discount-strategies');
      } catch {
        return [];
      }
    },
  });

  const staticStrategies = useMemo(
    () => discountStrategies.filter((s) => !s.code.toUpperCase().startsWith('KM:')),
    [discountStrategies]
  );

  const strategyCode = useMemo(() => {
    if (discountMode === 'policy') return selectedPolicyCode || 'NONE';
    if (discountMode === 'promo') return appliedPromo?.promotionCode ? `KM:${appliedPromo.promotionCode}` : 'NONE';
    return 'NONE';
  }, [discountMode, selectedPolicyCode, appliedPromo]);

  const { data: currentShiftData, isLoading: loadingShift } = useQuery({
    queryKey: ['current-shift'],
    queryFn: () => apiGet<CurrentWorkShiftResponse>('/api/shifts/current'),
  });

  const hasOpenShift = Boolean(currentShiftData?.hasOpenShift && currentShiftData.shift);
  const activeShift = currentShiftData?.shift ?? null;

  const { data: drugs = [] } = useQuery({
    queryKey: ['pos-drugs'],
    queryFn: () => apiGet<DrugDto[]>('/api/catalog/drugs'),
  });

  const { data: unitConversionsByDrug = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => apiGet<Record<number, DrugUnitConversionDto[]>>('/api/catalog/drugs/units'),
  });

  const { data: salesRules } = useQuery({
    queryKey: ['pos-sales-rules'],
    queryFn: () => apiGet<SalesPricingTaxRulesDto>('/api/sales/sales-rules'),
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);

  const filteredDrugs = useMemo(() => {
    const q = drugSearch.trim().toLowerCase();
    if (!q) return drugs.slice(0, 12);
    return drugs
      .filter((d) =>
        d.drugCode.toLowerCase().includes(q) ||
        (d.barcode ? d.barcode.toLowerCase().includes(q) : false) ||
        d.drugName.toLowerCase().includes(q) ||
        d.activeIngredient.toLowerCase().includes(q))
      .slice(0, 12);
  }, [drugs, drugSearch]);

  const subtotal = useMemo(() => cart.reduce((s, l) => s + l.quantity * l.unitPrice, 0), [cart]);

  const { data: effectivePromotions = [] } = useQuery({
    queryKey: ['pos-effective-promotions'],
    queryFn: async () => {
      try { return await apiGet<PromotionDto[]>('/api/promotions/effective'); }
      catch { return []; }
    },
  });

  useEffect(() => {
    if (discountMode !== 'promo' || manualPromoOverride) return;
    if (subtotal <= 0) {
      if (appliedPromo) { setAppliedPromo(null); setPromoCodeInput(''); }
      return;
    }

    let bestPromo: PromotionDto | null = null;
    let bestDiscount = 0;

    for (const p of effectivePromotions) {
      if (!p.isActive || subtotal < p.minOrderAmount) continue;
      const isPercent = p.discountType === 'Percentage' || p.discountType === 1;
      let est = isPercent ? Math.round((subtotal * p.discountValue) / 100) : Math.round(p.discountValue);
      if (isPercent && p.maxDiscountAmount != null && p.maxDiscountAmount > 0) est = Math.min(est, p.maxDiscountAmount);
      est = Math.min(subtotal, Math.max(0, est));
      if (est > bestDiscount) { bestDiscount = est; bestPromo = p; }
    }

    if (bestPromo?.promotionCode !== appliedPromo?.promotionCode) {
      setAppliedPromo(bestPromo);
      setPromoCodeInput(bestPromo?.promotionCode ?? '');
      setPromoError(null);
    }
  }, [discountMode, manualPromoOverride, subtotal, effectivePromotions, appliedPromo]);

  const previewItems = useMemo(() => cart.map((c) => ({ drugId: c.drugId, quantity: c.quantity })), [cart]);

  const { data: discountPreview } = useQuery({
    queryKey: ['pos-preview-discount', subtotal, strategyCode, customerId, previewItems],
    queryFn: () => apiPost<DiscountPreviewDto>('/api/sales/preview-discount', {
      subtotal, strategyCode, customerId: customerId > 0 ? customerId : null, items: previewItems,
    }),
    enabled: subtotal > 0,
  });

  const effectivePointValue = salesRules?.loyaltyPointRedemptionValue ?? 1000;
  const effectiveMaxRedeemPercent = salesRules?.maxLoyaltyRedeemPercent ?? 50;
  const effectiveEarnPerPoint = salesRules?.loyaltyEarnAmountPerPoint ?? 10000;

  const maxRedeemableAmount = useMemo(() => Math.floor((subtotal * effectiveMaxRedeemPercent) / 100), [subtotal, effectiveMaxRedeemPercent]);
  const maxRedeemablePoints = useMemo(() => {
    if (!matchedCustomer || subtotal <= 0 || effectivePointValue <= 0) return 0;
    return Math.max(0, Math.min(matchedCustomer.loyaltyPoints, Math.floor(maxRedeemableAmount / effectivePointValue)));
  }, [matchedCustomer, subtotal, maxRedeemableAmount, effectivePointValue]);

  const parsedRedeemPoints = useMemo(() => {
    if (discountMode !== 'points' || !matchedCustomer) return 0;
    return Math.max(0, Math.min(Math.floor(Number(redeemPointsInput) || 0), maxRedeemablePoints));
  }, [discountMode, matchedCustomer, redeemPointsInput, maxRedeemablePoints]);

  const discountAmount = useMemo(() => {
    if (subtotal <= 0) return 0;
    return discountMode === 'points' ? parsedRedeemPoints * effectivePointValue : (discountPreview?.discountAmount ?? 0);
  }, [subtotal, discountMode, parsedRedeemPoints, effectivePointValue, discountPreview]);

  const finalTotal = Math.max(0, subtotal - discountAmount);
  const estimatedPoints = subtotal > 0 && customerId > 0
    ? (discountMode !== 'points' ? (discountPreview?.estimatedPoints ?? 0) : Math.floor(finalTotal / effectiveEarnPerPoint))
    : 0;

  const includedVatAmount = useMemo(() => {
    if (subtotal <= 0 || finalTotal <= 0) return 0;
    const drugVat = salesRules?.drugVatRatePercent ?? 5;
    const discountRatio = finalTotal / subtotal;
    return cart.reduce((sum, line) => {
      const linePayable = line.quantity * line.unitPrice * discountRatio;
      return sum + (linePayable * drugVat) / (100 + drugVat);
    }, 0);
  }, [cart, subtotal, finalTotal, salesRules]);

  const { data: inlineVietQr, isLoading: loadingInlineQr, error: inlineQrError } = useQuery({
    queryKey: ['pos-inline-vietqr', invoiceCode.trim(), Math.round(finalTotal)],
    queryFn: () => apiPost<VietQrPayloadDto>('/api/vietqr/generate', { invoiceCode: invoiceCode.trim(), amount: Math.round(finalTotal) }),
    enabled: paymentMethod === 'BankTransfer' && Boolean(invoiceCode.trim()) && finalTotal > 0,
    retry: false,
  });

  const copyText = async (value: string, label: string) => {
    try { await navigator.clipboard.writeText(value); toast.success(`Đã sao chép ${label}.`); }
    catch { toast.error('Không thể sao chép vào clipboard.'); }
  };

  const addDrugToCart = (d: DrugDto) => {
    setError(null);
    const existing = cart.find((l) => l.drugId === d.drugId);
    if (d.totalAvailableStock <= 0) {
      toast.warning(`Thuốc "${d.drugName}" đã hết tồn kho khả dụng.`);
      return;
    }
    if (existing) {
      const rate = existing.conversionRate ?? 1;
      const maxQty = Math.max(1, Math.floor(d.totalAvailableStock / rate));
      if (existing.quantity >= maxQty) {
        toast.warning(`Thuốc "${d.drugName}" đã đạt tối đa tồn kho (${maxQty} ${existing.unit}).`);
        return;
      }
      setCart((prev) =>
        prev.map((l) =>
          l.drugId === d.drugId ? { ...l, quantity: Math.min(l.quantity + 1, maxQty) } : l
        )
      );
      return;
    }
    setCart((prev) => [
      ...prev,
      {
        drugId: d.drugId,
        drugCode: d.drugCode,
        drugName: d.drugName,
        activeIngredient: d.activeIngredient,
        unit: d.unit,
        unitPrice: d.listPrice,
        quantity: 1,
        maxStock: d.totalAvailableStock,
      },
    ]);
  };

  const clearCustomerSelection = () => {
    setPhoneInput(''); setMatchedCustomer(null); setPhoneLookupStatus('idle'); setPhoneLookupError(null); setNewCustomerName('');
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
      const found = await apiGet<CustomerDto>(`/api/customers/by-phone?phone=${encodeURIComponent(trimmed)}`);
      setMatchedCustomer(found); setPhoneLookupStatus('found'); setNewCustomerName('');
    } catch (e) {
      setMatchedCustomer(null);
      if (e instanceof ApiError && e.status === 404) { setPhoneLookupStatus('not_found'); setPhoneLookupError(null); }
      else { setPhoneLookupStatus('error'); setPhoneLookupError(e instanceof Error ? e.message : 'Không thể tra cứu số điện thoại.'); }
    }
  };

  const quickCreateCustomer = async (): Promise<CustomerDto> => {
    const trimmedPhone = phoneInput.trim();
    const trimmedName = newCustomerName.trim();
    if (!trimmedPhone) throw new Error('Vui lòng nhập số điện thoại.');
    if (!trimmedName) throw new Error('Vui lòng nhập họ tên khách hàng mới.');
    setCreatingCustomer(true); setPhoneLookupError(null);
    try {
      const created = await apiPost<CustomerDto>('/api/customers/quick', { phoneNumber: trimmedPhone, fullName: trimmedName });
      setMatchedCustomer(created); setPhoneLookupStatus('found'); setNewCustomerName('');
      toast.success(`Đã tạo khách hàng mới: ${created.fullName} (${created.customerCode})`);
      return created;
    } catch (e) {
      setPhoneLookupError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tạo khách hàng mới.');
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
      const promo = await apiGet<PromotionDto>(`/api/promotions/by-code?code=${encodeURIComponent(code)}`);
      if (!promo.isActive) { setAppliedPromo(null); setPromoError(`Mã giảm giá '${promo.promotionCode}' đang tạm khóa.`); return; }
      const today = toIsoDateInput(new Date());
      if (today < promo.startDate.slice(0, 10) || today > promo.endDate.slice(0, 10)) {
        setAppliedPromo(null); setPromoError(`Mã giảm giá '${promo.promotionCode}' đã hết hạn hoặc chưa đến ngày áp dụng.`); return;
      }
      if (subtotal > 0 && subtotal < promo.minOrderAmount) {
        setAppliedPromo(null); setPromoError(`Mã '${promo.promotionCode}' yêu cầu đơn tối thiểu ${formatVnd(promo.minOrderAmount)}.`); return;
      }
      setPromoCodeInput(promo.promotionCode); setAppliedPromo(promo);
      toast.success(`Đã áp dụng mã giảm giá ${promo.promotionCode} — ${promo.programName}`);
    } catch (e) {
      setAppliedPromo(null);
      setPromoError(e instanceof ApiError && e.status === 404 ? `Không tìm thấy mã giảm giá '${code}'.` : (e instanceof Error ? e.message : 'Không thể kiểm tra mã giảm giá.'));
    } finally { setCheckingPromo(false); }
  };

  const checkoutMutation = useMutation({
    mutationFn: async (): Promise<CompletedReceiptState> => {
      if (!invoiceCode.trim()) throw new Error('Mã hóa đơn không được để trống.');
      if (cart.length === 0) throw new Error('Giỏ hàng đang trống.');
      let resolvedCustomer = matchedCustomer;
      if (!resolvedCustomer && phoneInput.trim()) {
        if (phoneLookupStatus === 'not_found') resolvedCustomer = await quickCreateCustomer();
        else throw new Error('Vui lòng tra cứu số điện thoại khách hàng trước khi thanh toán.');
      }
      const customerName = resolvedCustomer?.fullName || 'Khách lẻ';
      const customerPhone = resolvedCustomer?.phoneNumber || undefined;
      const result = await apiPost<CompleteSaleResultDto>('/api/sales/invoices', {
        invoiceCode: invoiceCode.trim(),
        items: cart.map((c) => {
          const drugListPrice = drugMap.get(c.drugId)?.listPrice;
          return {
            drugId: c.drugId, quantity: c.quantity, unitConversionId: c.unitConversionId ?? null, conversionRate: c.conversionRate ?? 1,
            overrideUnitPrice: c.unitConversionId || (drugListPrice !== undefined && c.unitPrice !== drugListPrice) ? c.unitPrice : null,
          };
        }),
        customerId: resolvedCustomer ? resolvedCustomer.id : null,
        discountStrategyCode: strategyCode, paymentMethod, notes: notes.trim() || null,
        overrideNearExpiryLock: isAdmin && overrideNearExpiryLock,
        redeemedPoints: discountMode === 'points' ? parsedRedeemPoints : 0, manualDiscountAmount: 0,
      });
      return { result, customerName, customerPhone };
    },
    onSuccess: (payload) => {
      toast.success(`Thanh toán thành công hóa đơn ${payload.result.invoice.invoiceCode}!`);
      setCompletedReceipt(payload);
      setCart([]);
      setNotes('');
      setDiscountMode('promo');
      setSelectedPolicyCode('NONE');
      setRedeemPointsInput('');
      setManualPromoOverride(false);
      clearCustomerSelection();
      clearPromoCode(false);
      setInvoiceCode(`HD-${Date.now().toString().slice(-6)}`);
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      refreshNow();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi thanh toán.'),
  });

  return {
    isAdmin, pharmacyProfile, inventoryRules, navigate,
    drugSearch, setDrugSearch, invoiceCode,
    phoneInput, setPhoneInput, matchedCustomer, setMatchedCustomer, phoneLookupStatus, setPhoneLookupStatus,
    phoneLookupError, newCustomerName, setNewCustomerName, creatingCustomer,
    discountMode, setDiscountMode, staticStrategies, selectedPolicyCode, setSelectedPolicyCode,
    redeemPointsInput, setRedeemPointsInput,
    promoCodeInput, setPromoCodeInput, appliedPromo, manualPromoOverride, setManualPromoOverride, promoError, checkingPromo,
    effectivePromotionsCount: effectivePromotions.length,
    paymentMethod, setPaymentMethod, overrideNearExpiryLock, setOverrideNearExpiryLock,
    cart, setCart, error, setError,
    completedReceipt, setCompletedReceipt, quickOpenShiftModal, setQuickOpenShiftModal,
    loadingShift, hasOpenShift, activeShift, drugs, unitConversionsByDrug, salesRules,
    drugMap, filteredDrugs,
    subtotal, effectivePointValue, effectiveMaxRedeemPercent, maxRedeemablePoints, parsedRedeemPoints,
    discountAmount, finalTotal, estimatedPoints, includedVatAmount,
    inlineVietQr, loadingInlineQr, inlineQrError,
    copyText, addDrugToCart, clearCustomerSelection, lookupCustomerByPhone,
    quickCreateCustomer, clearPromoCode, applyPromoCode, checkoutMutation,
  };
}
