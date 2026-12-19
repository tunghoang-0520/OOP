import type { BadgeTone } from '../../../../components/ui/StatusBadge';

// Shared types, presets, dirty-state helpers, and download helpers for the Excel report template editor.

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
  shortText: string;
  tone: BadgeTone;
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

export const BUILDER_CONFIG_KEYS: (keyof ExcelTemplateBuilderConfigDto)[] = [
  'sheetName',
  'organizationTitle',
  'headerSubline',
  'primaryColorHex',
  'accentBackgroundHex',
  'fontFamily',
  'baseFontSize',
  'includeRowNumbers',
  'enableZebraStriping',
  'includeSignatureBlock',
  'leftSignatureTitle',
  'centerSignatureTitle',
  'rightSignatureTitle',
  'footerNote',
];

/** Returns true when a single builder config field differs from the saved config. */
export function isBuilderFieldDirty(
  key: keyof ExcelTemplateBuilderConfigDto,
  current: ExcelTemplateBuilderConfigDto,
  saved: ExcelTemplateBuilderConfigDto,
): boolean {
  return current[key] !== saved[key];
}

/** Counts how many fields in the builder draft differ from the saved config. */
export function countDirtyBuilderFields(
  current: ExcelTemplateBuilderConfigDto,
  saved: ExcelTemplateBuilderConfigDto,
): number {
  let count = 0;
  for (const key of BUILDER_CONFIG_KEYS) {
    if (isBuilderFieldDirty(key, current, saved)) {
      count += 1;
    }
  }
  return count;
}

/** Builds Tailwind classes for a text/number/select builder input based on dirty state. */
export function getBuilderFieldClassName(isDirty: boolean, extra = ''): string {
  const base =
    'rounded-md border text-xs transition-all duration-150 focus:outline-none focus:ring-2 focus:ring-primary/20';
  const state = isDirty
    ? 'border-amber-400 bg-amber-50/60 text-amber-900 ring-1 ring-amber-300'
    : 'border-input-border bg-surface-lowest text-on-surface hover:border-primary/50 focus:border-primary';
  return `${base} ${state} ${extra}`.trim();
}

/** Builds Tailwind classes for a checkbox card wrapper based on dirty state. */
export function getBuilderCheckboxCardClassName(isDirty: boolean): string {
  const base =
    'flex items-center gap-2 h-9 px-3 rounded-lg border text-xs font-medium cursor-pointer transition-all duration-150';
  const state = isDirty
    ? 'border-amber-400 bg-amber-50/60 text-amber-900'
    : 'border-border-hairline bg-surface-low/60 hover:border-primary/40 text-on-surface';
  return `${base} ${state}`;
}

/** Maps the template mode returned by the backend to its display badge label, tone, and Tailwind classes. */
export function resolveTemplateModeBadge(mode: string | undefined): ExcelTemplateModeBadge {
  if (mode === 'UPLOADED_XLSX') {
    return {
      text: 'Khung tùy chỉnh (Upload .xlsx)',
      shortText: 'Upload .xlsx',
      tone: 'mint',
      cls: 'bg-indigo-500/15 text-indigo-700',
    };
  }
  if (mode === 'BUILDER') {
    return {
      text: 'Khung tùy chỉnh (Trình dựng nhanh)',
      shortText: 'Tùy chỉnh Web',
      tone: 'safe',
      cls: 'bg-emerald-500/15 text-emerald-700',
    };
  }
  return {
    text: 'Khung mặc định hệ thống',
    shortText: 'Mặc định',
    tone: 'neutral',
    cls: 'bg-slate-500/15 text-slate-700',
  };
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
