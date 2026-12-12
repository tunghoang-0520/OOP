// Shared types, presets, and download helpers for the Excel report template editor.

export interface ExcelTemplatePlaceholderDto {
  token: string;
  label: string;
  description: string;
  required: boolean;
}

export interface ExcelTemplateBuilderConfigDto {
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

export interface ExcelTemplateInfoDto {
  mode: 'DEFAULT' | 'BUILDER' | 'UPLOADED_XLSX' | string;
  fileName: string;
  fileSizeBytes: number;
  isCustom: boolean;
  updatedAt: string | null;
  updatedByName: string | null;
  builderConfig: ExcelTemplateBuilderConfigDto;
  supportedPlaceholders: ExcelTemplatePlaceholderDto[];
}

export interface ExcelTemplateColorSwatch {
  label: string;
  primary: string;
  accent: string;
}

export interface ExcelTemplateModeBadge {
  text: string;
  cls: string;
}

export type ExcelTemplateDownloadMode = 'download' | 'preview';

export const EXCEL_TEMPLATE_QUERY_KEY = ['excel-report-template'] as const;

export const DEFAULT_BUILDER_CONFIG: ExcelTemplateBuilderConfigDto = {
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

export const COLOR_SWATCHES: ExcelTemplateColorSwatch[] = [
  { label: 'Ngọc y tế', primary: '#0F766E', accent: '#F0FDFA' },
  { label: 'Xanh dương', primary: '#1D4ED8', accent: '#EFF6FF' },
  { label: 'Lục đậm', primary: '#047857', accent: '#ECFDF5' },
  { label: 'Tím hiện đại', primary: '#6D28D9', accent: '#F5F3FF' },
  { label: 'Hổ phách', primary: '#B45309', accent: '#FFFBEB' },
];

export const FONT_OPTIONS: string[] = [
  'Arial',
  'Calibri',
  'Times New Roman',
  'Tahoma',
  'Segoe UI',
];

const HEX_COLOR_PATTERN = /^#[0-9A-Fa-f]{6}$/;

/** Resolves a valid 6-digit hex color for inline previews, falling back when input is incomplete. */
export function resolvePreviewHex(value: string, fallback: string): string {
  return HEX_COLOR_PATTERN.test(value) ? value : fallback;
}

/** Maps the template mode returned by the backend to its display badge label and Tailwind classes. */
export function resolveTemplateModeBadge(mode: string | undefined): ExcelTemplateModeBadge {
  if (mode === 'UPLOADED_XLSX') {
    return { text: 'Khung tùy chỉnh (Upload .xlsx)', cls: 'bg-indigo-500/15 text-indigo-700' };
  }
  if (mode === 'BUILDER') {
    return { text: 'Khung tùy chỉnh (Trình dựng nhanh)', cls: 'bg-emerald-500/15 text-emerald-700' };
  }
  return { text: 'Khung mặc định hệ thống', cls: 'bg-slate-500/15 text-slate-700' };
}

/** Downloads a binary file from an authenticated API endpoint and triggers a browser file save. */
export async function downloadBlobFromApi(url: string, fallbackFileName: string): Promise<void> {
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
      // Keep the default HTTP status message when response body is not JSON.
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
