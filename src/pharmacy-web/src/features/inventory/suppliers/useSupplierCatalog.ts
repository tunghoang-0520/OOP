import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { useAuth } from '../../../context/AuthContext';
import type { SupplierDto } from './supplierTypes';

export function useSupplierCatalog() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [supplierCode, setSupplierCode] = useState('');
  const [supplierName, setSupplierName] = useState('');
  const [contactPerson, setContactPerson] = useState('');
  const [paymentTermDays, setPaymentTermDays] = useState('30');
  const [taxCode, setTaxCode] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [selectedDebt, setSelectedDebt] = useState(0);
  const [formError, setFormError] = useState<string | null>(null);

  const buildFilterParams = () => {
    const params = new URLSearchParams();
    if (keyword.trim()) params.set('keyword', keyword.trim());
    if (includeInactive) params.set('includeInactive', 'true');
    return params;
  };

  const { data: suppliers = [], isLoading } = useQuery({
    queryKey: ['catalog-suppliers', keyword, includeInactive],
    queryFn: () => {
      const params = buildFilterParams();
      return apiGet<SupplierDto[]>(`/api/catalog/suppliers?${params.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setSupplierCode('');
    setSupplierName('');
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
    keyword,
    setKeyword,
    includeInactive,
    setIncludeInactive,
    formModalOpen,
    setFormModalOpen,
    selectedId,
    supplierCode,
    setSupplierCode,
    supplierName,
    setSupplierName,
    contactPerson,
    setContactPerson,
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
    suppliers,
    isLoading,
    saveMutation,
    toggleMutation,
    startNew,
    selectRow,
  };
}
