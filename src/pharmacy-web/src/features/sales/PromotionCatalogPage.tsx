import { useEffect, useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calendar, Check, ChevronDown, Copy, Lock, Plus, Search, Sparkles, Tag, Trash2, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiDelete, apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDate,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  type PromotionDiscountType,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface PromotionDto {
  id: number;
  promotionCode: string;
  programName: string;
  discountType: PromotionDiscountType;
  discountValue: number;
  maxDiscountAmount: number | null;
  minOrderAmount: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
  description: string | null;
  usageLimit?: number | null;
  usedCount?: number;
}

function formatMoneyInput(raw: string): string {
  const digits = raw.replace(/\D/g, '');
  if (!digits) return '';
  return Number(digits).toLocaleString('vi-VN');
}

function parseMoneyDigits(raw: string): string {
  return raw.replace(/\D/g, '');
}

interface PresetOption {
  label: string;
  value: string;
}

const PERCENT_PRESETS: PresetOption[] = [
  { label: '5%', value: '5' },
  { label: '10%', value: '10' },
  { label: '15%', value: '15' },
  { label: '20%', value: '20' },
  { label: '25%', value: '25' },
  { label: '30%', value: '30' },
  { label: '50%', value: '50' },
];

const FIXED_AMOUNT_PRESETS: PresetOption[] = [
  { label: '10.000 đ', value: '10000' },
  { label: '20.000 đ', value: '20000' },
  { label: '30.000 đ', value: '30000' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
];

const MAX_DISCOUNT_PRESETS: PresetOption[] = [
  { label: 'Không giới hạn', value: '' },
  { label: '20.000 đ', value: '20000' },
  { label: '30.000 đ', value: '30000' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
  { label: '500.000 đ', value: '500000' },
];

const MIN_ORDER_PRESETS: PresetOption[] = [
  { label: '0 đ', value: '0' },
  { label: '50.000 đ', value: '50000' },
  { label: '100.000 đ', value: '100000' },
  { label: '200.000 đ', value: '200000' },
  { label: '300.000 đ', value: '300000' },
  { label: '500.000 đ', value: '500000' },
  { label: '1.000.000 đ', value: '1000000' },
];

const USAGE_LIMIT_PRESETS: PresetOption[] = [
  { label: 'Không giới hạn', value: '' },
  { label: '50 lượt', value: '50' },
  { label: '100 lượt', value: '100' },
  { label: '200 lượt', value: '200' },
  { label: '500 lượt', value: '500' },
  { label: '1.000 lượt', value: '1000' },
];

function isoToDdMmYyyy(iso: string): string {
  if (!iso || !/^\d{4}-\d{2}-\d{2}$/.test(iso)) return '';
  const [y, m, d] = iso.split('-');
  return `${d}/${m}/${y}`;
}

function ddMmYyyyToIso(display: string): string | null {
  const match = display.trim().match(/^(\d{2})\/(\d{2})\/(\d{4})$/);
  if (!match) return null;
  const day = Number(match[1]);
  const month = Number(match[2]);
  const year = Number(match[3]);
  if (month < 1 || month > 12 || day < 1 || day > 31 || year < 1900 || year > 2100) return null;
  const dt = new Date(year, month - 1, day);
  if (dt.getFullYear() !== year || dt.getMonth() !== month - 1 || dt.getDate() !== day) return null;
  return `${match[3]}-${match[2]}-${match[1]}`;
}

function formatDateMask(raw: string): string {
  const digits = raw.replace(/\D/g, '').slice(0, 8);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

function DateInputDdMmYyyy({
  value,
  onChange,
  min,
  disabled,
}: {
  value: string;
  onChange: (iso: string) => void;
  min?: string;
  disabled?: boolean;
}) {
  const [text, setText] = useState(() => isoToDdMmYyyy(value));
  const pickerRef = useRef<HTMLInputElement | null>(null);

  useEffect(() => {
    setText(isoToDdMmYyyy(value));
  }, [value]);

  return (
    <div className="relative">
      <input
        type="text"
        inputMode="numeric"
        disabled={disabled}
        value={text}
        placeholder="dd/mm/yyyy"
        onChange={(e) => {
          const masked = formatDateMask(e.target.value);
          setText(masked);
          const iso = ddMmYyyyToIso(masked);
          if (iso) {
            onChange(iso);
          }
        }}
        onBlur={() => {
          const iso = ddMmYyyyToIso(text);
          if (!iso) {
            setText(isoToDdMmYyyy(value));
          } else if (min && iso < min) {
            onChange(min);
            setText(isoToDdMmYyyy(min));
          }
        }}
        className="w-full h-11 pl-3 pr-10 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all disabled:bg-surface-low"
      />
      <input
        ref={pickerRef}
        type="date"
        tabIndex={-1}
        min={min}
        disabled={disabled}
        value={value}
        onChange={(e) => {
          if (e.target.value) {
            onChange(e.target.value);
            setText(isoToDdMmYyyy(e.target.value));
          }
        }}
        className="sr-only"
      />
      {!disabled && (
        <button
          type="button"
          tabIndex={-1}
          title="Chọn ngày từ lịch"
          onClick={() => {
            const el = pickerRef.current as (HTMLInputElement & { showPicker?: () => void }) | null;
            if (!el) return;
            if (typeof el.showPicker === 'function') {
              el.showPicker();
            } else {
              el.click();
            }
          }}
          className="absolute right-1.5 top-1/2 -translate-y-1/2 w-8 h-8 rounded-md flex items-center justify-center text-outline hover:text-primary hover:bg-surface-low transition-colors cursor-pointer"
        >
          <Calendar className="w-4 h-4" />
        </button>
      )}
    </div>
  );
}

function PresetDropdownInput({
  value,
  displayValue,
  onChange,
  presets,
  disabled,
  placeholder,
  type = 'text',
  inputMode = 'numeric',
  min,
  max,
}: {
  value: string;
  displayValue?: string;
  onChange: (next: string) => void;
  presets: PresetOption[];
  disabled?: boolean;
  placeholder?: string;
  type?: 'text' | 'number';
  inputMode?: 'numeric' | 'decimal';
  min?: number;
  max?: number;
}) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!open) return;
    const handleOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false);
    };
    document.addEventListener('mousedown', handleOutside);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handleOutside);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  return (
    <div ref={containerRef} className="relative">
      <input
        type={type}
        inputMode={inputMode}
        min={min}
        max={max}
        disabled={disabled}
        value={displayValue ?? value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        className="w-full h-11 pl-3 pr-9 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all disabled:bg-surface-low"
      />
      {!disabled && (
        <button
          type="button"
          tabIndex={-1}
          title="Chọn nhanh giá trị hay dùng"
          onClick={() => setOpen((v) => !v)}
          className="absolute right-1.5 top-1/2 -translate-y-1/2 w-7 h-7 rounded-md flex items-center justify-center text-outline hover:text-primary hover:bg-surface-low transition-colors cursor-pointer"
        >
          <ChevronDown className={cn('w-4 h-4 transition-transform duration-200', open && 'rotate-180 text-primary')} />
        </button>
      )}
      {open && !disabled && (
        <div className="absolute z-30 left-0 right-0 mt-1.5 py-1 rounded-xl border border-border-hairline bg-surface-lowest shadow-lg max-h-52 overflow-y-auto animate-in fade-in-0 zoom-in-95 duration-150">
          <div className="px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider text-outline">
            Giá trị hay dùng
          </div>
          {presets.map((opt) => {
            const isSelected = value === opt.value;
            return (
              <button
                key={opt.label}
                type="button"
                onClick={() => {
                  onChange(opt.value);
                  setOpen(false);
                }}
                className={cn(
                  'w-full px-3 py-2 text-left text-sm flex items-center justify-between transition-colors cursor-pointer',
                  isSelected
                    ? 'bg-secondary-fixed/50 text-primary font-semibold'
                    : 'text-on-surface hover:bg-surface-low'
                )}
              >
                <span className="font-mono-data">{opt.label}</span>
                {isSelected && <Check className="w-3.5 h-3.5 text-primary" />}
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}

function UsageProgress({ usedCount, usageLimit }: { usedCount: number; usageLimit: number | null | undefined }) {
  if (usageLimit === null || usageLimit === undefined || usageLimit <= 0) {
    return (
      <div className="text-xs font-mono-data text-on-surface-variant">
        {formatNumber(usedCount)} / <span className="text-outline">∞</span>
      </div>
    );
  }

  const pct = Math.min(100, Math.round((usedCount / usageLimit) * 100));
  const barColor =
    usedCount >= usageLimit ? 'bg-error' : pct >= 80 ? 'bg-warning' : 'bg-primary';
  const textColor =
    usedCount >= usageLimit ? 'text-error font-semibold' : 'text-on-surface';

  return (
    <div className="space-y-1 min-w-[96px]">
      <div className={`text-xs font-mono-data ${textColor}`}>
        {formatNumber(usedCount)} / {formatNumber(usageLimit)}
      </div>
      <div className="h-1.5 w-full rounded-full bg-surface-container overflow-hidden">
        <div className={`h-full rounded-full transition-all duration-500 ease-out ${barColor}`} style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}

export function PromotionCatalogPage() {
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
        discountType === 'Percentage' && maxDiscountAmount.trim() ? Number(maxDiscountAmount.trim()) : null;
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
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu khuyến mãi.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) => apiPatch(`/api/promotions/${d.id}/active`, { isActive: d.next }),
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

  const columns: DataTableColumn<PromotionDto>[] = [
    {
      key: 'code',
      header: 'Mã CTKM',
      render: (p) => (
        <div className="inline-flex items-center gap-1.5 group">
          <span className="font-mono-data text-sm font-bold text-primary">{p.promotionCode}</span>
          <button
            type="button"
            title="Sao chép mã"
            onClick={(e) => {
              e.stopPropagation();
              copyPromoCode(p.promotionCode);
            }}
            className="p-1 rounded hover:bg-surface-container text-outline hover:text-primary opacity-70 group-hover:opacity-100 transition-all cursor-pointer"
          >
            {copiedCode === p.promotionCode ? (
              <Check className="w-3.5 h-3.5 text-emerald-600" />
            ) : (
              <Copy className="w-3.5 h-3.5" />
            )}
          </button>
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Tên chương trình',
      render: (p) => (
        <div>
          <div className="text-sm font-semibold text-on-surface">{p.programName}</div>
          <div className="text-xs text-outline">Đơn tối thiểu: {formatVnd(p.minOrderAmount)}</div>
        </div>
      ),
    },
    {
      key: 'val',
      header: 'Mức giảm',
      align: 'right',
      render: (p) => (
        <span className="font-mono-data text-sm font-bold text-tertiary">
          {p.discountType === 'Percentage' ? `${p.discountValue}%` : formatVnd(p.discountValue)}
        </span>
      ),
    },
    {
      key: 'usage',
      header: 'Lượt dùng',
      render: (p) => <UsageProgress usedCount={p.usedCount ?? 0} usageLimit={p.usageLimit} />,
    },
    {
      key: 'period',
      header: 'Hiệu lực',
      render: (p) => (
        <span className="font-mono-data text-sm">
          {formatDate(p.startDate)} → {formatDate(p.endDate)}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (p) => <StatusBadge label={p.isActive ? 'Đang chạy' : 'Tạm ngưng'} tone={p.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-2xl font-bold text-on-surface">Khuyến mãi</h2>
        </div>
        {isAdmin && (
          <button
            type="button"
            onClick={startNew}
            className="btn-primary-gradient btn-shine h-10 px-4 rounded-lg text-white text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98]"
          >
            <Plus className="w-4 h-4" />
            <span>Thêm khuyến mãi</span>
          </button>
        )}
      </div>

      <div className="bg-surface-lowest p-3.5 rounded-2xl border border-border-hairline shadow-clinical flex flex-wrap items-center gap-3 animate-intro-reveal">
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã hoặc tên chương trình khuyến mãi..."
            className="w-full h-11 pl-10 pr-3.5 bg-surface-low/50 border border-input-border rounded-xl text-base focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>
        <select
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value as 'all' | 'active' | 'inactive')}
          className="h-11 px-3.5 bg-surface-low/50 border border-input-border rounded-xl text-base focus:bg-surface-lowest focus:border-primary outline-none transition-all"
        >
          <option value="all">Tất cả trạng thái</option>
          <option value="active">Đang chạy</option>
          <option value="inactive">Tạm ngưng</option>
        </select>
      </div>

      <div className="animate-intro-reveal">
        <DataTable
          columns={columns}
          data={promotions}
          rowKey={(p) => p.id}
          loading={isLoading}
          onRowClick={selectPromo}
          rowClassName={(p) => (selectedId === p.id && formModalOpen ? 'bg-secondary-fixed/25' : '')}
        />
      </div>

      <Modal
        open={formModalOpen}
        onClose={() => setFormModalOpen(false)}
        title={selectedId ? 'Sửa khuyến mãi' : 'Thêm khuyến mãi'}
        maxWidthClass="max-w-xl"
      >
        <div className="space-y-4">
          <FormErrorBanner message={error} />

          {/* Live Voucher Preview Card */}
          <div className="relative overflow-hidden rounded-xl border border-primary/20 bg-gradient-to-br from-primary/10 via-secondary-fixed/35 to-surface-lowest p-4 transition-all duration-300">
            <div className="flex items-start justify-between gap-2">
              <div className="min-w-0 space-y-0.5">
                <div className="flex items-center gap-1.5">
                  <Tag className="w-4 h-4 text-primary shrink-0" />
                  <span className="font-mono-data text-sm font-bold text-primary tracking-wide truncate">
                    {promotionCode.trim() || 'MA-KHUYEN-MAI'}
                  </span>
                  {promotionCode.trim() && (
                    <button
                      type="button"
                      onClick={() => copyPromoCode(promotionCode)}
                      title="Sao chép mã"
                      className="p-0.5 rounded hover:bg-white/70 text-primary/80 hover:text-primary transition-colors cursor-pointer"
                    >
                      {copiedCode === promotionCode.trim() ? (
                        <Check className="w-3.5 h-3.5 text-emerald-600" />
                      ) : (
                        <Copy className="w-3.5 h-3.5" />
                      )}
                    </button>
                  )}
                </div>
                <div className="text-base font-bold text-on-surface truncate">
                  {programName.trim() || 'Tên chương trình khuyến mãi'}
                </div>
              </div>
              <div className="shrink-0 text-right">
                <div className="inline-flex items-center px-3 py-1 rounded-lg bg-primary text-white font-mono-data text-base font-bold shadow-sm transition-all duration-200">
                  {discountType === 'Percentage'
                    ? `-${Number(discountValue || 0)}%`
                    : `-${formatVnd(Number(discountValue || 0))}`}
                </div>
              </div>
            </div>

            <div className="my-2.5 border-t border-dashed border-primary/25" />

            <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-on-surface-variant">
              <div className="flex items-center gap-1.5">
                <span
                  className={cn(
                    'inline-block w-2 h-2 rounded-full',
                    selectedIsActive ? 'bg-emerald-500 animate-pulse' : 'bg-outline'
                  )}
                />
                <span className="font-semibold">
                  {selectedIsActive ? 'Đang chạy' : 'Tạm ngưng'}
                </span>
                {Number(minOrderAmount || 0) > 0 && (
                  <span>• Đơn ≥ {formatVnd(Number(minOrderAmount))}</span>
                )}
              </div>
              <span className="font-mono-data font-medium">
                {startDate ? formatDate(startDate) : '—'} → {endDate ? formatDate(endDate) : '—'}
              </span>
            </div>

            {selectedPromo && (
              <div className="mt-2 pt-2 border-t border-primary/15 flex items-center justify-between gap-2 text-xs">
                <span className="text-on-surface-variant font-medium">Lượt đã dùng:</span>
                <UsageProgress
                  usedCount={selectedPromo.usedCount ?? 0}
                  usageLimit={selectedPromo.usageLimit}
                />
              </div>
            )}
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã khuyến mãi *</label>
            <div className="flex gap-1.5">
              <input
                type="text"
                disabled={Boolean(selectedId) || !isAdmin}
                value={promotionCode}
                onChange={(e) => setPromotionCode(e.target.value.toUpperCase())}
                placeholder="KM-HE2026"
                className="flex-1 h-11 px-3 rounded-lg border border-input-border text-base font-mono-data uppercase disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
              {!selectedId && isAdmin && (
                <button
                  type="button"
                  onClick={generatePromoCode}
                  title="Tự sinh mã khuyến mãi"
                  className="h-11 px-3.5 rounded-lg bg-secondary-fixed text-primary text-sm font-semibold inline-flex items-center gap-1.5 hover:opacity-90 active:scale-[0.97] transition-all cursor-pointer shrink-0"
                >
                  <Sparkles className="w-4 h-4" />
                  <span>Tự sinh</span>
                </button>
              )}
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Tên chương trình *</label>
            <input
              type="text"
              disabled={!isAdmin}
              value={programName}
              onChange={(e) => setProgramName(e.target.value)}
              placeholder="Nhập tên chương trình khuyến mãi..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Loại giảm</label>
              <div className="grid grid-cols-2 gap-1 p-1 rounded-lg bg-surface-low border border-border-hairline h-11">
                <button
                  type="button"
                  disabled={!isAdmin}
                  onClick={() => {
                    setDiscountType('Percentage');
                    const num = Number(discountValue);
                    if (!discountValue || Number.isNaN(num) || num <= 0 || num > 100) {
                      setDiscountValue('10');
                    }
                  }}
                  className={cn(
                    'rounded-md text-sm font-semibold transition-all duration-200 cursor-pointer',
                    discountType === 'Percentage'
                      ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                      : 'text-outline hover:text-on-surface'
                  )}
                >
                  Theo %
                </button>
                <button
                  type="button"
                  disabled={!isAdmin}
                  onClick={() => {
                    setDiscountType('FixedAmount');
                    setMaxDiscountAmount('');
                    const num = Number(discountValue);
                    if (!discountValue || Number.isNaN(num) || num <= 100) {
                      setDiscountValue('20000');
                    }
                  }}
                  className={cn(
                    'rounded-md text-sm font-semibold transition-all duration-200 cursor-pointer',
                    discountType === 'FixedAmount'
                      ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                      : 'text-outline hover:text-on-surface'
                  )}
                >
                  Tiền mặt
                </button>
              </div>
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                {discountType === 'Percentage' ? 'Phần trăm giảm *' : 'Số tiền giảm *'}
              </label>
              <PresetDropdownInput
                type={discountType === 'Percentage' ? 'number' : 'text'}
                min={discountType === 'Percentage' ? 1 : undefined}
                max={discountType === 'Percentage' ? 100 : undefined}
                disabled={!isAdmin}
                value={discountValue}
                displayValue={discountType === 'FixedAmount' ? formatMoneyInput(discountValue) : discountValue}
                onChange={(val) =>
                  setDiscountValue(discountType === 'FixedAmount' ? parseMoneyDigits(val) : val)
                }
                presets={discountType === 'Percentage' ? PERCENT_PRESETS : FIXED_AMOUNT_PRESETS}
                placeholder={discountType === 'FixedAmount' ? '50.000' : '10'}
              />
            </div>
          </div>

          {discountType === 'Percentage' ? (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Giảm tối đa</label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={maxDiscountAmount}
                  displayValue={formatMoneyInput(maxDiscountAmount)}
                  onChange={(val) => setMaxDiscountAmount(parseMoneyDigits(val))}
                  presets={MAX_DISCOUNT_PRESETS}
                  placeholder="Không giới hạn"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Đơn tối thiểu</label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={minOrderAmount}
                  displayValue={formatMoneyInput(minOrderAmount)}
                  onChange={(val) => setMinOrderAmount(parseMoneyDigits(val))}
                  presets={MIN_ORDER_PRESETS}
                  placeholder="0"
                />
              </div>
            </div>
          ) : (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Đơn tối thiểu</label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={minOrderAmount}
                  displayValue={formatMoneyInput(minOrderAmount)}
                  onChange={(val) => setMinOrderAmount(parseMoneyDigits(val))}
                  presets={MIN_ORDER_PRESETS}
                  placeholder="0"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Giới hạn lượt dùng</label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={usageLimit}
                  displayValue={formatMoneyInput(usageLimit)}
                  onChange={(val) => setUsageLimit(parseMoneyDigits(val))}
                  presets={USAGE_LIMIT_PRESETS}
                  placeholder="Không giới hạn"
                />
              </div>
            </div>
          )}

          {discountType === 'Percentage' && (
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Giới hạn lượt dùng</label>
              <PresetDropdownInput
                disabled={!isAdmin}
                value={usageLimit}
                displayValue={formatMoneyInput(usageLimit)}
                onChange={(val) => setUsageLimit(parseMoneyDigits(val))}
                presets={USAGE_LIMIT_PRESETS}
                placeholder="Để trống = không giới hạn"
              />
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Từ ngày</label>
              <DateInputDdMmYyyy
                disabled={!isAdmin}
                value={startDate}
                onChange={setStartDate}
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Đến ngày</label>
              <DateInputDdMmYyyy
                disabled={!isAdmin}
                min={startDate}
                value={endDate}
                onChange={setEndDate}
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mô tả</label>
            <textarea
              rows={2}
              disabled={!isAdmin}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Ghi chú điều kiện hoặc nội dung chương trình..."
              className="w-full p-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          {isAdmin && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khuyến mãi'}
              </button>
              {selectedId && (
                <>
                  <button
                    type="button"
                    onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                    className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
                  >
                    {selectedIsActive ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
                    <span>{selectedIsActive ? 'Tạm ngưng' : 'Kích hoạt'}</span>
                  </button>
                  <button
                    type="button"
                    title="Xóa chương trình khuyến mãi"
                    onClick={() => setDeleteModalOpen(true)}
                    className="h-11 px-3.5 rounded-xl border border-input-border hover:border-error hover:bg-rose-50 text-error text-sm font-semibold inline-flex items-center justify-center cursor-pointer active:scale-[0.98] transition-all"
                  >
                    <Trash2 className="w-4 h-4" />
                  </button>
                </>
              )}
            </div>
          )}
        </div>
      </Modal>

      <Modal
        open={deleteModalOpen}
        onClose={() => setDeleteModalOpen(false)}
        title="Xác nhận xóa khuyến mãi"
        subtitle={selectedPromo ? `${selectedPromo.promotionCode} — ${selectedPromo.programName}` : undefined}
        maxWidthClass="max-w-md"
      >
        <div className="space-y-4">
          <p className="text-sm text-on-surface-variant">
            Bạn có chắc chắn muốn xóa chương trình khuyến mãi này? Hành động này không thể hoàn tác.
          </p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setDeleteModalOpen(false)}
              className="h-9 px-4 rounded-lg border border-input-border text-sm font-semibold cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={deleteMutation.isPending || !selectedId}
              onClick={() => selectedId && deleteMutation.mutate(selectedId)}
              className="h-9 px-4 rounded-lg bg-error hover:opacity-90 text-white text-sm font-semibold cursor-pointer disabled:opacity-60"
            >
              {deleteMutation.isPending ? 'Đang xóa...' : 'Xóa khuyến mãi'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
