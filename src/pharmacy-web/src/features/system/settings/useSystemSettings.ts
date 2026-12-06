import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPut, ApiError } from '../../../lib/apiClient';
import {
  CATEGORY_META,
  DEFAULT_GROUP,
  GROUP_META,
  resolveActiveGroup,
  SHORT_LABELS,
  type ActiveGroup,
  type ConfigFormState,
  type SystemSettingItemDto,
  type SystemSettingsSnapshotDto,
} from './settingsMetadata';

export function useSystemSettings() {
  const qc = useQueryClient();
  const [searchParams, setSearchParams] = useSearchParams();
  const [formValues, setFormValues] = useState<ConfigFormState>({});
  const [clearSecretKeys, setClearSecretKeys] = useState<Record<string, boolean>>({});
  const [activeGroup, setActiveGroup] = useState<ActiveGroup>(() =>
    resolveActiveGroup(searchParams.get('category'))
  );
  const [error, setError] = useState<string | null>(null);
  const initializedRef = useRef(false);
  const lastSavedSecretInputsRef = useRef<Record<string, string>>({});

  useEffect(() => {
    const param = searchParams.get('category');
    if (param) {
      const resolved = resolveActiveGroup(param);
      if (resolved !== activeGroup) setActiveGroup(resolved);
    }
  }, [searchParams, activeGroup]);

  const handleSelectGroup = (group: ActiveGroup) => {
    setActiveGroup(group);
    if (group === DEFAULT_GROUP) {
      searchParams.delete('category');
      setSearchParams(searchParams, { replace: true });
    } else {
      setSearchParams({ category: group }, { replace: true });
    }
  };

  const {
    data: snapshot,
    isLoading,
    isError,
    error: queryError,
    refetch,
  } = useQuery({
    queryKey: ['system-settings'],
    queryFn: () => apiGet<SystemSettingsSnapshotDto>('/api/system-settings'),
  });

  useEffect(() => {
    if (!snapshot?.items || initializedRef.current) return;
    const next: ConfigFormState = {};
    for (const item of snapshot.items) {
      // Trường secret để trống mặc định để chỉ gửi lên khi người dùng nhập mới
      next[item.key] = item.valueType === 'secret' ? '' : item.value;
    }
    setFormValues(next);
    setClearSecretKeys({});
    initializedRef.current = true;
  }, [snapshot]);

  const hasChanges = useMemo(() => {
    if (!snapshot?.items) return false;
    if (Object.values(clearSecretKeys).some(Boolean)) return true;
    return snapshot.items.some((item) => {
      const current = (formValues[item.key] ?? '').trim();
      if (item.valueType === 'secret') return current.length > 0;
      return current !== item.value;
    });
  }, [snapshot, formValues, clearSecretKeys]);

  const invalidateRelatedQueries = () => {
    qc.invalidateQueries({ queryKey: ['pharmacy-profile'] });
    qc.invalidateQueries({ queryKey: ['print-peripherals'] });
    qc.invalidateQueries({ queryKey: ['inventory-rules'] });
    qc.invalidateQueries({ queryKey: ['sales-rules'] });
    qc.invalidateQueries({ queryKey: ['dashboard'] });
    qc.invalidateQueries({ queryKey: ['batches'] });
    qc.invalidateQueries({ queryKey: ['alerts'] });
    qc.invalidateQueries({ queryKey: ['reports'] });
  };

  const buildPayload = (
    values: ConfigFormState = formValues,
    clearSecrets: Record<string, boolean> = clearSecretKeys
  ): { payload: Record<string, unknown> | null; validationError: string | null } => {
    if (!snapshot?.items) {
      return { payload: null, validationError: 'Chưa tải được danh sách cấu hình.' };
    }

    const payload: Record<string, unknown> = {
      clearGeminiApiKey: Boolean(clearSecrets['GeminiApiKey']),
      clearSmtpPassword: Boolean(clearSecrets['SmtpPassword']),
      clearBackupEncryptionPassword: Boolean(clearSecrets['BackupEncryptionPassword']),
    };

    for (const item of snapshot.items) {
      const raw = (values[item.key] ?? '').trim();
      const camelKey = item.key.charAt(0).toLowerCase() + item.key.slice(1);

      if (item.valueType === 'number') {
        const parsed = Number(raw);
        if (!raw || !Number.isInteger(parsed)) {
          return { payload: null, validationError: `"${item.label}" phải là số nguyên hợp lệ.` };
        }
        if (
          item.minValue !== null &&
          item.maxValue !== null &&
          (parsed < item.minValue || parsed > item.maxValue)
        ) {
          return {
            payload: null,
            validationError: `"${item.label}" phải nằm trong khoảng từ ${item.minValue.toLocaleString('vi-VN')} đến ${item.maxValue.toLocaleString('vi-VN')} ${item.unit}.`,
          };
        }
        payload[camelKey] = parsed;
      } else if (item.valueType === 'boolean') {
        payload[camelKey] = raw === 'true';
      } else if (item.valueType === 'secret') {
        if (raw.length > 0) payload[camelKey] = raw;
      } else {
        const allowEmpty =
          item.category === 'EMAIL_SMTP' ||
          (item.category === 'PHARMACY_PROFILE' && item.key !== 'PharmacyName') ||
          item.key === 'ReceiptGreetingMessage' ||
          item.key === 'ReceiptUsageNote' ||
          item.key === 'AnomalyAlertRecipient' ||
          (item.key === 'AllowedCounterIpsOrDevices' &&
            values['RestrictCashierByIpOrDevice'] !== 'true');
        if (!raw && !allowEmpty) {
          return { payload: null, validationError: `"${item.label}" không được để trống.` };
        }
        payload[camelKey] = raw;
      }
    }

    return { payload, validationError: null };
  };

  const saveMutation = useMutation({
    mutationFn: (payload: Record<string, unknown>) =>
      apiPut<SystemSettingsSnapshotDto>('/api/system-settings', payload),
    onSuccess: (updatedSnapshot) => {
      setError(null);
      qc.setQueryData(['system-settings'], updatedSnapshot);
      setFormValues((prev) => {
        const next = { ...prev };
        for (const [key, sentValue] of Object.entries(lastSavedSecretInputsRef.current)) {
          if ((next[key] ?? '').trim() === sentValue) next[key] = '';
        }
        return next;
      });
      setClearSecretKeys({});
      toast.success('Đã lưu toàn bộ cấu hình hệ thống. Thay đổi có hiệu lực ngay lập tức.', {
        id: 'save-settings',
      });
      invalidateRelatedQueries();
    },
    onError: (e) => {
      setError(
        e instanceof ApiError || e instanceof Error
          ? e.message
          : 'Không thể lưu cấu hình hệ thống.'
      );
    },
  });

  const triggerSave = () => {
    const { payload, validationError } = buildPayload(formValues, clearSecretKeys);
    if (validationError || !payload) {
      if (validationError) setError(validationError);
      return;
    }
    const secretSnapshot: Record<string, string> = {};
    for (const item of snapshot?.items ?? []) {
      if (item.valueType === 'secret') {
        const val = (formValues[item.key] ?? '').trim();
        if (val.length > 0) secretSnapshot[item.key] = val;
      }
    }
    lastSavedSecretInputsRef.current = secretSnapshot;
    setError(null);
    saveMutation.mutate(payload);
  };

  const modifiedCount = useMemo(() => {
    if (!snapshot?.items) return 0;
    return snapshot.items.filter((item) => {
      const current = (formValues[item.key] ?? '').trim();
      if (item.valueType === 'secret') {
        return current.length > 0 || Boolean(clearSecretKeys[item.key]);
      }
      return current !== item.value;
    }).length;
  }, [snapshot, formValues, clearSecretKeys]);

  const activeGroupMeta = useMemo(
    () => GROUP_META.find((g) => g.code === activeGroup) ?? GROUP_META[0],
    [activeGroup]
  );

  const visibleCategories = useMemo(
    () => CATEGORY_META.filter((c) => activeGroupMeta.categories.includes(c.code)),
    [activeGroupMeta]
  );

  const getShortLabel = (item: SystemSettingItemDto) =>
    SHORT_LABELS[item.key] ?? item.label.replace(/\s*\([^)]*\)/g, '').trim();

  const isItemModified = (item: SystemSettingItemDto) => {
    const currentInput = formValues[item.key] ?? '';
    const isClearingThisSecret = Boolean(clearSecretKeys[item.key]);
    return item.valueType === 'secret'
      ? currentInput.trim().length > 0 || isClearingThisSecret
      : currentInput.trim() !== item.value;
  };

  const updateField = (key: string, value: string) => {
    setError(null);
    setFormValues((prev) => ({ ...prev, [key]: value }));
  };

  const toggleBooleanField = (key: string) => {
    setError(null);
    setFormValues((prev) => ({
      ...prev,
      [key]: prev[key] === 'true' ? 'false' : 'true',
    }));
  };

  const updateSecretField = (key: string, value: string) => {
    setError(null);
    setClearSecretKeys((prev) => ({ ...prev, [key]: false }));
    setFormValues((prev) => ({ ...prev, [key]: value }));
  };

  const markClearSecret = (key: string) => {
    setError(null);
    setClearSecretKeys((prev) => ({ ...prev, [key]: true }));
    setFormValues((prev) => ({ ...prev, [key]: '' }));
  };

  return {
    snapshot,
    isLoading,
    isError,
    queryError,
    refetch,
    formValues,
    clearSecretKeys,
    activeGroup,
    activeGroupMeta,
    visibleCategories,
    hasChanges,
    modifiedCount,
    error,
    saveMutation,
    handleSelectGroup,
    triggerSave,
    getShortLabel,
    isItemModified,
    updateField,
    toggleBooleanField,
    updateSecretField,
    markClearSecret,
  };
}
