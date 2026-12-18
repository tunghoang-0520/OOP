import { Check, Copy } from 'lucide-react';
import type {
  ExcelTemplateBuilderConfigDto,
  ExcelTemplatePlaceholderDto,
} from './excelTemplateTypes';

interface ExcelTemplatePreviewCardProps {
  form: ExcelTemplateBuilderConfigDto;
  previewPrimary: string;
  previewAccent: string;
  placeholders: ExcelTemplatePlaceholderDto[];
  copiedToken: string | null;
  onCopyToken: (token: string) => void;
}

/** Live visual preview of the configured Excel report sheet and copyable placeholder reference list. */
export function ExcelTemplatePreviewCard({
  form,
  previewPrimary,
  previewAccent,
  placeholders,
  copiedToken,
  onCopyToken,
}: ExcelTemplatePreviewCardProps) {
  return (
    <div className="xl:col-span-6 space-y-5">
      {/* Live sheet layout preview */}
      <div className="rounded-xl border border-border-hairline bg-surface-low/50 p-4 space-y-3">
        <div className="flex items-center justify-between">
          <span className="text-[11px] font-bold uppercase tracking-wider text-outline">
            Xem trước bố cục khung Excel ({form.sheetName || 'BaoCao'})
          </span>
          <span className="font-mono-data text-[11px] text-outline">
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

      {/* Supported placeholder tokens for custom .xlsx uploads */}
      <div className="rounded-xl border border-border-hairline bg-surface-low/50 p-4 space-y-2.5">
        <div className="flex items-center justify-between">
          <h5 className="text-[11px] font-bold uppercase tracking-wider text-on-surface">
            Thẻ điền tự động (Placeholder) cho tệp .xlsx tự thiết kế
          </h5>
          <span className="text-[11px] text-outline">Bấm để sao chép</span>
        </div>
        <div className="max-h-56 overflow-y-auto divide-y divide-border-hairline pr-1">
          {placeholders.map((p) => (
            <div key={p.token} className="py-1.5 flex items-center justify-between gap-3">
              <div className="min-w-0">
                <div className="flex items-center gap-1.5">
                  <code className="text-[11px] font-mono-data font-semibold text-primary bg-primary/10 px-1.5 py-0.5 rounded">
                    {p.token}
                  </code>
                  {p.required && (
                    <span className="text-[10px] font-semibold text-amber-700 bg-amber-500/15 px-1.5 py-0.5 rounded">
                      Bắt buộc 1 thẻ bảng
                    </span>
                  )}
                </div>
                <p className="text-[11px] text-on-surface-variant truncate">{p.description}</p>
              </div>
              <button
                type="button"
                onClick={() => onCopyToken(p.token)}
                className="p-1.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:text-primary shrink-0 cursor-pointer transition-colors"
                title={`Sao chép ${p.token}`}
              >
                {copiedToken === p.token ? (
                  <Check className="w-3.5 h-3.5 text-tertiary" />
                ) : (
                  <Copy className="w-3.5 h-3.5 text-outline" />
                )}
              </button>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
