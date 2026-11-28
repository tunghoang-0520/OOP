import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { FolderTree, Lock, Plus, RefreshCw, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface DrugCategoryDto {
  id: number;
  groupCode: string;
  groupName: string;
  description: string | null;
  isActive: boolean;
}

interface DrugSummaryDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  drugGroupId: number;
  groupName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
  minimumStockLevel: number;
  isPrescriptionOnly: boolean;
  isActive: boolean;
}

export function DrugCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [categoryId, setCategoryId] = useState<string>('');
  const [rxFilter, setRxFilter] = useState<string>('');
  const [onlyBelowMin, setOnlyBelowMin] = useState(false);
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [drugCode, setDrugCode] = useState('');
  const [drugName, setDrugName] = useState('');
  const [drugGroupId, setDrugGroupId] = useState<number>(0);
  const [activeIngredient, setActiveIngredient] = useState('');
  const [unit, setUnit] = useState('Hộp');
  const [listPrice, setListPrice] = useState('0');
  const [minimumStockLevel, setMinimumStockLevel] = useState('10');
  const [isPrescriptionOnly, setIsPrescriptionOnly] = useState(false);
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [formError, setFormError] = useState<string | null>(null);

  const [catModalOpen, setCatModalOpen] = useState(false);

  const { data: categories = [] } = useQuery({
    queryKey: ['catalog-categories', true],
    queryFn: () => apiGet<DrugCategoryDto[]>('/api/catalog/categories?includeInactive=true'),
  });

  const activeCategories = useMemo(() => categories.filter((c) => c.isActive), [categories]);

  const { data: drugs = [], isLoading } = useQuery({
    queryKey: ['catalog-drugs', keyword, categoryId, rxFilter, onlyBelowMin, includeInactive],
    queryFn: () => {
      const params = new URLSearchParams();
      if (keyword.trim()) params.set('keyword', keyword.trim());
      if (categoryId) params.set('categoryId', categoryId);
      if (rxFilter === 'rx') params.set('isPrescriptionOnly', 'true');
      if (rxFilter === 'otc') params.set('isPrescriptionOnly', 'false');
      if (onlyBelowMin) params.set('onlyBelowMinStock', 'true');
      if (includeInactive) params.set('includeInactive', 'true');
      return apiGet<DrugSummaryDto[]>(`/api/catalog/drugs?${params.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setDrugCode('');
    setDrugName('');
    setDrugGroupId(activeCategories[0]?.id || 0);
    setActiveIngredient('');
    setUnit('Hộp');
    setListPrice('0');
    setMinimumStockLevel('10');
    setIsPrescriptionOnly(false);
    setSelectedIsActive(true);
    setFormError(null);
  };

  const selectRow = (d: DrugSummaryDto) => {
    setSelectedId(d.drugId);
    setDrugCode(d.drugCode);
    setDrugName(d.drugName);
    setDrugGroupId(d.drugGroupId);
    setActiveIngredient(d.activeIngredient);
    setUnit(d.unit);
    setListPrice(String(d.listPrice));
    setMinimumStockLevel(String(d.minimumStockLevel));
    setIsPrescriptionOnly(d.isPrescriptionOnly);
    setSelectedIsActive(d.isActive);
    setFormError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const priceNum = Number(listPrice);
      const minStockNum = Number(minimumStockLevel);
      if (!selectedId && !drugCode.trim()) throw new Error('Mã thuốc không được để trống.');
      if (!drugName.trim()) throw new Error('Tên thuốc không được để trống.');
      if (!drugGroupId) throw new Error('Vui lòng chọn nhóm thuốc.');
      if (!activeIngredient.trim()) throw new Error('Hoạt chất không được để trống.');
      if (Number.isNaN(priceNum) || priceNum <= 0) throw new Error('Giá niêm yết phải lớn hơn 0.');
      if (Number.isNaN(minStockNum) || minStockNum < 0) throw new Error('Định mức tối thiểu không hợp lệ.');

      if (selectedId) {
        await apiPut(`/api/catalog/drugs/${selectedId}`, {
          drugName: drugName.trim(),
          drugGroupId,
          activeIngredient: activeIngredient.trim(),
          unit: unit.trim(),
          listPrice: priceNum,
          minimumStockLevel: minStockNum,
          isPrescriptionOnly,
        });
      } else {
        await apiPost('/api/catalog/drugs', {
          drugCode: drugCode.trim(),
          drugName: drugName.trim(),
          drugGroupId,
          activeIngredient: activeIngredient.trim(),
          unit: unit.trim(),
          listPrice: priceNum,
          minimumStockLevel: minStockNum,
          isPrescriptionOnly,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật thuốc thành công.' : 'Thêm thuốc mới thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      if (!selectedId) startNew();
    },
    onError: (err) => {
      setFormError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lưu thuốc.');
    },
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) => apiPatch(`/api/catalog/drugs/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái thuốc.');
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (err) => toast.error(err instanceof ApiError ? err.message : 'Không thể đổi trạng thái.'),
  });

  const columns: DataTableColumn<DrugSummaryDto>[] = [
    {
      key: 'code',
      header: 'Mã thuốc',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.drugCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên thuốc & Hoạt chất',
      render: (r) => (
        <div>
          <div className="font-semibold text-on-surface">{r.drugName}</div>
          <div className="text-[11px] text-outline">{r.activeIngredient} • {r.groupName}</div>
        </div>
      ),
    },
    {
      key: 'type',
      header: 'Phân loại',
      render: (r) => (
        <StatusBadge
          label={r.isPrescriptionOnly ? 'Kê đơn (Rx)' : 'OTC'}
          tone={r.isPrescriptionOnly ? 'danger' : 'safe'}
        />
      ),
    },
    {
      key: 'stock',
      header: 'Tồn / ĐM',
      align: 'right',
      render: (r) => (
        <span
          className={cn(
            'font-mono-data font-bold',
            r.totalAvailableStock < r.minimumStockLevel ? 'text-error' : 'text-on-surface'
          )}
        >
          {formatNumber(r.totalAvailableStock)} / {formatNumber(r.minimumStockLevel)} {r.unit}
        </span>
      ),
    },
    {
      key: 'price',
      header: 'Giá niêm yết',
      align: 'right',
      render: (r) => <span className="font-mono-data font-semibold text-primary">{formatVnd(r.listPrice)}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => (
        <StatusBadge label={r.isActive ? 'Đang dùng' : 'Đã khóa'} tone={r.isActive ? 'safe' : 'neutral'} />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Thuốc &amp; Nhóm thuốc</h2>
          <p className="text-xs text-outline">Quản lý thông tin dược phẩm, hoạt chất, định mức tồn tối thiểu (BFD 2.1)</p>
        </div>
        {canEdit && (
          <button
            type="button"
            onClick={() => setCatModalOpen(true)}
            className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer"
          >
            <FolderTree className="w-4 h-4 text-primary" />
            <span>Quản lý Nhóm thuốc ({categories.length})</span>
          </button>
        )}
      </div>

      {/* Filter Bar */}
      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center">
        <div className="md:col-span-4 relative">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã, tên thuốc, hoạt chất..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
          />
        </div>
        <select
          value={categoryId}
          onChange={(e) => setCategoryId(e.target.value)}
          className="md:col-span-3 h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
        >
          <option value="">Tất cả nhóm thuốc</option>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>{c.groupName}</option>
          ))}
        </select>
        <select
          value={rxFilter}
          onChange={(e) => setRxFilter(e.target.value)}
          className="md:col-span-2 h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
        >
          <option value="">Tất cả Rx/OTC</option>
          <option value="rx">Thuốc kê đơn (Rx)</option>
          <option value="otc">Không kê đơn (OTC)</option>
        </select>
        <div className="md:col-span-3 flex items-center justify-between gap-2 text-xs">
          <label className="inline-flex items-center gap-1.5 cursor-pointer">
            <input type="checkbox" checked={onlyBelowMin} onChange={(e) => setOnlyBelowMin(e.target.checked)} />
            <span>Dưới ĐM</span>
          </label>
          <label className="inline-flex items-center gap-1.5 cursor-pointer">
            <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
            <span>Đã khóa</span>
          </label>
          <button
            type="button"
            onClick={() => {
              setKeyword('');
              setCategoryId('');
              setRxFilter('');
              setOnlyBelowMin(false);
              setIncludeInactive(false);
            }}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        </div>
      </div>

      {/* Main Split */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={drugs}
            rowKey={(r) => r.drugId}
            loading={isLoading}
            onRowClick={selectRow}
            rowClassName={(r) =>
              cn(
                selectedId === r.drugId && 'bg-secondary-fixed/25',
                r.totalAvailableStock < r.minimumStockLevel && 'bg-amber-50/60'
              )
            }
          />
        </div>

        {/* Detail Card */}
        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold text-on-surface">
              {selectedId ? `Sửa thuốc #${selectedId}` : 'Thêm thuốc mới'}
            </h3>
            {canEdit && (
              <button
                type="button"
                onClick={startNew}
                className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
              >
                <Plus className="w-3.5 h-3.5" /> Tạo mới
              </button>
            )}
          </div>

          <FormErrorBanner message={formError} />

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã thuốc *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={drugCode}
                onChange={(e) => setDrugCode(e.target.value)}
                placeholder="TH015"
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Đơn vị tính *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={unit}
                onChange={(e) => setUnit(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
              />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Tên biệt dược *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={drugName}
              onChange={(e) => setDrugName(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhóm thuốc *</label>
            <select
              disabled={!canEdit}
              value={drugGroupId}
              onChange={(e) => setDrugGroupId(Number(e.target.value))}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
            >
              <option value={0}>-- Chọn nhóm thuốc --</option>
              {activeCategories.map((c) => (
                <option key={c.id} value={c.id}>{c.groupName}</option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Hoạt chất chính *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={activeIngredient}
              onChange={(e) => setActiveIngredient(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Giá niêm yết (đ) *</label>
              <input
                type="number"
                min={0}
                disabled={!canEdit}
                value={listPrice}
                onChange={(e) => setListPrice(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Tồn tối thiểu *</label>
              <input
                type="number"
                min={0}
                disabled={!canEdit}
                value={minimumStockLevel}
                onChange={(e) => setMinimumStockLevel(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
          </div>

          <label className="flex items-center gap-2 text-xs font-medium text-on-surface cursor-pointer pt-1">
            <input
              type="checkbox"
              disabled={!canEdit}
              checked={isPrescriptionOnly}
              onChange={(e) => setIsPrescriptionOnly(e.target.checked)}
            />
            <span>Thuốc bán theo đơn bác sĩ (Rx)</span>
          </label>

          {canEdit && (
            <div className="flex gap-2 pt-2">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => {
                  setFormError(null);
                  saveMutation.mutate();
                }}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm thuốc mới'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className={cn(
                    'h-9 px-3 rounded-md text-xs font-semibold inline-flex items-center gap-1 cursor-pointer border',
                    selectedIsActive
                      ? 'bg-rose-50 border-rose-200 text-error hover:bg-rose-100'
                      : 'bg-emerald-50 border-emerald-200 text-tertiary hover:bg-emerald-100'
                  )}
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5" /> : <Unlock className="w-3.5 h-3.5" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở khóa'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>

      <CategoryManagerModal
        open={catModalOpen}
        onClose={() => setCatModalOpen(false)}
        categories={categories}
      />
    </div>
  );
}

function CategoryManagerModal({
  open,
  onClose,
  categories,
}: {
  open: boolean;
  onClose: () => void;
  categories: DrugCategoryDto[];
}) {
  const qc = useQueryClient();
  const [editId, setEditId] = useState<number | null>(null);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');
  const [err, setErr] = useState<string | null>(null);

  const reset = () => {
    setEditId(null);
    setCode('');
    setName('');
    setDesc('');
    setErr(null);
  };

  const saveCat = useMutation({
    mutationFn: async () => {
      if (!editId && !code.trim()) throw new Error('Mã nhóm không được để trống.');
      if (!name.trim()) throw new Error('Tên nhóm không được để trống.');
      if (editId) {
        await apiPut(`/api/catalog/categories/${editId}`, { groupName: name.trim(), description: desc.trim() || null });
      } else {
        await apiPost('/api/catalog/categories', { groupCode: code.trim(), groupName: name.trim(), description: desc.trim() || null });
      }
    },
    onSuccess: () => {
      toast.success(editId ? 'Cập nhật nhóm thuốc thành công.' : 'Thêm nhóm thuốc mới thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-categories'] });
      reset();
    },
    onError: (e) => setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu nhóm thuốc.'),
  });

  const toggleCat = useMutation({
    mutationFn: (c: DrugCategoryDto) =>
      apiPatch(`/api/catalog/categories/${c.id}/active`, { isActive: !c.isActive }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhóm thuốc.');
      qc.invalidateQueries({ queryKey: ['catalog-categories'] });
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quản lý Nhóm thuốc"
      subtitle="Thêm mới, chỉnh sửa hoặc khóa/mở khóa nhóm điều trị."
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={err} />

        <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end bg-surface-low p-3 rounded-lg">
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mã nhóm</label>
            <input
              type="text"
              disabled={Boolean(editId)}
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="NH07"
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest disabled:bg-surface-container"
            />
          </div>
          <div className="sm:col-span-4">
            <label className="block text-[11px] font-semibold mb-1">Tên nhóm *</label>
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mô tả</label>
            <input
              type="text"
              value={desc}
              onChange={(e) => setDesc(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-2 flex gap-1">
            <button
              type="button"
              onClick={() => saveCat.mutate()}
              className="flex-1 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
            >
              {editId ? 'Lưu' : 'Thêm'}
            </button>
            {editId && (
              <button type="button" onClick={reset} className="px-2 h-8 rounded border border-input-border text-xs cursor-pointer">
                Hủy
              </button>
            )}
          </div>
        </div>

        <div className="divide-y divide-surface-container border border-border-hairline rounded-lg overflow-hidden">
          {categories.map((c) => (
            <div key={c.id} className="px-3.5 py-2.5 flex items-center justify-between gap-2 text-xs bg-surface-lowest hover:bg-surface-low/50">
              <div>
                <span className="font-mono-data font-bold text-primary mr-2">{c.groupCode}</span>
                <span className="font-semibold text-on-surface">{c.groupName}</span>
                {c.description && <span className="text-outline ml-2">— {c.description}</span>}
              </div>
              <div className="flex items-center gap-2 shrink-0">
                <StatusBadge label={c.isActive ? 'Hoạt động' : 'Đã khóa'} tone={c.isActive ? 'safe' : 'neutral'} />
                <button
                  type="button"
                  onClick={() => {
                    setEditId(c.id);
                    setCode(c.groupCode);
                    setName(c.groupName);
                    setDesc(c.description || '');
                  }}
                  className="text-primary font-semibold hover:underline cursor-pointer"
                >
                  Sửa
                </button>
                <button
                  type="button"
                  onClick={() => toggleCat.mutate(c)}
                  className="text-on-surface-variant font-semibold hover:underline cursor-pointer"
                >
                  {c.isActive ? 'Khóa' : 'Mở'}
                </button>
              </div>
            </div>
          ))}
        </div>
      </div>
    </Modal>
  );
}
