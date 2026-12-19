import { useState, type Dispatch, type SetStateAction } from 'react';
import { ChevronDown, ChevronUp, SlidersHorizontal, Sparkles } from 'lucide-react';
import {
  COLOR_SWATCHES,
  FONT_OPTIONS,
  getBuilderCheckboxCardClassName,
  getBuilderFieldClassName,
  type ExcelTemplateBuilderConfigDto,
} from './excelTemplateTypes';

interface ExcelTemplateBuilderFormProps {
  form: ExcelTemplateBuilderConfigDto;
  setForm: Dispatch<SetStateAction<ExcelTemplateBuilderConfigDto>>;
  dirtyFieldCount: number;
  isFieldDirty: (key: keyof ExcelTemplateBuilderConfigDto) => boolean;
  previewPrimary: string;
  previewAccent: string;
  isLoading: boolean;
  isSaving: boolean;
  onSubmit: () => void;
}

const ADVANCED_KEYS: (keyof ExcelTemplateBuilderConfigDto)[] = [
  'sheetName',
  'fontFamily',
  'baseFontSize',
  'headerSubline',
  'primaryColorHex',
  'accentBackgroundHex',
  'leftSignatureTitle',
  'centerSignatureTitle',
  'rightSignatureTitle',
  'footerNote',
];

/** Minimalist web form for customizing the Excel report template with rarely-changed options collapsed. */
export function ExcelTemplateBuilderForm({
  form,
  setForm,
  dirtyFieldCount,
  isFieldDirty,
  previewPrimary,
  previewAccent,
  isLoading,
  isSaving,
  onSubmit,
}: ExcelTemplateBuilderFormProps) {
  const [showAdvanced, setShowAdvanced] = useState(false);
  const canSave = dirtyFieldCount > 0 && !isLoading && !isSaving;
  const dirtyAdvancedCount = ADVANCED_KEYS.filter((k) => isFieldDirty(k)).length;

  return (
    <form
      className="xl:col-span-6 space-y-4"
      onSubmit={(e) => {
        e.preventDefault();
        if (canSave) {
          onSubmit();
        }
      }}
    >
      <div className="flex items-center justify-between border-b border-border-hairline pb-2.5">
        <div className="flex items-center gap-2">
          <Sparkles className="w-4 h-4 text-primary" />
          <h4 className="font-headline text-sm font-bold text-on-surface">
            Thiết lập nhanh khung mẫu
          </h4>
        </div>
        <span className="text-[11px] text-outline">Áp dụng tức thì cho mọi báo cáo</span>
      </div>

      {/* 1. Primary editable info (optional) */}
      <div className="space-y-1">
        <label className="block text-xs font-semibold text-on-surface">
          Tiêu đề đơn vị đầu trang{' '}
          <span className="font-normal text-outline">(Để trống = tự lấy Tên nhà thuốc)</span>
        </label>
        <input
          type="text"
          maxLength={200}
          value={form.organizationTitle}
          onChange={(e) => setForm((p) => ({ ...p, organizationTitle: e.target.value }))}
          className={getBuilderFieldClassName(isFieldDirty('organizationTitle'), 'w-full h-9 px-3')}
          placeholder="Mặc định: {{PHARMACY_NAME}}"
        />
      </div>

      {/* 2. One-click theme color presets */}
      <div className="space-y-2">
        <label className="block text-xs font-semibold text-on-surface">Màu chủ đạo</label>
        <div className="flex flex-wrap items-center gap-2">
          {COLOR_SWATCHES.map((sw) => {
            const isSelected =
              form.primaryColorHex.toUpperCase() === sw.primary.toUpperCase() &&
              form.accentBackgroundHex.toUpperCase() === sw.accent.toUpperCase();
            return (
              <button
                key={sw.primary}
                type="button"
                onClick={() =>
                  setForm((p) => ({
                    ...p,
                    primaryColorHex: sw.primary,
                    accentBackgroundHex: sw.accent,
                  }))
                }
                className={`inline-flex items-center gap-2 h-8 px-3 rounded-full border text-xs font-medium cursor-pointer transition-all duration-150 ${
                  isSelected
                    ? 'border-primary bg-primary/10 text-primary ring-1 ring-primary/30'
                    : 'border-border-hairline bg-surface-lowest text-on-surface-variant hover:border-primary/40 hover:text-on-surface'
                }`}
              >
                <span
                  className="w-3.5 h-3.5 rounded-full border border-white shadow-sm ring-1 ring-black/15 shrink-0"
                  style={{ backgroundColor: sw.primary }}
                />
                <span>{sw.label}</span>
              </button>
            );
          })}
        </div>
      </div>

      {/* 3. Quick toggles */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-0.5">
        <label className={getBuilderCheckboxCardClassName(isFieldDirty('includeRowNumbers'))}>
          <input
            type="checkbox"
            checked={form.includeRowNumbers}
            onChange={(e) => setForm((p) => ({ ...p, includeRowNumbers: e.target.checked }))}
            className="rounded accent-primary"
          />
          <span>Thêm cột STT</span>
        </label>
        <label className={getBuilderCheckboxCardClassName(isFieldDirty('enableZebraStriping'))}>
          <input
            type="checkbox"
            checked={form.enableZebraStriping}
            onChange={(e) => setForm((p) => ({ ...p, enableZebraStriping: e.target.checked }))}
            className="rounded accent-primary"
          />
          <span>Nền xen kẽ dòng</span>
        </label>
        <label className={getBuilderCheckboxCardClassName(isFieldDirty('includeSignatureBlock'))}>
          <input
            type="checkbox"
            checked={form.includeSignatureBlock}
            onChange={(e) => setForm((p) => ({ ...p, includeSignatureBlock: e.target.checked }))}
            className="rounded accent-primary"
          />
          <span>Khối chữ ký</span>
        </label>
      </div>

      {/* Collapsible advanced options */}
      <div className="pt-1 border-t border-border-hairline">
        <button
          type="button"
          onClick={() => setShowAdvanced((v) => !v)}
          className="inline-flex items-center gap-2 text-xs font-semibold text-on-surface-variant hover:text-primary cursor-pointer transition-colors py-1"
        >
          <SlidersHorizontal className="w-3.5 h-3.5" />
          <span>Tùy chỉnh nâng cao</span>
          {dirtyAdvancedCount > 0 && (
            <span className="px-1.5 py-0.5 rounded-full bg-amber-100 text-amber-800 text-[10px] font-semibold">
              {dirtyAdvancedCount} thay đổi
            </span>
          )}
          {showAdvanced ? (
            <ChevronUp className="w-3.5 h-3.5" />
          ) : (
            <ChevronDown className="w-3.5 h-3.5" />
          )}
        </button>

        {showAdvanced && (
          <div className="mt-3 space-y-3.5 rounded-lg border border-border-hairline bg-surface-low/40 p-3.5 animate-fade-slide-in">
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div className="space-y-1">
                <label className="block text-xs font-semibold text-on-surface">
                  Tên trang tính (Sheet)
                </label>
                <input
                  type="text"
                  maxLength={31}
                  value={form.sheetName}
                  onChange={(e) => setForm((p) => ({ ...p, sheetName: e.target.value }))}
                  className={getBuilderFieldClassName(isFieldDirty('sheetName'), 'w-full h-8 px-2.5')}
                  placeholder="BaoCao"
                />
              </div>
              <div className="space-y-1">
                <label className="block text-xs font-semibold text-on-surface">Font chữ</label>
                <select
                  value={form.fontFamily}
                  onChange={(e) => setForm((p) => ({ ...p, fontFamily: e.target.value }))}
                  className={getBuilderFieldClassName(
                    isFieldDirty('fontFamily'),
                    'w-full h-8 px-2 cursor-pointer',
                  )}
                >
                  {FONT_OPTIONS.map((f) => (
                    <option key={f} value={f}>
                      {f}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1">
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
                  className={getBuilderFieldClassName(
                    isFieldDirty('baseFontSize'),
                    'w-full h-8 px-2.5 font-mono-data',
                  )}
                />
              </div>
            </div>

            <div className="space-y-1">
              <label className="block text-xs font-semibold text-on-surface">
                Thông tin phụ đầu trang{' '}
                <span className="font-normal text-outline">
                  (Để trống = tự lấy Địa chỉ &amp; Hotline)
                </span>
              </label>
              <input
                type="text"
                maxLength={250}
                value={form.headerSubline}
                onChange={(e) => setForm((p) => ({ ...p, headerSubline: e.target.value }))}
                className={getBuilderFieldClassName(
                  isFieldDirty('headerSubline'),
                  'w-full h-8 px-2.5',
                )}
                placeholder="Mặc định: Địa chỉ: {{PHARMACY_ADDRESS}} | Hotline: {{PHARMACY_PHONE}}"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div className="space-y-1">
                <label className="block text-[11px] font-semibold text-outline">Mã màu chủ đạo</label>
                <div
                  className={getBuilderFieldClassName(
                    isFieldDirty('primaryColorHex'),
                    'flex items-center gap-2 h-8 px-2',
                  )}
                >
                  <input
                    type="color"
                    value={previewPrimary}
                    onChange={(e) =>
                      setForm((p) => ({ ...p, primaryColorHex: e.target.value.toUpperCase() }))
                    }
                    className="w-5 h-5 rounded cursor-pointer border-0 bg-transparent shrink-0"
                  />
                  <input
                    type="text"
                    value={form.primaryColorHex}
                    onChange={(e) => setForm((p) => ({ ...p, primaryColorHex: e.target.value }))}
                    className="w-full bg-transparent text-xs font-mono-data focus:outline-none"
                    placeholder="#0F766E"
                  />
                </div>
              </div>
              <div className="space-y-1">
                <label className="block text-[11px] font-semibold text-outline">Mã màu nền xen kẽ</label>
                <div
                  className={getBuilderFieldClassName(
                    isFieldDirty('accentBackgroundHex'),
                    'flex items-center gap-2 h-8 px-2',
                  )}
                >
                  <input
                    type="color"
                    value={previewAccent}
                    onChange={(e) =>
                      setForm((p) => ({ ...p, accentBackgroundHex: e.target.value.toUpperCase() }))
                    }
                    className="w-5 h-5 rounded cursor-pointer border-0 bg-transparent shrink-0"
                  />
                  <input
                    type="text"
                    value={form.accentBackgroundHex}
                    onChange={(e) => setForm((p) => ({ ...p, accentBackgroundHex: e.target.value }))}
                    className="w-full bg-transparent text-xs font-mono-data focus:outline-none"
                    placeholder="#F0FDFA"
                  />
                </div>
              </div>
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
                    className={getBuilderFieldClassName(
                      isFieldDirty('leftSignatureTitle'),
                      'w-full h-8 px-2.5',
                    )}
                  />
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-semibold text-outline">Chữ ký giữa</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.centerSignatureTitle}
                    onChange={(e) =>
                      setForm((p) => ({ ...p, centerSignatureTitle: e.target.value }))
                    }
                    className={getBuilderFieldClassName(
                      isFieldDirty('centerSignatureTitle'),
                      'w-full h-8 px-2.5',
                    )}
                  />
                </div>
                <div className="space-y-1">
                  <label className="block text-[11px] font-semibold text-outline">Chữ ký phải</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.rightSignatureTitle}
                    onChange={(e) => setForm((p) => ({ ...p, rightSignatureTitle: e.target.value }))}
                    className={getBuilderFieldClassName(
                      isFieldDirty('rightSignatureTitle'),
                      'w-full h-8 px-2.5',
                    )}
                  />
                </div>
              </div>
            )}

            <div className="space-y-1">
              <label className="block text-xs font-semibold text-on-surface">Ghi chú chân trang</label>
              <input
                type="text"
                maxLength={300}
                value={form.footerNote}
                onChange={(e) => setForm((p) => ({ ...p, footerNote: e.target.value }))}
                className={getBuilderFieldClassName(isFieldDirty('footerNote'), 'w-full h-8 px-2.5')}
              />
            </div>
          </div>
        )}
      </div>
    </form>
  );
}
