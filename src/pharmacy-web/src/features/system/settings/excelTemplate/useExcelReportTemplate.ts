import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../../../lib/apiClient';
import {
  DEFAULT_BUILDER_CONFIG,
  EXCEL_TEMPLATE_QUERY_KEY,
  downloadBlobFromApi,
  resolvePreviewHex,
  resolveTemplateModeBadge,
  type ExcelTemplateBuilderConfigDto,
  type ExcelTemplateDownloadMode,
  type ExcelTemplateInfoDto,
} from './excelTemplateTypes';

/** Manages loading, saving, uploading, previewing, downloading, and resetting the shared Excel report template. */
export function useExcelReportTemplate() {
  const qc = useQueryClient();
  const [form, setForm] = useState<ExcelTemplateBuilderConfigDto>(DEFAULT_BUILDER_CONFIG);
  const [copiedToken, setCopiedToken] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [downloadingKey, setDownloadingKey] = useState<ExcelTemplateDownloadMode | null>(null);

  const {
    data: info,
    isLoading,
    isError,
    error: queryError,
  } = useQuery({
    queryKey: EXCEL_TEMPLATE_QUERY_KEY,
    queryFn: () => apiGet<ExcelTemplateInfoDto>('/api/reports/excel-template'),
  });

  useEffect(() => {
    if (info?.builderConfig) {
      setForm(info.builderConfig);
    }
  }, [info]);

  const saveConfigMutation = useMutation({
    mutationFn: (payload: ExcelTemplateBuilderConfigDto) =>
      apiPut<ExcelTemplateInfoDto>('/api/reports/excel-template/builder-config', payload),
    onSuccess: (updated) => {
      qc.setQueryData(EXCEL_TEMPLATE_QUERY_KEY, updated);
      setActionError(null);
      toast.success('Đã lưu và áp dụng khung mẫu báo cáo Excel mới.');
    },
    onError: (err) => {
      const msg = err instanceof ApiError || err instanceof Error ? err.message : 'Không thể lưu khung mẫu.';
      setActionError(msg);
      toast.error(msg);
    },
  });

  const uploadMutation = useMutation({
    mutationFn: (file: File) => {
      const fd = new FormData();
      fd.append('file', file);
      return apiPostForm<ExcelTemplateInfoDto>('/api/reports/excel-template/upload', fd);
    },
    onSuccess: (updated) => {
      qc.setQueryData(EXCEL_TEMPLATE_QUERY_KEY, updated);
      setActionError(null);
      toast.success(`Đã tải lên khung mẫu "${updated.fileName}" thành công.`);
    },
    onError: (err) => {
      const msg = err instanceof ApiError || err instanceof Error ? err.message : 'Không thể tải lên tệp Excel.';
      setActionError(msg);
      toast.error(msg);
    },
  });

  const resetMutation = useMutation({
    mutationFn: () => apiPost<ExcelTemplateInfoDto>('/api/reports/excel-template/reset'),
    onSuccess: (updated) => {
      qc.setQueryData(EXCEL_TEMPLATE_QUERY_KEY, updated);
      setForm(updated.builderConfig);
      setActionError(null);
      toast.success('Đã khôi phục khung mẫu báo cáo Excel về mặc định.');
    },
    onError: (err) => {
      const msg = err instanceof ApiError || err instanceof Error ? err.message : 'Không thể khôi phục mặc định.';
      setActionError(msg);
      toast.error(msg);
    },
  });

  const handleDownload = async (mode: ExcelTemplateDownloadMode) => {
    setActionError(null);
    setDownloadingKey(mode);
    try {
      if (mode === 'download') {
        await downloadBlobFromApi('/api/reports/excel-template/download', info?.fileName || 'khung-bao-cao.xlsx');
        toast.success('Đã tải khung mẫu Excel (.xlsx) về máy.');
      } else {
        await downloadBlobFromApi('/api/reports/excel-template/preview-export', 'XemTruoc_KhungBaoCao.xlsx');
        toast.success('Đã xuất thử báo cáo mẫu theo khung hiện hành.');
      }
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Không thể tải tệp Excel.';
      setActionError(msg);
      toast.error(msg);
    } finally {
      setDownloadingKey(null);
    }
  };

  const handleCopyToken = async (token: string) => {
    try {
      await navigator.clipboard.writeText(token);
      setCopiedToken(token);
      toast.success(`Đã sao chép ${token}`);
      setTimeout(() => setCopiedToken((curr) => (curr === token ? null : curr)), 1600);
    } catch {
      toast.error('Trình duyệt không cho phép sao chép tự động.');
    }
  };

  const saveBuilderConfig = () => {
    saveConfigMutation.mutate(form);
  };

  const uploadTemplate = (file: File) => {
    uploadMutation.mutate(file);
  };

  const resetTemplate = () => {
    resetMutation.mutate();
  };

  const bannerError =
    actionError ??
    (isError
      ? queryError instanceof Error
        ? queryError.message
        : 'Không thể tải thông tin khung mẫu báo cáo Excel.'
      : null);

  const modeBadge = resolveTemplateModeBadge(info?.mode);
  const previewPrimary = resolvePreviewHex(form.primaryColorHex, '#0F766E');
  const previewAccent = resolvePreviewHex(form.accentBackgroundHex, '#F0FDFA');

  return {
    info,
    form,
    setForm,
    isLoading,
    bannerError,
    copiedToken,
    downloadingKey,
    isSaving: saveConfigMutation.isPending,
    isUploading: uploadMutation.isPending,
    isResetting: resetMutation.isPending,
    modeBadge,
    previewPrimary,
    previewAccent,
    saveBuilderConfig,
    uploadTemplate,
    resetTemplate,
    handleDownload,
    handleCopyToken,
  };
}
