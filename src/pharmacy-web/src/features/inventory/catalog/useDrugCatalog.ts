import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { useAuth } from '../../../context/AuthContext';
import { useInventoryRules, type DrugUnitConversionDto } from '../useInventoryRules';
import type { DrugCategoryDto } from './CategoryManagerModal';
import type {
  DrugSummaryDto,
  FormTab,
  RxFilter,
} from './catalogTypes';

export function useDrugCatalog() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const { rules } = useInventoryRules();

  const [keyword, setKeyword] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [rxFilter, setRxFilter] = useState<RxFilter>('all');
  const [onlyBelowMin, setOnlyBelowMin] = useState(false);
  const [includeInactive, setIncludeInactive] = useState(false);

  const [activeTab, setActiveTab] = useState<FormTab>('general');
  const [selectedId, setSelectedId] = useState<number | null>(null);

  const [drugCode, setDrugCode] = useState('');
  const [drugName, setDrugName] = useState('');
  const [barcode, setBarcode] = useState('');
  const [drugGroupId, setDrugGroupId] = useState(0);
  const [activeIngredient, setActiveIngredient] = useState('');
  const [unit, setUnit] = useState('Hộp');
  const [listPrice, setListPrice] = useState('0');
  const [minimumStockLevel, setMinimumStockLevel] = useState('10');
  const [isReturnable, setIsReturnable] = useState(true);
  const [selectedIsActive, setSelectedIsActive] = useState(true);

  const [isPrescriptionDrug, setIsPrescriptionDrug] = useState(false);
  const [registrationNumber, setRegistrationNumber] = useState('');
  const [dosageForm, setDosageForm] = useState('');
  const [concentration, setConcentration] = useState('');
  const [manufacturer, setManufacturer] = useState('');

  const [storageCondition, setStorageCondition] = useState('');

  const [formError, setFormError] = useState<string | null>(null);
  const [formModalOpen, setFormModalOpen] = useState(false);
  const [catModalOpen, setCatModalOpen] = useState(false);
  const [unitModalOpen, setUnitModalOpen] = useState(false);

  const { data: categories = [] } = useQuery({
    queryKey: ['catalog-categories', true],
    queryFn: () => apiGet<DrugCategoryDto[]>('/api/catalog/categories?includeInactive=true'),
  });

  const activeCategories = useMemo(() => categories.filter((c) => c.isActive), [categories]);
  const categoryNameMap = useMemo(() => new Map(categories.map((c) => [c.id, c.groupName])), [categories]);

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

  const startNew = () => {
    setSelectedId(null);
    setActiveTab('general');
    setDrugCode('');
    setDrugName('');
    setBarcode('');
    setDrugGroupId(activeCategories[0]?.id || 0);
    setActiveIngredient('');
    setUnit(rules.standardUnits[0] || 'Hộp');
    setListPrice('0');
    setMinimumStockLevel(String(rules.defaultMinStockThreshold));
    setIsReturnable(true);
    setSelectedIsActive(true);
    setIsPrescriptionDrug(false);
    setRegistrationNumber('');
    setDosageForm('');
    setConcentration('');
    setManufacturer('');
    setStorageCondition('');
    setFormError(null);
    setFormModalOpen(true);
  };

  const selectRow = (d: DrugSummaryDto) => {
    setSelectedId(d.drugId);
    setActiveTab('general');
    setDrugCode(d.drugCode);
    setDrugName(d.drugName);
    setBarcode(d.barcode ?? '');
    setDrugGroupId(d.drugGroupId);
    setActiveIngredient(d.activeIngredient);
    setUnit(d.unit);
    setListPrice(String(d.listPrice));
    setMinimumStockLevel(String(d.minimumStockLevel));
    setIsReturnable(d.isReturnable ?? true);
    setSelectedIsActive(d.isActive);
    setIsPrescriptionDrug(Boolean(d.isPrescriptionDrug));
    setRegistrationNumber(d.registrationNumber ?? '');
    setDosageForm(d.dosageForm ?? '');
    setConcentration(d.concentration ?? '');
    setManufacturer(d.manufacturer ?? '');
    setStorageCondition(d.storageCondition ?? '');
    setFormError(null);
    setFormModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const priceNum = Number(listPrice);
      const minStockNum = Number(minimumStockLevel);
      if (!selectedId && !drugCode.trim()) throw new Error('Mã thuốc không được để trống.');
      if (!drugName.trim()) throw new Error('Tên thuốc không được để trống.');
      if (!drugGroupId) throw new Error('Vui lòng chọn nhóm thuốc.');
      if (!activeIngredient.trim()) throw new Error('Hoạt chất không được để trống.');
      if (!unit.trim()) throw new Error('Đơn vị tính cơ bản không được để trống.');
      if (Number.isNaN(priceNum) || priceNum <= 0) throw new Error('Giá niêm yết phải lớn hơn 0.');
      if (Number.isNaN(minStockNum) || minStockNum < 0) throw new Error('Định mức tối thiểu không hợp lệ.');

      const basePayload = {
        drugName: drugName.trim(),
        shortName: null,
        drugGroupId,
        activeIngredient: activeIngredient.trim(),
        unit: unit.trim(),
        listPrice: priceNum,
        minimumStockLevel: minStockNum,
        maximumStockLevel: null,
        storageLocation: null,
        isReturnable,
        isPrescriptionDrug,
        nationalDrugCode: null,
        countryOfOrigin: null,
      };

      if (selectedId) {
        await apiPut(`/api/catalog/drugs/${selectedId}`, {
          ...basePayload,
          barcode: barcode.trim(),
          registrationNumber: registrationNumber.trim(),
          dosageForm: dosageForm.trim(),
          concentration: concentration.trim(),
          manufacturer: manufacturer.trim(),
          storageCondition: storageCondition.trim(),
        });
      } else {
        await apiPost('/api/catalog/drugs', {
          drugCode: drugCode.trim(),
          ...basePayload,
          barcode: barcode.trim() || null,
          registrationNumber: registrationNumber.trim() || null,
          dosageForm: dosageForm.trim() || null,
          concentration: concentration.trim() || null,
          manufacturer: manufacturer.trim() || null,
          storageCondition: storageCondition.trim() || null,
        });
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

  return {
    canEdit, rules,
    keyword, setKeyword, categoryId, setCategoryId, rxFilter, setRxFilter,
    onlyBelowMin, setOnlyBelowMin, includeInactive, setIncludeInactive,
    activeTab, setActiveTab, selectedId,
    drugCode, setDrugCode, drugName, setDrugName,
    barcode, setBarcode, drugGroupId, setDrugGroupId, activeIngredient, setActiveIngredient,
    unit, setUnit, listPrice, setListPrice, minimumStockLevel, setMinimumStockLevel,
    isReturnable, setIsReturnable, selectedIsActive,
    isPrescriptionDrug, setIsPrescriptionDrug,
    registrationNumber, setRegistrationNumber, dosageForm, setDosageForm,
    concentration, setConcentration, manufacturer, setManufacturer,
    storageCondition, setStorageCondition,
    formError, setFormError, formModalOpen, setFormModalOpen,
    catModalOpen, setCatModalOpen, unitModalOpen, setUnitModalOpen,
    categories, activeCategories, categoryNameMap, drugs, isLoading, unitConversionsByDrug,
    startNew, selectRow,
    saveMutation, toggleMutation,
  };
}
