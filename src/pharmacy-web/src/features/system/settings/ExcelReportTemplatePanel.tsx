import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Check,
  Copy,
  Download,
  FileSpreadsheet,
  FlaskConical,
  RotateCcw,
  Save,
  Sparkles,
  Upload,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../../lib/apiClient';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { formatDateTimeVi } from './settingsMetadata';

interface ExcelTemplatePlaceholderDto {
  token: string;
  label: string;
  description: string;
  required: boolean;
}

interface ExcelTemplateBuilderConfigDto {
  sheetName: string;
  organizationTitle: string;
  headerSubline: string;
  primaryColorHex: string;
  accentBackgroundHex: string;
  fontFamily: string;
  baseFontSize: number;
  includeRowNumbers: boolean;
  enableZebraStriping: boolean;
  includeSignatureBlock: boolean;
  leftSignatureTitle: string;
  centerSignatureTitle: string;
  rightSignatureTitle: string;
  footerNote: string;
}

interface ExcelTemplateInfoDto {
  mode: 'DEFAULT' | 'BUILDER' | 'UPLOADED_XLSX' | string;
  fileName: string;
  fileSizeBytes: number;
  isCustom: boolean;
  updatedAt: string | null;
  updatedByName: string | null;
  builderConfig: ExcelTemplateBuilderConfigDto;
  supportedPlaceholders: ExcelTemplatePlaceholderDto[];
}

const DEFAULT_BUILDER_CONFIG: ExcelTemplateBuilderConfigDto = {
  sheetName: 'BaoCao',
  organizationTitle: '',
  headerSubline: '',
  primaryColorHex: '#0F766E',
  accentBackgroundHex: '#F0FDFA',
  fontFamily: 'Arial',
  baseFontSize: 10,
  includeRowNumbers: false,
  enableZebraStriping: true,
  includeSignatureBlock: true,
  leftSignatureTitle: 'Người lập biểu',
  centerSignatureTitle: 'Dược sĩ phụ trách',
  rightSignatureTitle: 'Quản lý nhà thuốc',
  footerNote: 'Báo cáo được xuất tự động từ hệ thống PharmCare Pro GPP.',
};

const COLOR_SWATCHES = [
  { label: 'Ngọc y tế', primary: '#0F766E', accent: '#F0FDFA' },
  { label: 'Xanh dương', primary: '#1D4ED8', accent: '#EFF6FF' },
  { label: 'Lục đậm', primary: '#047857', accent: '#ECFDF5' },
  { label: 'Tím hiện đại', primary: '#6D28D9', accent: '#F5F3FF' },
  { label: 'Hổ phách', primary: '#B45309', accent: '#FFFBEB' },
];

const FONT_OPTIONS = ['Arial', 'Calibri', 'Times New Roman', 'Tahoma', 'Segoe UI'];

async function downloadBlobFromApi(url: string, fallbackFileName: string) {
  const res = await fetch(url, {
    method: 'GET',
    credentials: 'include',
    cache: 'no-store',
  });
  if (!res.ok) {
    let message = `Không thể tải tệp (HTTP ${res.status}).`;
    try {
      const json = (await res.json()) as { message?: string };
      if (json?.message) message = json.message;
    } catch {
      // Giữ thông báo mặc định
    }
    throw new Error(message);
  }
  const blob = await res.blob();
  const disposition = res.headers.get('Content-Disposition') || '';
  const utfMatch = disposition.match(/filename\*=UTF-8''([^;]+)/i);
  const plainMatch = disposition.match(/filename="?([^";]+)"?/i);
  const resolvedName = utfMatch?.[1]
    ? decodeURIComponent(utfMatch[1])
    : plainMatch?.[1] || fallbackFileName;

  const objectUrl = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = objectUrl;
  link.download = resolvedName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(objectUrl);
}

export function ExcelReportTemplatePanel() {
  const qc = useQueryClient();
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [form, setForm] = useState<ExcelTemplateBuilderConfigDto>(DEFAULT_BUILDER_CONFIG);
  const [copiedToken, setCopiedToken] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [downloadingKey, setDownloadingKey] = useState<'download' | 'preview' | null>(null);

  const {
    data: info,
    isLoading,
    isError,
    error: queryError,
  } = useQuery({
    queryKey: ['excel-report-template'],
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
      qc.setQueryData(['excel-report-template'], updated);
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
      qc.setQueryData(['excel-report-template'], updated);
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
      qc.setQueryData(['excel-report-template'], updated);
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

  const handleDownload = async (mode: 'download' | 'preview') => {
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

  const modeBadge =
    info?.mode === 'UPLOADED_XLSX'
      ? { text: 'Khung tùy chỉnh (Upload .xlsx)', cls: 'bg-indigo-500/15 text-indigo-700' }
      : info?.mode === 'BUILDER'
        ? { text: 'Khung tùy chỉnh (Trình dựng nhanh)', cls: 'bg-emerald-500/15 text-emerald-700' }
        : { text: 'Khung mặc định hệ thống', cls: 'bg-slate-500/15 text-slate-700' };

  const previewPrimary = /^#[0-9A-Fa-f]{6}$/.test(form.primaryColorHex) ? form.primaryColorHex : '#0F766E';
  const previewAccent = /^#[0-9A-Fa-f]{6}$/.test(form.accentBackgroundHex) ? form.accentBackgroundHex : '#F0FDFA';

  return (
    <div className="space-y-6 animate-fade-slide-in">
      <FormErrorBanner
        message={
          actionError ??
          (isError
            ? queryError instanceof Error
              ? queryError.message
              : 'Không thể tải thông tin khung mẫu báo cáo Excel.'
            : null)
        }
      />

      {/* Thẻ trạng thái & thanh thao tác */}
      <section className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden">
        <div className="px-6 py-4 bg-gradient-to-r from-surface-base/80 to-surface-lowest border-b border-border-hairline flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
          <div className="flex items-start gap-3">
            <div className="w-10 h-10 rounded-xl bg-primary/10 flex items-center justify-center shrink-0">
              <FileSpreadsheet className="w-5 h-5 text-primary" />
            </div>
            <div className="space-y-1">
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                  Khung mẫu báo cáo Excel (.xlsx) dùng chung
                </h3>
                <span className={`text-xs font-semibold px-2.5 py-0.5 rounded-full ${modeBadge.cls}`}>
                  {modeBadge.text}
                </span>
              </div>
              <p className="text-xs text-on-surface-variant">
                Mọi báo cáo (BC01–BC05, Dự báo nhập hàng, Xả kho) khi xuất Excel đều tự động điền dữ liệu vào khung mẫu này.
              </p>
              {info && (
                <p className="text-xs text-outline">
                  Tệp hiện hành: <strong className="text-on-surface">{info.fileName}</strong> (
                  {(info.fileSizeBytes / 1024).toFixed(1)} KB)
                  {info.updatedAt && (
                    <>
                      {' '}
                      • Cập nhật: <strong className="text-on-surface">{info.updatedByName || 'Admin'}</strong> (
                      {formatDateTimeVi(info.updatedAt)})
                    </>
                  )}
                </p>
              )}
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              disabled={isLoading || downloadingKey !== null}
              onClick={() => handleDownload('preview')}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-primary/30 bg-primary/5 text-primary text-xs sm:text-sm font-semibold hover:bg-primary/10 transition-colors cursor-pointer disabled:opacity-50"
            >
              <FlaskConical className="w-4 h-4" />
              {downloadingKey === 'preview' ? 'Đang xuất thử...' : 'Xuất thử mẫu'}
            </button>

            <button
              type="button"
              disabled={isLoading || downloadingKey !== null}
              onClick={() => handleDownload('download')}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-border-hairline bg-surface-lowest text-on-surface text-xs sm:text-sm font-semibold hover:bg-surface-container transition-colors cursor-pointer disabled:opacity-50"
            >
              <Download className="w-4 h-4" />
              {downloadingKey === 'download' ? 'Đang tải...' : 'Tải khung (.xlsx)'}
            </button>

            <input
              ref={fileInputRef}
              type="file"
              accept=".xlsx"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                e.target.value = '';
                if (file) {
                  uploadMutation.mutate(file);
                }
              }}
            />
            <button
              type="button"
              disabled={isLoading || uploadMutation.isPending}
              onClick={() => fileInputRef.current?.click()}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-indigo-600 text-white text-xs sm:text-sm font-semibold hover:bg-indigo-700 transition-colors cursor-pointer disabled:opacity-50"
            >
              <Upload className="w-4 h-4" />
              {uploadMutation.isPending ? 'Đang tải lên...' : 'Tải lên khung (.xlsx)'}
            </button>

            <button
              type="button"
              disabled={isLoading || resetMutation.isPending || !info?.isCustom}
              onClick={() => resetMutation.mutate()}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-border-hairline text-on-surface-variant text-xs sm:text-sm font-semibold hover:bg-surface-container transition-colors cursor-pointer disabled:opacity-40"
            >
              <RotateCcw className="w-4 h-4" />
              Khôi phục mặc định
            </button>
          </div>
        </div>

        {info?.mode === 'UPLOADED_XLSX' && (
          <div className="px-6 py-3 bg-indigo-50/70 border-b border-indigo-200/70 text-xs text-indigo-800">
            Hệ thống đang dùng tệp <strong>.xlsx</strong> do Admin tự thiết kế và tải lên. Nếu bạn bấm{' '}
            <strong>Lưu &amp; Áp dụng cấu hình nhanh</strong> bên dưới, hệ thống sẽ tạo lại khung chuẩn theo thông số trên web.
          </div>
        )}

        <div className="p-6 grid grid-cols-1 xl:grid-cols-12 gap-6">
          {/* Cột trái: Form chỉnh nhanh khung mẫu trên Web */}
          <form
            className="xl:col-span-6 space-y-4"
            onSubmit={(e) => {
              e.preventDefault();
              saveConfigMutation.mutate(form);
            }}
          >
            <div className="flex items-center justify-between border-b border-border-hairline pb-2.5">
              <div className="flex items-center gap-2">
                <Sparkles className="w-4 h-4 text-primary" />
                <h4 className="font-headline text-[15px] font-bold text-on-surface">
                  Chỉnh nhanh bố cục khung mẫu trên Web
                </h4>
              </div>
              <span className="text-xs text-outline">Áp dụng tức thì cho mọi báo cáo</span>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div className="space-y-1.5">
                <label className="block text-xs font-semibold text-on-surface">Tên trang tính (Sheet)</label>
                <input
                  type="text"
                  maxLength={31}
                  value={form.sheetName}
                  onChange={(e) => setForm((p) => ({ ...p, sheetName: e.target.value }))}
                  className="w-full px-3 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
                  placeholder="BaoCao"
                />
              </div>

              <div className="grid grid-cols-2 gap-2.5">
                <div className="space-y-1.5">
                  <label className="block text-xs font-semibold text-on-surface">Font chữ</label>
                  <select
                    value={form.fontFamily}
                    onChange={(e) => setForm((p) => ({ ...p, fontFamily: e.target.value }))}
                    className="w-full px-2.5 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
                  >
                    {FONT_OPTIONS.map((f) => (
                      <option key={f} value={f}>
                        {f}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1.5">
                  <label className="block text-xs font-semibold text-on-surface">Cỡ chữ (pt)</label>
                  <input
                    type="number"
                    min={8}
                    max={16}
                    value={form.baseFontSize}
                    onChange={(e) =>
                      setForm((p) => ({
                        ...p,
                        baseFontSize: Math.min(16, Math.max(8, Number(e.target.value) || 10)),
                      }))
                    }
                    className="w-full px-3 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
                  />
                </div>
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="block text-xs font-semibold text-on-surface">
                Tiêu đề đơn vị đầu trang{' '}
                <span className="font-normal text-outline">(Để trống = tự lấy Tên nhà thuốc)</span>
              </label>
              <input
                type="text"
                maxLength={200}
                value={form.organizationTitle}
                onChange={(e) => setForm((p) => ({ ...p, organizationTitle: e.target.value }))}
                className="w-full px-3 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
                placeholder="Mặc định: {{PHARMACY_NAME}}"
              />
            </div>

            <div className="space-y-1.5">
              <label className="block text-xs font-semibold text-on-surface">
                Thông tin phụ đầu trang{' '}
                <span className="font-normal text-outline">(Để trống = tự lấy Địa chỉ &amp; Hotline)</span>
              </label>
              <input
                type="text"
                maxLength={250}
                value={form.headerSubline}
                onChange={(e) => setForm((p) => ({ ...p, headerSubline: e.target.value }))}
                className="w-full px-3 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
                placeholder="Mặc định: Địa chỉ: {{PHARMACY_ADDRESS}} | Hotline: {{PHARMACY_PHONE}}"
              />
            </div>

            <div className="space-y-2">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <label className="text-xs font-semibold text-on-surface">Màu chủ đạo &amp; màu nền xen kẽ</label>
                <div className="flex flex-wrap items-center gap-1.5">
                  {COLOR_SWATCHES.map((sw) => (
                    <button
                      key={sw.primary}
                      type="button"
                      title={sw.label}
                      onClick={() =>
                        setForm((p) => ({
                          ...p,
                          primaryColorHex: sw.primary,
                          accentBackgroundHex: sw.accent,
                        }))
                      }
                      className="w-5 h-5 rounded-full border border-white shadow ring-1 ring-black/15 cursor-pointer transition-transform hover:scale-110"
                      style={{ backgroundColor: sw.primary }}
                    />
                  ))}
                </div>
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl border border-border-hairline bg-surface-base/40">
                  <input
                    type="color"
                    value={previewPrimary}
                    onChange={(e) =>
                      setForm((p) => ({ ...p, primaryColorHex: e.target.value.toUpperCase() }))
                    }
                    className="w-7 h-7 rounded cursor-pointer border-0 bg-transparent"
                  />
                  <input
                    type="text"
                    value={form.primaryColorHex}
                    onChange={(e) => setForm((p) => ({ ...p, primaryColorHex: e.target.value }))}
                    className="w-full bg-transparent text-xs font-mono focus:outline-none"
                    placeholder="#0F766E"
                  />
                </div>
                <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl border border-border-hairline bg-surface-base/40">
                  <input
                    type="color"
                    value={previewAccent}
                    onChange={(e) =>
                      setForm((p) => ({ ...p, accentBackgroundHex: e.target.value.toUpperCase() }))
                    }
                    className="w-7 h-7 rounded cursor-pointer border-0 bg-transparent"
                  />
                  <input
                    type="text"
                    value={form.accentBackgroundHex}
                    onChange={(e) => setForm((p) => ({ ...p, accentBackgroundHex: e.target.value }))}
                    className="w-full bg-transparent text-xs font-mono focus:outline-none"
                    placeholder="#F0FDFA"
                  />
                </div>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-1">
              <label className="flex items-center gap-2 p-2.5 rounded-xl border border-border-hairline bg-surface-base/30 text-xs font-medium cursor-pointer">
                <input
                  type="checkbox"
                  checked={form.includeRowNumbers}
                  onChange={(e) => setForm((p) => ({ ...p, includeRowNumbers: e.target.checked }))}
                  className="rounded accent-primary"
                />
                <span>Thêm cột STT</span>
              </label>
              <label className="flex items-center gap-2 p-2.5 rounded-xl border border-border-hairline bg-surface-base/30 text-xs font-medium cursor-pointer">
                <input
                  type="checkbox"
                  checked={form.enableZebraStriping}
                  onChange={(e) => setForm((p) => ({ ...p, enableZebraStriping: e.target.checked }))}
                  className="rounded accent-primary"
                />
                <span>Tô nền xen kẽ dòng</span>
              </label>
              <label className="flex items-center gap-2 p-2.5 rounded-xl border border-border-hairline bg-surface-base/30 text-xs font-medium cursor-pointer">
                <input
                  type="checkbox"
                  checked={form.includeSignatureBlock}
                  onChange={(e) => setForm((p) => ({ ...p, includeSignatureBlock: e.target.checked }))}
                  className="rounded accent-primary"
                />
                <span>Khối chữ ký cuối trang</span>
              </label>
            </div>

            {form.includeSignatureBlock && (
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div className="space-y-1">
                  <label className="block text-[11px] font-semibold text-outline">Chữ ký trái</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.leftSignatureTitle}
                    onChange={(e) => setForm((p) => ({ ...p, leftSignatureTitle: e.target.value }))}
                    className="w-full px-2.5 py-1.5 rounded-lg border border-border-hairline bg-surface-base/40 text-xs"
                  />
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-semibold text-outline">Chữ ký giữa</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.centerSignatureTitle}
                    onChange={(e) => setForm((p) => ({ ...p, centerSignatureTitle: e.target.value }))}
                    className="w-full px-2.5 py-1.5 rounded-lg border border-border-hairline bg-surface-base/40 text-xs"
                  />
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-semibold text-outline">Chữ ký phải</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.rightSignatureTitle}
                    onChange={(e) => setForm((p) => ({ ...p, rightSignatureTitle: e.target.value }))}
                    className="w-full px-2.5 py-1.5 rounded-lg border border-border-hairline bg-surface-base/40 text-xs"
                  />
                </div>
              </div>
            )}

            <div className="space-y-1.5">
              <label className="block text-xs font-semibold text-on-surface">Ghi chú chân trang</label>
              <input
                type="text"
                maxLength={300}
                value={form.footerNote}
                onChange={(e) => setForm((p) => ({ ...p, footerNote: e.target.value }))}
                className="w-full px-3 py-2 rounded-xl border border-border-hairline bg-surface-base/40 text-sm focus:outline-none focus:ring-2 focus:ring-primary/25"
              />
            </div>

            <div className="pt-2 flex justify-end">
              <button
                type="submit"
                disabled={isLoading || saveConfigMutation.isPending}
                className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-primary text-white text-sm font-semibold hover:bg-primary/90 active:scale-[0.98] transition-all cursor-pointer disabled:opacity-50"
              >
                <Save className="w-4 h-4" />
                {saveConfigMutation.isPending ? 'Đang áp dụng...' : 'Lưu & Áp dụng khung mẫu'}
              </button>
            </div>
          </form>

          {/* Cột phải: Xem trước trực quan & Bảng Placeholder */}
          <div className="xl:col-span-6 space-y-5">
            <div className="rounded-2xl border border-border-hairline bg-surface-base/30 p-4 space-y-3">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold uppercase tracking-wider text-outline">
                  Xem trước bố cục khung Excel ({form.sheetName || 'BaoCao'})
                </span>
                <span className="text-[11px] text-outline">
                  {form.fontFamily} • {form.baseFontSize}pt
                </span>
              </div>

              <div
                className="rounded-xl border border-slate-300 bg-white p-3.5 shadow-sm text-[11px] space-y-2 overflow-x-auto"
                style={{ fontFamily: form.fontFamily }}
              >
                <div className="font-bold text-xs" style={{ color: previewPrimary }}>
                  {form.organizationTitle.trim() || 'PharmCare Pro — Nhà thuốc GPP'}
                </div>
                <div className="text-[10px] text-slate-500">
                  {form.headerSubline.trim() || 'Địa chỉ: Chi nhánh Trung tâm - Hà Nội | Hotline: 1900 1234'}
                </div>
                <div
                  className="text-center font-bold text-white py-1.5 rounded text-xs"
                  style={{ backgroundColor: previewPrimary }}
                >
                  BÁO CÁO TỒN KHO / DOANH THU (MẪU)
                </div>
                <div className="text-center italic text-[10px] text-slate-600">
                  Từ ngày 01/12/2026 đến ngày 31/12/2026
                </div>
                <div className="text-center text-[10px] text-slate-500">
                  Ngày xuất: 11/12/2026 09:30 | Người xuất: Admin
                </div>

                <table className="w-full border-collapse text-[10px] mt-1">
                  <thead>
                    <tr style={{ backgroundColor: previewPrimary }} className="text-white">
                      {form.includeRowNumbers && <th className="border border-slate-300 px-2 py-1">STT</th>}
                      <th className="border border-slate-300 px-2 py-1">Mã thuốc</th>
                      <th className="border border-slate-300 px-2 py-1">Tên thuốc</th>
                      <th className="border border-slate-300 px-2 py-1">Số lượng</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr>
                      {form.includeRowNumbers && <td className="border border-slate-300 px-2 py-1 text-center">1</td>}
                      <td className="border border-slate-300 px-2 py-1">TH001</td>
                      <td className="border border-slate-300 px-2 py-1">Paracetamol 500mg</td>
                      <td className="border border-slate-300 px-2 py-1 text-right">120</td>
                    </tr>
                    <tr style={{ backgroundColor: form.enableZebraStriping ? previewAccent : 'transparent' }}>
                      {form.includeRowNumbers && <td className="border border-slate-300 px-2 py-1 text-center">2</td>}
                      <td className="border border-slate-300 px-2 py-1">TH002</td>
                      <td className="border border-slate-300 px-2 py-1">Amoxicillin 500mg</td>
                      <td className="border border-slate-300 px-2 py-1 text-right">85</td>
                    </tr>
                  </tbody>
                </table>

                <div
                  className="px-2 py-1 border border-slate-300 font-semibold text-[10px] flex justify-between"
                  style={{ backgroundColor: previewAccent }}
                >
                  <span>Tổng giá trị</span>
                  <span>14,175,000 đ</span>
                </div>

                {form.includeSignatureBlock && (
                  <div className="grid grid-cols-3 gap-2 pt-2 text-center text-[10px]">
                    <div>
                      <div className="font-bold">{form.leftSignatureTitle || 'Người lập biểu'}</div>
                      <div className="italic text-slate-400">(Ký, ghi rõ họ tên)</div>
                    </div>
                    <div>
                      <div className="font-bold">{form.centerSignatureTitle || 'Dược sĩ phụ trách'}</div>
                      <div className="italic text-slate-400">(Ký, ghi rõ họ tên)</div>
                    </div>
                    <div>
                      <div className="font-bold">{form.rightSignatureTitle || 'Quản lý nhà thuốc'}</div>
                      <div className="italic text-slate-400">(Ký, ghi rõ họ tên)</div>
                    </div>
                  </div>
                )}

                {form.footerNote.trim() && (
                  <div className="italic text-[9px] text-slate-500 pt-1 border-t border-slate-200">
                    {form.footerNote}
                  </div>
                )}
              </div>
            </div>

            {/* Danh sách placeholder khi tự sửa file .xlsx */}
            <div className="rounded-2xl border border-border-hairline bg-surface-base/30 p-4 space-y-2.5">
              <div className="flex items-center justify-between">
                <h5 className="text-xs font-bold uppercase tracking-wider text-on-surface">
                  Thẻ điền tự động (Placeholder) cho tệp .xlsx tự thiết kế
                </h5>
                <span className="text-[11px] text-outline">Bấm để sao chép</span>
              </div>
              <div className="max-h-56 overflow-y-auto divide-y divide-border-hairline pr-1">
                {(info?.supportedPlaceholders ?? []).map((p) => (
                  <div key={p.token} className="py-1.5 flex items-center justify-between gap-3">
                    <div className="min-w-0">
                      <div className="flex items-center gap-1.5">
                        <code className="text-[11px] font-mono font-semibold text-primary bg-primary/10 px-1.5 py-0.5 rounded">
                          {p.token}
                        </code>
                        {p.required && (
                          <span className="text-[10px] font-semibold text-amber-700 bg-amber-500/15 px-1.5 py-0.2 rounded">
                            Bắt buộc 1 thẻ bảng
                          </span>
                        )}
                      </div>
                      <p className="text-[11px] text-on-surface-variant truncate">{p.description}</p>
                    </div>
                    <button
                      type="button"
                      onClick={() => handleCopyToken(p.token)}
                      className="p-1.5 rounded-lg border border-border-hairline hover:bg-surface-container shrink-0 cursor-pointer"
                      title={`Sao chép ${p.token}`}
                    >
                      {copiedToken === p.token ? (
                        <Check className="w-3.5 h-3.5 text-emerald-600" />
                      ) : (
                        <Copy className="w-3.5 h-3.5 text-outline" />
                      )}
                    </button>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
      </section>
    </div>
  );
}
