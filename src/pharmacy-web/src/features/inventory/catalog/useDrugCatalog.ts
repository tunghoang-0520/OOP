import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { useAuth } from '../../../context/AuthContext';
import { useInventoryRules, type DrugUnitConversionDto } from '../useInventoryRules';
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
  const [rxFilter, setRxFilter] = useState<RxFilter>('all');
  const [onlyBelowMin, setOnlyBelowMin] = useState(false);
  const [includeInactive, setIncludeInactive] = useState(false);

  const [activeTab, setActiveTab] = useState<FormTab>('general');
  const [selectedId, setSelectedId] = useState<number | null>(null);

  const [drugCode, setDrugCode] = useState('');
  const [drugName, setDrugName] = useState('');
  const [barcode, setBarcode] = useState('');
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
  const [unitModalOpen, setUnitModalOpen] = useState(false);

  const buildFilterParams = () => {
    const params = new URLSearchParams();
    if (keyword.trim()) params.set('keyword', keyword.trim());
    if (rxFilter === 'rx') params.set('isPrescriptionDrug', 'true');
    if (rxFilter === 'otc') params.set('isPrescriptionDrug', 'false');
    if (onlyBelowMin) params.set('onlyBelowMinStock', 'true');
    if (includeInactive) params.set('includeInactive', 'true');
    return params;
  };

  const { data: drugs = [], isLoading, isError, error: queryError } = useQuery({
    queryKey: ['catalog-drugs', keyword, rxFilter, onlyBelowMin, includeInactive],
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

  const openUnitModalForDrug = (row: DrugSummaryDto) => {
    setSelectedId(row.drugId);
    setDrugName(row.drugName);
    setUnit(row.unit);
    setListPrice(String(row.listPrice));
    setFormModalOpen(false);
    setUnitModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const priceNum = Number(listPrice);
      const minStockNum = Number(minimumStockLevel);
      if (!selectedId && !drugCode.trim()) throw new Error('Mã thuốc không được để trống.');
      if (!drugName.trim()) throw new Error('Tên thuốc không được để trống.');
      if (!activeIngredient.trim()) throw new Error('Hoạt chất không được để trống.');
      if (!unit.trim()) throw new Error('Đơn vị tính cơ bản không được để trống.');
      if (Number.isNaN(priceNum) || priceNum <= 0) throw new Error('Giá niêm yết phải lớn hơn 0.');
      if (Number.isNaN(minStockNum) || minStockNum < 0) throw new Error('Định mức tối thiểu không hợp lệ.');

      const existingDrug = selectedId ? drugs.find((d) => d.drugId === selectedId) : undefined;
      const basePayload = {
        drugName: drugName.trim(),
        shortName: existingDrug?.shortName ?? null,
        activeIngredient: activeIngredient.trim(),
        unit: unit.trim(),
        listPrice: priceNum,
        minimumStockLevel: minStockNum,
        maximumStockLevel: existingDrug?.maximumStockLevel ?? null,
        storageLocation: existingDrug?.storageLocation ?? null,
        isReturnable,
        isPrescriptionDrug,
        nationalDrugCode: existingDrug?.nationalDrugCode ?? null,
        countryOfOrigin: existingDrug?.countryOfOrigin ?? null,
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
    keyword, setKeyword, rxFilter, setRxFilter,
    onlyBelowMin, setOnlyBelowMin, includeInactive, setIncludeInactive,
    activeTab, setActiveTab, selectedId,
    drugCode, setDrugCode, drugName, setDrugName,
    barcode, setBarcode, activeIngredient, setActiveIngredient,
    unit, setUnit, listPrice, setListPrice, minimumStockLevel, setMinimumStockLevel,
    isReturnable, setIsReturnable, selectedIsActive,
    isPrescriptionDrug, setIsPrescriptionDrug,
    registrationNumber, setRegistrationNumber, dosageForm, setDosageForm,
    concentration, setConcentration, manufacturer, setManufacturer,
    storageCondition, setStorageCondition,
    formError, setFormError, formModalOpen, setFormModalOpen,
    unitModalOpen, setUnitModalOpen,
    drugs, isLoading, isError, queryError, unitConversionsByDrug,
    startNew, selectRow, openUnitModalForDrug,
    saveMutation, toggleMutation,
  };
}
