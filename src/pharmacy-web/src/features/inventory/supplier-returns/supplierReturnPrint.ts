import { toast } from 'sonner';
import {
  formatDate,
  formatNumber,
  formatVnd,
  translateDocumentStatus,
} from '../../../lib/formatters';
import type {
  BatchRowDto,
  SupplierDto,
  SupplierReturnReceiptDto,
} from './supplierReturnTypes';

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

export function printSupplierReturnReceipt(
  receipt: SupplierReturnReceiptDto,
  supplierMap: Map<number, SupplierDto>,
  batchMap: Map<number, BatchRowDto>
) {
  const win = window.open('', '_blank', 'width=920,height=720');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }

  const sup = supplierMap.get(receipt.supplierId);
  const supplierLabel = sup
    ? `${sup.supplierCode} - ${sup.supplierName}`
    : receipt.supplierName || `NCC #${receipt.supplierId}`;
  const supplierPhone = sup?.phoneNumber || sup?.phone;

  const rowsHtml = receipt.items
    .map((item, idx) => {
      const resolvedBatchId = item.drugBatchId ?? item.batchId ?? 0;
      const b = batchMap.get(resolvedBatchId);
      const drugLabel =
        item.drugCode && item.drugName
          ? `${item.drugCode} - ${item.drugName}`
          : b
            ? `${b.drugCode} - ${b.drugName}`
            : `Lô #${resolvedBatchId}`;
      const batchNumber = item.batchNumber || b?.batchNumber || `#${resolvedBatchId}`;
      const lineTotal = item.lineTotal ?? item.quantity * item.unitReturnPrice;

      return `
        <tr>
          <td style="text-align:center;">${idx + 1}</td>
          <td>${escapeHtml(drugLabel)}</td>
          <td style="font-family:monospace;">${escapeHtml(batchNumber)}</td>
          <td style="text-align:right;">${escapeHtml(formatNumber(item.quantity))}</td>
          <td style="text-align:right;">${escapeHtml(formatVnd(item.unitReturnPrice))}</td>
          <td style="text-align:right;font-weight:600;">${escapeHtml(formatVnd(lineTotal))}</td>
        </tr>`;
    })
    .join('');

  const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Phiếu xuất trả NCC - ${escapeHtml(receipt.returnCode)}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 13px; }
    h1 { text-align: center; margin: 0 0 4px; font-size: 20px; letter-spacing: 0.5px; }
    .subtitle { text-align: center; color: #4b5563; margin-bottom: 18px; font-size: 12px; }
    .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 8px 24px; margin-bottom: 16px; padding: 12px; border: 1px solid #d1d5db; border-radius: 6px; }
    .meta div span { color: #4b5563; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 16px; }
    th, td { border: 1px solid #d1d5db; padding: 6px 8px; }
    th { background: #f3f4f6; text-align: left; font-size: 11px; text-transform: uppercase; }
    .summary { width: 340px; margin-left: auto; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; }
    .summary-row { display: flex; justify-content: space-between; padding: 3px 0; }
    .summary-total { border-top: 1px solid #9ca3af; margin-top: 6px; padding-top: 6px; font-weight: 700; font-size: 14px; }
    .signatures { display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; margin-top: 36px; }
    .signatures div p { margin-bottom: 56px; font-weight: 600; }
    @media print { body { margin: 12px; } }
  </style>
</head>
<body>
  <h1>PHIẾU XUẤT TRẢ HÀNG NHÀ CUNG CẤP</h1>
  <div class="subtitle">Trạng thái: ${escapeHtml(translateDocumentStatus(receipt.status))}</div>
  <div class="meta">
    <div><span>Mã phiếu trả:</span> <strong>${escapeHtml(receipt.returnCode)}</strong></div>
    <div><span>Ngày chứng từ:</span> <strong>${escapeHtml(formatDate(receipt.documentDate))}</strong></div>
    <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(supplierLabel)}</strong></div>
    <div><span>SĐT / Địa chỉ NCC:</span> ${escapeHtml([supplierPhone, sup?.address].filter(Boolean).join(' - ') || '—')}</div>
    <div><span>Lý do xuất trả:</span> <strong>${escapeHtml(receipt.reason)}</strong></div>
    <div><span>Ghi chú:</span> ${escapeHtml(receipt.notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:40px;">STT</th>
        <th>Thuốc</th>
        <th>Số lô</th>
        <th style="text-align:right;">SL trả</th>
        <th style="text-align:right;">Đơn giá trả</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row summary-total">
      <span>Tổng tiền xuất trả:</span>
      <span>${escapeHtml(formatVnd(receipt.totalReturnAmount))}</span>
    </div>
  </div>
  <div class="signatures">
    <div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div>
    <div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div>
    <div><p>Đại diện Nhà cung cấp</p><span>(Ký, họ tên)</span></div>
  </div>
</body>
</html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
  win.focus();
  setTimeout(() => win.print(), 250);
}
