import { useEffect, useMemo, useState } from 'react';
import { Barcode, Printer, Sparkles } from 'lucide-react';
import { Modal } from '../../components/ui/Modal';
import { formatVnd } from '../../lib/formatters';

export interface BarcodeLabelDrug {
  drugId?: number;
  drugCode: string;
  drugName: string;
  barcode: string | null;
  unit: string;
  listPrice: number;
}

interface BarcodeLabelModalProps {
  open: boolean;
  onClose: () => void;
  drug: BarcodeLabelDrug | null;
  onSaveGeneratedBarcode?: (barcode: string) => void;
}

// Bảng mã Code128 (0..106): mỗi phần tử là chuỗi độ rộng [bar, space, bar, space, bar, space, (bar)]
const CODE128_PATTERNS: readonly string[] = [
  '212222', '222122', '222221', '121223', '121322', '131222', '122213', '122312', '132212', '221213',
  '221312', '231212', '112232', '122132', '122231', '113222', '123122', '123221', '223211', '221132',
  '221231', '213212', '223112', '312131', '311222', '321122', '321221', '312212', '322112', '322211',
  '212123', '212321', '232121', '111323', '131123', '131321', '112313', '132113', '132311', '211313',
  '231113', '231311', '112133', '112331', '132131', '113123', '113321', '133121', '313121', '211331',
  '231131', '213113', '213311', '213131', '311123', '311321', '331121', '312113', '312311', '332111',
  '314111', '221411', '431111', '111224', '111422', '121124', '121421', '141122', '141221', '112214',
  '112412', '122114', '122411', '142112', '142211', '241211', '221114', '413111', '241112', '134111',
  '111242', '121142', '121241', '114212', '124112', '124211', '411212', '421112', '421211', '212141',
  '214121', '412121', '111143', '111341', '131141', '114113', '114311', '411113', '411311', '113141',
  '114131', '311141', '411131', '211412', '211214', '211232', '2331112',
];

/** Sinh mã vạch EAN-13 hợp lệ (tiền tố 893 Việt Nam + 9 chữ số + 1 chữ số kiểm tra). */
export function generateEan13Barcode(seed?: string): string {
  const digitsFromSeed = (seed ?? '').replace(/\D/g, '');
  const timePart = String(Date.now()).slice(-9);
  const body = (digitsFromSeed + timePart).slice(0, 9).padStart(9, '0');
  const first12 = `893${body}`;

  let sum = 0;
  for (let i = 0; i < 12; i += 1) {
    const digit = Number(first12[i]);
    sum += i % 2 === 0 ? digit : digit * 3;
  }
  const checkDigit = (10 - (sum % 10)) % 10;
  return `${first12}${checkDigit}`;
}

function encodeCode128B(text: string): { bars: Array<{ x: number; width: number }>; totalWidth: number } {
  const sanitized = text.replace(/[^\x20-\x7E]/g, '');
  if (!sanitized) return { bars: [], totalWidth: 0 };

  const values: number[] = [104]; // Start Code B
  let checksum = 104;

  for (let i = 0; i < sanitized.length; i += 1) {
    const val = sanitized.charCodeAt(i) - 32;
    values.push(val);
    checksum += (i + 1) * val;
  }

  values.push(checksum % 103);
  values.push(106); // Stop

  const quietZone = 10;
  let cursor = quietZone;
  const bars: Array<{ x: number; width: number }> = [];

  for (const val of values) {
    const pattern = CODE128_PATTERNS[val] ?? '';
    for (let j = 0; j < pattern.length; j += 1) {
      const w = Number(pattern[j]);
      if (j % 2 === 0) {
        bars.push({ x: cursor, width: w });
      }
      cursor += w;
    }
  }

  return { bars, totalWidth: cursor + quietZone };
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function BarcodeSvg({ value, height = 56 }: { value: string; height?: number }) {
  const { bars, totalWidth } = useMemo(() => encodeCode128B(value), [value]);

  if (!bars.length) return null;

  return (
    <svg
      viewBox={`0 0 ${totalWidth} ${height}`}
      className="w-full max-w-[260px] h-14 mx-auto"
      role="img"
      aria-label={`Mã vạch ${value}`}
      preserveAspectRatio="none"
    >
      <rect x={0} y={0} width={totalWidth} height={height} fill="#ffffff" />
      {bars.map((bar, idx) => (
        <rect key={idx} x={bar.x} y={2} width={bar.width} height={height - 4} fill="#0f172a" />
      ))}
    </svg>
  );
}

export function BarcodeLabelModal({
  open,
  onClose,
  drug,
  onSaveGeneratedBarcode,
}: BarcodeLabelModalProps) {
  const [localBarcode, setLocalBarcode] = useState('');
  const [copies, setCopies] = useState(1);

  useEffect(() => {
    if (open && drug) {
      setLocalBarcode(drug.barcode?.trim() ?? '');
      setCopies(1);
    }
  }, [open, drug]);

  const effectiveBarcode = localBarcode.trim();
  const encoded = useMemo(() => encodeCode128B(effectiveBarcode), [effectiveBarcode]);

  const handleGenerate = () => {
    const nextBarcode = generateEan13Barcode(drug?.drugCode);
    setLocalBarcode(nextBarcode);
    onSaveGeneratedBarcode?.(nextBarcode);
  };

  const handlePrint = () => {
    if (!drug || !effectiveBarcode || !encoded.bars.length) return;

    const svgBars = encoded.bars
      .map((b) => `<rect x="${b.x}" y="2" width="${b.width}" height="50" fill="#000" />`)
      .join('');
    const svgMarkup = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${encoded.totalWidth} 54" width="210" height="46" preserveAspectRatio="none"><rect x="0" y="0" width="${encoded.totalWidth}" height="54" fill="#fff"/>${svgBars}</svg>`;

    const labelHtml = `
      <div class="label-card">
        <div class="drug-name">${escapeHtml(drug.drugName)}</div>
        <div class="barcode-wrap">${svgMarkup}</div>
        <div class="barcode-text">${escapeHtml(effectiveBarcode)}</div>
        <div class="meta-row">
          <span>${escapeHtml(drug.drugCode)}</span>
          <span class="price">${escapeHtml(formatVnd(drug.listPrice))} / ${escapeHtml(drug.unit)}</span>
        </div>
      </div>
    `;

    const count = Math.max(1, Math.min(50, copies));
    const printWin = window.open('', '_blank', 'width=520,height=680');
    if (!printWin) {
      window.print();
      return;
    }

    printWin.document.write(`<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>In tem mã vạch - ${escapeHtml(drug.drugCode)}</title>
  <style>
    @page { margin: 8mm; }
    * { box-sizing: border-box; font-family: Arial, Helvetica, sans-serif; }
    body { margin: 0; padding: 12px; color: #0f172a; }
    .grid { display: flex; flex-wrap: wrap; gap: 10px; }
    .label-card {
      width: 58mm;
      border: 1px dashed #cbd5e1;
      border-radius: 6px;
      padding: 6px 8px;
      text-align: center;
      page-break-inside: avoid;
    }
    .drug-name {
      font-size: 11px;
      font-weight: 700;
      line-height: 1.25;
      margin-bottom: 4px;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .barcode-wrap { display: flex; justify-content: center; }
    .barcode-text {
      font-family: "Courier New", monospace;
      font-size: 11px;
      letter-spacing: 1px;
      margin-top: 2px;
    }
    .meta-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 10px;
      margin-top: 4px;
      border-top: 1px solid #e2e8f0;
      padding-top: 3px;
    }
    .price { font-weight: 700; }
    @media print {
      body { padding: 0; }
      .label-card { border-color: #94a3b8; }
    }
  </style>
</head>
<body>
  <div class="grid">${labelHtml.repeat(count)}</div>
  <script>
    window.onload = function () {
      window.focus();
      window.print();
    };
  </script>
</body>
</html>`);
    printWin.document.close();
  };

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="In tem mã vạch sản phẩm"
      maxWidthClass="max-w-lg"
    >
      {!drug ? (
        <p className="text-xs text-outline">Chưa chọn thuốc để in tem.</p>
      ) : (
        <div className="space-y-4">
          <div className="bg-surface-low rounded-xl p-3.5 border border-border-hairline flex items-center justify-between gap-3">
            <div className="min-w-0">
              <div className="text-xs font-mono-data font-bold text-primary">{drug.drugCode}</div>
              <div className="text-sm font-semibold text-on-surface truncate">{drug.drugName}</div>
              <div className="text-xs text-outline">
                ĐVT: <span className="font-medium text-on-surface">{drug.unit}</span> • Giá:{' '}
                <span className="font-mono-data font-semibold text-primary">{formatVnd(drug.listPrice)}</span>
              </div>
            </div>
            <Barcode className="w-8 h-8 text-primary/70 shrink-0" />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 items-end">
            <div className="sm:col-span-2">
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                Mã vạch (EAN-13 / Code128)
              </label>
              <div className="flex gap-1.5">
                <input
                  type="text"
                  value={localBarcode}
                  onChange={(e) => setLocalBarcode(e.target.value)}
                  placeholder="Chưa có mã vạch..."
                  className="flex-1 h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data bg-surface-lowest"
                />
                {!effectiveBarcode && (
                  <button
                    type="button"
                    onClick={handleGenerate}
                    className="h-9 px-3 rounded-md bg-secondary-fixed text-primary text-xs font-semibold inline-flex items-center gap-1 hover:opacity-90 cursor-pointer shrink-0"
                  >
                    <Sparkles className="w-3.5 h-3.5" />
                    <span>Tự sinh mã vạch</span>
                  </button>
                )}
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                Số lượng tem
              </label>
              <input
                type="number"
                min={1}
                max={50}
                value={copies}
                onChange={(e) => setCopies(Math.max(1, Math.min(50, Number(e.target.value) || 1)))}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data bg-surface-lowest"
              />
            </div>
          </div>

          {/* Label Preview */}
          <div className="bg-surface-low rounded-xl p-5 border border-dashed border-input-border flex flex-col items-center">
            {effectiveBarcode ? (
              <div className="w-full max-w-[290px] bg-white rounded-lg border border-slate-200 shadow-sm px-4 py-3 text-center space-y-1.5">
                <div className="text-xs font-bold text-slate-900 truncate" title={drug.drugName}>
                  {drug.drugName}
                </div>
                <BarcodeSvg value={effectiveBarcode} />
                <div className="text-xs font-mono-data tracking-widest text-slate-800 font-semibold">
                  {effectiveBarcode}
                </div>
                <div className="flex items-center justify-between text-[11px] pt-1.5 border-t border-slate-200 text-slate-700">
                  <span className="font-mono-data">{drug.drugCode}</span>
                  <span className="font-mono-data font-bold text-slate-900">
                    {formatVnd(drug.listPrice)} / {drug.unit}
                  </span>
                </div>
              </div>
            ) : (
              <div className="text-center py-4 space-y-2">
                <p className="text-xs text-outline">
                  Thuốc này chưa có mã vạch. Nhấn <strong>Tự sinh mã vạch</strong> hoặc nhập mã thủ công để xem trước tem.
                </p>
                <button
                  type="button"
                  onClick={handleGenerate}
                  className="h-8 px-3 rounded-md bg-primary text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer"
                >
                  <Sparkles className="w-3.5 h-3.5" />
                  <span>Tự sinh mã vạch</span>
                </button>
              </div>
            )}
          </div>

          <div className="flex items-center justify-end gap-2 pt-1">
            <button
              type="button"
              onClick={onClose}
              className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold text-on-surface hover:bg-surface-low cursor-pointer"
            >
              Đóng
            </button>
            <button
              type="button"
              disabled={!effectiveBarcode}
              onClick={handlePrint}
              className="h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-50"
            >
              <Printer className="w-4 h-4" />
              <span>In tem (Print)</span>
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}
