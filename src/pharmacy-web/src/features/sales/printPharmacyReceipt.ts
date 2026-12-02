import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { QRCodeSVG } from 'qrcode.react';
import { toast } from 'sonner';
import { formatDateTime, formatNumber, formatVnd, translatePaymentMethod } from '../../lib/formatters';

export interface PrintableReceiptLine {
  drugName: string;
  batchInfo?: string;
  usageTiming?: string;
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
  customerAddress?: string;
  cashierName?: string;
  paymentMethod?: string | number;
  subtotal: number;
  discountAmount: number;
  vatAmount?: number;
  totalAmount: number;
  usageNote?: string;
  greetingMessage?: string;
  paperSize?: 'K58' | 'K80' | 'A5' | string;
  items: PrintableReceiptLine[];
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function printPharmacyReceipt(data: PrintableReceiptPayload): void {
  const win = window.open('', '_blank', 'width=820,height=900');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup để in hóa đơn.');
    return;
  }

  const isThermal = data.paperSize === 'K58' || data.paperSize === 'K80';
  const pageCss =
    data.paperSize === 'K58'
      ? '@page { size: 58mm auto; margin: 2.5mm; } body { width: 53mm; font-size: 10px; }'
      : data.paperSize === 'K80'
        ? '@page { size: 80mm auto; margin: 3.5mm; } body { width: 73mm; font-size: 11px; }'
        : '@page { size: A5 portrait; margin: 8mm; } body { max-width: 148mm; font-size: 11.5px; }';

  const qrSvg = renderToStaticMarkup(
    createElement(QRCodeSVG, {
      value: `PHARMACY|${data.invoiceCode}|${Math.round(data.totalAmount)}`,
      size: data.paperSize === 'K58' ? 68 : 76,
      level: 'M',
    })
  );

  // KiotViet thermal style: Item title + per-drug usage timing + price x qty = total; A5 style: clean 6-column table
  const rowsHtml = isThermal
    ? data.items
        .map(
          (item, idx) => `
      <tr class="kv-item-name">
        <td colspan="3">
          <strong>${idx + 1}. ${escapeHtml(item.drugName)}</strong>
          <div class="sub">Cách dùng: ${escapeHtml(item.usageTiming || 'Sáng .... | Trưa .... | Chiều .... | Tối .... (Trước/Sau ăn)')}</div>
        </td>
      </tr>
      <tr class="kv-item-nums">
        <td class="mono">${escapeHtml(formatVnd(item.unitPrice))}</td>
        <td class="c mono">${formatNumber(item.quantity)} ${escapeHtml(item.unit || '')}</td>
        <td class="r mono bold">${escapeHtml(formatVnd(item.lineTotal))}</td>
      </tr>`
        )
        .join('')
    : data.items
        .map(
          (item, idx) => `
      <tr>
        <td class="c">${idx + 1}</td>
        <td>
          <div class="drug-name">${escapeHtml(item.drugName)}</div>
          <div class="sub">Cách dùng: ${escapeHtml(item.usageTiming || 'Sáng ...... | Trưa ...... | Chiều ...... | Tối ...... (Trước/Sau ăn)')}</div>
        </td>
        <td class="c">${escapeHtml(item.unit || '—')}</td>
        <td class="r mono">${formatNumber(item.quantity)}</td>
        <td class="r mono">${escapeHtml(formatVnd(item.unitPrice))}</td>
        <td class="r mono bold">${escapeHtml(formatVnd(item.lineTotal))}</td>
      </tr>`
        )
        .join('');

  const legalParts = [
    data.pharmacyTaxCode ? `MST: ${data.pharmacyTaxCode}` : '',
    data.gppCertificateNumber ? `GPP: ${data.gppCertificateNumber}` : '',
  ]
    .filter(Boolean)
    .join(' • ');

  const totalQty = data.items.reduce((s, x) => s + x.quantity, 0);

  const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Hóa đơn ${escapeHtml(data.invoiceCode)}</title>
  <style>
    ${pageCss}
    * { box-sizing: border-box; }
    html, body {
      margin: 0 auto;
      padding: 0;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
      color: #0f172a;
      background: #fff;
      line-height: 1.38;
    }
    .sheet { padding: ${isThermal ? '2mm 0' : '2mm'}; }
    .hdr { text-align: center; padding-bottom: 6px; border-bottom: 1px dashed #64748b; }
    .shop-name { font-size: ${isThermal ? '12.5px' : '15px'}; font-weight: 800; text-transform: uppercase; letter-spacing: 0.2px; }
    .shop-meta { font-size: ${isThermal ? '9.5px' : '10.5px'}; color: #334155; margin-top: 1px; }
    .inv-title { text-align: center; font-size: ${isThermal ? '13px' : '16px'}; font-weight: 800; text-transform: uppercase; margin: 8px 0 2px; letter-spacing: 0.4px; }
    .inv-sub { text-align: center; font-size: ${isThermal ? '10px' : '11px'}; color: #334155; margin-bottom: 6px; }
    .kv-meta { font-size: ${isThermal ? '10px' : '11px'}; display: grid; grid-template-columns: ${isThermal ? '1fr' : '1fr 1fr'}; gap: 2px 10px; padding: 5px 0; border-bottom: 1px dashed #94a3b8; margin-bottom: 6px; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 6px; }
    th {
      font-size: ${isThermal ? '9.5px' : '10.5px'};
      font-weight: 700;
      padding: 4px 4px;
      border-top: 1px solid #0f172a;
      border-bottom: 1px solid #0f172a;
      background: ${isThermal ? 'transparent' : '#f8fafc'};
    }
    td { padding: 4px 4px; font-size: ${isThermal ? '10px' : '11px'}; vertical-align: top; border-bottom: 1px dashed #cbd5e1; }
    .kv-item-name td { border-bottom: none; padding-bottom: 1px; padding-top: 5px; }
    .kv-item-nums td { padding-top: 0; padding-bottom: 4px; border-bottom: 1px dashed #cbd5e1; }
    .c { text-align: center; }
    .r { text-align: right; }
    .mono { font-family: "Consolas", "Courier New", monospace; }
    .bold { font-weight: 700; }
    .drug-name { font-weight: 600; }
    .sub { font-size: 9.5px; color: #475569; }
    .summary { border-top: 1px solid #0f172a; padding-top: 5px; font-size: ${isThermal ? '10.5px' : '11.5px'}; }
    .sum-row { display: flex; justify-content: space-between; padding: 1.5px 0; }
    .sum-grand { font-size: ${isThermal ? '12.5px' : '14px'}; font-weight: 800; padding-top: 4px; margin-top: 3px; border-top: 1px dashed #64748b; }
    .usage-box { margin-top: 6px; padding: 5px 7px; border: 1px dashed #94a3b8; border-radius: 4px; font-size: ${isThermal ? '9.5px' : '10.5px'}; background: #fafafa; }
    .qr-footer { display: flex; align-items: center; justify-content: ${isThermal ? 'center' : 'space-between'}; flex-direction: ${isThermal ? 'column' : 'row'}; gap: 8px; margin-top: 8px; padding-top: 6px; border-top: 1px dashed #94a3b8; }
    .sigs { display: flex; justify-content: space-between; gap: 16px; flex: 1; text-align: center; font-size: 10.5px; }
    .sig-col { flex: 1; }
    .sig-gap { height: 28px; }
    .thanks { text-align: center; font-size: ${isThermal ? '10px' : '11px'}; font-style: italic; color: #334155; margin-top: 6px; }
  </style>
</head>
<body>
  <div class="sheet">
    <div class="hdr">
      <div class="shop-name">${escapeHtml(data.pharmacyName || 'NHÀ THUỐC GPP')}</div>
      ${data.pharmacyAddress ? `<div class="shop-meta">Đ/c: ${escapeHtml(data.pharmacyAddress)}</div>` : ''}
      ${data.pharmacyHotline ? `<div class="shop-meta">ĐT: ${escapeHtml(data.pharmacyHotline)}</div>` : ''}
      ${legalParts ? `<div class="shop-meta">${escapeHtml(legalParts)}</div>` : ''}
    </div>

    <div class="inv-title">HÓA ĐƠN BÁN HÀNG${data.isCopy ? ' (IN LẠI)' : ''}</div>
    <div class="inv-sub">
      Số HĐ: <strong class="mono">${escapeHtml(data.invoiceCode)}</strong> &nbsp;|&nbsp; ${escapeHtml(formatDateTime(data.documentDate))}
    </div>

    <div class="kv-meta">
      <div><strong>Khách hàng:</strong> ${escapeHtml(data.customerName || 'Khách lẻ')}${data.customerPhone ? ` (${escapeHtml(data.customerPhone)})` : ''}</div>
      <div><strong>Thu ngân:</strong> ${escapeHtml(data.cashierName || data.chiefPharmacistName || 'Dược sĩ quầy')}</div>
      ${data.customerAddress ? `<div style="grid-column: 1 / -1;"><strong>Địa chỉ:</strong> ${escapeHtml(data.customerAddress)}</div>` : ''}
    </div>

    <table>
      <thead>
        ${
          isThermal
            ? `<tr>
                <th style="text-align:left;">Đơn giá</th>
                <th class="c">SL</th>
                <th class="r">Thành tiền</th>
              </tr>`
            : `<tr>
                <th class="c" style="width:28px;">STT</th>
                <th style="text-align:left;">Tên thuốc &amp; Cách dùng</th>
                <th class="c" style="width:48px;">ĐVT</th>
                <th class="r" style="width:44px;">SL</th>
                <th class="r" style="width:74px;">Đơn giá</th>
                <th class="r" style="width:84px;">Thành tiền</th>
              </tr>`
        }
      </thead>
      <tbody>${rowsHtml}</tbody>
    </table>

    <div class="summary">
      <div class="sum-row"><span>Tổng số lượng (${data.items.length} mặt hàng):</span><span class="mono">${formatNumber(totalQty)}</span></div>
      <div class="sum-row"><span>Tổng tiền hàng:</span><span class="mono">${escapeHtml(formatVnd(data.subtotal))}</span></div>
      ${data.discountAmount > 0 ? `<div class="sum-row"><span>Chiết khấu:</span><span class="mono">-${escapeHtml(formatVnd(data.discountAmount))}</span></div>` : ''}
      ${data.vatAmount && data.vatAmount > 0 ? `<div class="sum-row"><span>Thuế GTGT (đã gồm):</span><span class="mono">${escapeHtml(formatVnd(Math.round(data.vatAmount)))}</span></div>` : ''}
      <div class="sum-row sum-grand"><span>Tổng thanh toán:</span><span class="mono">${escapeHtml(formatVnd(data.totalAmount))}</span></div>
      <div class="sum-row"><span>Thanh toán:</span><span>${escapeHtml(data.paymentMethod !== undefined ? translatePaymentMethod(data.paymentMethod as never) : 'Tiền mặt')}</span></div>
    </div>

    <div class="usage-box">
      <div><strong>Lưu ý HDSD:</strong> ${escapeHtml(data.usageNote?.trim() || 'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.')}</div>
    </div>

    <div class="qr-footer">
      <div style="text-align:center;">
        ${qrSvg}
        <div class="sub">Quét QR đối chiếu (${escapeHtml(data.invoiceCode)})</div>
      </div>
      ${
        isThermal
          ? ''
          : `<div class="sigs">
              <div class="sig-col">
                <strong>Người mua hàng</strong>
                <div class="sig-gap"></div>
                <div class="sub">(Ký, ghi rõ họ tên)</div>
              </div>
              <div class="sig-col">
                <strong>Dược sĩ bán hàng</strong>
                <div class="sig-gap"></div>
                <div class="sub">(Ký, ghi rõ họ tên)</div>
              </div>
            </div>`
      }
    </div>

    <div class="thanks">${escapeHtml(data.greetingMessage?.trim() || 'Cảm ơn quý khách và hẹn gặp lại!')}</div>
  </div>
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
