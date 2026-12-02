import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { BookOpen, Lock, Plus, Search, Trash2, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface DrugOptionDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
  listPrice: number;
}

export interface PriceBookItemDto {
  id?: number;
  drugId: number;
  drugCode?: string | null;
  drugName?: string | null;
  unit?: string | null;
  listPrice?: number | null;
  customPrice: number;
}

export interface PriceBookDto {
  id: number;
  priceBookCode: string;
  priceBookName: string;
  customerGroupId: number | null;
  minMemberTier: number | null;
  startDate: string | null;
  endDate: string | null;
  isDefault: boolean;
  isActive: boolean;
  description: string | null;
  items?: PriceBookItemDto[];
}

interface PriceBookItemDraft {
  key: number;
  drugId: string;
  customPrice: string;
}

const TIER_LABELS: Record<number, string> = {
  1: 'Standard',
  2: 'Silver',
  3: 'Gold',
  4: 'VIP',
};

function createEmptyItem(key: number): PriceBookItemDraft {
  return {
    key,
    drugId: '',
    customPrice: '',
  };
}

function toDateInputValue(value: string | null | undefined): string {
  if (!value) return '';
  return value.slice(0, 10);
}

export function PriceBookPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [priceBookCode, setPriceBookCode] = useState('');
  const [priceBookName, setPriceBookName] = useState('');
  const [customerGroupId, setCustomerGroupId] = useState('');
  const [minMemberTier, setMinMemberTier] = useState('');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [isDefault, setIsDefault] = useState(false);
  const [description, setDescription] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [nextRowKey, setNextRowKey] = useState(2);
  const [items, setItems] = useState<PriceBookItemDraft[]>([createEmptyItem(1)]);
  const [error, setError] = useState<string | null>(null);

  const { data: priceBooks = [], isLoading } = useQuery({
    queryKey: ['price-books', keyword, includeInactive],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (includeInactive) p.set('includeInactive', 'true');
      const qs = p.toString();
      return apiGet<PriceBookDto[]>(qs ? `/api/price-books?${qs}` : '/api/price-books');
    },
  });

  const { data: drugs = [] } = useQuery({
    queryKey: ['price-book-drugs'],
    queryFn: () => apiGet<DrugOptionDto[]>('/api/catalog/drugs'),
  });

  const startNew = () => {
    setSelectedId(null);
    setPriceBookCode('');
    setPriceBookName('');
    setCustomerGroupId('');
    setMinMemberTier('');
    setStartDate('');
    setEndDate('');
    setIsDefault(false);
    setDescription('');
    setSelectedIsActive(true);
    setItems([createEmptyItem(nextRowKey)]);
    setNextRowKey((k) => k + 1);
    setError(null);
  };

  const selectPriceBook = (pb: PriceBookDto) => {
    setSelectedId(pb.id);
    setPriceBookCode(pb.priceBookCode);
    setPriceBookName(pb.priceBookName);
    setCustomerGroupId(pb.customerGroupId ? String(pb.customerGroupId) : '');
    setMinMemberTier(pb.minMemberTier ? String(pb.minMemberTier) : '');
    setStartDate(toDateInputValue(pb.startDate));
    setEndDate(toDateInputValue(pb.endDate));
    setIsDefault(pb.isDefault);
    setDescription(pb.description || '');
    setSelectedIsActive(pb.isActive);

    const mapped = (pb.items ?? []).map((item, idx) => ({
      key: nextRowKey + idx,
      drugId: String(item.drugId),
      customPrice: String(item.customPrice),
    }));

    if (mapped.length > 0) {
      setItems(mapped);
      setNextRowKey((k) => k + mapped.length);
    } else {
      setItems([createEmptyItem(nextRowKey)]);
      setNextRowKey((k) => k + 1);
    }
    setError(null);
  };

  const addItemRow = () => {
    setItems((prev) => [...prev, createEmptyItem(nextRowKey)]);
    setNextRowKey((k) => k + 1);
  };

  const removeItemRow = (key: number) => {
    setItems((prev) => (prev.length <= 1 ? prev : prev.filter((row) => row.key !== key)));
  };

  const updateItemRow = (key: number, field: keyof Omit<PriceBookItemDraft, 'key'>, value: string) => {
    setItems((prev) =>
      prev.map((row) => {
        if (row.key !== key) return row;
        if (field === 'drugId' && !row.customPrice) {
          const matched = drugs.find((d) => String(d.drugId) === value);
          return {
            ...row,
            drugId: value,
            customPrice: matched ? String(matched.listPrice) : row.customPrice,
          };
        }
        return { ...row, [field]: value };
      })
    );
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !priceBookCode.trim()) throw new Error('Mã bảng giá không được để trống.');
      if (!priceBookName.trim()) throw new Error('Tên bảng giá không được để trống.');
      if (startDate && endDate && endDate < startDate) {
        throw new Error('Ngày kết thúc không được nhỏ hơn ngày bắt đầu.');
      }

      const parsedGroupId = customerGroupId.trim() ? Number(customerGroupId) : null;
      if (parsedGroupId !== null && (!Number.isInteger(parsedGroupId) || parsedGroupId <= 0)) {
        throw new Error('Mã nhóm khách hàng phải là số nguyên dương.');
      }

      const parsedTier = minMemberTier ? Number(minMemberTier) : null;

      const normalizedItems = items
        .filter((row) => row.drugId || row.customPrice)
        .map((row, idx) => {
          const drugId = Number(row.drugId);
          const customPrice = Number(row.customPrice);
          if (!row.drugId || !Number.isInteger(drugId) || drugId <= 0) {
            throw new Error(`Dòng thuốc #${idx + 1}: Vui lòng chọn thuốc.`);
          }
          if (!Number.isFinite(customPrice) || customPrice <= 0) {
            throw new Error(`Dòng thuốc #${idx + 1}: Giá áp dụng phải lớn hơn 0.`);
          }
          return { drugId, customPrice };
        });

      const payload = {
        priceBookName: priceBookName.trim(),
        customerGroupId: parsedGroupId,
        minMemberTier: parsedTier,
        startDate: startDate || null,
        endDate: endDate || null,
        isDefault,
        description: description.trim() || null,
        items: normalizedItems,
      };

      if (selectedId) {
        await apiPut(`/api/price-books/${selectedId}`, payload);
      } else {
        await apiPost('/api/price-books', {
          priceBookCode: priceBookCode.trim(),
          ...payload,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật bảng giá thành công.' : 'Tạo bảng giá thành công.');
      qc.invalidateQueries({ queryKey: ['price-books'] });
      if (!selectedId) startNew();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu bảng giá.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/price-books/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái bảng giá.');
      qc.invalidateQueries({ queryKey: ['price-books'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  const columns: DataTableColumn<PriceBookDto>[] = [
    {
      key: 'code',
      header: 'Mã bảng giá',
      render: (pb) => <span className="font-mono-data font-bold text-primary">{pb.priceBookCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên bảng giá',
      render: (pb) => (
        <div className="space-y-0.5">
          <div className="font-semibold text-on-surface flex items-center gap-1.5">
            <span>{pb.priceBookName}</span>
            {pb.isDefault && (
              <span className="text-[10px] px-1.5 py-0.5 rounded bg-primary/10 text-primary font-semibold">
                Mặc định
              </span>
            )}
          </div>
          {pb.items && <div className="text-[11px] text-outline">{pb.items.length} thuốc áp giá</div>}
        </div>
      ),
    },
    {
      key: 'tier',
      header: 'Hạng tối thiểu',
      render: (pb) => (
        <span className="text-xs text-on-surface">
          {pb.minMemberTier ? TIER_LABELS[pb.minMemberTier] ?? `Tier ${pb.minMemberTier}` : 'Tất cả'}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (pb) => <StatusBadge label={pb.isActive ? 'Hoạt động' : 'Đã khóa'} tone={pb.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Bảng giá đa tầng</h2>
        <p className="text-xs text-outline">Thiết lập bảng giá theo nhóm khách hàng, hạng thành viên và thời gian hiệu lực</p>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[260px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm theo mã bảng giá, tên bảng giá, mô tả..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Hiện đã khóa</span>
        </label>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-6">
          <DataTable
            columns={columns}
            data={priceBooks}
            rowKey={(pb) => pb.id}
            loading={isLoading}
            onRowClick={selectPriceBook}
            rowClassName={(pb) => (selectedId === pb.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-6 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <BookOpen className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa bảng giá #${selectedId}` : 'Tạo bảng giá mới'}</h3>
            </div>
            {canEdit && (
              <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
                <Plus className="w-3.5 h-3.5" /> Mới
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã bảng giá *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={priceBookCode}
                onChange={(e) => setPriceBookCode(e.target.value)}
                placeholder="VD: BG-VIP"
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Tên bảng giá *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={priceBookName}
                onChange={(e) => setPriceBookName(e.target.value)}
                placeholder="VD: Bảng giá khách hàng VIP"
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Nhóm khách hàng (ID)</label>
              <input
                type="number"
                min={1}
                disabled={!canEdit}
                value={customerGroupId}
                onChange={(e) => setCustomerGroupId(e.target.value)}
                placeholder="Để trống = Tất cả"
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Hạng thành viên tối thiểu</label>
              <select
                disabled={!canEdit}
                value={minMemberTier}
                onChange={(e) => setMinMemberTier(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
              >
                <option value="">Tất cả hạng</option>
                <option value="1">Standard</option>
                <option value="2">Silver</option>
                <option value="3">Gold</option>
                <option value="4">VIP</option>
              </select>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày bắt đầu</label>
              <input
                type="date"
                disabled={!canEdit}
                value={startDate}
                onChange={(e) => setStartDate(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày kết thúc</label>
              <input
                type="date"
                disabled={!canEdit}
                value={endDate}
                onChange={(e) => setEndDate(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low"
              />
            </div>
          </div>

          <div className="flex items-center justify-between gap-3">
            <label className="inline-flex items-center gap-2 text-xs font-medium cursor-pointer">
              <input
                type="checkbox"
                disabled={!canEdit}
                checked={isDefault}
                onChange={(e) => setIsDefault(e.target.checked)}
              />
              <span>Đặt làm bảng giá mặc định</span>
            </label>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Mô tả</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Ghi chú phạm vi áp dụng bảng giá..."
              className="w-full px-2.5 py-1.5 rounded border border-input-border text-xs resize-none disabled:bg-surface-low"
            />
          </div>

          <div className="space-y-2 pt-1">
            <div className="flex items-center justify-between">
              <label className="text-[11px] font-semibold text-on-surface">Danh sách giá thuốc áp dụng</label>
              {canEdit && (
                <button
                  type="button"
                  onClick={addItemRow}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  <Plus className="w-3.5 h-3.5" /> Thêm thuốc
                </button>
              )}
            </div>

            <div className="space-y-2">
              {items.map((row, idx) => {
                const selectedDrug = drugs.find((d) => String(d.drugId) === row.drugId);
                return (
                  <div key={row.key} className="p-2.5 rounded-lg bg-surface-low border border-border-hairline space-y-1.5">
                    <div className="flex items-center gap-2">
                      <span className="text-[11px] font-mono-data font-bold text-outline w-5 shrink-0">#{idx + 1}</span>
                      <select
                        disabled={!canEdit}
                        value={row.drugId}
                        onChange={(e) => updateItemRow(row.key, 'drugId', e.target.value)}
                        className="flex-1 h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
                      >
                        <option value="">-- Chọn thuốc --</option>
                        {drugs.map((d) => (
                          <option key={d.drugId} value={String(d.drugId)}>
                            {d.drugCode} - {d.drugName} ({d.unit})
                          </option>
                        ))}
                      </select>
                      <input
                        type="number"
                        min={1}
                        step="100"
                        disabled={!canEdit}
                        value={row.customPrice}
                        onChange={(e) => updateItemRow(row.key, 'customPrice', e.target.value)}
                        placeholder="Giá áp dụng"
                        title="Giá áp dụng (VND)"
                        className="w-28 h-9 px-2 rounded border border-input-border text-xs font-mono-data text-right bg-surface-lowest disabled:bg-surface-low"
                      />
                      {canEdit && (
                        <button
                          type="button"
                          disabled={items.length <= 1}
                          onClick={() => removeItemRow(row.key)}
                          title="Xóa dòng"
                          className="h-9 w-9 rounded border border-input-border bg-surface-lowest hover:border-error text-error inline-flex items-center justify-center cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      )}
                    </div>
                    {selectedDrug && (
                      <div className="pl-7 text-[11px] text-outline">
                        Giá niêm yết: <span className="font-mono-data font-semibold">{selectedDrug.listPrice.toLocaleString('vi-VN')} đ</span>
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          </div>

          {canEdit && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Tạo bảng giá'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  disabled={toggleMutation.isPending}
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-9 px-3 rounded-md border border-input-border text-xs font-semibold inline-flex items-center gap-1 cursor-pointer disabled:opacity-60"
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5 text-error" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
