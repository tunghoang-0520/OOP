import { Eye } from 'lucide-react';
import { usePharmacyProfile } from '../../usePharmacyProfile';
import type { ExcelTemplateBuilderConfigDto } from './excelTemplateTypes';

interface ExcelTemplatePreviewCardProps {
  form: ExcelTemplateBuilderConfigDto;
  previewPrimary: string;
  previewAccent: string;
  dirtyFieldCount: number;
}

const SAMPLE_ROWS = [
  { code: 'TH001', name: 'Paracetamol 500mg', unit: 'Hộp', qty: '120', value: '7,800,000' },
  { code: 'TH002', name: 'Amoxicillin 500mg', unit: 'Hộp', qty: '85', value: '6,375,000' },
  { code: 'TH003', name: 'Vitamin C 1000mg sủi', unit: 'Tuýp', qty: '60', value: '3,300,000' },
] as const;

function resolveHeaderTokens(
  raw: string,
  fallback: string,
  pharmacyName: string,
  pharmacyAddress: string,
  pharmacyHotline: string,
): string {
  const source = raw.trim() || fallback;
  return source
    .replaceAll('{{PHARMACY_NAME}}', pharmacyName)
    .replaceAll('{{PHARMACY_ADDRESS}}', pharmacyAddress)
    .replaceAll('{{PHARMACY_PHONE}}', pharmacyHotline);
}

function formatTodayDdMmYyyy(): string {
  const now = new Date();
  const dd = String(now.getDate()).padStart(2, '0');
  const mm = String(now.getMonth() + 1).padStart(2, '0');
  const yyyy = now.getFullYear();
  return `${dd}/${mm}/${yyyy}`;
}

/** Live visual preview of the configured Excel report sheet without custom upload placeholder docs. */
export function ExcelTemplatePreviewCard({
  form,
  previewPrimary,
  previewAccent,
  dirtyFieldCount,
}: ExcelTemplatePreviewCardProps) {
  const { profile } = usePharmacyProfile();
  const orgTitle = resolveHeaderTokens(
    form.organizationTitle,
    profile.pharmacyName,
    profile.pharmacyName,
    profile.pharmacyAddress,
    profile.pharmacyHotline,
  );
  const subline = resolveHeaderTokens(
    form.headerSubline,
    `Địa chỉ: ${profile.pharmacyAddress} | Hotline: ${profile.pharmacyHotline}`,
    profile.pharmacyName,
    profile.pharmacyAddress,
    profile.pharmacyHotline,
  );
  const previewDate = formatTodayDdMmYyyy();
  const sheetFontSize = `${Math.min(13, Math.max(9.5, form.baseFontSize))}px`;
  const hasDraft = dirtyFieldCount > 0;

  return (
    <div className="xl:col-span-6 space-y-3">
      <div className="rounded-xl border border-border-hairline bg-surface-low/50 p-4 space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-1.5 min-w-0">
            <Eye className="w-3.5 h-3.5 text-primary shrink-0" />
            <span className="text-[11px] font-bold uppercase tracking-wider text-outline truncate">
              Xem trước bố cục khung Excel ({form.sheetName.trim() || 'BaoCao'})
            </span>
          </div>
          <div className="flex items-center gap-2 shrink-0">
            <span
              className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                hasDraft
                  ? 'bg-amber-100 text-amber-800'
                  : 'bg-emerald-500/15 text-emerald-700'
              }`}
            >
              <span
                className={`w-1.5 h-1.5 rounded-full ${
                  hasDraft ? 'bg-amber-500 animate-pulse' : 'bg-emerald-500'
                }`}
              />
              {hasDraft ? 'Bản nháp chưa lưu' : 'Đang áp dụng'}
            </span>
            <span className="font-mono-data text-[11px] text-outline">
              {form.fontFamily} • {form.baseFontSize}pt
            </span>
          </div>
        </div>

        <div
          className="rounded-xl border border-slate-300 bg-white p-3.5 shadow-sm space-y-2 overflow-x-auto"
          style={{ fontFamily: form.fontFamily, fontSize: sheetFontSize }}
        >
          <div className="font-bold" style={{ color: previewPrimary }}>
            {orgTitle}
          </div>
          <div className="text-[0.9em] text-slate-500">{subline}</div>

          <div
            className="text-center font-bold text-white py-1.5 px-2 rounded text-[1.08em]"
            style={{ backgroundColor: previewPrimary }}
          >
            BÁO CÁO MẪU KIỂM TRA KHUNG EXCEL
          </div>

          <div className="text-center italic text-[0.9em] text-slate-600">
            Dữ liệu minh họa kiểm tra bố cục khung xuất | Ngày {previewDate}
          </div>
          <div className="text-center text-[0.88em] text-slate-500">
            Ngày xuất: {previewDate} | Người xuất: Admin
          </div>

          <table className="w-full border-collapse text-[0.92em] mt-1">
            <thead>
              <tr style={{ backgroundColor: previewPrimary }} className="text-white">
                {form.includeRowNumbers && (
                  <th className="border border-slate-300 px-2 py-1 text-center font-semibold">
                    STT
                  </th>
                )}
                <th className="border border-slate-300 px-2 py-1 text-left font-semibold">
                  Mã thuốc
                </th>
                <th className="border border-slate-300 px-2 py-1 text-left font-semibold">
                  Tên thuốc
                </th>
                <th className="border border-slate-300 px-2 py-1 text-center font-semibold">
                  ĐVT
                </th>
                <th className="border border-slate-300 px-2 py-1 text-right font-semibold">
                  Số lượng tồn
                </th>
                <th className="border border-slate-300 px-2 py-1 text-right font-semibold">
                  Giá trị tồn (VNĐ)
                </th>
              </tr>
            </thead>
            <tbody>
              {SAMPLE_ROWS.map((row, idx) => {
                const isEvenRow = idx % 2 === 1;
                return (
                  <tr
                    key={row.code}
                    style={{
                      backgroundColor:
                        form.enableZebraStriping && isEvenRow ? previewAccent : 'transparent',
                    }}
                  >
                    {form.includeRowNumbers && (
                      <td className="border border-slate-300 px-2 py-1 text-center">{idx + 1}</td>
                    )}
                    <td className="border border-slate-300 px-2 py-1 font-mono-data">
                      {row.code}
                    </td>
                    <td className="border border-slate-300 px-2 py-1">{row.name}</td>
                    <td className="border border-slate-300 px-2 py-1 text-center">{row.unit}</td>
                    <td className="border border-slate-300 px-2 py-1 text-right">{row.qty}</td>
                    <td className="border border-slate-300 px-2 py-1 text-right">{row.value}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>

          <div
            className="px-2.5 py-1.5 border border-slate-300 font-semibold text-[0.92em] flex flex-wrap items-center justify-between gap-2"
            style={{ backgroundColor: previewAccent }}
          >
            <span>Tổng số mặt hàng mẫu: 3</span>
            <span>Tổng giá trị tồn minh họa: 17,475,000 đ</span>
          </div>

          {form.includeSignatureBlock && (
            <div className="grid grid-cols-3 gap-2 pt-2 text-center text-[0.9em]">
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
            <div className="italic text-[0.85em] text-slate-500 pt-1.5 border-t border-slate-200">
              {form.footerNote}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
