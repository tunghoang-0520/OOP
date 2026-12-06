import { useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiDownload, apiGet, apiPatch, apiPost, apiPostForm, apiPut, ApiError } from '../../../lib/apiClient';
import { useAuth } from '../../../context/AuthContext';
import type {
  ImportSuppliersResponse,
  SupplierDto,
  SupplierGroupDto,
} from './supplierTypes';

export function useSupplierCatalog() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const importInputRef = useRef<HTMLInputElement | null>(null);

  const [keyword, setKeyword] = useState('');
  const [supplierGroupFilter, setSupplierGroupFilter] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [groupModalOpen, setGroupModalOpen] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);
  const [isExporting, setIsExporting] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [supplierCode, setSupplierCode] = useState('');
  const [supplierName, setSupplierName] = useState('');
  const [supplierGroupId, setSupplierGroupId] = useState('');
  const [contactPerson, setContactPerson] = useState('');
  const [paymentTermDays, setPaymentTermDays] = useState('30');
  const [taxCode, setTaxCode] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [selectedDebt, setSelectedDebt] = useState(0);
  const [formError, setFormError] = useState<string | null>(null);

  const { data: supplierGroups = [] } = useQuery({
    queryKey: ['catalog-supplier-groups'],
    queryFn: () =>
      apiGet<SupplierGroupDto[]>('/api/catalog/supplier-groups?includeInactive=true'),
  });

  const activeGroups = useMemo(
    () => supplierGroups.filter((g) => g.isActive),
    [supplierGroups]
  );
  const groupNameMap = useMemo(
    () => new Map(supplierGroups.map((g) => [g.id, g.groupName])),
    [supplierGroups]
  );

  const buildFilterParams = () => {
    const params = new URLSearchParams();
    if (keyword.trim()) params.set('keyword', keyword.trim());
    if (supplierGroupFilter) params.set('supplierGroupId', supplierGroupFilter);
    if (includeInactive) params.set('includeInactive', 'true');
    return params;
  };

  const { data: suppliers = [], isLoading } = useQuery({
    queryKey: ['catalog-suppliers', keyword, supplierGroupFilter, includeInactive],
    queryFn: () => {
      const params = buildFilterParams();
      return apiGet<SupplierDto[]>(`/api/catalog/suppliers?${params.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setSupplierCode('');
    setSupplierName('');
    setSupplierGroupId('');
    setContactPerson('');
    setPaymentTermDays('30');
    setTaxCode('');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setSelectedIsActive(true);
    setSelectedDebt(0);
    setFormError(null);
    setFormModalOpen(true);
  };

  const selectRow = (s: SupplierDto) => {
    setSelectedId(s.id);
    setSupplierCode(s.supplierCode);
    setSupplierName(s.supplierName);
    setSupplierGroupId(s.supplierGroupId ? String(s.supplierGroupId) : '');
    setContactPerson(s.contactPerson || '');
    setPaymentTermDays(String(s.paymentTermDays ?? 30));
    setTaxCode(s.taxCode || '');
    setPhoneNumber(s.phoneNumber || '');
    setEmail(s.email || '');
    setAddress(s.address || '');
    setSelectedIsActive(s.isActive);
    setSelectedDebt(s.currentDebt);
    setFormError(null);
    setFormModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !supplierCode.trim()) {
        throw new Error('Mã nhà cung cấp không được để trống.');
      }
      if (!supplierName.trim()) throw new Error('Tên nhà cung cấp không được để trống.');

      const parsedTermDays = Number(paymentTermDays);
      if (Number.isNaN(parsedTermDays) || parsedTermDays < 0 || !Number.isInteger(parsedTermDays)) {
        throw new Error('Kỳ hạn thanh toán phải là số nguyên không âm.');
      }

      const commonPayload = {
        supplierName: supplierName.trim(),
        supplierGroupId: supplierGroupId ? Number(supplierGroupId) : null,
        contactPerson: contactPerson.trim() || null,
        paymentTermDays: parsedTermDays,
        taxCode: taxCode.trim() || null,
        phoneNumber: phoneNumber.trim() || null,
        email: email.trim() || null,
        address: address.trim() || null,
      };

      if (selectedId) {
        await apiPut(`/api/catalog/suppliers/${selectedId}`, commonPayload);
      } else {
        await apiPost('/api/catalog/suppliers', {
          supplierCode: supplierCode.trim(),
          ...commonPayload,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật nhà cung cấp thành công.' : 'Thêm nhà cung cấp thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      setFormModalOpen(false);
    },
    onError: (err) =>
      setFormError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lưu NCC.'),
  });

  const handleExport = async () => {
    try {
      setIsExporting(true);
      const params = buildFilterParams();
      await apiDownload(
        `/api/catalog/suppliers/export?${params.toString()}`,
        'danh-muc-nha-cung-cap.xlsx'
      );
      toast.success('Đã xuất tệp Excel danh mục nhà cung cấp.');
    } catch (err) {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể xuất Excel.');
    } finally {
      setIsExporting(false);
    }
  };

  const importMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<ImportSuppliersResponse>('/api/catalog/suppliers/import', formData);
    },
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      const created = res?.importedCount ?? 0;
      const updated = res?.updatedCount ?? 0;
      const skipped = res?.skippedCount ?? 0;
      toast.success(
        `Nhập danh mục NCC hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`
      );
      if (res?.errors && res.errors.length > 0) {
        const firstErr = res.errors[0];
        const msg = typeof firstErr === 'string' ? firstErr : firstErr?.message || 'Lỗi dữ liệu';
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${msg}`);
      }
    },
    onError: (err) => {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp NCC.');
    },
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/catalog/suppliers/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhà cung cấp.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (err) => toast.error(err instanceof ApiError ? err.message : 'Không thể đổi trạng thái.'),
  });

  return {
    canEdit,
    importInputRef,
    keyword,
    setKeyword,
    supplierGroupFilter,
    setSupplierGroupFilter,
    includeInactive,
    setIncludeInactive,
    groupModalOpen,
    setGroupModalOpen,
    formModalOpen,
    setFormModalOpen,
    isExporting,
    selectedId,
    supplierCode,
    setSupplierCode,
    supplierName,
    setSupplierName,
    supplierGroupId,
    setSupplierGroupId,
    contactPerson,
    setContactPerson,
    paymentTermDays,
    setPaymentTermDays,
    taxCode,
    setTaxCode,
    phoneNumber,
    setPhoneNumber,
    email,
    setEmail,
    address,
    setAddress,
    selectedIsActive,
    selectedDebt,
    formError,
    setFormError,
    supplierGroups,
    activeGroups,
    groupNameMap,
    suppliers,
    isLoading,
    saveMutation,
    importMutation,
    toggleMutation,
    startNew,
    selectRow,
    handleExport,
  };
}
