import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Power, Search, Tag } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatVnd, toIsoDateInput, type PromotionDiscountType } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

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
    setSelectedIsActive(p.isActive);
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !promotionCode.trim()) throw new Error('Mã khuyến mãi không được để trống.');
      if (!programName.trim()) throw new Error('Tên chương trình không được để trống.');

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
        <p className="text-xs text-outline">Cấu hình chiết khấu % / VNĐ tích hợp trực tiếp vào CatalogPromotionDiscountStrategy trên POS (BFD 2.4)</p>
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
              <label className="block text-[11px] font-semibold mb-1">Từ ngày</label>
              <input type="date" disabled={!isAdmin} value={startDate} onChange={(e) => setStartDate(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Đến ngày</label>
              <input type="date" disabled={!isAdmin} value={endDate} onChange={(e) => setEndDate(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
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
