import { useRef } from 'react';
import {
  Download,
  FileSpreadsheet,
  FlaskConical,
  RotateCcw,
  Upload,
} from 'lucide-react';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { formatDateTime } from '../../../lib/formatters';
import { ExcelTemplateBuilderForm } from './excelTemplate/ExcelTemplateBuilderForm';
import { ExcelTemplatePreviewCard } from './excelTemplate/ExcelTemplatePreviewCard';
import { useExcelReportTemplate } from './excelTemplate/useExcelReportTemplate';

/** Shared Excel (.xlsx) report template configuration panel with quick builder, upload, and live preview. */
export function ExcelReportTemplatePanel() {
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const {
    info,
    form,
    setForm,
    isLoading,
    bannerError,
    copiedToken,
    downloadingKey,
    isSaving,
    isUploading,
    isResetting,
    modeBadge,
    previewPrimary,
    previewAccent,
    saveBuilderConfig,
    uploadTemplate,
    resetTemplate,
    handleDownload,
    handleCopyToken,
  } = useExcelReportTemplate();

  return (
    <div className="space-y-4 animate-fade-slide-in">
      <FormErrorBanner message={bannerError} />

      {/* Status summary and template action bar */}
      <section className="card-elevated overflow-hidden">
        <div className="px-5 py-4 bg-surface-low/60 border-b border-border-hairline flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
          <div className="flex items-start gap-3">
            <div className="w-9 h-9 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <FileSpreadsheet className="w-4 h-4" />
            </div>
            <div className="space-y-1">
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="font-headline text-sm sm:text-base font-bold text-on-surface">
                  Khung mẫu báo cáo Excel (.xlsx) dùng chung
                </h3>
                <span className={`text-[11px] font-semibold px-2.5 py-0.5 rounded-full ${modeBadge.cls}`}>
                  {modeBadge.text}
                </span>
              </div>
              <p className="text-xs text-on-surface-variant">
                Mọi báo cáo (BC01–BC05, Dự báo nhập hàng, Xả kho) khi xuất Excel đều tự động điền dữ liệu vào khung mẫu này.
              </p>
              {info && (
                <p className="text-[11px] text-outline">
                  Tệp hiện hành: <strong className="font-mono-data text-on-surface">{info.fileName}</strong> (
                  {(info.fileSizeBytes / 1024).toFixed(1)} KB)
                  {info.updatedAt && (
                    <>
                      {' '}
                      • Cập nhật: <strong className="text-on-surface">{info.updatedByName || 'Admin'}</strong> (
                      {formatDateTime(info.updatedAt)})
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
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-primary/30 bg-primary/5 text-primary text-xs font-semibold hover:bg-primary/10 transition-colors cursor-pointer disabled:opacity-50"
            >
              <FlaskConical className="w-3.5 h-3.5" />
              {downloadingKey === 'preview' ? 'Đang xuất thử...' : 'Xuất thử mẫu'}
            </button>

            <button
              type="button"
              disabled={isLoading || downloadingKey !== null}
              onClick={() => handleDownload('download')}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest text-on-surface text-xs font-semibold hover:border-primary hover:text-primary transition-colors cursor-pointer disabled:opacity-50"
            >
              <Download className="w-3.5 h-3.5" />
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
                  uploadTemplate(file);
                }
              }}
            />
            <button
              type="button"
              disabled={isLoading || isUploading}
              onClick={() => fileInputRef.current?.click()}
              className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg btn-primary-gradient btn-shine text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
            >
              <Upload className="w-3.5 h-3.5" />
              {isUploading ? 'Đang tải lên...' : 'Tải lên khung (.xlsx)'}
            </button>

            <button
              type="button"
              disabled={isLoading || isResetting || !info?.isCustom}
              onClick={resetTemplate}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest text-on-surface-variant text-xs font-semibold hover:bg-surface-low transition-colors cursor-pointer disabled:opacity-40"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              Khôi phục mặc định
            </button>
          </div>
        </div>

        {info?.mode === 'UPLOADED_XLSX' && (
          <div className="px-5 py-2.5 bg-primary/5 border-b border-primary/20 text-xs text-on-surface">
            Hệ thống đang dùng tệp <strong className="text-primary">.xlsx</strong> do Admin tự thiết kế và tải lên. Nếu bạn bấm{' '}
            <strong>Lưu &amp; Áp dụng khung mẫu</strong> bên dưới, hệ thống sẽ tạo lại khung chuẩn theo thông số trên web.
          </div>
        )}

        <div className="p-5 grid grid-cols-1 xl:grid-cols-12 gap-5">
          <ExcelTemplateBuilderForm
            form={form}
            setForm={setForm}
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
            placeholders={info?.supportedPlaceholders ?? []}
            copiedToken={copiedToken}
            onCopyToken={handleCopyToken}
          />
        </div>
      </section>
    </div>
  );
}
