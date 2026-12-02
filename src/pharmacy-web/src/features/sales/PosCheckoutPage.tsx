import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocation, useNavigate } from 'react-router-dom';
import {
  AlertOctagon,
  AlertTriangle,
  Ban,
  CheckCircle2,
  Copy,
  Maximize2,
  Minus,
  PlayCircle,
  Plus,
  Printer,
  QrCode,
  ScanBarcode,
  Search,
  Settings,
  Sparkles,
  Tag,
  Trash2,
  UserPlus,
  Wallet,
  X,
} from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { usePharmacyProfile } from '../system/usePharmacyProfile';
import { usePrintSettings } from '../system/usePrintSettings';
import { printPharmacyReceipt, type PrintableReceiptPayload } from './printPharmacyReceipt';
import { KiotVietReceiptPreview } from './KiotVietReceiptPreview';
import { formatMultiLevelStock, useInventoryRules, type DrugUnitConversionDto } from '../inventory/useInventoryRules';
import {
  addDays,
  formatDateTime,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateDocumentStatus,
  translatePaymentMethod,
  type CustomerTier,
  type DocumentStatus,
  type PaymentMethod,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { cn } from '../../lib/cn';
import { VietQrPaymentModal, type VietQrPayloadDto } from './VietQrPaymentModal';
import { PrescriptionScannerModal, type ScannedCartItem } from './PrescriptionScannerModal';
import { BarcodeScannerPanel } from './BarcodeScannerPanel';
import type { CurrentWorkShiftResponse, WorkShiftDetailDto } from './ShiftManagementPage';

interface DrugDto {
  drugId: number;
  drugCode: string;
  drugGroupId?: number;
  barcode: string | null;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
}

interface SalesPricingTaxRulesDto {
  rxProfitMarginPercent: number;
  otcProfitMarginPercent: number;
  supplementProfitMarginPercent: number;
  cosmeticProfitMarginPercent: number;
  allowStaffManualDiscount: boolean;
  drugVatRatePercent: number;
  medicalSupplyCosmeticVatRatePercent: number;
  returnWindowDays: number;
  requireOriginalInvoiceForReturn: boolean;
  loyaltyEarnAmountPerPoint: number;
  loyaltyPointRedemptionValue: number;
  maxLoyaltyRedeemPercent: number;
}

interface DrugCategoryDto {
  id: number;
  groupCode: string;
  groupName: string;
  isActive: boolean;
}

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  memberTier: CustomerTier;
  loyaltyPoints: number;
  isActive: boolean;
  allergyNotes?: string | null;
  citizenId?: string | null;
  healthInsuranceNumber?: string | null;
  currentDebt?: number;
}

interface PromotionDto {
  id: number;
  promotionCode: string;
  programName: string;
  discountType: 'Percentage' | 'FixedAmount' | number;
  discountValue: number;
  maxDiscountAmount: number | null;
  minOrderAmount: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
}

interface DiscountPreviewDto {
  strategyCode: string;
  strategyDisplayName: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  estimatedPoints: number;
}

interface InvoiceDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  paymentMethod: PaymentMethod;
  status: DocumentStatus;
  notes: string | null;
  items: {
    drugId: number;
    batchId: number;
    quantity: number;
    historicalUnitPrice: number;
    historicalCostPrice: number;
  }[];
}

interface CompleteSaleResultDto {
  invoice: InvoiceDto;
  pointsEarned: number;
  previousTier: CustomerTier | null;
  currentTier: CustomerTier | null;
}

interface CartLine {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  baseUnit?: string;
  unitConversionId?: number | null;
  conversionRate?: number;
  unitPrice: number;
  basePrice?: number;
  quantity: number;
  maxStock: number;
}

interface ExchangeLocationState {
  exchangeCustomerId?: number | null;
  exchangeNote?: string;
  replacementDrugId?: number | null;
  replacementQuantity?: number;
  prefillCustomerId?: number | null;
}


export function PosCheckoutPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const { refreshNow } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { settings: printSettings } = usePrintSettings();
  const { rules: inventoryRules } = useInventoryRules();
  const qc = useQueryClient();
  const location = useLocation();
  const navigate = useNavigate();

  const [tab] = useState<'pos' | 'history'>('pos');
  const [addMode, setAddMode] = useState<'barcode' | 'search' | 'ai'>('search');
  const [drugSearch, setDrugSearch] = useState('');
  const [invoiceCode, setInvoiceCode] = useState(`HD-${Date.now().toString().slice(-6)}`);

  // Phone-based customer lookup & quick registration
  const [phoneInput, setPhoneInput] = useState('');
  const [matchedCustomer, setMatchedCustomer] = useState<CustomerDto | null>(null);
  const [phoneLookupStatus, setPhoneLookupStatus] = useState<'idle' | 'searching' | 'found' | 'not_found' | 'error'>('idle');
  const [phoneLookupError, setPhoneLookupError] = useState<string | null>(null);
  const [newCustomerName, setNewCustomerName] = useState('');
  const [creatingCustomer, setCreatingCustomer] = useState(false);

  // Direct promo code input & exclusive discount mode
  const [discountMode, setDiscountMode] = useState<'strategy' | 'points'>('strategy');
  const [redeemPointsInput, setRedeemPointsInput] = useState('');
  const [promoCodeInput, setPromoCodeInput] = useState('');
  const [appliedPromo, setAppliedPromo] = useState<PromotionDto | null>(null);
  const [manualPromoOverride, setManualPromoOverride] = useState(false);
  const [promoError, setPromoError] = useState<string | null>(null);
  const [checkingPromo, setCheckingPromo] = useState(false);

  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [notes, setNotes] = useState('');
  const [overrideNearExpiryLock, setOverrideNearExpiryLock] = useState(false);
  const selectedPriceBookId = 0;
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
      // ignore storage quota errors
    }
  }, [cart]);
  const [error, setError] = useState<string | null>(null);
  const [qrModalOpen, setQrModalOpen] = useState(false);
  const [scannerOpen, setScannerOpen] = useState(false);
  const [completedReceipt, setCompletedReceipt] = useState<CompleteSaleResultDto | null>(null);
  const [quickOpenShiftModal, setQuickOpenShiftModal] = useState(false);
  const [quickOpeningCash, setQuickOpeningCash] = useState('0');
  const [quickOpenNotes, setQuickOpenNotes] = useState('');
  const [quickOpenError, setQuickOpenError] = useState<string | null>(null);

  const customerId = matchedCustomer?.id ?? 0;

  const strategyCode = useMemo(() => {
    const promoCode = appliedPromo?.promotionCode;
    if (promoCode) return `KM:${promoCode}`;
    return 'NONE';
  }, [appliedPromo]);

  const { data: currentShiftData, isLoading: loadingShift } = useQuery({
    queryKey: ['current-shift'],
    queryFn: () => apiGet<CurrentWorkShiftResponse>('/api/shifts/current'),
  });

  const todayIso = toIsoDateInput(new Date());
  const { data: todayClosedShifts = [] } = useQuery({
    queryKey: ['shifts-closed-today', todayIso],
    queryFn: () =>
      apiGet<WorkShiftDetailDto[]>(
        `/api/shifts?fromDate=${todayIso}&toDate=${todayIso}&status=Closed`
      ),
    enabled: quickOpenShiftModal,
  });

  const latestClosedShiftToday = useMemo(() => {
    if (todayClosedShifts.length === 0) return null;
    return todayClosedShifts[0];
  }, [todayClosedShifts]);

  useEffect(() => {
    if (
      quickOpenShiftModal &&
      latestClosedShiftToday &&
      latestClosedShiftToday.actualClosingCash !== null
    ) {
      setQuickOpeningCash(String(latestClosedShiftToday.actualClosingCash));
    }
  }, [quickOpenShiftModal, latestClosedShiftToday]);

  const quickShiftHandoverDiff = useMemo(() => {
    if (!latestClosedShiftToday || latestClosedShiftToday.actualClosingCash === null) {
      return null;
    }
    const val = Number(quickOpeningCash);
    if (Number.isNaN(val) || val === latestClosedShiftToday.actualClosingCash) {
      return null;
    }
    return val - latestClosedShiftToday.actualClosingCash;
  }, [latestClosedShiftToday, quickOpeningCash]);

  const hasOpenShift = Boolean(currentShiftData?.hasOpenShift && currentShiftData.shift);
  const activeShift = currentShiftData?.shift ?? null;

  const quickOpenShiftMutation = useMutation({
    mutationFn: () =>
      apiPost<WorkShiftDetailDto>('/api/shifts/open', {
        openingCash: Number(quickOpeningCash) || 0,
        openNotes: quickOpenNotes.trim() || null,
      }),
    onSuccess: (opened) => {
      toast.success(`Đã mở ca ${opened.shiftCode} thành công.`);
      setQuickOpenShiftModal(false);
      setQuickOpeningCash('0');
      setQuickOpenNotes('');
      setQuickOpenError(null);
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['shifts-history'] });
    },
    onError: (e) => {
      setQuickOpenError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể mở ca làm việc.');
    },
  });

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

  const { data: drugCategories = [] } = useQuery({
    queryKey: ['pos-drug-categories'],
    queryFn: () => apiGet<DrugCategoryDto[]>('/api/catalog/categories'),
  });

  const { data: invoices = [], isLoading: loadingInvoices } = useQuery({
    queryKey: ['pos-invoices'],
    queryFn: () => {
      const from = toIsoDateInput(addDays(new Date(), -90));
      const to = toIsoDateInput(new Date());
      return apiGet<InvoiceDto[]>(`/api/sales/invoices?fromDate=${from}&toDate=${to}`);
    },
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);

  // Apply prefill state if navigated from ReturnExchangePage
  useEffect(() => {
    const state = location.state as ExchangeLocationState | null;
    if (!state || drugs.length === 0) return;

    const targetCustomerId = state.exchangeCustomerId || state.prefillCustomerId;
    if (targetCustomerId && targetCustomerId > 0) {
      apiGet<CustomerDto>(`/api/customers/${targetCustomerId}`)
        .then((c) => {
          setMatchedCustomer(c);
          setPhoneInput(c.phoneNumber || '');
          setPhoneLookupStatus('found');
          setPhoneLookupError(null);
        })
        .catch(() => {
          // Bỏ qua nếu không tải được khách hàng prefill
        });
    }
    if (state.exchangeNote) setNotes(state.exchangeNote);
    if (state.replacementDrugId) {
      const d = drugMap.get(state.replacementDrugId);
      if (d) {
        setCart([
          {
            drugId: d.drugId,
            drugCode: d.drugCode,
            drugName: d.drugName,
            activeIngredient: d.activeIngredient,
            unit: d.unit,
            unitPrice: d.listPrice,
            quantity: Math.max(1, state.replacementQuantity || 1),
            maxStock: d.totalAvailableStock,
          },
        ]);
      }
    }
    window.history.replaceState({}, document.title);
  }, [location.state, drugs.length, drugMap]);

  const filteredDrugs = useMemo(() => {
    const q = drugSearch.trim().toLowerCase();
    if (!q) return drugs.slice(0, 12);
    return drugs
      .filter(
        (d) =>
          d.drugCode.toLowerCase().includes(q) ||
          (d.barcode ? d.barcode.toLowerCase().includes(q) : false) ||
          d.drugName.toLowerCase().includes(q) ||
          d.activeIngredient.toLowerCase().includes(q)
      )
      .slice(0, 12);
  }, [drugs, drugSearch]);

  const cartQuantities = useMemo(
    () => new Map(cart.map((c) => [c.drugId, c.quantity])),
    [cart]
  );

  const subtotal = useMemo(() => cart.reduce((s, l) => s + l.quantity * l.unitPrice, 0), [cart]);

  const uniqueCartDrugIds = useMemo(
    () => Array.from(new Set(cart.map((c) => c.drugId))),
    [cart]
  );

  const { data: resolvedPriceMap } = useQuery({
    queryKey: ['pos-price-book-resolve', selectedPriceBookId, uniqueCartDrugIds],
    queryFn: async () => {
      try {
        const res = await apiGet<
          Record<string, number> | { drugId: number; unitPrice?: number; sellingPrice?: number; price?: number }[]
        >(`/api/price-books/${selectedPriceBookId}/resolve-prices`);
        const map: Record<number, number> = {};
        if (Array.isArray(res)) {
          for (const item of res) {
            const p = item.unitPrice ?? item.sellingPrice ?? item.price;
            if (typeof p === 'number') map[item.drugId] = p;
          }
        } else if (res && typeof res === 'object') {
          for (const [k, v] of Object.entries(res)) {
            if (typeof v === 'number') map[Number(k)] = v;
          }
        }
        return map;
      } catch {
        return {};
      }
    },
    enabled: selectedPriceBookId > 0 && uniqueCartDrugIds.length > 0,
    retry: false,
  });

  useEffect(() => {
    setCart((prev) =>
      prev.map((line) => {
        const fallbackBase = line.basePrice ?? drugMap.get(line.drugId)?.listPrice ?? line.unitPrice;
        const customBasePrice =
          selectedPriceBookId > 0 && resolvedPriceMap?.[line.drugId] !== undefined
            ? resolvedPriceMap[line.drugId]
            : fallbackBase;
        return line.unitPrice === customBasePrice && line.basePrice === fallbackBase
          ? line
          : { ...line, basePrice: fallbackBase, unitPrice: customBasePrice };
      })
    );
  }, [selectedPriceBookId, resolvedPriceMap, drugMap]);

  const { data: effectivePromotions = [] } = useQuery({
    queryKey: ['pos-effective-promotions'],
    queryFn: async () => {
      try {
        return await apiGet<PromotionDto[]>('/api/promotions/effective');
      } catch {
        return [];
      }
    },
  });

  useEffect(() => {
    if (discountMode !== 'strategy' || manualPromoOverride) return;
    if (subtotal <= 0) {
      if (appliedPromo) {
        setAppliedPromo(null);
        setPromoCodeInput('');
      }
      return;
    }

    let bestPromo: PromotionDto | null = null;
    let bestDiscount = 0;

    for (const p of effectivePromotions) {
      if (!p.isActive || subtotal < p.minOrderAmount) continue;
      const isPercent = p.discountType === 'Percentage' || p.discountType === 1;
      let est = isPercent ? Math.round((subtotal * p.discountValue) / 100) : Math.round(p.discountValue);
      if (isPercent && p.maxDiscountAmount != null && p.maxDiscountAmount > 0) {
        est = Math.min(est, p.maxDiscountAmount);
      }
      est = Math.min(subtotal, Math.max(0, est));
      if (est > bestDiscount) {
        bestDiscount = est;
        bestPromo = p;
      }
    }

    if (bestPromo?.promotionCode !== appliedPromo?.promotionCode) {
      setAppliedPromo(bestPromo);
      setPromoCodeInput(bestPromo?.promotionCode ?? '');
      setPromoError(null);
    }
  }, [discountMode, manualPromoOverride, subtotal, effectivePromotions, appliedPromo]);

  const previewItems = useMemo(
    () => cart.map((c) => ({ drugId: c.drugId, quantity: c.quantity })),
    [cart]
  );

  // Live Discount Preview
  const { data: discountPreview } = useQuery({
    queryKey: ['pos-preview-discount', subtotal, strategyCode, customerId, previewItems],
    queryFn: () =>
      apiPost<DiscountPreviewDto>('/api/sales/preview-discount', {
        subtotal,
        strategyCode,
        customerId: customerId > 0 ? customerId : null,
        items: previewItems,
      }),
    enabled: subtotal > 0,
  });

  const effectivePointValue = salesRules?.loyaltyPointRedemptionValue ?? 1000;
  const effectiveMaxRedeemPercent = salesRules?.maxLoyaltyRedeemPercent ?? 50;
  const effectiveEarnPerPoint = salesRules?.loyaltyEarnAmountPerPoint ?? 10000;

  const maxRedeemableAmount = useMemo(
    () => Math.floor((subtotal * effectiveMaxRedeemPercent) / 100),
    [subtotal, effectiveMaxRedeemPercent]
  );

  const maxRedeemablePoints = useMemo(() => {
    if (!matchedCustomer || subtotal <= 0 || effectivePointValue <= 0) return 0;
    const byCap = Math.floor(maxRedeemableAmount / effectivePointValue);
    return Math.max(0, Math.min(matchedCustomer.loyaltyPoints, byCap));
  }, [matchedCustomer, subtotal, maxRedeemableAmount, effectivePointValue]);

  const parsedRedeemPoints = useMemo(() => {
    if (discountMode !== 'points' || !matchedCustomer) return 0;
    const raw = Math.floor(Number(redeemPointsInput) || 0);
    return Math.max(0, Math.min(raw, maxRedeemablePoints));
  }, [discountMode, matchedCustomer, redeemPointsInput, maxRedeemablePoints]);

  const discountAmount = useMemo(() => {
    if (subtotal <= 0) return 0;
    if (discountMode === 'points') return parsedRedeemPoints * effectivePointValue;
    return discountPreview?.discountAmount ?? 0;
  }, [subtotal, discountMode, parsedRedeemPoints, effectivePointValue, discountPreview]);

  const finalTotal = Math.max(0, subtotal - discountAmount);
  const estimatedPoints =
    subtotal > 0 && customerId > 0
      ? discountMode === 'strategy'
        ? (discountPreview?.estimatedPoints ?? 0)
        : Math.floor(finalTotal / effectiveEarnPerPoint)
      : 0;

  const medicalSupplyCategoryIds = useMemo(() => {
    const ids = new Set<number>();
    for (const cat of drugCategories) {
      const name = cat.groupName.toLowerCase();
      if (
        name.includes('vật tư') ||
        name.includes('thiết bị') ||
        name.includes('mỹ phẩm') ||
        name.includes('dụng cụ')
      ) {
        ids.add(cat.id);
      }
    }
    return ids;
  }, [drugCategories]);

  const includedVatAmount = useMemo(() => {
    if (subtotal <= 0 || finalTotal <= 0) return 0;
    const drugVat = salesRules?.drugVatRatePercent ?? 5;
    const supplyVat = salesRules?.medicalSupplyCosmeticVatRatePercent ?? 8;
    const discountRatio = finalTotal / subtotal;
    return cart.reduce((sum, line) => {
      const drug = drugMap.get(line.drugId);
      const rate = drug?.drugGroupId && medicalSupplyCategoryIds.has(drug.drugGroupId) ? supplyVat : drugVat;
      const linePayable = line.quantity * line.unitPrice * discountRatio;
      return sum + (linePayable * rate) / (100 + rate);
    }, 0);
  }, [cart, subtotal, finalTotal, salesRules, drugMap, medicalSupplyCategoryIds]);

  const {
    data: inlineVietQr,
    isLoading: loadingInlineQr,
    error: inlineQrError,
  } = useQuery({
    queryKey: ['pos-inline-vietqr', invoiceCode.trim(), Math.round(finalTotal)],
    queryFn: () =>
      apiPost<VietQrPayloadDto>('/api/vietqr/generate', {
        invoiceCode: invoiceCode.trim(),
        amount: Math.round(finalTotal),
      }),
    enabled: paymentMethod === 'BankTransfer' && Boolean(invoiceCode.trim()) && finalTotal > 0,
    retry: false,
  });

  const copyText = async (value: string, label: string) => {
    try {
      await navigator.clipboard.writeText(value);
      toast.success(`Đã sao chép ${label}.`);
    } catch {
      toast.error('Không thể sao chép vào clipboard.');
    }
  };

  const addDrugToCart = (d: DrugDto) => {
    setError(null);
    const existing = cart.find((l) => l.drugId === d.drugId);
    if (d.totalAvailableStock <= 0) {
      toast.warning(`Thuốc "${d.drugName}" đã hết tồn kho khả dụng.`);
      return;
    }
    if (existing && existing.quantity >= d.totalAvailableStock) {
      toast.warning(`Thuốc "${d.drugName}" đã đạt tối đa tồn kho (${d.totalAvailableStock} ${d.unit}).`);
      return;
    }

    setCart((prev) => {
      const found = prev.find((l) => l.drugId === d.drugId);
      if (found) {
        return prev.map((l) =>
          l.drugId === d.drugId
            ? { ...l, quantity: Math.min(l.quantity + 1, d.totalAvailableStock) }
            : l
        );
      }
      return [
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
      ];
    });
  };

  const handleApplyScannedItems = (scannedItems: ScannedCartItem[], summaryNote?: string) => {
    setCart((prev) => {
      const next = [...prev];
      for (const item of scannedItems) {
        const idx = next.findIndex((c) => c.drugId === item.drug.drugId);
        if (idx >= 0) {
          const mergedQty = Math.min(next[idx].quantity + item.quantity, item.drug.totalAvailableStock);
          next[idx] = { ...next[idx], quantity: mergedQty };
        } else {
          next.push({
            drugId: item.drug.drugId,
            drugCode: item.drug.drugCode,
            drugName: item.drug.drugName,
            activeIngredient: item.drug.activeIngredient,
            unit: item.drug.unit,
            unitPrice: item.drug.listPrice,
            quantity: Math.min(item.quantity, item.drug.totalAvailableStock),
            maxStock: item.drug.totalAvailableStock,
          });
        }
      }
      return next;
    });

    if (summaryNote && !notes.trim()) {
      setNotes(summaryNote);
    }

    toast.success(`Đã nạp ${scannedItems.length} thuốc từ quét đơn AI/QR vào giỏ hàng.`);
  };

  const clearCustomerSelection = () => {
    setPhoneInput('');
    setMatchedCustomer(null);
    setPhoneLookupStatus('idle');
    setPhoneLookupError(null);
    setNewCustomerName('');
  };

  const lookupCustomerByPhone = async (rawPhone?: string) => {
    const trimmed = (rawPhone ?? phoneInput).trim();
    if (!trimmed) {
      clearCustomerSelection();
      return;
    }

    const digitCount = (trimmed.match(/\d/g) || []).length;
    if (!/^[0-9+\-\s]{8,15}$/.test(trimmed) || digitCount < 8 || digitCount > 15) {
      setMatchedCustomer(null);
      setPhoneLookupStatus('error');
      setPhoneLookupError('Số điện thoại không hợp lệ (cần 8–15 chữ số).');
      return;
    }

    setPhoneLookupStatus('searching');
    setPhoneLookupError(null);
    try {
      const found = await apiGet<CustomerDto>(`/api/customers/by-phone?phone=${encodeURIComponent(trimmed)}`);
      setMatchedCustomer(found);
      setPhoneLookupStatus('found');
      setNewCustomerName('');
    } catch (e) {
      if (e instanceof ApiError && e.status === 404) {
        setMatchedCustomer(null);
        setPhoneLookupStatus('not_found');
        setPhoneLookupError(null);
      } else {
        setMatchedCustomer(null);
        setPhoneLookupStatus('error');
        setPhoneLookupError(e instanceof Error ? e.message : 'Không thể tra cứu số điện thoại.');
      }
    }
  };

  const quickCreateCustomer = async (): Promise<CustomerDto> => {
    const trimmedPhone = phoneInput.trim();
    const trimmedName = newCustomerName.trim();
    if (!trimmedPhone) throw new Error('Vui lòng nhập số điện thoại.');
    if (!trimmedName) throw new Error('Vui lòng nhập họ tên khách hàng mới.');

    setCreatingCustomer(true);
    setPhoneLookupError(null);
    try {
      const created = await apiPost<CustomerDto>('/api/customers/quick', {
        phoneNumber: trimmedPhone,
        fullName: trimmedName,
      });
      setMatchedCustomer(created);
      setPhoneLookupStatus('found');
      setNewCustomerName('');
      toast.success(`Đã tạo khách hàng mới: ${created.fullName} (${created.customerCode})`);
      return created;
    } catch (e) {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tạo khách hàng mới.';
      setPhoneLookupError(msg);
      throw e;
    } finally {
      setCreatingCustomer(false);
    }
  };

  const clearPromoCode = (isManual = true) => {
    if (isManual) setManualPromoOverride(true);
    setPromoCodeInput('');
    setAppliedPromo(null);
    setPromoError(null);
  };

  const applyPromoCode = async () => {
    setManualPromoOverride(true);
    const code = promoCodeInput.trim().toUpperCase().replace(/^KM:/, '');
    if (!code) {
      clearPromoCode(true);
      return;
    }

    setCheckingPromo(true);
    setPromoError(null);
    try {
      const promo = await apiGet<PromotionDto>(`/api/promotions/by-code?code=${encodeURIComponent(code)}`);
      if (!promo.isActive) {
        setAppliedPromo(null);
        setPromoError(`Mã giảm giá '${promo.promotionCode}' đang tạm khóa.`);
        return;
      }

      const today = toIsoDateInput(new Date());
      const start = promo.startDate.slice(0, 10);
      const end = promo.endDate.slice(0, 10);
      if (today < start || today > end) {
        setAppliedPromo(null);
        setPromoError(`Mã giảm giá '${promo.promotionCode}' đã hết hạn hoặc chưa đến ngày áp dụng.`);
        return;
      }

      if (subtotal > 0 && subtotal < promo.minOrderAmount) {
        setAppliedPromo(null);
        setPromoError(`Mã '${promo.promotionCode}' yêu cầu đơn tối thiểu ${formatVnd(promo.minOrderAmount)}.`);
        return;
      }

      setPromoCodeInput(promo.promotionCode);
      setAppliedPromo(promo);
      toast.success(`Đã áp dụng mã giảm giá ${promo.promotionCode} — ${promo.programName}`);
    } catch (e) {
      setAppliedPromo(null);
      if (e instanceof ApiError && e.status === 404) {
        setPromoError(`Không tìm thấy mã giảm giá '${code}'.`);
      } else {
        setPromoError(e instanceof Error ? e.message : 'Không thể kiểm tra mã giảm giá.');
      }
    } finally {
      setCheckingPromo(false);
    }
  };

  const checkoutMutation = useMutation({
    mutationFn: async () => {
      if (!invoiceCode.trim()) throw new Error('Mã hóa đơn không được để trống.');
      if (cart.length === 0) throw new Error('Giỏ hàng đang trống.');

      let resolvedCustomer = matchedCustomer;
      if (!resolvedCustomer && phoneInput.trim()) {
        if (phoneLookupStatus === 'not_found') {
          resolvedCustomer = await quickCreateCustomer();
        } else {
          throw new Error('Vui lòng tra cứu số điện thoại khách hàng trước khi thanh toán.');
        }
      }

      const promoCode = appliedPromo?.promotionCode;
      const effectiveStrategyCode =
        discountMode !== 'strategy'
          ? 'NONE'
          : promoCode
            ? `KM:${promoCode}`
            : 'NONE';

      return apiPost<CompleteSaleResultDto>('/api/sales/invoices', {
        invoiceCode: invoiceCode.trim(),
        items: cart.map((c) => {
          const drugListPrice = drugMap.get(c.drugId)?.listPrice;
          return {
            drugId: c.drugId,
            quantity: c.quantity,
            unitConversionId: c.unitConversionId ?? null,
            conversionRate: c.conversionRate ?? 1,
            overrideUnitPrice:
              c.unitConversionId || (drugListPrice !== undefined && c.unitPrice !== drugListPrice)
                ? c.unitPrice
                : null,
          };
        }),
        customerId: resolvedCustomer ? resolvedCustomer.id : null,
        priceBookId: selectedPriceBookId > 0 ? selectedPriceBookId : null,
        discountStrategyCode: effectiveStrategyCode,
        paymentMethod,
        notes: notes.trim() || null,
        overrideNearExpiryLock: isAdmin && overrideNearExpiryLock,
        redeemedPoints: discountMode === 'points' ? parsedRedeemPoints : 0,
        manualDiscountAmount: 0,
      });
    },
    onSuccess: (res) => {
      toast.success(`Thanh toán thành công hóa đơn ${res.invoice.invoiceCode}!`);
      setQrModalOpen(false);
      setCompletedReceipt(res);
      setCart([]);
      setNotes('');
      setDiscountMode('strategy');
      setRedeemPointsInput('');
      setManualPromoOverride(false);
      clearCustomerSelection();
      clearPromoCode(false);
      setInvoiceCode(`HD-${Date.now().toString().slice(-6)}`);
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      refreshNow();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi thanh toán.'),
  });

  const cancelInvoiceMutation = useMutation({
    mutationFn: (id: number) => {
      const reason = window.prompt('Nhập lý do hủy hóa đơn (Admin ≤ 24h):');
      if (!reason || !reason.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost(`/api/sales/invoices/${id}/cancel`, { reason: reason.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy hóa đơn và hoàn tồn kho FEFO.');
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      refreshNow();
    },
    onError: (e) => {
      if (e instanceof Error && e.message === 'CANCELLED_PROMPT') return;
      toast.error(e instanceof ApiError ? e.message : 'Không thể hủy hóa đơn.');
    },
  });

  const historyCols: DataTableColumn<InvoiceDto>[] = [
    { key: 'code', header: 'Mã Hóa Đơn', render: (i) => <span className="font-mono-data font-bold text-primary">{i.invoiceCode}</span> },
    { key: 'date', header: 'Thời gian', render: (i) => <span className="font-mono-data text-xs">{formatDateTime(i.documentDate)}</span> },
    { key: 'pay', header: 'Thanh toán', render: (i) => <span className="text-xs">{translatePaymentMethod(i.paymentMethod)}</span> },
    { key: 'total', header: 'Tổng tiền', align: 'right', render: (i) => <span className="font-mono-data font-bold">{formatVnd(i.totalAmount)}</span> },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (i) => (
        <StatusBadge
          label={translateDocumentStatus(i.status)}
          tone={i.status === 'Completed' ? 'safe' : i.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (i) =>
        isAdmin && i.status === 'Completed' ? (
          <button
            type="button"
            onClick={() => cancelInvoiceMutation.mutate(i.id)}
            className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer"
          >
            <Ban className="w-3.5 h-3.5" /> Hủy 24h
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Bán thuốc</h2>
        </div>
      </div>

      {/* Shift Status Banner */}
      {!loadingShift && (
        hasOpenShift && activeShift ? (
          <div className="flex flex-wrap items-center justify-between gap-4 px-4 py-3 rounded-xl bg-emerald-50/80 border border-emerald-200 text-sm text-emerald-950">
            <div className="flex flex-wrap items-center gap-4 sm:gap-6">
              <div className="flex items-center gap-2 font-bold text-emerald-800">
                <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                <span>Ca đang mở</span>
              </div>
              <div className="flex flex-wrap items-center gap-4 sm:gap-6 text-xs sm:text-sm">
                <div>
                  <span className="text-emerald-700">Mã ca: </span>
                  <strong className="font-mono-data">{activeShift.shiftCode}</strong>
                </div>
                <div>
                  <span className="text-emerald-700">Người mở: </span>
                  <strong>{activeShift.openedByUserName}</strong>
                </div>
                <div>
                  <span className="text-emerald-700">Giờ mở: </span>
                  <strong className="font-mono-data">{formatDateTime(activeShift.openedAt)}</strong>
                </div>
              </div>
            </div>
            <button
              type="button"
              onClick={() => navigate('/shifts')}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-white border border-emerald-200 text-xs sm:text-sm font-semibold text-emerald-800 hover:bg-emerald-100/60 transition-colors cursor-pointer"
            >
              <Wallet className="w-4 h-4" /> Quản lý &amp; Giao ca
            </button>
          </div>
        ) : (
          <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-2.5 rounded-xl bg-amber-50 border border-amber-300 text-xs text-amber-900">
            <div className="flex items-center gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
              <span>
                <strong>Chưa có ca làm việc đang mở.</strong> Vui lòng mở ca thu ngân trước khi thanh toán hóa đơn POS.
              </span>
            </div>
            <button
              type="button"
              onClick={() => {
                setQuickOpenError(null);
                setQuickOpeningCash('0');
                setQuickOpenNotes('');
                setQuickOpenShiftModal(true);
              }}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-amber-600 hover:bg-amber-700 text-white font-bold cursor-pointer"
            >
              <PlayCircle className="w-3.5 h-3.5" /> Mở ca ngay
            </button>
          </div>
        )
      )}

      {tab === 'pos' ? (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          {/* Left: Drug Picker */}
          <div className="lg:col-span-7 space-y-4">
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 space-y-3">
              {/* 3 chế độ thêm sản phẩm vào hóa đơn */}
              <div className="grid grid-cols-3 gap-1.5 p-1 rounded-xl bg-surface-low border border-border-hairline">
                <button
                  type="button"
                  onClick={() => setAddMode('barcode')}
                  className={cn(
                    'h-9 px-2.5 rounded-lg text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-colors',
                    addMode === 'barcode'
                      ? 'bg-primary text-white shadow-xs'
                      : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-lowest/60'
                  )}
                >
                  <ScanBarcode className="w-4 h-4 shrink-0" />
                  <span className="truncate">Quét mã vạch</span>
                </button>
                <button
                  type="button"
                  onClick={() => setAddMode('search')}
                  className={cn(
                    'h-9 px-2.5 rounded-lg text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-colors',
                    addMode === 'search'
                      ? 'bg-primary text-white shadow-xs'
                      : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-lowest/60'
                  )}
                >
                  <Search className="w-4 h-4 shrink-0" />
                  <span className="truncate">Tra cứu</span>
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setAddMode('ai');
                    setScannerOpen(true);
                  }}
                  className={cn(
                    'h-9 px-2.5 rounded-lg text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-colors',
                    addMode === 'ai'
                      ? 'bg-gradient-to-r from-primary to-primary-container text-white shadow-xs'
                      : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-lowest/60'
                  )}
                >
                  <Sparkles className="w-4 h-4 shrink-0" />
                  <span className="truncate">AI đọc đơn</span>
                </button>
              </div>

              {addMode === 'barcode' && (
                <BarcodeScannerPanel
                  drugs={drugs}
                  cartQuantities={cartQuantities}
                  onAddDrug={addDrugToCart}
                />
              )}

              {addMode === 'search' && (
                <>
                  <div className="relative">
                    <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                    <input
                      type="text"
                      value={drugSearch}
                      onChange={(e) => setDrugSearch(e.target.value)}
                      placeholder="Tìm nhanh thuốc theo tên biệt dược, hoạt chất, mã thuốc hoặc mã vạch..."
                      className="w-full h-10 pl-9 pr-3.5 rounded-lg border border-input-border bg-surface-low/40 text-sm outline-none focus:border-primary focus:bg-surface-lowest"
                    />
                  </div>
                  <div className="grid grid-cols-1 gap-2 max-h-[480px] overflow-y-auto pr-1">
                    {filteredDrugs.map((d) => (
                      <button
                        key={d.drugId}
                        type="button"
                        disabled={d.totalAvailableStock <= 0}
                        onClick={() => addDrugToCart(d)}
                        className="p-2.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:bg-surface-low/50 text-left transition-colors flex items-center justify-between gap-2 cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
                      >
                        <div className="min-w-0">
                          <div className="flex items-center gap-1.5">
                            <span className="text-xs font-bold text-on-surface truncate">{d.drugName}</span>
                            {d.barcode && (
                              <span className="text-[10px] font-mono-data px-1.5 py-0.2 rounded bg-surface-low text-outline border border-border-hairline shrink-0">
                                {d.barcode}
                              </span>
                            )}
                          </div>
                          <div className="text-[11px] text-outline truncate">
                          {d.activeIngredient} • Tồn:{' '}
                          {formatMultiLevelStock(d.totalAvailableStock, d.unit, unitConversionsByDrug[d.drugId]) ??
                            `${formatNumber(d.totalAvailableStock)} ${d.unit}`}
                        </div>
                        </div>
                        <span className="font-mono-data text-xs font-bold text-primary shrink-0">{formatVnd(d.listPrice)}</span>
                      </button>
                    ))}
                  </div>
                </>
              )}

              {addMode === 'ai' && (
                <div className="rounded-xl border border-dashed border-primary/40 bg-primary/5 p-5 flex flex-col sm:flex-row items-center justify-between gap-3">
                  <div className="space-y-1 text-center sm:text-left">
                    <div className="text-sm font-bold text-on-surface flex items-center justify-center sm:justify-start gap-1.5">
                      <Sparkles className="w-4 h-4 text-primary" />
                      <span>Tích hợp AI đọc đơn thuốc bệnh viện</span>
                    </div>
                    <p className="text-xs text-outline">
                      Tải ảnh, dán ảnh (Ctrl+V) hoặc chụp đơn thuốc / mã QR bệnh viện để tự động đối chiếu thuốc vào giỏ hàng.
                    </p>
                  </div>
                  <button
                    type="button"
                    onClick={() => setScannerOpen(true)}
                    className="h-10 px-4 rounded-lg bg-gradient-to-r from-primary to-primary-container text-white text-xs font-semibold inline-flex items-center justify-center gap-1.5 shrink-0 shadow-sm hover:opacity-95 cursor-pointer"
                  >
                    <Sparkles className="w-4 h-4" />
                    <span>Mở trình quét đơn AI</span>
                  </button>
                </div>
              )}
            </div>
          </div>

          {/* Right: Cart & Billing Panel */}
          <div className="lg:col-span-5 space-y-4">
            {/* Cart Table */}
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
              <div className="px-4 py-3 border-b border-surface-container flex flex-wrap items-center justify-between gap-2">
                <h3 className="font-headline text-base font-bold">Giỏ hàng ({cart.length})</h3>
                <div className="flex items-center gap-2">
                  {cart.length > 0 && (
                    <button
                      type="button"
                      onClick={() => {
                        setCart([]);
                        setManualPromoOverride(false);
                      }}
                      className="text-xs text-error font-semibold hover:underline cursor-pointer"
                    >
                      Xóa giỏ
                    </button>
                  )}
                </div>
              </div>
              <div className="overflow-x-auto max-h-72 overflow-y-auto">
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-surface-low text-outline uppercase text-[10px] border-b border-border-hairline sticky top-0 z-10">
                      <th className="py-2.5 px-2.5">Thuốc</th>
                      <th className="py-2.5 px-2 text-right">Đơn giá</th>
                      <th className="py-2.5 px-2 text-center">Số lượng</th>
                      <th className="py-2.5 px-2.5 text-right">Thành tiền</th>
                      <th className="py-2.5 px-1.5" />
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {cart.length === 0 ? (
                      <tr>
                        <td colSpan={5} className="py-10 text-center text-outline">
                          Chọn thuốc từ danh sách bên trái để thêm vào giỏ hàng.
                        </td>
                      </tr>
                    ) : (
                      cart.map((c) => {
                        const conversions = unitConversionsByDrug[c.drugId] ?? [];
                        return (
                        <tr key={c.drugId}>
                          <td className="py-2.5 px-2.5">
                            <div className="font-semibold text-on-surface">{c.drugName}</div>
                            <div className="text-[10px] text-outline">
                              {c.activeIngredient} • Tồn:{' '}
                              {formatMultiLevelStock(c.maxStock, c.baseUnit || c.unit, conversions) ??
                                `${formatNumber(c.maxStock)} ${c.baseUnit || c.unit}`}
                            </div>
                            {conversions.length > 0 && (
                              <div className="mt-1 flex items-center gap-1.5">
                                <span className="text-[10px] text-outline">ĐVT:</span>
                                <select
                                  value={c.unitConversionId ?? ''}
                                  onChange={(e) => {
                                    const selectedId = e.target.value ? Number(e.target.value) : null;
                                    const oldRate = c.conversionRate ?? 1;
                                    const currentBaseQty = c.quantity * oldRate;
                                    const drugBasePrice = c.basePrice ?? drugMap.get(c.drugId)?.listPrice ?? c.unitPrice;
                                    const drugBaseUnit = c.baseUnit ?? drugMap.get(c.drugId)?.unit ?? c.unit;

                                    if (selectedId === null) {
                                      const nextQty = currentBaseQty <= c.maxStock ? currentBaseQty : 1;
                                      setCart((p) =>
                                        p.map((x) =>
                                          x.drugId === c.drugId
                                            ? {
                                                ...x,
                                                unit: drugBaseUnit,
                                                baseUnit: drugBaseUnit,
                                                unitConversionId: null,
                                                conversionRate: 1,
                                                unitPrice: drugBasePrice,
                                                quantity: nextQty,
                                              }
                                            : x
                                        )
                                      );
                                      return;
                                    }

                                    const conv = conversions.find((u) => u.id === selectedId);
                                    if (!conv) return;
                                    const newRate = Math.max(1, conv.conversionFactor);
                                    let nextQty = currentBaseQty % newRate === 0 ? currentBaseQty / newRate : 1;
                                    if (nextQty * newRate > c.maxStock) {
                                      if (newRate <= c.maxStock) {
                                        nextQty = 1;
                                      } else {
                                        toast.warning(
                                          `Tồn kho (${c.maxStock} ${drugBaseUnit}) không đủ cho 1 ${conv.unitName} (${newRate} ${drugBaseUnit}).`
                                        );
                                        return;
                                      }
                                    }

                                    setCart((p) =>
                                      p.map((x) =>
                                        x.drugId === c.drugId
                                          ? {
                                              ...x,
                                              unit: conv.unitName,
                                              baseUnit: drugBaseUnit,
                                              unitConversionId: conv.id,
                                              conversionRate: newRate,
                                              unitPrice: conv.sellingPrice,
                                              quantity: nextQty,
                                            }
                                          : x
                                      )
                                    );
                                  }}
                                  className="h-6 px-1.5 rounded border border-input-border bg-surface-lowest text-[11px] font-semibold text-primary cursor-pointer"
                                >
                                  <option value="">
                                    {c.baseUnit || drugMap.get(c.drugId)?.unit || c.unit} (×1 — {formatVnd(c.basePrice ?? drugMap.get(c.drugId)?.listPrice ?? c.unitPrice)})
                                  </option>
                                  {conversions
                                    .filter((u) => !u.isBaseUnit && u.conversionFactor > 1)
                                    .map((u) => (
                                      <option key={u.id} value={u.id}>
                                        {u.unitName} (×{u.conversionFactor} — {formatVnd(u.sellingPrice)})
                                      </option>
                                    ))}
                                </select>
                              </div>
                            )}
                          </td>
                          <td className="py-2.5 px-2 text-right font-mono-data whitespace-nowrap">{formatVnd(c.unitPrice)}</td>
                          <td className="py-2.5 px-2">
                            <div className="inline-flex items-center justify-center gap-1 w-full">
                              <button
                                type="button"
                                onClick={() =>
                                  setCart((p) =>
                                    p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: Math.max(1, x.quantity - 1) } : x))
                                  )
                                }
                                className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                              >
                                <Minus className="w-3 h-3" />
                              </button>
                              <input
                                type="number"
                                min={1}
                                value={c.quantity}
                                onChange={(e) => {
                                  const q = Math.max(1, Number(e.target.value));
                                  setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: q } : x)));
                                }}
                                className="w-10 h-6 text-center rounded border border-input-border font-mono-data font-bold"
                              />
                              <button
                                type="button"
                                onClick={() =>
                                  setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: x.quantity + 1 } : x)))
                                }
                                className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                              >
                                <Plus className="w-3 h-3" />
                              </button>
                            </div>
                          </td>
                          <td className="py-2.5 px-2.5 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                            {formatVnd(c.quantity * c.unitPrice)}
                          </td>
                          <td className="py-2.5 px-1.5 text-center">
                            <button
                              type="button"
                              onClick={() => setCart((p) => p.filter((x) => x.drugId !== c.drugId))}
                              className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </td>
                        </tr>
                        );
                      })
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            {/* Billing & Clinical Safety Panel */}
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 lg:sticky lg:top-20">
            <FormErrorBanner message={error} />

            {/* Patient Allergy Alert Banner (GPP) */}
            {matchedCustomer?.allergyNotes?.trim() && (
              <div className="p-3 rounded-xl border-2 border-rose-400 bg-error-container/80 text-on-error-container text-xs flex items-start gap-2.5 shadow-sm">
                <AlertOctagon className="w-5 h-5 shrink-0 mt-0.5 text-error" />
                <div>
                  <div className="font-bold uppercase tracking-wide text-[11px] text-error">
                    Cảnh báo dị ứng bệnh nhân ({matchedCustomer.fullName})
                  </div>
                  <div className="mt-0.5 font-semibold">{matchedCustomer.allergyNotes}</div>
                  <div className="mt-1 text-[11px] opacity-90">
                    Dược sĩ cần đối chiếu kỹ hoạt chất trước khi cấp phát thuốc.
                  </div>
                </div>
              </div>
            )}

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Phương thức thanh toán</label>
              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={() => setPaymentMethod('Cash')}
                  className={cn(
                    'h-10 px-3 rounded-lg border text-sm font-semibold transition-all cursor-pointer flex items-center justify-center',
                    paymentMethod === 'Cash'
                      ? 'border-primary bg-primary/10 text-primary shadow-sm'
                      : 'border-input-border bg-surface-lowest text-on-surface-variant hover:bg-surface-low'
                  )}
                >
                  Tiền mặt
                </button>
                <button
                  type="button"
                  onClick={() => setPaymentMethod('BankTransfer')}
                  className={cn(
                    'h-10 px-3 rounded-lg border text-sm font-semibold transition-all cursor-pointer flex items-center justify-center',
                    paymentMethod === 'BankTransfer'
                      ? 'border-primary bg-primary/10 text-primary shadow-sm'
                      : 'border-input-border bg-surface-lowest text-on-surface-variant hover:bg-surface-low'
                  )}
                >
                  Chuyển khoản
                </button>
              </div>
            </div>

            {/* Phone-based Customer Lookup & Quick Create */}
            <div className="space-y-2">
              <label className="block text-xs font-semibold text-on-surface">Số điện thoại</label>
              <div className="flex gap-1.5">
                <input
                  type="tel"
                  value={phoneInput}
                  onChange={(e) => {
                    const val = e.target.value;
                    setPhoneInput(val);
                    if (!val.trim()) {
                      clearCustomerSelection();
                    } else if (matchedCustomer && val.trim() !== (matchedCustomer.phoneNumber || '')) {
                      setMatchedCustomer(null);
                      setPhoneLookupStatus('idle');
                    }
                  }}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') {
                      e.preventDefault();
                      lookupCustomerByPhone();
                    }
                  }}
                  onBlur={() => {
                    if (phoneInput.trim() && phoneLookupStatus === 'idle') {
                      lookupCustomerByPhone();
                    }
                  }}
                  placeholder="Nhập số điện thoại..."
                  className="flex-1 h-9 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest"
                />
                <button
                  type="button"
                  onClick={() => lookupCustomerByPhone()}
                  disabled={phoneLookupStatus === 'searching' || !phoneInput.trim()}
                  className="h-9 px-3 rounded border border-input-border bg-surface-low text-xs font-semibold hover:border-primary disabled:opacity-50 inline-flex items-center gap-1 cursor-pointer"
                >
                  <Search className="w-3.5 h-3.5" />
                  {phoneLookupStatus === 'searching' ? 'Đang tìm...' : 'Tìm'}
                </button>
                {(phoneInput || matchedCustomer) && (
                  <button
                    type="button"
                    onClick={clearCustomerSelection}
                    title="Xóa / Khách vãng lai"
                    className="h-9 px-2.5 rounded border border-input-border bg-surface-low text-xs text-on-surface-variant hover:text-error cursor-pointer"
                  >
                    <X className="w-3.5 h-3.5" />
                  </button>
                )}
              </div>

              {phoneLookupError && (
                <p className="text-[11px] text-error font-medium">{phoneLookupError}</p>
              )}

              {matchedCustomer && (
                <div className="p-2.5 rounded-lg bg-emerald-50/70 border border-emerald-200 flex items-center justify-between gap-2 text-xs">
                  <div>
                    <div className="font-semibold text-on-surface">
                      {matchedCustomer.fullName}{' '}
                      <span className="font-mono-data text-[11px] text-on-surface-variant">({matchedCustomer.customerCode})</span>
                    </div>
                    <div className="text-[11px] text-on-surface-variant mt-0.5">
                      Điểm hiện tại: <span className="font-mono-data font-semibold text-primary">{formatNumber(matchedCustomer.loyaltyPoints)}</span>
                    </div>
                  </div>
                </div>
              )}

              {phoneLookupStatus === 'not_found' && (
                <div className="p-2.5 rounded-lg bg-amber-50/70 border border-amber-200 space-y-2">
                  <div className="text-[11px] font-semibold text-amber-800 flex items-center gap-1.5">
                    <UserPlus className="w-3.5 h-3.5" />
                    SĐT chưa có trong hệ thống — Nhập họ tên để tạo nhanh &amp; tích điểm:
                  </div>
                  <div className="flex gap-1.5">
                    <input
                      type="text"
                      value={newCustomerName}
                      onChange={(e) => setNewCustomerName(e.target.value)}
                      onKeyDown={(e) => {
                        if (e.key === 'Enter') {
                          e.preventDefault();
                          quickCreateCustomer();
                        }
                      }}
                      placeholder="Họ tên khách hàng mới *"
                      className="flex-1 h-8 px-2.5 rounded border border-amber-300 bg-white text-xs"
                    />
                    <button
                      type="button"
                      onClick={() => quickCreateCustomer()}
                      disabled={creatingCustomer || !newCustomerName.trim()}
                      className="h-8 px-3 rounded bg-primary text-white text-xs font-semibold hover:opacity-90 disabled:opacity-50 cursor-pointer"
                    >
                      {creatingCustomer ? 'Đang tạo...' : 'Tạo nhanh'}
                    </button>
                  </div>
                </div>
              )}
            </div>

            {/* Discount Mode Selector (Promo Code or Points) */}
            <div className="space-y-2">
              <div className="flex items-center justify-between">
                <label className="block text-xs font-semibold text-on-surface">Giảm giá</label>
              </div>
              <div className="grid grid-cols-2 gap-1 p-1 rounded-lg bg-surface-container text-xs font-semibold">
                <button
                  type="button"
                  onClick={() => {
                    setDiscountMode('strategy');
                    setRedeemPointsInput('');
                  }}
                  className={cn(
                    'py-1.5 px-2 rounded-md transition-colors cursor-pointer',
                    discountMode === 'strategy'
                      ? 'bg-surface-lowest text-primary shadow-sm'
                      : 'text-on-surface-variant hover:text-on-surface'
                  )}
                >
                  Mã giảm giá
                </button>
                <button
                  type="button"
                  disabled={!matchedCustomer || matchedCustomer.loyaltyPoints <= 0}
                  onClick={() => {
                    setDiscountMode('points');
                    clearPromoCode();
                  }}
                  className={cn(
                    'py-1.5 px-2 rounded-md transition-colors cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed',
                    discountMode === 'points'
                      ? 'bg-surface-lowest text-primary shadow-sm'
                      : 'text-on-surface-variant hover:text-on-surface'
                  )}
                >
                  Đổi điểm
                </button>
              </div>

              {discountMode === 'strategy' && (
                <div className="space-y-1.5">
                  <div className="flex gap-1.5">
                    <div className="relative flex-1">
                      <Tag className="w-3.5 h-3.5 text-on-surface-variant absolute left-2.5 top-1/2 -translate-y-1/2" />
                      <input
                        type="text"
                        value={promoCodeInput}
                        onChange={(e) => setPromoCodeInput(e.target.value.toUpperCase())}
                        onKeyDown={(e) => {
                          if (e.key === 'Enter') {
                            e.preventDefault();
                            applyPromoCode();
                          }
                        }}
                        placeholder="Nhập mã giảm giá..."
                        className="w-full h-10 pl-8 pr-2.5 rounded-lg border border-input-border text-sm font-mono-data uppercase bg-surface-lowest"
                      />
                    </div>
                    <button
                      type="button"
                      onClick={applyPromoCode}
                      disabled={checkingPromo || !promoCodeInput.trim()}
                      className="h-10 px-3.5 rounded-lg border border-primary text-primary bg-primary/5 text-sm font-semibold hover:bg-primary/10 disabled:opacity-50 cursor-pointer"
                    >
                      {checkingPromo ? 'Đang kiểm tra...' : 'Áp dụng'}
                    </button>
                    {appliedPromo && (
                      <button
                        type="button"
                        onClick={() => clearPromoCode(true)}
                        title="Xóa mã giảm giá"
                        className="h-10 px-3 rounded-lg border border-input-border bg-surface-low text-sm text-on-surface-variant hover:text-error cursor-pointer"
                      >
                        <X className="w-4 h-4" />
                      </button>
                    )}
                  </div>

                  {manualPromoOverride && effectivePromotions.length > 0 && (
                    <button
                      type="button"
                      onClick={() => setManualPromoOverride(false)}
                      className="text-xs font-semibold text-primary hover:underline cursor-pointer"
                    >
                      Tự động chọn mã tốt nhất
                    </button>
                  )}

                  {promoError && <p className="text-xs text-error font-medium">{promoError}</p>}

                  {appliedPromo && (
                    <div className="px-3 py-2 rounded-lg bg-emerald-50/70 border border-emerald-200 text-xs text-emerald-800 flex items-center justify-between">
                      <span>
                        Đang áp dụng: <strong className="font-mono-data">{appliedPromo.promotionCode}</strong> —{' '}
                        {appliedPromo.programName}
                      </span>
                      {subtotal > 0 && subtotal < appliedPromo.minOrderAmount && (
                        <span className="text-amber-700 font-semibold ml-2">
                          (Chưa đạt đơn tối thiểu {formatVnd(appliedPromo.minOrderAmount)})
                        </span>
                      )}
                    </div>
                  )}
                </div>
              )}

              {discountMode === 'points' && matchedCustomer && (
                <div className="p-3 rounded-lg bg-surface-low border border-border-hairline space-y-2 text-xs">
                  <div className="flex justify-between text-xs text-on-surface-variant">
                    <span>Điểm khả dụng: <strong className="font-mono-data text-primary">{formatNumber(matchedCustomer.loyaltyPoints)}</strong></span>
                    <span>1 điểm = {formatVnd(effectivePointValue)} (tối đa {effectiveMaxRedeemPercent}%)</span>
                  </div>
                  <div className="flex gap-1.5">
                    <input
                      type="number"
                      min={0}
                      max={maxRedeemablePoints}
                      value={redeemPointsInput}
                      onChange={(e) => setRedeemPointsInput(e.target.value)}
                      placeholder={`Nhập số điểm (tối đa ${formatNumber(maxRedeemablePoints)})...`}
                      className="flex-1 h-9 px-3 rounded-lg border border-input-border text-sm font-mono-data bg-surface-lowest"
                    />
                    <button
                      type="button"
                      onClick={() => setRedeemPointsInput(String(maxRedeemablePoints))}
                      className="h-9 px-3 rounded-lg border border-primary text-primary bg-primary/5 text-xs font-semibold hover:bg-primary/10 cursor-pointer"
                    >
                      Dùng tối đa
                    </button>
                  </div>
                </div>
              )}
            </div>

            {/* Totals Card */}
            <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1.5">
              <div className="flex justify-between text-xs text-on-surface-variant">
                <span>Tạm tính:</span>
                <span className="font-mono-data font-semibold">{formatVnd(subtotal)}</span>
              </div>
              <div className="flex justify-between text-xs text-emerald-700">
                <span>
                  Đã giảm giá
                  {discountMode === 'points' && parsedRedeemPoints > 0
                    ? ` (Đổi ${formatNumber(parsedRedeemPoints)} điểm)`
                    : appliedPromo && discountAmount > 0
                      ? ` (${appliedPromo.promotionCode})`
                      : ''}
                  :
                </span>
                <span className="font-mono-data font-semibold">-{formatVnd(discountAmount)}</span>
              </div>
              {includedVatAmount > 0 && (
                <div className="flex justify-between text-[11px] text-on-surface-variant">
                  <span>Trong đó VAT (đã bao gồm):</span>
                  <span className="font-mono-data">{formatVnd(Math.round(includedVatAmount))}</span>
                </div>
              )}
              <div className="pt-1.5 border-t border-dashed border-emerald-300 flex items-baseline justify-between">
                <span className="text-xs font-bold text-on-surface uppercase">Tổng thanh toán:</span>
                <span className="font-mono-data text-[22px] font-bold text-primary">{formatVnd(finalTotal)}</span>
              </div>
              {estimatedPoints > 0 && (
                <div className="flex justify-between text-[11px] text-primary">
                  <span>Điểm tích lũy dự kiến (BR10):</span>
                  <span className="font-mono-data font-semibold">+{formatNumber(estimatedPoints)} điểm</span>
                </div>
              )}
            </div>

            {paymentMethod === 'BankTransfer' && (
              <div className="p-3.5 rounded-xl bg-sky-50/70 border border-sky-200 text-xs space-y-2.5">
                <div className="flex items-center justify-between gap-2">
                  <div className="inline-flex items-center gap-1.5 font-bold text-on-surface">
                    <QrCode className="w-4 h-4 text-primary" />
                    <span>Mã VietQR</span>
                  </div>
                  <div className="inline-flex items-center gap-2">
                    {inlineVietQr && (
                      <button
                        type="button"
                        onClick={() => setQrModalOpen(true)}
                        className="inline-flex items-center gap-1 text-[11px] font-semibold text-primary hover:underline cursor-pointer"
                      >
                        <Maximize2 className="w-3 h-3" /> Phóng to QR
                      </button>
                    )}
                    {isAdmin && (
                      <button
                        type="button"
                        onClick={() => navigate('/system-settings?category=VIETQR')}
                        className="inline-flex items-center gap-1 text-[11px] font-semibold text-on-surface-variant hover:text-primary cursor-pointer"
                      >
                        <Settings className="w-3 h-3" /> Cài đặt TK
                      </button>
                    )}
                  </div>
                </div>

                {cart.length === 0 || finalTotal <= 0 ? (
                  <div className="py-3 text-center text-[11px] text-outline bg-white/70 rounded-lg border border-dashed border-sky-200">
                    Thêm thuốc vào giỏ để tự động sinh mã VietQR.
                  </div>
                ) : !invoiceCode.trim() ? (
                  <div className="py-3 text-center text-[11px] text-error bg-white/70 rounded-lg border border-dashed border-rose-200">
                    Nhập mã hóa đơn (HD-...) để tạo mã VietQR.
                  </div>
                ) : loadingInlineQr ? (
                  <div className="py-5 text-center text-[11px] text-outline bg-white/70 rounded-lg">
                    Đang sinh mã VietQR chuẩn Napas 247...
                  </div>
                ) : inlineQrError ? (
                  <div className="p-2.5 rounded-lg bg-rose-50 border border-rose-200 text-error text-[11px] space-y-1.5">
                    <div>
                      {inlineQrError instanceof ApiError || inlineQrError instanceof Error
                        ? inlineQrError.message
                        : 'Không thể tạo mã VietQR.'}
                    </div>
                    {isAdmin && (
                      <button
                        type="button"
                        onClick={() => navigate('/system-settings?category=VIETQR')}
                        className="inline-flex items-center gap-1 font-semibold underline cursor-pointer"
                      >
                        <Settings className="w-3 h-3" /> Thiết lập tài khoản ngân hàng ngay
                      </button>
                    )}
                  </div>
                ) : inlineVietQr ? (
                  <div className="flex flex-col sm:flex-row items-center gap-3 bg-white p-2.5 rounded-xl border border-sky-200">
                    <div className="shrink-0 p-1.5 rounded-lg border border-border-hairline bg-white">
                      <QRCodeSVG
                        value={inlineVietQr.qrPayload}
                        size={140}
                        level="M"
                        includeMargin
                        bgColor="#FFFFFF"
                        fgColor="#0F172A"
                      />
                    </div>
                    <div className="flex-1 min-w-0 w-full space-y-1.5 text-[11px]">
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-outline">Ngân hàng:</span>
                        <span className="font-semibold text-on-surface truncate">
                          {inlineVietQr.bankShortName} ({inlineVietQr.bankBin})
                        </span>
                      </div>
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-outline">Số TK:</span>
                        <span className="inline-flex items-center gap-1 font-mono-data font-bold text-on-surface">
                          {inlineVietQr.accountNumber}
                          <button
                            type="button"
                            onClick={() => copyText(inlineVietQr.accountNumber, 'số tài khoản')}
                            className="text-primary hover:opacity-75 cursor-pointer"
                            title="Sao chép số tài khoản"
                          >
                            <Copy className="w-3 h-3" />
                          </button>
                        </span>
                      </div>
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-outline">Chủ TK:</span>
                        <span className="font-semibold text-on-surface truncate">{inlineVietQr.accountName}</span>
                      </div>
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-outline">Số tiền:</span>
                        <span className="font-mono-data font-bold text-primary text-xs">
                          {formatVnd(inlineVietQr.amount)}
                        </span>
                      </div>
                      <div className="flex items-center justify-between gap-2 pt-1 border-t border-dashed border-border-hairline">
                        <span className="text-outline shrink-0">Nội dung:</span>
                        <span className="inline-flex items-center gap-1 font-mono-data font-bold text-primary truncate">
                          {inlineVietQr.transferContent}
                          <button
                            type="button"
                            onClick={() => copyText(inlineVietQr.transferContent, 'nội dung chuyển khoản')}
                            className="text-primary hover:opacity-75 shrink-0 cursor-pointer"
                            title="Sao chép nội dung chuyển khoản"
                          >
                            <Copy className="w-3 h-3" />
                          </button>
                        </span>
                      </div>
                    </div>
                  </div>
                ) : null}
              </div>
            )}

            {isAdmin && inventoryRules.nearExpiryLockDays > 0 && inventoryRules.allowAdminOverrideNearExpiryLock && (
              <label className="flex items-center gap-2 text-[11px] font-semibold text-error bg-rose-50 border border-rose-200 rounded-lg px-2.5 py-1.5 cursor-pointer">
                <input
                  type="checkbox"
                  checked={overrideNearExpiryLock}
                  onChange={(e) => setOverrideNearExpiryLock(e.target.checked)}
                />
                <span>Admin: Mở khóa xuất bán lô cận hạn (&lt;= {inventoryRules.nearExpiryLockDays} ngày)</span>
              </label>
            )}

            <button
              type="button"
              disabled={checkoutMutation.isPending || cart.length === 0 || !hasOpenShift}
              onClick={() => {
                if (!hasOpenShift) {
                  setError('Chưa có ca làm việc nào đang mở. Vui lòng mở ca trước khi thanh toán.');
                  return;
                }
                if (!invoiceCode.trim()) {
                  setError('Mã hóa đơn không được để trống.');
                  return;
                }
                if (cart.length === 0) {
                  setError('Giỏ hàng đang trống.');
                  return;
                }
                setError(null);
                checkoutMutation.mutate();
              }}
              className="w-full h-11 rounded-xl btn-primary-gradient text-white text-sm font-bold cursor-pointer disabled:opacity-50"
            >
              {!hasOpenShift
                ? 'Vui lòng mở ca trước khi thanh toán'
                : checkoutMutation.isPending
                  ? 'Đang xuất kho FEFO...'
                  : paymentMethod === 'BankTransfer' && finalTotal > 0
                    ? 'Xác nhận đã nhận tiền & Xuất kho FEFO'
                    : 'Thanh toán & Xuất kho FEFO'}
            </button>
            </div>
          </div>
        </div>
      ) : (
        <div className="space-y-3">
          <div className="flex items-center justify-between bg-surface-lowest border border-border-hairline rounded-xl px-4 py-2.5">
            <span className="text-xs text-on-surface-variant">
              Hiển thị nhanh hóa đơn 90 ngày gần nhất. Cần lọc nâng cao, xem chi tiết lô FEFO hoặc in lại?
            </span>
            <button
              type="button"
              onClick={() => navigate('/invoices')}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-primary text-white text-xs font-bold hover:opacity-90 cursor-pointer"
            >
              Mở Quản lý Hóa đơn đầy đủ →
            </button>
          </div>
          <DataTable columns={historyCols} data={invoices} rowKey={(i) => i.id} loading={loadingInvoices} />
        </div>
      )}

      {/* Printable Receipt Modal */}
      <Modal
        open={Boolean(completedReceipt)}
        onClose={() => setCompletedReceipt(null)}
        title="Hóa đơn Thanh toán Thành công"
        subtitle={`Đã hoàn tất xuất kho FEFO • Khổ in: ${printSettings.receiptPaperSize} (${printSettings.receiptPrinterPort})`}
        maxWidthClass={printSettings.receiptPaperSize === 'A5' ? 'max-w-2xl' : 'max-w-lg'}
      >
        {completedReceipt && (() => {
          const inv = completedReceipt.invoice;
          const invSubtotal = inv.subtotal || 0;
          const ratio = invSubtotal > 0 ? inv.totalAmount / invSubtotal : 1;
          const drugVat = salesRules?.drugVatRatePercent ?? 5;
          const supplyVat = salesRules?.medicalSupplyCosmeticVatRatePercent ?? 8;
          const vatSum = inv.items.reduce((s, it) => {
            const d = drugMap.get(it.drugId);
            const rate = d?.drugGroupId && medicalSupplyCategoryIds.has(d.drugGroupId) ? supplyVat : drugVat;
            const linePayable = it.quantity * it.historicalUnitPrice * ratio;
            return s + (linePayable * rate) / (100 + rate);
          }, 0);
          const receiptPayload: PrintableReceiptPayload = {
            invoiceCode: inv.invoiceCode,
            documentDate: inv.documentDate,
            pharmacyName: pharmacyProfile.pharmacyName,
            pharmacyAddress: pharmacyProfile.pharmacyAddress,
            pharmacyHotline: pharmacyProfile.pharmacyHotline,
            pharmacyTaxCode: pharmacyProfile.pharmacyTaxCode,
            gppCertificateNumber: pharmacyProfile.gppCertificateNumber,
            chiefPharmacistName: pharmacyProfile.chiefPharmacistName,
            customerName: matchedCustomer?.fullName || 'Khách lẻ',
            customerPhone: matchedCustomer?.phoneNumber || undefined,
            paymentMethod: inv.paymentMethod,
            subtotal: inv.subtotal,
            discountAmount: inv.discountAmount,
            vatAmount: vatSum,
            totalAmount: inv.totalAmount,
            usageNote: printSettings.receiptUsageNote,
            greetingMessage: printSettings.receiptGreetingMessage,
            paperSize: printSettings.receiptPaperSize,
            items: inv.items.map((it) => {
              const drug = drugMap.get(it.drugId);
              return {
                drugName: drug?.drugName || `Thuốc #${it.drugId}`,
                batchInfo: `Lô #${it.batchId}`,
                unit: drug?.unit || '—',
                quantity: it.quantity,
                unitPrice: it.historicalUnitPrice,
                lineTotal: it.quantity * it.historicalUnitPrice,
              };
            }),
          };

          return (
            <div className="space-y-4">
              <KiotVietReceiptPreview data={receiptPayload} />

              <div className="flex justify-end gap-2">
                <button
                  type="button"
                  onClick={() => printPharmacyReceipt(receiptPayload)}
                  className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
                >
                  <Printer className="w-4 h-4" /> In hóa đơn
                </button>
                <button
                  type="button"
                  onClick={() => setCompletedReceipt(null)}
                  className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
                >
                  Đóng
                </button>
              </div>
            </div>
          );
        })()}
      </Modal>

      <VietQrPaymentModal
        open={qrModalOpen}
        onClose={() => setQrModalOpen(false)}
        invoiceCode={invoiceCode}
        amount={finalTotal}
        isAdmin={isAdmin}
        isSubmitting={checkoutMutation.isPending}
        submitError={error}
        onConfirmPaid={() => checkoutMutation.mutate()}
      />

      <PrescriptionScannerModal
        open={scannerOpen}
        onClose={() => setScannerOpen(false)}
        drugs={drugs}
        onApplyToCart={handleApplyScannedItems}
      />

      <Modal
        open={quickOpenShiftModal}
        onClose={() => setQuickOpenShiftModal(false)}
        title="Mở ca làm việc POS"
        maxWidthClass="max-w-md"
      >
        <div className="space-y-4">
          {quickOpenError && <FormErrorBanner message={quickOpenError} />}
          {quickShiftHandoverDiff !== null && latestClosedShiftToday && (
            <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-amber-900 text-xs flex items-start gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
              <div>
                <strong>Cảnh báo bàn giao cùng ngày:</strong> Ca trước ({latestClosedShiftToday.shiftCode}) chốt két{' '}
                <strong className="font-mono-data">{formatVnd(latestClosedShiftToday.actualClosingCash ?? 0)}</strong>, tiền đầu ca đang lệch{' '}
                <strong className="font-mono-data">
                  {quickShiftHandoverDiff > 0 ? '+' : ''}
                  {formatVnd(quickShiftHandoverDiff)}
                </strong>
                . Vui lòng kiểm tra lại hoặc ghi chú lý do.
              </div>
            </div>
          )}
          <div>
            <label className="block text-xs font-semibold mb-1">Tiền mặt đầu ca (VNĐ) *</label>
            <input
              type="number"
              min={0}
              step={1000}
              value={quickOpeningCash}
              onFocus={(e) => e.target.select()}
              onChange={(e) => setQuickOpeningCash(e.target.value.replace(/^0+(?=\d)/, ''))}
              className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
              placeholder="Ví dụ: 1000000"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold mb-1">Ghi chú mở ca</label>
            <textarea
              rows={2}
              value={quickOpenNotes}
              onChange={(e) => setQuickOpenNotes(e.target.value)}
              className="w-full p-2.5 rounded-lg border border-input-border text-xs"
              placeholder="Ghi chú bàn giao đầu ca (nếu có)..."
            />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={() => setQuickOpenShiftModal(false)}
              className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={quickOpenShiftMutation.isPending}
              onClick={() => {
                const amount = Number(quickOpeningCash);
                if (Number.isNaN(amount) || amount < 0) {
                  setQuickOpenError('Tiền mặt đầu ca phải là số không âm.');
                  return;
                }
                setQuickOpenError(null);
                quickOpenShiftMutation.mutate();
              }}
              className="px-4 py-2 rounded-lg btn-primary-gradient text-white text-xs font-bold cursor-pointer disabled:opacity-50"
            >
              {quickOpenShiftMutation.isPending ? 'Đang mở ca...' : 'Xác nhận mở ca'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
