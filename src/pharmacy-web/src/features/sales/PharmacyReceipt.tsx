import { toast } from 'sonner';
import { formatDateTime, formatNumber, formatVnd, translatePaymentMethod } from '../../lib/formatters';

export interface PrintableReceiptLine {
  drugName: string;
  batchInfo?: string;
  unit?: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface PrintableReceiptPayload {
  invoiceCode: string;
  documentDate: string;
  isCopy?: boolean;
  pharmacyName: string;
  pharmacyAddress?: string;
  pharmacyHotline?: string;
  pharmacyTaxCode?: string;
  gppCertificateNumber?: string;
  chiefPharmacistName?: string;
  customerName: string;
  customerPhone?: string;
  cashierName?: string;
  paymentMethod?: string | number;
  subtotal: number;
  discountAmount: number;
  vatAmount?: number;
  totalAmount: number;
  usageNote?: string;
  greetingMessage?: string;
  items: PrintableReceiptLine[];
}

export function PharmacyReceipt({
  data,
  elementId = 'pharmacy-print-receipt',
}: {
  data: PrintableReceiptPayload;
  elementId?: string;
}) {
  const totalQty = data.items.reduce((s, x) => s + x.quantity, 0);
  const legalParts = [
    data.pharmacyTaxCode ? `MST: ${data.pharmacyTaxCode}` : '',
    data.gppCertificateNumber ? `GPP: ${data.gppCertificateNumber}` : '',
  ]
    .filter(Boolean)
    .join(' • ');

  return (
    <div
      id={elementId}
      className="receipt-sheet max-w-[360px] mx-auto p-4 border border-border-hairline rounded-lg space-y-2.5 bg-white text-slate-900 text-xs"
    >
      {/* Header */}
      <div className="hdr text-center border-b border-dashed border-slate-400 pb-2 space-y-0.5">
        <div className="shop-name font-extrabold uppercase text-sm tracking-wide">
          {data.pharmacyName || 'NHÀ THUỐC GPP'}
        </div>
        {data.pharmacyAddress && (
          <div className="shop-meta text-[11px] text-slate-600">Đ/c: {data.pharmacyAddress}</div>
        )}
        {data.pharmacyHotline && (
          <div className="shop-meta text-[11px] text-slate-600">ĐT: {data.pharmacyHotline}</div>
        )}
        {legalParts && (
          <div className="shop-meta text-[10px] text-slate-500">{legalParts}</div>
        )}
      </div>

      {/* Title */}
      <div className="text-center">
        <div className="inv-title font-extrabold text-sm uppercase tracking-wide">
          HÓA ĐƠN BÁN HÀNG{data.isCopy ? ' (IN LẠI)' : ''}
        </div>
        <div className="inv-sub text-[11px] text-slate-600">
          Số HĐ: <strong className="font-mono-data text-slate-900">{data.invoiceCode}</strong> |{' '}
          {formatDateTime(data.documentDate)}
        </div>
      </div>

      {/* Meta */}
      <div className="meta border-y border-dashed border-slate-300 py-1.5 text-[11px] space-y-0.5">
        <div>
          <strong>Khách hàng:</strong> {data.customerName || 'Khách lẻ'}
          {data.customerPhone ? ` (${data.customerPhone})` : ''}
        </div>
        <div>
          <strong>Thu ngân:</strong> {data.cashierName || data.chiefPharmacistName || 'Dược sĩ quầy'}
        </div>
      </div>

      {/* Items */}
      <table className="w-full border-collapse text-[11px]">
        <thead>
          <tr className="border-y border-slate-900 text-slate-800">
            <th className="py-1 text-left font-bold">Đơn giá</th>
            <th className="py-1 text-center font-bold">SL</th>
            <th className="py-1 text-right font-bold">Thành tiền</th>
          </tr>
        </thead>
        <tbody>
          {data.items.map((item, idx) => (
            <tr key={idx} className="item-row border-b border-dashed border-slate-300">
              <td colSpan={3} className="py-1.5">
                <div className="drug-name font-semibold">
                  {idx + 1}. {item.drugName}
                </div>
                {item.batchInfo && (
                  <div className="batch-info text-[10px] text-slate-500">{item.batchInfo}</div>
                )}
                <div className="item-nums flex justify-between font-mono-data text-[10.5px] mt-0.5">
                  <span>{formatVnd(item.unitPrice)}</span>
                  <span>
                    {formatNumber(item.quantity)} {item.unit || ''}
                  </span>
                  <span className="font-bold">{formatVnd(item.lineTotal)}</span>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {/* Totals */}
      <div className="summary border-t border-slate-900 pt-1.5 space-y-1 text-[11px]">
        <div className="sum-row flex justify-between">
          <span>Tổng số lượng ({data.items.length} mặt hàng):</span>
          <span className="font-mono-data">{formatNumber(totalQty)}</span>
        </div>
        <div className="sum-row flex justify-between">
          <span>Tổng tiền hàng:</span>
          <span className="font-mono-data">{formatVnd(data.subtotal)}</span>
        </div>
        {data.discountAmount > 0 && (
          <div className="sum-row flex justify-between text-emerald-700">
            <span>Chiết khấu:</span>
            <span className="font-mono-data">-{formatVnd(data.discountAmount)}</span>
          </div>
        )}
        {data.vatAmount !== undefined && data.vatAmount > 0 && (
          <div className="sum-row flex justify-between text-slate-500">
            <span>Thuế GTGT (đã gồm):</span>
            <span className="font-mono-data">{formatVnd(Math.round(data.vatAmount))}</span>
          </div>
        )}
        <div className="sum-row sum-grand flex justify-between font-extrabold text-sm pt-1 border-t border-dashed border-slate-400">
          <span>Tổng thanh toán:</span>
          <span className="font-mono-data text-primary">{formatVnd(data.totalAmount)}</span>
        </div>
        <div className="sum-row flex justify-between text-[11px] text-slate-600">
          <span>Thanh toán:</span>
          <span className="font-semibold text-slate-900">
            {data.paymentMethod !== undefined ? translatePaymentMethod(data.paymentMethod as never) : 'Tiền mặt'}
          </span>
        </div>
      </div>

      {/* Usage Note */}
      <div className="usage-box p-2 rounded border border-dashed border-slate-400 bg-slate-50 text-[10.5px] leading-snug">
        <strong>Lưu ý HDSD:</strong>{' '}
        {data.usageNote?.trim() ||
          'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.'}
      </div>

      {/* Greeting */}
      <div className="thanks text-center text-[11px] italic text-slate-600 pt-1">
        {data.greetingMessage?.trim() || 'Cảm ơn quý khách và hẹn gặp lại!'}
      </div>
    </div>
  );
}

export function printPharmacyReceipt(elementId: string, title: string): void {
  const el = document.getElementById(elementId);
  if (!el) {
    toast.error('Không tìm thấy nội dung hóa đơn để in.');
    return;
  }

  const win = window.open('', '_blank', 'width=420,height=720');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup để in hóa đơn.');
    return;
  }

  const safeTitle = title
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;');

  const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>${safeTitle}</title>
  <style>
    @page { size: 80mm auto; margin: 3.5mm; }
    * { box-sizing: border-box; }
    html, body {
      width: 73mm;
      margin: 0 auto;
      padding: 0;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
      color: #0f172a;
      background: #fff;
      font-size: 11px;
      line-height: 1.4;
    }
    .receipt-sheet { padding: 2mm 0; border: none; max-width: none; }
    .hdr { text-align: center; padding-bottom: 6px; border-bottom: 1px dashed #64748b; }
    .shop-name { font-size: 12.5px; font-weight: 800; text-transform: uppercase; letter-spacing: 0.2px; }
    .shop-meta { font-size: 9.5px; color: #334155; margin-top: 1px; }
    .inv-title { text-align: center; font-size: 13px; font-weight: 800; text-transform: uppercase; margin: 8px 0 2px; letter-spacing: 0.3px; }
    .inv-sub { text-align: center; font-size: 10px; color: #334155; margin-bottom: 6px; }
    .meta { font-size: 10px; padding: 5px 0; border-top: 1px dashed #94a3b8; border-bottom: 1px dashed #94a3b8; margin-bottom: 6px; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 6px; }
    th {
      font-size: 9.5px;
      font-weight: 700;
      padding: 4px 2px;
      border-top: 1px solid #0f172a;
      border-bottom: 1px solid #0f172a;
    }
    th:nth-child(1) { text-align: left; }
    th:nth-child(2) { text-align: center; }
    th:nth-child(3) { text-align: right; }
    td { padding: 5px 2px; font-size: 10px; border-bottom: 1px dashed #cbd5e1; }
    .drug-name { font-weight: 600; }
    .batch-info { font-size: 9px; color: #475569; }
    .item-nums { display: flex; justify-content: space-between; font-family: "Consolas", "Courier New", monospace; font-size: 10px; margin-top: 2px; }
    .summary { border-top: 1px solid #0f172a; padding-top: 5px; font-size: 10.5px; }
    .sum-row { display: flex; justify-content: space-between; padding: 1.5px 0; }
    .sum-grand { font-size: 12.5px; font-weight: 800; padding-top: 4px; margin-top: 3px; border-top: 1px dashed #64748b; }
    .usage-box { margin-top: 6px; padding: 5px 7px; border: 1px dashed #94a3b8; border-radius: 4px; font-size: 9.5px; background: #fafafa; }
    .thanks { text-align: center; font-size: 10px; font-style: italic; color: #334155; margin-top: 8px; }
    .font-mono-data { font-family: "Consolas", "Courier New", monospace; }
    .font-bold, strong { font-weight: 700; }
    .font-semibold { font-weight: 600; }
    .text-center { text-align: center; }
  </style>
</head>
<body>
  ${el.outerHTML}
</body>
</html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
  win.focus();
  setTimeout(() => {
    win.print();
  }, 200);
}
