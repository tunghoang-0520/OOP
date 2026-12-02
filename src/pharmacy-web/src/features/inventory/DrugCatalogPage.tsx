import { useEffect, useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Barcode,
  Download,
  FileSpreadsheet,
  FolderTree,
  Layers,
  Lock,
  Plus,
  RefreshCw,
  Search,
  Sparkles,
  Trash2,
  Unlock,
  Upload,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPostForm, apiPut, apiDownload, ApiError } from '../../lib/apiClient';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';
import { BarcodeLabelModal, generateEan13Barcode, type BarcodeLabelDrug } from './BarcodeLabelModal';
import { formatMultiLevelStock, useInventoryRules, type DrugUnitConversionDto } from './useInventoryRules';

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
  barcode: string | null;
  drugName: string;
  shortName: string | null;
  drugGroupId: number;
  groupName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
  pendingReceiveQuantity?: number;
  minimumStockLevel: number;
  maximumStockLevel?: number | null;
  isActive: boolean;
  isReturnable?: boolean;
  storageCondition?: string | null;
  storageLocation: string | null;
  nationalDrugCode: string | null;
  registrationNumber: string | null;
  dosageForm: string | null;
  concentration: string | null;
  manufacturer: string | null;
  countryOfOrigin: string | null;
  isPrescriptionDrug: boolean;
}

interface ImportDrugsResponse {
  createdCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  totalRows?: number;
  errors?: string[];
  message?: string;
}

interface NationalDrugReferenceDto {
  nationalDrugCode: string;
  registrationNumber: string;
  drugName: string;
  shortName: string;
  activeIngredient: string;
  dosageForm: string;
  concentration: string;
  manufacturer: string;
  countryOfOrigin: string;
  isPrescriptionDrug: boolean;
  unit: string;
  listPrice: number;
}

type FormTab = 'general' | 'gpp' | 'warehouse';
type RxFilter = 'all' | 'rx' | 'otc';

export function DrugCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const { rules } = useInventoryRules();
  const importInputRef = useRef<HTMLInputElement | null>(null);

  const [keyword, setKeyword] = useState('');
  const [categoryId, setCategoryId] = useState<string>('');
  const [rxFilter, setRxFilter] = useState<RxFilter>('all');
  const [onlyBelowMin, setOnlyBelowMin] = useState(false);
  const [includeInactive, setIncludeInactive] = useState(false);

  const [activeTab, setActiveTab] = useState<FormTab>('general');
  const [selectedId, setSelectedId] = useState<number | null>(null);

  // Tab 1: Thông tin chung
  const [drugCode, setDrugCode] = useState('');
  const [drugName, setDrugName] = useState('');
  const [shortName, setShortName] = useState('');
  const [barcode, setBarcode] = useState('');
  const [drugGroupId, setDrugGroupId] = useState<number>(0);
  const [activeIngredient, setActiveIngredient] = useState('');
  const [unit, setUnit] = useState('Hộp');
  const [listPrice, setListPrice] = useState('0');
  const [minimumStockLevel, setMinimumStockLevel] = useState('10');
  const [maximumStockLevel, setMaximumStockLevel] = useState('');
  const [pendingReceiveQuantity, setPendingReceiveQuantity] = useState<number>(0);
  const [isReturnable, setIsReturnable] = useState(true);
  const [selectedIsActive, setSelectedIsActive] = useState(true);

  // Tab 2: Thông tin GPP / Dược QG
  const [isPrescriptionDrug, setIsPrescriptionDrug] = useState(false);
  const [nationalDrugCode, setNationalDrugCode] = useState('');
  const [registrationNumber, setRegistrationNumber] = useState('');
  const [dosageForm, setDosageForm] = useState('');
  const [concentration, setConcentration] = useState('');
  const [manufacturer, setManufacturer] = useState('');
  const [countryOfOrigin, setCountryOfOrigin] = useState('');

  // Tab 3: Kho & Quy đổi ĐVT
  const [storageCondition, setStorageCondition] = useState('');
  const [storageLocation, setStorageLocation] = useState('');

  const [formError, setFormError] = useState<string | null>(null);
  const [catModalOpen, setCatModalOpen] = useState(false);
  const [unitModalOpen, setUnitModalOpen] = useState(false);
  const [barcodeModalOpen, setBarcodeModalOpen] = useState(false);
  const [nationalRefModalOpen, setNationalRefModalOpen] = useState(false);
  const [nationalRefKeyword, setNationalRefKeyword] = useState('');
  const [isExporting, setIsExporting] = useState(false);

  const { data: nationalRefResults = [], isFetching: isSearchingNationalRef } = useQuery({
    queryKey: ['national-drug-reference', nationalRefKeyword],
    enabled: nationalRefModalOpen,
    queryFn: () => {
      const p = new URLSearchParams();
      if (nationalRefKeyword.trim()) p.set('keyword', nationalRefKeyword.trim());
      return apiGet<NationalDrugReferenceDto[]>(`/api/catalog/drugs/national-reference?${p.toString()}`);
    },
  });

  const applyNationalDrugReference = (item: NationalDrugReferenceDto) => {
    setDrugName(item.drugName);
    setShortName(item.shortName);
    setActiveIngredient(item.activeIngredient);
    setNationalDrugCode(item.nationalDrugCode);
    setRegistrationNumber(item.registrationNumber);
    setDosageForm(item.dosageForm);
    setConcentration(item.concentration);
    setManufacturer(item.manufacturer);
    setCountryOfOrigin(item.countryOfOrigin);
    setIsPrescriptionDrug(item.isPrescriptionDrug);
    setUnit(item.unit);
    setListPrice(String(item.listPrice));
    setNationalRefModalOpen(false);
    toast.success(`Đã điền thông tin GPP cho "${item.drugName}" từ kho thuốc QG.`);
  };

  const { data: categories = [] } = useQuery({
    queryKey: ['catalog-categories', true],
    queryFn: () => apiGet<DrugCategoryDto[]>('/api/catalog/categories?includeInactive=true'),
  });

  const activeCategories = useMemo(() => categories.filter((c) => c.isActive), [categories]);

  const buildFilterParams = () => {
    const params = new URLSearchParams();
    if (keyword.trim()) params.set('keyword', keyword.trim());
    if (categoryId) params.set('categoryId', categoryId);
    if (rxFilter === 'rx') params.set('isPrescriptionDrug', 'true');
    if (rxFilter === 'otc') params.set('isPrescriptionDrug', 'false');
    if (onlyBelowMin) params.set('onlyBelowMinStock', 'true');
    if (includeInactive) params.set('includeInactive', 'true');
    return params;
  };

  const { data: drugs = [], isLoading } = useQuery({
    queryKey: ['catalog-drugs', keyword, categoryId, rxFilter, onlyBelowMin, includeInactive],
    queryFn: () => {
      const params = buildFilterParams();
      return apiGet<DrugSummaryDto[]>(`/api/catalog/drugs?${params.toString()}`);
    },
  });

  const { data: unitConversionsByDrug = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => apiGet<Record<number, DrugUnitConversionDto[]>>('/api/catalog/drugs/units'),
  });

  const startNew = () => {
    setSelectedId(null);
    setActiveTab('general');
    setDrugCode('');
    setDrugName('');
    setShortName('');
    setBarcode('');
    setDrugGroupId(activeCategories[0]?.id || 0);
    setActiveIngredient('');
    setUnit(rules.standardUnits[0] || 'Hộp');
    setListPrice('0');
    setMinimumStockLevel(String(rules.defaultMinStockThreshold));
    setMaximumStockLevel('');
    setPendingReceiveQuantity(0);
    setIsReturnable(true);
    setSelectedIsActive(true);

    setIsPrescriptionDrug(false);
    setNationalDrugCode('');
    setRegistrationNumber('');
    setDosageForm('');
    setConcentration('');
    setManufacturer('');
    setCountryOfOrigin('');

    setStorageCondition('');
    setStorageLocation('');
    setFormError(null);
  };

  const selectRow = (d: DrugSummaryDto) => {
    setSelectedId(d.drugId);
    setDrugCode(d.drugCode);
    setDrugName(d.drugName);
    setShortName(d.shortName ?? '');
    setBarcode(d.barcode ?? '');
    setDrugGroupId(d.drugGroupId);
    setActiveIngredient(d.activeIngredient);
    setUnit(d.unit);
    setListPrice(String(d.listPrice));
    setMinimumStockLevel(String(d.minimumStockLevel));
    setMaximumStockLevel(d.maximumStockLevel != null ? String(d.maximumStockLevel) : '');
    setPendingReceiveQuantity(d.pendingReceiveQuantity ?? 0);
    setIsReturnable(d.isReturnable ?? true);
    setSelectedIsActive(d.isActive);

    setIsPrescriptionDrug(Boolean(d.isPrescriptionDrug));
    setNationalDrugCode(d.nationalDrugCode ?? '');
    setRegistrationNumber(d.registrationNumber ?? '');
    setDosageForm(d.dosageForm ?? '');
    setConcentration(d.concentration ?? '');
    setManufacturer(d.manufacturer ?? '');
    setCountryOfOrigin(d.countryOfOrigin ?? '');

    setStorageCondition(d.storageCondition ?? '');
    setStorageLocation(d.storageLocation ?? '');
    setFormError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const priceNum = Number(listPrice);
      const minStockNum = Number(minimumStockLevel);
      const maxStockNum = maximumStockLevel.trim() ? Number(maximumStockLevel.trim()) : null;
      if (!selectedId && !drugCode.trim()) throw new Error('Mã thuốc không được để trống.');
      if (!drugName.trim()) throw new Error('Tên thuốc không được để trống.');
      if (!drugGroupId) throw new Error('Vui lòng chọn nhóm thuốc.');
      if (!activeIngredient.trim()) throw new Error('Hoạt chất không được để trống.');
      if (!unit.trim()) throw new Error('Đơn vị tính cơ bản không được để trống.');
      if (Number.isNaN(priceNum) || priceNum <= 0) throw new Error('Giá niêm yết phải lớn hơn 0.');
      if (Number.isNaN(minStockNum) || minStockNum < 0) throw new Error('Định mức tối thiểu không hợp lệ.');
      if (maxStockNum !== null && (Number.isNaN(maxStockNum) || maxStockNum < minStockNum)) {
        throw new Error('Định mức tối đa phải >= tồn tối thiểu.');
      }

      const commonPayload = {
        drugName: drugName.trim(),
        shortName: shortName.trim() || null,
        drugGroupId,
        activeIngredient: activeIngredient.trim(),
        unit: unit.trim(),
        listPrice: priceNum,
        minimumStockLevel: minStockNum,
        maximumStockLevel: maxStockNum,
        storageCondition: storageCondition.trim() || null,
        storageLocation: storageLocation.trim() || null,
        isReturnable,
        barcode: barcode.trim() || null,
        isPrescriptionDrug,
        nationalDrugCode: nationalDrugCode.trim() || null,
        registrationNumber: registrationNumber.trim() || null,
        dosageForm: dosageForm.trim() || null,
        concentration: concentration.trim() || null,
        manufacturer: manufacturer.trim() || null,
        countryOfOrigin: countryOfOrigin.trim() || null,
      };

      if (selectedId) {
        await apiPut(`/api/catalog/drugs/${selectedId}`, commonPayload);
      } else {
        await apiPost('/api/catalog/drugs', {
          drugCode: drugCode.trim(),
          ...commonPayload,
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

  const importMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<ImportDrugsResponse>('/api/catalog/drugs/import', formData);
    },
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      const created = res?.createdCount ?? 0;
      const updated = res?.updatedCount ?? 0;
      const skipped = res?.skippedCount ?? 0;
      if (res?.message) {
        toast.success(res.message);
      } else {
        toast.success(`Nhập danh mục hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`);
      }
      if (res?.errors && res.errors.length > 0) {
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${res.errors[0]}`);
      }
    },
    onError: (err) => {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp danh mục.');
    },
  });

  const handleExport = async (format: 'xlsx' | 'csv') => {
    try {
      setIsExporting(true);
      const params = buildFilterParams();
      params.set('format', format);
      await apiDownload(`/api/catalog/drugs/export?${params.toString()}`, `danh-muc-thuoc.${format}`);
      toast.success(`Đã xuất tệp ${format.toUpperCase()}.`);
    } catch (err) {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể xuất danh mục.');
    } finally {
      setIsExporting(false);
    }
  };

  const barcodeTargetDrug: BarcodeLabelDrug | null = selectedId
    ? {
        drugId: selectedId,
        drugCode,
        drugName,
        barcode: barcode.trim() || null,
        unit,
        listPrice: Number(listPrice) || 0,
      }
    : null;

  const columns: DataTableColumn<DrugSummaryDto>[] = [
    {
      key: 'code',
      header: 'Mã thuốc',
      render: (r) => (
        <div>
          <div className="flex items-center gap-1.5">
            <span className="font-mono-data font-bold text-primary">{r.drugCode}</span>
            <span
              className={cn(
                'px-1.5 py-0.5 rounded text-[10px] font-bold leading-none',
                r.isPrescriptionDrug
                  ? 'bg-rose-100 text-rose-700'
                  : 'bg-sky-100 text-sky-700'
              )}
            >
              {r.isPrescriptionDrug ? 'Rx' : 'OTC'}
            </span>
          </div>
          {r.barcode && (
            <div className="text-[10px] font-mono-data text-outline">{r.barcode}</div>
          )}
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Tên thuốc & Hoạt chất',
      render: (r) => (
        <div>
          <div className="font-semibold text-on-surface">
            {r.drugName}
            {r.shortName && (
              <span className="ml-1.5 text-[11px] font-normal text-outline">({r.shortName})</span>
            )}
          </div>
          <div className="text-[11px] text-outline">
            {r.activeIngredient} • {r.groupName}
            {r.registrationNumber ? ` • SĐK: ${r.registrationNumber}` : ''}
          </div>
        </div>
      ),
    },
    {
      key: 'stock',
      header: 'Tồn / ĐM',
      align: 'right',
      render: (r) => {
        const effMax = r.maximumStockLevel ?? rules.defaultMaxStockThreshold;
        const isBelowMin = r.totalAvailableStock <= r.minimumStockLevel;
        const isOverMax = effMax > 0 && r.totalAvailableStock >= effMax;
        const multiLevel = formatMultiLevelStock(
          r.totalAvailableStock,
          r.unit,
          unitConversionsByDrug[r.drugId]
        );
        const pendingQty = r.pendingReceiveQuantity ?? 0;
        return (
          <div className="text-right">
            {multiLevel ? (
              <>
                <div
                  className={cn(
                    'font-mono-data font-bold text-xs',
                    isBelowMin ? 'text-error' : isOverMax ? 'text-amber-700' : 'text-on-surface'
                  )}
                >
                  {multiLevel}
                </div>
                <div className="text-[10px] text-outline font-mono-data">
                  ({formatNumber(r.totalAvailableStock)} / ĐM {formatNumber(r.minimumStockLevel)} {r.unit})
                </div>
              </>
            ) : (
              <span
                className={cn(
                  'font-mono-data font-bold',
                  isBelowMin ? 'text-error' : isOverMax ? 'text-amber-700' : 'text-on-surface'
                )}
              >
                {formatNumber(r.totalAvailableStock)} / {formatNumber(r.minimumStockLevel)} {r.unit}
              </span>
            )}
            {effMax > 0 && (
              <div className="text-[10px] text-outline font-mono-data">Max: {formatNumber(effMax)}</div>
            )}
            {pendingQty > 0 && (
              <div className="mt-0.5">
                <span className="inline-flex items-center px-1.5 py-0.5 rounded bg-sky-50 text-sky-700 border border-sky-200 text-[10px] font-mono-data font-semibold">
                  Đang về: +{formatNumber(pendingQty)}
                </span>
              </div>
            )}
          </div>
        );
      },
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
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Thuốc &amp; Nhóm thuốc</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => {
              if (!selectedId) {
                toast.info('Vui lòng chọn một thuốc trong bảng để in tem mã vạch.');
                return;
              }
              setBarcodeModalOpen(true);
            }}
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer"
          >
            <Barcode className="w-4 h-4 text-primary" />
            <span>In tem mã vạch</span>
          </button>

          <button
            type="button"
            disabled={isExporting}
            onClick={() => handleExport('xlsx')}
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer disabled:opacity-50"
          >
            <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
            <span>Xuất Excel</span>
          </button>

          <button
            type="button"
            disabled={isExporting}
            onClick={() => handleExport('csv')}
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer disabled:opacity-50"
          >
            <Download className="w-4 h-4 text-primary" />
            <span>Xuất CSV</span>
          </button>

          {canEdit && (
            <>
              <input
                ref={importInputRef}
                type="file"
                accept=".xlsx,.csv"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) {
                    importMutation.mutate(file);
                    e.target.value = '';
                  }
                }}
              />
              <button
                type="button"
                disabled={importMutation.isPending}
                onClick={() => importInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer disabled:opacity-50"
              >
                <Upload className="w-4 h-4 text-primary" />
                <span>{importMutation.isPending ? 'Đang nhập...' : 'Nhập CSV/Excel'}</span>
              </button>

              <button
                type="button"
                onClick={() => setCatModalOpen(true)}
                className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer"
              >
                <FolderTree className="w-4 h-4 text-primary" />
                <span>Nhóm thuốc ({categories.length})</span>
              </button>
            </>
          )}
        </div>
      </div>

      {/* Filter Bar */}
      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center">
        <div className="md:col-span-4 relative">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã, tên, viết tắt, mã vạch, SĐK, hoạt chất..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
          />
        </div>
        <select
          value={categoryId}
          onChange={(e) => setCategoryId(e.target.value)}
          className="md:col-span-2 h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
        >
          <option value="">Tất cả nhóm thuốc</option>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>{c.groupName}</option>
          ))}
        </select>
        <select
          value={rxFilter}
          onChange={(e) => setRxFilter(e.target.value as RxFilter)}
          className="md:col-span-2 h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
        >
          <option value="all">Tất cả (Rx &amp; OTC)</option>
          <option value="rx">Thuốc kê đơn (Rx)</option>
          <option value="otc">Thuốc không đơn (OTC)</option>
        </select>
        <div className="md:col-span-4 flex items-center justify-between gap-2 text-xs">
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
              setRxFilter('all');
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
        <div className="lg:col-span-7">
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

        {/* Detail Card with 3 Tabs */}
        <div className="lg:col-span-5 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <h3 className="font-headline text-sm font-bold text-on-surface">
                {selectedId ? `Sửa thuốc #${selectedId}` : 'Thêm thuốc mới'}
              </h3>
              {selectedId && (
                <StatusBadge
                  label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'}
                  tone={selectedIsActive ? 'safe' : 'neutral'}
                />
              )}
            </div>
            {canEdit && (
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => {
                    setNationalRefKeyword(drugName.trim() || activeIngredient.trim() || '');
                    setNationalRefModalOpen(true);
                  }}
                  className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-secondary-fixed text-primary text-[11px] font-semibold hover:opacity-90 cursor-pointer"
                >
                  <Search className="w-3 h-3" /> Tra cứu kho thuốc QG
                </button>
                <button
                  type="button"
                  onClick={startNew}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  <Plus className="w-3.5 h-3.5" /> Tạo mới
                </button>
              </div>
            )}
          </div>

          {/* 3 Form Tabs */}
          <div className="grid grid-cols-3 gap-1 p-1 rounded-lg bg-surface-low border border-border-hairline">
            {(
              [
                { id: 'general', label: 'Thông tin chung' },
                { id: 'gpp', label: 'GPP / Dược QG' },
                { id: 'warehouse', label: 'Kho & Quy đổi ĐVT' },
              ] as const
            ).map((tab) => (
              <button
                key={tab.id}
                type="button"
                onClick={() => setActiveTab(tab.id)}
                className={cn(
                  'h-8 px-2 rounded-md text-[11px] font-semibold transition-colors cursor-pointer truncate',
                  activeTab === tab.id
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-outline hover:text-on-surface'
                )}
              >
                {tab.label}
              </button>
            ))}
          </div>

          <FormErrorBanner message={formError} />

          {/* Tab 1: Thông tin chung */}
          {activeTab === 'general' && (
            <div className="space-y-3">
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
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">ĐVT cơ bản *</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={unit}
                    onChange={(e) => setUnit(e.target.value)}
                    placeholder="Hộp / Chai / Viên"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div className="sm:col-span-2">
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Tên thuốc *</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={drugName}
                    onChange={(e) => setDrugName(e.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Tên viết tắt</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={shortName}
                    onChange={(e) => setShortName(e.target.value)}
                    placeholder="VD: PARA500"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã vạch (Barcode)</label>
                <div className="flex gap-1.5">
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={barcode}
                    onChange={(e) => setBarcode(e.target.value)}
                    placeholder="VD: 8934567890123 (tùy chọn)"
                    className="flex-1 h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                  {canEdit && (
                    <button
                      type="button"
                      onClick={() => setBarcode(generateEan13Barcode(drugCode))}
                      title="Tự sinh mã vạch EAN-13"
                      className="h-9 px-2.5 rounded-md bg-secondary-fixed text-primary text-xs font-semibold inline-flex items-center gap-1 hover:opacity-90 cursor-pointer shrink-0"
                    >
                      <Sparkles className="w-3.5 h-3.5" />
                      <span>Tự sinh</span>
                    </button>
                  )}
                </div>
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

              <div className="grid grid-cols-3 gap-3">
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
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                    Tồn tối đa (mặc định {rules.defaultMaxStockThreshold})
                  </label>
                  <input
                    type="number"
                    min={0}
                    disabled={!canEdit}
                    placeholder="Mặc định hệ thống"
                    value={maximumStockLevel}
                    onChange={(e) => setMaximumStockLevel(e.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
              </div>

              {selectedId !== null && (
                <div className="flex items-center justify-between px-3 py-2 rounded-lg bg-sky-50/70 border border-sky-200 text-xs">
                  <span className="font-semibold text-sky-900">Hàng đang về (PO đã duyệt)</span>
                  <span className="font-mono-data font-bold text-sky-700">
                    {formatNumber(pendingReceiveQuantity)} {unit}
                  </span>
                </div>
              )}

              <div className="flex items-center justify-between pt-1">
                <label className="inline-flex items-center gap-2 text-xs text-on-surface cursor-pointer">
                  <input
                    type="checkbox"
                    disabled={!canEdit}
                    checked={isReturnable}
                    onChange={(e) => setIsReturnable(e.target.checked)}
                  />
                  <span>Cho phép đổi trả</span>
                </label>
                <span className="text-[11px] text-outline">
                  Trạng thái: <strong className="text-on-surface">{selectedIsActive ? 'Hoạt động' : 'Đã khóa'}</strong>
                </span>
              </div>
            </div>
          )}

          {/* Tab 2: Thông tin GPP / Dược QG */}
          {activeTab === 'gpp' && (
            <div className="space-y-3">
              <div className="p-2.5 rounded-lg bg-surface-low border border-border-hairline">
                <label className="inline-flex items-center gap-2 text-xs font-semibold text-on-surface cursor-pointer">
                  <input
                    type="checkbox"
                    disabled={!canEdit}
                    checked={isPrescriptionDrug}
                    onChange={(e) => setIsPrescriptionDrug(e.target.checked)}
                  />
                  <span>Thuốc kê đơn (Rx) — yêu cầu đơn bác sĩ khi bán</span>
                </label>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã thuốc QG</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={nationalDrugCode}
                    onChange={(e) => setNationalDrugCode(e.target.value)}
                    placeholder="VD: DQGVN-00123"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số đăng ký</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={registrationNumber}
                    onChange={(e) => setRegistrationNumber(e.target.value)}
                    placeholder="VD: VD-12345-21"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Dạng bào chế</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={dosageForm}
                    onChange={(e) => setDosageForm(e.target.value)}
                    placeholder="Viên nén, Hỗn dịch..."
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Hàm lượng</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={concentration}
                    onChange={(e) => setConcentration(e.target.value)}
                    placeholder="500mg, 250mg/5ml..."
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Hãng sản xuất</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={manufacturer}
                    onChange={(e) => setManufacturer(e.target.value)}
                    placeholder="DHG Pharma, Sanofi..."
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nước sản xuất</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={countryOfOrigin}
                    onChange={(e) => setCountryOfOrigin(e.target.value)}
                    placeholder="Việt Nam, Pháp..."
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
              </div>
            </div>
          )}

          {/* Tab 3: Kho & Quy đổi ĐVT */}
          {activeTab === 'warehouse' && (
            <div className="space-y-3.5">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Điều kiện bảo quản</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={storageCondition}
                    onChange={(e) => setStorageCondition(e.target.value)}
                    placeholder="Nơi khô mát, dưới 30°C"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Vị trí lưu kho</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={storageLocation}
                    onChange={(e) => setStorageLocation(e.target.value)}
                    placeholder="Kệ A1 - Tầng 2"
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                  />
                </div>
              </div>

              <div className="border-t border-surface-container pt-3 space-y-2.5">
                <div className="flex items-center justify-between">
                  <h4 className="text-xs font-bold text-on-surface">Quy đổi đơn vị tính đa cấp (Hộp / Vỉ / Viên)</h4>
                  {selectedId !== null && (
                    <span className="text-[11px] text-outline">ĐVT gốc: {unit || '—'}</span>
                  )}
                </div>

                {selectedId === null ? (
                  <div className="p-3 rounded-lg bg-surface-low border border-border-hairline text-xs text-outline">
                    Vui lòng lưu thuốc mới trước để cấu hình bảng đơn vị quy đổi (Hộp / Vỉ / Viên).
                  </div>
                ) : (
                  <button
                    type="button"
                    onClick={() => setUnitModalOpen(true)}
                    className="w-full h-9 px-3 rounded-md border border-primary/40 bg-secondary-fixed/50 text-primary text-xs font-semibold inline-flex items-center justify-center gap-1.5 hover:bg-secondary-fixed cursor-pointer"
                  >
                    <Layers className="w-3.5 h-3.5" />
                    <span>Mở bảng quy đổi đơn vị ({unit || 'ĐVT'})</span>
                  </button>
                )}
              </div>
            </div>
          )}

          {canEdit && (
            <div className="flex gap-2 pt-2 border-t border-surface-container">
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

      <BarcodeLabelModal
        open={barcodeModalOpen}
        onClose={() => setBarcodeModalOpen(false)}
        drug={barcodeTargetDrug}
        onSaveGeneratedBarcode={(generated) => {
          setBarcode(generated);
          toast.success('Đã tự sinh mã vạch mới. Nhấn "Lưu cập nhật" để lưu vào hồ sơ thuốc.');
        }}
      />

      {selectedId && (
        <UnitConversionModal
          open={unitModalOpen}
          onClose={() => setUnitModalOpen(false)}
          drugId={selectedId}
          drugName={drugName}
          baseUnit={unit}
          basePrice={Number(listPrice) || 0}
          standardUnits={rules.standardUnits}
          canEdit={canEdit}
        />
      )}

      <Modal
        open={nationalRefModalOpen}
        onClose={() => setNationalRefModalOpen(false)}
        title="Tra cứu kho thuốc Dược Quốc Gia (GPP)"
        subtitle="Chọn một thuốc chuẩn để tự động điền toàn bộ thông tin chung và GPP trong 1 cú nhấp"
        maxWidthClass="max-w-3xl"
      >
        <div className="space-y-3">
          <div className="relative">
            <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={nationalRefKeyword}
              onChange={(e) => setNationalRefKeyword(e.target.value)}
              placeholder="Tìm theo tên thuốc, hoạt chất, mã DQG, số đăng ký, hãng SX..."
              className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
              autoFocus
            />
          </div>

          <div className="border border-border-hairline rounded-lg divide-y divide-border-hairline max-h-96 overflow-y-auto">
            {isSearchingNationalRef ? (
              <div className="p-6 text-center text-xs text-outline">Đang tra cứu kho thuốc QG...</div>
            ) : nationalRefResults.length === 0 ? (
              <div className="p-6 text-center text-xs text-outline">Không tìm thấy thuốc phù hợp trong kho tham chiếu.</div>
            ) : (
              nationalRefResults.map((item) => (
                <button
                  key={item.nationalDrugCode}
                  type="button"
                  onClick={() => applyNationalDrugReference(item)}
                  className="w-full text-left px-3.5 py-2.5 hover:bg-surface-low/80 transition-colors cursor-pointer flex items-start justify-between gap-3"
                >
                  <div className="space-y-0.5">
                    <div className="flex items-center gap-2 flex-wrap">
                      <span className="font-semibold text-xs text-on-surface">{item.drugName}</span>
                      <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-container text-primary font-semibold">
                        {item.nationalDrugCode}
                      </span>
                      <span className="font-mono-data text-[10px] text-outline">SĐK: {item.registrationNumber}</span>
                      <StatusBadge
                        label={item.isPrescriptionDrug ? 'Thuốc kê đơn (Rx)' : 'Không kê đơn (OTC)'}
                        tone={item.isPrescriptionDrug ? 'warning' : 'mint'}
                      />
                    </div>
                    <div className="text-[11px] text-on-surface-variant">
                      {item.activeIngredient} • {item.dosageForm} ({item.concentration})
                    </div>
                    <div className="text-[11px] text-outline">
                      NSX: {item.manufacturer} ({item.countryOfOrigin})
                    </div>
                  </div>
                  <div className="text-right shrink-0">
                    <div className="font-mono-data text-xs font-bold text-primary">{formatVnd(item.listPrice)}</div>
                    <div className="text-[11px] text-outline">ĐVT: {item.unit}</div>
                    <div className="text-[10px] font-semibold text-primary mt-1">Chọn điền →</div>
                  </div>
                </button>
              ))
            )}
          </div>
        </div>
      </Modal>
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

interface EditableUnitRow {
  unitName: string;
  conversionFactor: string;
  sellingPrice: string;
  barcode: string;
  isBaseUnit: boolean;
}

function UnitConversionModal({
  open,
  onClose,
  drugId,
  drugName,
  baseUnit,
  basePrice,
  standardUnits,
  canEdit,
}: {
  open: boolean;
  onClose: () => void;
  drugId: number;
  drugName: string;
  baseUnit: string;
  basePrice: number;
  standardUnits: string[];
  canEdit: boolean;
}) {
  const qc = useQueryClient();
  const [rows, setRows] = useState<EditableUnitRow[]>([]);
  const [err, setErr] = useState<string | null>(null);

  const { data: existing, isLoading } = useQuery({
    queryKey: ['drug-unit-conversions', drugId],
    queryFn: () => apiGet<DrugUnitConversionDto[]>(`/api/catalog/drugs/${drugId}/units`),
    enabled: open && drugId > 0,
  });

  useEffect(() => {
    if (!open || isLoading) return;
    setErr(null);
    if (existing && existing.length > 0) {
      setRows(
        existing.map((x) => ({
          unitName: x.unitName,
          conversionFactor: String(x.conversionFactor),
          sellingPrice: String(x.sellingPrice),
          barcode: x.barcode ?? '',
          isBaseUnit: x.isBaseUnit,
        }))
      );
    } else {
      setRows([
        {
          unitName: baseUnit || 'Viên',
          conversionFactor: '1',
          sellingPrice: String(basePrice > 0 ? basePrice : 1000),
          barcode: '',
          isBaseUnit: true,
        },
      ]);
    }
  }, [open, isLoading, existing, baseUnit, basePrice]);

  const saveMutation = useMutation({
    mutationFn: () => {
      const payload = rows.map((r) => {
        const factor = Number(r.conversionFactor);
        const price = Number(r.sellingPrice);
        if (!r.unitName.trim()) throw new Error('Tên đơn vị không được để trống.');
        if (!Number.isInteger(factor) || factor < 1) throw new Error(`Hệ số quy đổi của "${r.unitName}" phải >= 1.`);
        if (Number.isNaN(price) || price <= 0) throw new Error(`Giá bán của "${r.unitName}" phải > 0.`);
        return {
          unitName: r.unitName.trim(),
          conversionFactor: r.isBaseUnit ? 1 : factor,
          sellingPrice: price,
          barcode: r.barcode.trim() || null,
          isBaseUnit: r.isBaseUnit,
        };
      });

      return apiPut<DrugUnitConversionDto[]>(`/api/catalog/drugs/${drugId}/units`, { items: payload });
    },
    onSuccess: () => {
      setErr(null);
      toast.success('Đã lưu bảng quy đổi đơn vị tính.');
      qc.invalidateQueries({ queryKey: ['drug-unit-conversions', drugId] });
      qc.invalidateQueries({ queryKey: ['all-drug-unit-conversions'] });
      onClose();
    },
    onError: (e) => {
      setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể lưu quy đổi đơn vị.');
    },
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quy đổi Đơn vị tính đa cấp"
      subtitle={`${drugName} • Đơn vị cơ bản: ${baseUnit}`}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-3">
        <FormErrorBanner message={err} />
        {(() => {
          const normalizedBase = (baseUnit || '').trim().toLowerCase();
          const isPackageBase = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(normalizedBase);
          const exampleText = isPackageBase
            ? `VD: 1 Lốc = 5 ${baseUnit}, 1 Thùng = 20 ${baseUnit}`
            : `VD: 1 Vỉ = 10 ${baseUnit || 'Viên'}, 1 Hộp = 100 ${baseUnit || 'Viên'}`;
          return (
            <p className="text-xs text-outline">
              Thiết lập các đơn vị đóng gói lớn hơn đơn vị cơ bản <strong>{baseUnit || 'ĐVT'}</strong> ({exampleText}) kèm giá bán và mã vạch riêng.
              {isPackageBase && (
                <span className="block mt-0.5 text-[11px] text-amber-700">
                  Lưu ý: Đơn vị cơ bản hiện tại là &ldquo;{baseUnit}&rdquo; (hệ số 1). Nếu muốn quy đổi từ Viên/Vỉ lên Hộp, hãy đổi Đơn vị cơ bản của thuốc về &ldquo;Viên&rdquo;.
                </span>
              )}
            </p>
          );
        })()}

        {isLoading ? (
          <div className="py-6 text-center text-xs text-outline">Đang tải quy đổi đơn vị...</div>
        ) : (
          <div className="space-y-2 max-h-80 overflow-y-auto">
            {rows.map((row, idx) => (
              <div
                key={idx}
                className="grid grid-cols-12 gap-2 items-center p-2.5 rounded-lg border border-border-hairline bg-surface-base text-xs"
              >
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Đơn vị</label>
                  <input
                    type="text"
                    list="modal-standard-units"
                    disabled={!canEdit}
                    value={row.unitName}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, unitName: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs"
                  />
                </div>
                <div className="col-span-2">
                  <label className="block text-[10px] text-outline mb-0.5">Quy đổi ({baseUnit})</label>
                  <input
                    type="number"
                    min={1}
                    disabled={!canEdit || row.isBaseUnit}
                    value={row.isBaseUnit ? '1' : row.conversionFactor}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, conversionFactor: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data disabled:bg-surface-low"
                  />
                </div>
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Giá bán (đ)</label>
                  <input
                    type="number"
                    min={1}
                    disabled={!canEdit}
                    value={row.sellingPrice}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, sellingPrice: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data"
                  />
                </div>
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Mã vạch riêng</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={row.barcode}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, barcode: e.target.value };
                      setRows(next);
                    }}
                    placeholder="Tùy chọn"
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data"
                  />
                </div>
                <div className="col-span-1 flex justify-end pt-4">
                  {canEdit && !row.isBaseUnit && (
                    <button
                      type="button"
                      onClick={() => setRows(rows.filter((_, i) => i !== idx))}
                      className="p-1.5 text-error hover:bg-rose-50 rounded cursor-pointer"
                      title="Xóa đơn vị"
                    >
                      <Trash2 className="w-3.5 h-3.5" />
                    </button>
                  )}
                </div>
              </div>
            ))}
            <datalist id="modal-standard-units">
              {standardUnits.map((u) => (
                <option key={u} value={u} />
              ))}
            </datalist>
          </div>
        )}

        {canEdit && (
          <div className="flex items-center justify-between pt-2 border-t border-surface-container">
            <button
              type="button"
              onClick={() => {
                const normalizedBase = (baseUnit || '').trim().toLowerCase();
                const isPackageBase = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(normalizedBase);
                const preferredOrder = isPackageBase
                  ? ['Lốc', 'Thùng', 'Kiện', ...standardUnits]
                  : ['Vỉ', 'Hộp', 'Thùng', ...standardUnits];
                const nextUnit =
                  preferredOrder.find(
                    (u) =>
                      u.trim().toLowerCase() !== normalizedBase &&
                      !rows.some((r) => r.unitName.trim().toLowerCase() === u.trim().toLowerCase())
                  ) ?? 'Thùng';
                setRows([
                  ...rows,
                  {
                    unitName: nextUnit,
                    conversionFactor: '10',
                    sellingPrice: String((basePrice || 1000) * 10),
                    barcode: '',
                    isBaseUnit: false,
                  },
                ]);
              }}
              className="h-8 px-3 rounded-md border border-border-hairline text-xs font-semibold hover:bg-surface-container cursor-pointer inline-flex items-center gap-1"
            >
              <Plus className="w-3.5 h-3.5" /> Thêm đơn vị quy đổi
            </button>

            <div className="flex gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-8 px-3 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="h-8 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {saveMutation.isPending ? 'Đang lưu...' : 'Lưu quy đổi'}
              </button>
            </div>
          </div>
        )}
      </div>
    </Modal>
  );
}
