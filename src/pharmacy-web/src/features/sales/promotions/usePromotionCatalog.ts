import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiDelete, apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { addDays, toIsoDateInput, type PromotionDiscountType } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import type { PromotionDto } from './promotionTypes';

export function usePromotionCatalog() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);
  const [copiedCode, setCopiedCode] = useState<string | null>(null);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [promotionCode, setPromotionCode] = useState('');
  const [programName, setProgramName] = useState('');
  const [discountType, setDiscountType] = useState<PromotionDiscountType>('Percentage');
  const [discountValue, setDiscountValue] = useState('10');
  const [maxDiscountAmount, setMaxDiscountAmount] = useState('');
  const [minOrderAmount, setMinOrderAmount] = useState('0');
  const [startDate, setStartDate] = useState(toIsoDateInput(new Date()));
  const [endDate, setEndDate] = useState(toIsoDateInput(addDays(new Date(), 30)));
  const [description, setDescription] = useState('');
  const [usageLimit, setUsageLimit] = useState<string>('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: promotions = [], isLoading } = useQuery({
    queryKey: ['promotions', keyword, statusFilter],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (statusFilter === 'active') p.set('isActive', 'true');
      if (statusFilter === 'inactive') p.set('isActive', 'false');
      return apiGet<PromotionDto[]>(`/api/promotions?${p.toString()}`);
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
    setDiscountType('Percentage');
    setDiscountValue('10');
    setMaxDiscountAmount('');
    setMinOrderAmount('0');
    setStartDate(toIsoDateInput(new Date()));
    setEndDate(toIsoDateInput(addDays(new Date(), 30)));
    setDescription('');
    setUsageLimit('');
    setSelectedIsActive(true);
    setError(null);
    setFormModalOpen(true);
  };

  const selectPromo = (p: PromotionDto) => {
    setSelectedId(p.id);
    setPromotionCode(p.promotionCode);
    setProgramName(p.programName);
    setDiscountType(p.discountType);
    setDiscountValue(String(p.discountValue));
    setMaxDiscountAmount(p.maxDiscountAmount ? String(p.maxDiscountAmount) : '');
    setMinOrderAmount(String(p.minOrderAmount));
    setStartDate(toIsoDateInput(new Date(p.startDate)));
    setEndDate(toIsoDateInput(new Date(p.endDate)));
    setDescription(p.description || '');
    setUsageLimit(p.usageLimit != null ? String(p.usageLimit) : '');
    setSelectedIsActive(p.isActive);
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
      if (discountType === 'Percentage' && numericDiscount > 100) {
        throw new Error('Tỷ lệ giảm theo phần trăm phải nằm trong khoảng (0, 100]%.');
      }

      const parsedMaxDiscount =
        discountType === 'Percentage' && maxDiscountAmount.trim()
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
        promotionCode: promotionCode.trim().toUpperCase(),
        programName: programName.trim(),
        discountType,
        discountValue: numericDiscount,
        maxDiscountAmount: parsedMaxDiscount,
        minOrderAmount: parsedMinOrder,
        startDate,
        endDate,
        description: description.trim() || null,
        applicableScope: 'All',
        targetCategoryId: null,
        targetDrugId: null,
        minMemberTier: null,
        usageLimit: parsedUsageLimit,
      };

      if (selectedId) {
        await apiPut(`/api/promotions/${selectedId}`, payload);
      } else {
        await apiPost('/api/promotions', payload);
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật khuyến mãi thành công.' : 'Tạo chương trình khuyến mãi thành công.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setFormModalOpen(false);
    },
    onError: (e) =>
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu khuyến mãi.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/promotions/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khuyến mãi.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => apiDelete(`/api/promotions/${id}`),
    onSuccess: () => {
      toast.success('Đã xóa chương trình khuyến mãi.');
      qc.invalidateQueries({ queryKey: ['promotions'] });
      setDeleteModalOpen(false);
      setFormModalOpen(false);
      setSelectedId(null);
    },
    onError: (e) => {
      setDeleteModalOpen(false);
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể xóa khuyến mãi.';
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
  };
}
