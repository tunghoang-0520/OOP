import type { CSSProperties } from 'react';
import {
  Download,
  FileSpreadsheet,
  FlaskConical,
  HardDrive,
  RotateCcw,
  Save,
  Type,
  Undo2,
} from 'lucide-react';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { formatDateTime } from '../../../lib/formatters';
import { ExcelTemplateBuilderForm } from './excelTemplate/ExcelTemplateBuilderForm';
import { ExcelTemplatePreviewCard } from './excelTemplate/ExcelTemplatePreviewCard';
import { useExcelReportTemplate } from './excelTemplate/useExcelReportTemplate';

/** Shared Excel (.xlsx) report template configuration panel with KPI strip, quick builder, and live preview. */
export function ExcelReportTemplatePanel() {
  const {
    info,
    form,
    setForm,
    dirtyFieldCount,
    isFieldDirty,
    discardDraft,
    isLoading,
    bannerError,
    downloadingKey,
    isSaving,
    isResetting,
    modeBadge,
    previewPrimary,
    previewAccent,
    saveBuilderConfig,
    resetTemplate,
    handleDownload,
  } = useExcelReportTemplate();

  const isBusy = isSaving || isResetting;
  const canSave = dirtyFieldCount > 0 && !isLoading && !isBusy;

  return (
    <div className="space-y-4 animate-fade-slide-in">
      {/* 3-card KPI Summary Strip matching RoleSummaryCards */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Chế độ khung</div>
            <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <FileSpreadsheet className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-headline text-lg font-bold text-on-surface mt-1 truncate">
            {modeBadge.shortText}
          </div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '120ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Dung lượng tệp</div>
            <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <HardDrive className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-primary mt-1">
            {info ? `${(info.fileSizeBytes / 1024).toFixed(1)} KB` : '—'}
          </div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '180ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Cỡ chữ &amp; Font</div>
            <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <Type className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-lg font-bold text-tertiary mt-1 truncate">
            {form.baseFontSize}pt • {form.fontFamily}
          </div>
        </div>
      </div>

      <FormErrorBanner message={bannerError} />

      {/* Main Card Container & Header Toolbar matching PermissionMatrixTable */}
      <section className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
        <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h3 className="font-headline text-sm font-bold text-on-surface">
                Khung mẫu báo cáo Excel (.xlsx) dùng chung
              </h3>
              <StatusBadge label={modeBadge.text} tone={modeBadge.tone} dot />
            </div>
            <p className="text-[11px] text-outline mt-0.5">
              {info ? (
                <>
                  Cập nhật gần nhất: {info.updatedAt ? formatDateTime(info.updatedAt) : 'Mặc định'}
                  {info.updatedByName ? ` bởi ${info.updatedByName}` : ''} • Tệp:{' '}
                  <span className="font-mono-data text-on-surface-variant">{info.fileName}</span>
                </>
              ) : (
                'Đang tải thông tin khung mẫu báo cáo Excel...'
              )}
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {dirtyFieldCount > 0 && (
              <>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold animate-fade-slide-in">
                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                  {dirtyFieldCount} thay đổi chưa lưu
                </span>
                <button
                  type="button"
                  disabled={isBusy}
                  onClick={discardDraft}
                  className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low active:scale-95 text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150 disabled:opacity-50"
                >
                  <Undo2 className="w-3.5 h-3.5" />
                  <span>Hủy thay đổi</span>
                </button>
              </>
            )}

            <button
              type="button"
              disabled={isLoading || downloadingKey !== null}
              onClick={() => handleDownload('preview')}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary/50 hover:text-primary text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150 disabled:opacity-50"
            >
              <FlaskConical className="w-3.5 h-3.5" />
              <span>{downloadingKey === 'preview' ? 'Đang xuất thử...' : 'Xuất thử mẫu'}</span>
            </button>

            <button
              type="button"
              disabled={isLoading || downloadingKey !== null}
              onClick={() => handleDownload('download')}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary/50 hover:text-primary text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150 disabled:opacity-50"
            >
              <Download className="w-3.5 h-3.5" />
              <span>{downloadingKey === 'download' ? 'Đang tải...' : 'Tải khung'}</span>
            </button>

            <button
              type="button"
              disabled={isLoading || isBusy || !info?.isCustom}
              onClick={resetTemplate}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-amber-400 hover:text-amber-700 disabled:opacity-50 text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              <span>{isResetting ? 'Đang khôi phục...' : 'Khôi phục mặc định'}</span>
            </button>

            <button
              type="button"
              disabled={!canSave}
              onClick={saveBuilderConfig}
              className={`inline-flex items-center gap-1.5 h-8 px-3.5 rounded-lg disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-95 ${
                canSave ? 'btn-primary-gradient btn-shine' : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{isSaving ? 'Đang lưu...' : 'Lưu khung mẫu'}</span>
            </button>
          </div>
        </div>

        <div className="p-4 sm:p-5 grid grid-cols-1 xl:grid-cols-12 gap-5 items-start">
          <ExcelTemplateBuilderForm
            form={form}
            setForm={setForm}
            dirtyFieldCount={dirtyFieldCount}
            isFieldDirty={isFieldDirty}
            previewPrimary={previewPrimary}
            previewAccent={previewAccent}
            isLoading={isLoading}
            isSaving={isSaving}
            onSubmit={saveBuilderConfig}
          />

          <ExcelTemplatePreviewCard
            form={form}
            previewPrimary={previewPrimary}
            previewAccent={previewAccent}
            dirtyFieldCount={dirtyFieldCount}
          />
        </div>
      </section>
    </div>
  );
}
