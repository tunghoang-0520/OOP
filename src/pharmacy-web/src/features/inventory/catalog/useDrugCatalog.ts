import { useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiDownload, apiGet, apiPatch, apiPost, apiPostForm, apiPut, ApiError } from '../../../lib/apiClient';
import { useAuth } from '../../../context/AuthContext';
import type { BarcodeLabelDrug } from '../BarcodeLabelModal';
import { useInventoryRules, type DrugUnitConversionDto } from '../useInventoryRules';
import type { DrugCategoryDto } from './CategoryManagerModal';
import type {
  DrugSummaryDto,
  FormTab,
  ImportDrugsResponse,
  NationalDrugReferenceDto,
  RxFilter,
} from './catalogTypes';

export function useDrugCatalog() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const { rules } = useInventoryRules();
  const importInputRef = useRef<HTMLInputElement | null>(null);

  const [keyword, setKeyword] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [rxFilter, setRxFilter] = useState<RxFilter>('all');
  const [onlyBelowMin, setOnlyBelowMin] = useState(false);
  const [includeInactive, setIncludeInactive] = useState(false);

  const [activeTab, setActiveTab] = useState<FormTab>('general');
  const [selectedId, setSelectedId] = useState<number | null>(null);

  const [drugCode, setDrugCode] = useState('');
  const [drugName, setDrugName] = useState('');
  const [shortName, setShortName] = useState('');
  const [barcode, setBarcode] = useState('');
  const [drugGroupId, setDrugGroupId] = useState(0);
  const [activeIngredient, setActiveIngredient] = useState('');
  const [unit, setUnit] = useState('Hộp');
  const [listPrice, setListPrice] = useState('0');
  const [minimumStockLevel, setMinimumStockLevel] = useState('10');
  const [maximumStockLevel, setMaximumStockLevel] = useState('');
  const [pendingReceiveQuantity, setPendingReceiveQuantity] = useState(0);
  const [isReturnable, setIsReturnable] = useState(true);
  const [selectedIsActive, setSelectedIsActive] = useState(true);

  const [isPrescriptionDrug, setIsPrescriptionDrug] = useState(false);
  const [nationalDrugCode, setNationalDrugCode] = useState('');
  const [registrationNumber, setRegistrationNumber] = useState('');
  const [dosageForm, setDosageForm] = useState('');
  const [concentration, setConcentration] = useState('');
  const [manufacturer, setManufacturer] = useState('');
  const [countryOfOrigin, setCountryOfOrigin] = useState('');

  const [storageCondition, setStorageCondition] = useState('');
  const [storageLocation, setStorageLocation] = useState('');

  const [formError, setFormError] = useState<string | null>(null);
  const [formModalOpen, setFormModalOpen] = useState(false);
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
    queryFn: () => apiGet<DrugSummaryDto[]>(`/api/catalog/drugs?${buildFilterParams().toString()}`),
  });

  const { data: unitConversionsByDrug = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => apiGet<Record<number, DrugUnitConversionDto[]>>('/api/catalog/drugs/units'),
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
    setFormModalOpen(true);
  };

  const selectRow = (d: DrugSummaryDto) => {
    setSelectedId(d.drugId);
    setActiveTab('general');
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
    setFormModalOpen(true);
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
        await apiPost('/api/catalog/drugs', { drugCode: drugCode.trim(), ...commonPayload });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật thuốc thành công.' : 'Thêm thuốc mới thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      setFormModalOpen(false);
    },
    onError: (err) => setFormError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lưu thuốc.'),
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
      toast.success(res?.message || `Nhập danh mục hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`);
      if (res?.errors && res.errors.length > 0) {
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${res.errors[0]}`);
      }
    },
    onError: (err) => toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp danh mục.'),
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
    ? { drugId: selectedId, drugCode, drugName, barcode: barcode.trim() || null, unit, listPrice: Number(listPrice) || 0 }
    : null;

  return {
    canEdit, rules, importInputRef,
    keyword, setKeyword, categoryId, setCategoryId, rxFilter, setRxFilter,
    onlyBelowMin, setOnlyBelowMin, includeInactive, setIncludeInactive,
    activeTab, setActiveTab, selectedId,
    drugCode, setDrugCode, drugName, setDrugName, shortName, setShortName,
    barcode, setBarcode, drugGroupId, setDrugGroupId, activeIngredient, setActiveIngredient,
    unit, setUnit, listPrice, setListPrice, minimumStockLevel, setMinimumStockLevel,
    maximumStockLevel, setMaximumStockLevel, pendingReceiveQuantity,
    isReturnable, setIsReturnable, selectedIsActive,
    isPrescriptionDrug, setIsPrescriptionDrug, nationalDrugCode, setNationalDrugCode,
    registrationNumber, setRegistrationNumber, dosageForm, setDosageForm,
    concentration, setConcentration, manufacturer, setManufacturer, countryOfOrigin, setCountryOfOrigin,
    storageCondition, setStorageCondition, storageLocation, setStorageLocation,
    formError, setFormError, formModalOpen, setFormModalOpen,
    catModalOpen, setCatModalOpen, unitModalOpen, setUnitModalOpen,
    barcodeModalOpen, setBarcodeModalOpen, nationalRefModalOpen, setNationalRefModalOpen,
    nationalRefKeyword, setNationalRefKeyword, isExporting,
    nationalRefResults, isSearchingNationalRef,
    categories, activeCategories, drugs, isLoading, unitConversionsByDrug,
    barcodeTargetDrug,
    applyNationalDrugReference, startNew, selectRow,
    saveMutation, toggleMutation, importMutation, handleExport,
  };
}
