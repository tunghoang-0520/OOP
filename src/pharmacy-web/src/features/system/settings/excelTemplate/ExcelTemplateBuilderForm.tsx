import type { Dispatch, SetStateAction } from 'react';
import { Save, Sparkles } from 'lucide-react';
import {
  COLOR_SWATCHES,
  FONT_OPTIONS,
  type ExcelTemplateBuilderConfigDto,
} from './excelTemplateTypes';

interface ExcelTemplateBuilderFormProps {
  form: ExcelTemplateBuilderConfigDto;
  setForm: Dispatch<SetStateAction<ExcelTemplateBuilderConfigDto>>;
  previewPrimary: string;
  previewAccent: string;
  isLoading: boolean;
  isSaving: boolean;
  onSubmit: () => void;
}

/** Interactive web form for customizing the Excel report template layout and styling. */
export function ExcelTemplateBuilderForm({
  form,
  setForm,
  previewPrimary,
  previewAccent,
  isLoading,
  isSaving,
  onSubmit,
}: ExcelTemplateBuilderFormProps) {
  return (
    <form
      className="xl:col-span-6 space-y-4"
      onSubmit={(e) => {
        e.preventDefault();
        onSubmit();
      }}
    >
      <div className="flex items-center justify-between border-b border-border-hairline pb-2.5">
        <div className="flex items-center gap-2">
          <Sparkles className="w-4 h-4 text-primary" />
          <h4 className="font-headline text-sm font-bold text-on-surface">
            Chỉnh nhanh bố cục khung mẫu trên Web
          </h4>
        </div>
        <span className="text-[11px] text-outline">Áp dụng tức thì cho mọi báo cáo</span>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
        <div className="space-y-1">
          <label className="block text-xs font-semibold text-on-surface">Tên trang tính (Sheet)</label>
          <input
            type="text"
            maxLength={31}
            value={form.sheetName}
            onChange={(e) => setForm((p) => ({ ...p, sheetName: e.target.value }))}
            className="w-full h-9 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
            placeholder="BaoCao"
          />
        </div>

        <div className="grid grid-cols-2 gap-2.5">
          <div className="space-y-1">
            <label className="block text-xs font-semibold text-on-surface">Font chữ</label>
            <select
              value={form.fontFamily}
              onChange={(e) => setForm((p) => ({ ...p, fontFamily: e.target.value }))}
              className="w-full h-9 px-2.5 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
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
              className="w-full h-9 px-3 rounded-lg border border-input-border bg-surface-lowest font-mono-data text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
            />
          </div>
        </div>
      </div>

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
          className="w-full h-9 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
          placeholder="Mặc định: {{PHARMACY_NAME}}"
        />
      </div>

      <div className="space-y-1">
        <label className="block text-xs font-semibold text-on-surface">
          Thông tin phụ đầu trang{' '}
          <span className="font-normal text-outline">(Để trống = tự lấy Địa chỉ &amp; Hotline)</span>
        </label>
        <input
          type="text"
          maxLength={250}
          value={form.headerSubline}
          onChange={(e) => setForm((p) => ({ ...p, headerSubline: e.target.value }))}
          className="w-full h-9 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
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
          <div className="flex items-center gap-2 h-9 px-2.5 rounded-lg border border-input-border bg-surface-lowest">
            <input
              type="color"
              value={previewPrimary}
              onChange={(e) =>
                setForm((p) => ({ ...p, primaryColorHex: e.target.value.toUpperCase() }))
              }
              className="w-6 h-6 rounded cursor-pointer border-0 bg-transparent shrink-0"
            />
            <input
              type="text"
              value={form.primaryColorHex}
              onChange={(e) => setForm((p) => ({ ...p, primaryColorHex: e.target.value }))}
              className="w-full bg-transparent text-xs font-mono-data focus:outline-none"
              placeholder="#0F766E"
            />
          </div>
          <div className="flex items-center gap-2 h-9 px-2.5 rounded-lg border border-input-border bg-surface-lowest">
            <input
              type="color"
              value={previewAccent}
              onChange={(e) =>
                setForm((p) => ({ ...p, accentBackgroundHex: e.target.value.toUpperCase() }))
              }
              className="w-6 h-6 rounded cursor-pointer border-0 bg-transparent shrink-0"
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

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-1">
        <label className="flex items-center gap-2 h-9 px-3 rounded-lg border border-border-hairline bg-surface-low/60 hover:border-primary/40 text-xs font-medium cursor-pointer transition-colors">
          <input
            type="checkbox"
            checked={form.includeRowNumbers}
            onChange={(e) => setForm((p) => ({ ...p, includeRowNumbers: e.target.checked }))}
            className="rounded accent-primary"
          />
          <span>Thêm cột STT</span>
        </label>
        <label className="flex items-center gap-2 h-9 px-3 rounded-lg border border-border-hairline bg-surface-low/60 hover:border-primary/40 text-xs font-medium cursor-pointer transition-colors">
          <input
            type="checkbox"
            checked={form.enableZebraStriping}
            onChange={(e) => setForm((p) => ({ ...p, enableZebraStriping: e.target.checked }))}
            className="rounded accent-primary"
          />
          <span>Tô nền xen kẽ dòng</span>
        </label>
        <label className="flex items-center gap-2 h-9 px-3 rounded-lg border border-border-hairline bg-surface-low/60 hover:border-primary/40 text-xs font-medium cursor-pointer transition-colors">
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
              className="w-full h-8 px-2.5 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
            />
          </div>
          <div className="space-y-1">
            <label className="block text-[11px] font-semibold text-outline">Chữ ký giữa</label>
            <input
              type="text"
              maxLength={80}
              value={form.centerSignatureTitle}
              onChange={(e) => setForm((p) => ({ ...p, centerSignatureTitle: e.target.value }))}
              className="w-full h-8 px-2.5 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
            />
          </div>
          <div className="space-y-1">
            <label className="block text-[11px] font-semibold text-outline">Chữ ký phải</label>
            <input
              type="text"
              maxLength={80}
              value={form.rightSignatureTitle}
              onChange={(e) => setForm((p) => ({ ...p, rightSignatureTitle: e.target.value }))}
              className="w-full h-8 px-2.5 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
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
          className="w-full h-9 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
        />
      </div>

      <div className="pt-2 flex justify-end">
        <button
          type="submit"
          disabled={isLoading || isSaving}
          className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg btn-primary-gradient btn-shine text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
        >
          <Save className="w-3.5 h-3.5" />
          {isSaving ? 'Đang áp dụng...' : 'Lưu & Áp dụng khung mẫu'}
        </button>
      </div>
    </form>
  );
}
