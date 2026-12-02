import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Power, Search, Tag } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDate,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  type CustomerTier,
  type PromotionDiscountType,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge, type BadgeTone } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useAuth } from '../../context/AuthContext';

type PromotionApplicableScope = 'All' | 'Category' | 'Drug';
type RawPromotionScope = PromotionApplicableScope | 1 | 2 | 3;
type RawMemberTier = CustomerTier | 1 | 2 | 3 | 4;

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
  applicableScope?: RawPromotionScope | null;
  targetCategoryId?: number | null;
  targetDrugId?: number | null;
  minMemberTier?: RawMemberTier | null;
  usageLimit?: number | null;
  usedCount?: number;
}

interface DrugCategoryOptionDto {
  id: number;
  groupCode: string;
  groupName: string;
  isActive: boolean;
}

interface DrugOptionDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
}

function normalizeScope(scope?: RawPromotionScope | null): PromotionApplicableScope {
  if (scope === 'Category' || scope === 2) return 'Category';
  if (scope === 'Drug' || scope === 3) return 'Drug';
  return 'All';
}

function normalizeTier(tier?: RawMemberTier | string | null): CustomerTier | '' {
  if (tier === null || tier === undefined || tier === '') return '';
  if (tier === 1 || tier === 'Standard') return 'Standard';
  if (tier === 2 || tier === 'Silver') return 'Silver';
  if (tier === 3 || tier === 'Gold') return 'Gold';
  if (tier === 4 || tier === 'VIP') return 'VIP';
  return '';
}

function getTierBadgeTone(tier: CustomerTier | ''): BadgeTone {
  if (tier === 'VIP' || tier === 'Gold') return 'warning';
  if (tier === 'Silver') return 'mint';
  return 'neutral';
}

function UsageProgress({ usedCount, usageLimit }: { usedCount: number; usageLimit: number | null | undefined }) {
  if (usageLimit === null || usageLimit === undefined || usageLimit <= 0) {
    return (
      <div className="text-[11px] font-mono-data text-on-surface-variant">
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
    <div className="space-y-1 min-w-[88px]">
      <div className={`text-[11px] font-mono-data ${textColor}`}>
        {formatNumber(usedCount)} / {formatNumber(usageLimit)}
      </div>
      <div className="h-1.5 w-full rounded-full bg-surface-container overflow-hidden">
        <div className={`h-full rounded-full transition-all ${barColor}`} style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}

export function PromotionCatalogPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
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
  const [applicableScope, setApplicableScope] = useState<PromotionApplicableScope>('All');
  const [targetCategoryId, setTargetCategoryId] = useState<string>('');
  const [targetDrugId, setTargetDrugId] = useState<string>('');
  const [minMemberTier, setMinMemberTier] = useState<CustomerTier | ''>('');
  const [usageLimit, setUsageLimit] = useState<string>('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: promotions = [], isLoading } = useQuery({
    queryKey: ['promotions', keyword],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      return apiGet<PromotionDto[]>(`/api/promotions?${p.toString()}`);
    },
  });

  const { data: categories = [] } = useQuery({
    queryKey: ['promo-catalog-categories'],
    queryFn: () => apiGet<DrugCategoryOptionDto[]>('/api/catalog/categories'),
  });

  const { data: drugs = [] } = useQuery({
    queryKey: ['promo-catalog-drugs'],
    queryFn: () => apiGet<DrugOptionDto[]>('/api/catalog/drugs'),
  });

  const categoryMap = useMemo(
    () => new Map(categories.map((c) => [c.id, c])),
    [categories]
  );

  const drugMap = useMemo(
    () => new Map(drugs.map((d) => [d.drugId, d])),
    [drugs]
  );

  const selectedPromo = useMemo(
    () => (selectedId ? promotions.find((p) => p.id === selectedId) ?? null : null),
    [promotions, selectedId]
  );

  const getScopeBadge = (p: PromotionDto): { label: string; tone: BadgeTone } => {
    const scope = normalizeScope(p.applicableScope);
    if (scope === 'Category') {
      const cat = p.targetCategoryId ? categoryMap.get(p.targetCategoryId) : undefined;
      return {
        label: cat ? `Nhóm: ${cat.groupName}` : `Nhóm #${p.targetCategoryId ?? '?'}`,
        tone: 'mint',
      };
    }
    if (scope === 'Drug') {
      const drug = p.targetDrugId ? drugMap.get(p.targetDrugId) : undefined;
      return {
        label: drug ? `Thuốc: ${drug.drugCode}` : `Thuốc #${p.targetDrugId ?? '?'}`,
        tone: 'primary',
      };
    }
    return { label: 'Toàn đơn', tone: 'neutral' };
  };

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
    setApplicableScope('All');
    setTargetCategoryId('');
    setTargetDrugId('');
    setMinMemberTier('');
    setUsageLimit('');
    setSelectedIsActive(true);
    setError(null);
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
    setApplicableScope(normalizeScope(p.applicableScope));
    setTargetCategoryId(p.targetCategoryId ? String(p.targetCategoryId) : '');
    setTargetDrugId(p.targetDrugId ? String(p.targetDrugId) : '');
    setMinMemberTier(normalizeTier(p.minMemberTier));
    setUsageLimit(p.usageLimit != null ? String(p.usageLimit) : '');
    setSelectedIsActive(p.isActive);
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !promotionCode.trim()) throw new Error('Mã khuyến mãi không được để trống.');
      if (!programName.trim()) throw new Error('Tên chương trình không được để trống.');
      if (applicableScope === 'Category' && !targetCategoryId) {
        throw new Error('Vui lòng chọn nhóm thuốc áp dụng.');
      }
      if (applicableScope === 'Drug' && !targetDrugId) {
        throw new Error('Vui lòng chọn thuốc áp dụng.');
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
        promotionCode: promotionCode.trim(),
        programName: programName.trim(),
        discountType,
        discountValue: Number(discountValue),
        maxDiscountAmount: maxDiscountAmount ? Number(maxDiscountAmount) : null,
        minOrderAmount: Number(minOrderAmount || 0),
        startDate,
        endDate,
        description: description.trim() || null,
        applicableScope,
        targetCategoryId: applicableScope === 'Category' ? Number(targetCategoryId) : null,
        targetDrugId: applicableScope === 'Drug' ? Number(targetDrugId) : null,
        minMemberTier: minMemberTier || null,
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
      if (!selectedId) startNew();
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

  const columns: DataTableColumn<PromotionDto>[] = [
    { key: 'code', header: 'Mã CTKM', render: (p) => <span className="font-mono-data font-bold text-primary">{p.promotionCode}</span> },
    {
      key: 'name',
      header: 'Tên chương trình',
      render: (p) => (
        <div>
          <div className="font-semibold text-on-surface">{p.programName}</div>
          <div className="text-[11px] text-outline">Đơn tối thiểu: {formatVnd(p.minOrderAmount)}</div>
        </div>
      ),
    },
    {
      key: 'scope',
      header: 'Phạm vi / Hạng',
      render: (p) => {
        const scope = getScopeBadge(p);
        const tier = normalizeTier(p.minMemberTier);
        return (
          <div className="flex flex-wrap gap-1">
            <StatusBadge label={scope.label} tone={scope.tone} />
            <StatusBadge
              label={tier ? `Từ ${tier}` : 'Tất cả'}
              tone={getTierBadgeTone(tier)}
            />
          </div>
        );
      },
    },
    {
      key: 'val',
      header: 'Mức giảm',
      align: 'right',
      render: (p) => (
        <span className="font-mono-data font-bold text-tertiary">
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
        <span className="font-mono-data text-xs">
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
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Chương trình Khuyến mãi (BR14)</h2>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex items-center gap-3">
        <div className="relative flex-1 max-w-md">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã hoặc tên chương trình khuyến mãi..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={promotions}
            rowKey={(p) => p.id}
            loading={isLoading}
            onRowClick={selectPromo}
            rowClassName={(p) => (selectedId === p.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <Tag className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold">{selectedId ? `CTKM #${selectedId}` : 'Tạo CTKM mới'}</h3>
            </div>
            {isAdmin && (
              <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
                <Plus className="w-3.5 h-3.5" /> Mới
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          {selectedPromo && (
            <div className="p-3 rounded-lg bg-surface-low border border-border-hairline space-y-2">
              <div className="flex flex-wrap items-center gap-1.5">
                {(() => {
                  const scope = getScopeBadge(selectedPromo);
                  return <StatusBadge label={scope.label} tone={scope.tone} />;
                })()}
                {(() => {
                  const tier = normalizeTier(selectedPromo.minMemberTier);
                  return (
                    <StatusBadge
                      label={tier ? `Hạng từ ${tier}` : 'Tất cả hạng'}
                      tone={getTierBadgeTone(tier)}
                    />
                  );
                })()}
              </div>
              <div className="flex items-center justify-between gap-2 text-[11px]">
                <span className="text-on-surface-variant font-medium">Tiến độ lượt dùng:</span>
                <UsageProgress
                  usedCount={selectedPromo.usedCount ?? 0}
                  usageLimit={selectedPromo.usageLimit}
                />
              </div>
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold mb-1">Mã khuyến mãi *</label>
            <input type="text" disabled={Boolean(selectedId) || !isAdmin} value={promotionCode} onChange={(e) => setPromotionCode(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Tên chương trình *</label>
            <input type="text" disabled={!isAdmin} value={programName} onChange={(e) => setProgramName(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Loại giảm</label>
              <select disabled={!isAdmin} value={discountType} onChange={(e) => setDiscountType(e.target.value as PromotionDiscountType)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest">
                <option value="Percentage">Phần trăm (%)</option>
                <option value="FixedAmount">Số tiền cố định (đ)</option>
              </select>
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Giá trị giảm *</label>
              <input type="number" min={0} disabled={!isAdmin} value={discountValue} onChange={(e) => setDiscountValue(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Giảm tối đa (đ)</label>
              <input type="number" min={0} disabled={!isAdmin} value={maxDiscountAmount} onChange={(e) => setMaxDiscountAmount(e.target.value)} placeholder="Không giới hạn" className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Đơn tối thiểu (đ)</label>
              <input type="number" min={0} disabled={!isAdmin} value={minOrderAmount} onChange={(e) => setMinOrderAmount(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Phạm vi áp dụng</label>
              <select
                disabled={!isAdmin}
                value={applicableScope}
                onChange={(e) => {
                  const next = e.target.value as PromotionApplicableScope;
                  setApplicableScope(next);
                  if (next !== 'Category') setTargetCategoryId('');
                  if (next !== 'Drug') setTargetDrugId('');
                }}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                <option value="All">Toàn đơn</option>
                <option value="Category">Theo nhóm thuốc</option>
                <option value="Drug">Theo thuốc cụ thể</option>
              </select>
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Hạng thành viên tối thiểu</label>
              <select
                disabled={!isAdmin}
                value={minMemberTier}
                onChange={(e) => setMinMemberTier(e.target.value as CustomerTier | '')}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                <option value="">Tất cả</option>
                <option value="Standard">Standard</option>
                <option value="Silver">Silver</option>
                <option value="Gold">Gold</option>
                <option value="VIP">VIP</option>
              </select>
            </div>
          </div>

          {applicableScope === 'Category' && (
            <div>
              <label className="block text-[11px] font-semibold mb-1">Nhóm thuốc áp dụng *</label>
              <select
                disabled={!isAdmin}
                value={targetCategoryId}
                onChange={(e) => setTargetCategoryId(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                <option value="">-- Chọn nhóm thuốc --</option>
                {categories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.groupCode} — {c.groupName}
                  </option>
                ))}
              </select>
            </div>
          )}

          {applicableScope === 'Drug' && (
            <div>
              <label className="block text-[11px] font-semibold mb-1">Thuốc áp dụng *</label>
              <select
                disabled={!isAdmin}
                value={targetDrugId}
                onChange={(e) => setTargetDrugId(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
              >
                <option value="">-- Chọn thuốc --</option>
                {drugs.map((d) => (
                  <option key={d.drugId} value={d.drugId}>
                    {d.drugCode} — {d.drugName} ({d.unit})
                  </option>
                ))}
              </select>
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold mb-1">Giới hạn lượt dùng</label>
            <input
              type="number"
              min={1}
              step={1}
              disabled={!isAdmin}
              value={usageLimit}
              onChange={(e) => setUsageLimit(e.target.value)}
              placeholder="Để trống = không giới hạn"
              className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Từ ngày</label>
              <DateInputVi disabled={!isAdmin} value={startDate} onChange={(v) => setStartDate(v)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Đến ngày</label>
              <DateInputVi disabled={!isAdmin} value={endDate} onChange={(v) => setEndDate(v)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
          </div>

          {isAdmin && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Cập nhật CTKM' : 'Tạo CTKM'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-9 px-3 rounded-md border border-input-border text-xs font-semibold inline-flex items-center gap-1 cursor-pointer"
                >
                  <Power className="w-3.5 h-3.5" />
                  <span>{selectedIsActive ? 'Tắt' : 'Bật'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
