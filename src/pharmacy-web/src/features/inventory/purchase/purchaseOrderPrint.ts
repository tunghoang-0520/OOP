import { toast } from 'sonner';
import { formatDate, formatNumber, formatVnd } from '../../../lib/formatters';
import {
  getStatusMeta,
  type DrugDto,
  type PurchaseOrderStatus,
  type WorkingPurchaseOrderLine,
} from './purchaseOrderTypes';

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export interface PrintPurchaseOrderParams {
  orderCode: string;
  documentDate: string;
  expectedDeliveryDate: string;
  supplierId: number;
  supplierName: string;
  currentStatus: PurchaseOrderStatus;
  notes: string;
  lines: WorkingPurchaseOrderLine[];
  drugMap: Map<number, DrugDto>;
  totalEstimatedAmount: number;
}

export function printPurchaseOrder(params: PrintPurchaseOrderParams) {
  const {
    orderCode,
    documentDate,
    expectedDeliveryDate,
    supplierName,
    currentStatus,
    notes,
    lines,
    drugMap,
    totalEstimatedAmount,
  } = params;

  if (lines.length === 0) {
    toast.error('Đơn đặt hàng chưa có dòng thuốc để in.');
    return;
  }

  const win = window.open('', '_blank', 'width=920,height=720');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }

  const statusLabel = getStatusMeta(currentStatus).label;

  const rowsHtml = lines
    .map((l, idx) => {
      const drug = drugMap.get(l.drugId);
      const drugLabel = drug
        ? `${drug.drugCode} - ${drug.drugName}`
        : `Thuốc #${l.drugId}`;
      const unitLabel = drug?.unit || '—';
      const remaining = Math.max(0, l.orderedQuantity - l.receivedQuantity);
      const lineTotal = l.orderedQuantity * l.estimatedUnitPrice;
      return `
        <tr>
          <td style="text-align:center;">${idx + 1}</td>
          <td>${escapeHtml(drugLabel)}</td>
          <td style="text-align:center;">${escapeHtml(unitLabel)}</td>
          <td style="text-align:right;">${escapeHtml(formatNumber(l.orderedQuantity))}</td>
          <td style="text-align:right;">${escapeHtml(formatNumber(l.receivedQuantity))}</td>
          <td style="text-align:right;">${escapeHtml(formatNumber(remaining))}</td>
          <td style="text-align:right;">${escapeHtml(formatVnd(l.estimatedUnitPrice))}</td>
          <td style="text-align:right;font-weight:600;">${escapeHtml(formatVnd(lineTotal))}</td>
        </tr>`;
    })
    .join('');

  const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Đơn đặt hàng NCC - ${escapeHtml(orderCode)}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 13px; }
    h1 { text-align: center; margin: 0 0 4px; font-size: 20px; letter-spacing: 0.5px; }
    .subtitle { text-align: center; color: #4b5563; margin-bottom: 18px; font-size: 12px; }
    .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 8px 24px; margin-bottom: 16px; padding: 12px; border: 1px solid #d1d5db; border-radius: 6px; }
    .meta div span { color: #4b5563; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 16px; }
    th, td { border: 1px solid #d1d5db; padding: 6px 8px; }
    th { background: #f3f4f6; text-align: left; font-size: 11px; text-transform: uppercase; }
    .summary { width: 320px; margin-left: auto; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; }
    .summary-row { display: flex; justify-content: space-between; padding: 3px 0; font-weight: 700; font-size: 14px; }
    .signatures { display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; margin-top: 36px; }
    .signatures div p { margin-bottom: 56px; font-weight: 600; }
    @media print { body { margin: 12px; } }
  </style>
</head>
<body>
  <h1>ĐƠN ĐẶT HÀNG NHÀ CUNG CẤP</h1>
  <div class="subtitle">Trạng thái: ${escapeHtml(statusLabel)}</div>
  <div class="meta">
    <div><span>Mã đơn đặt:</span> <strong>${escapeHtml(orderCode)}</strong></div>
    <div><span>Ngày lập đơn:</span> <strong>${escapeHtml(formatDate(documentDate))}</strong></div>
    <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(supplierName)}</strong></div>
    <div><span>Ngày giao dự kiến:</span> <strong>${escapeHtml(expectedDeliveryDate ? formatDate(expectedDeliveryDate) : '—')}</strong></div>
    <div style="grid-column: span 2;"><span>Ghi chú:</span> ${escapeHtml(notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:40px;">STT</th>
        <th>Thuốc</th>
        <th style="text-align:center;">ĐVT</th>
        <th style="text-align:right;">SL đặt</th>
        <th style="text-align:right;">Đã nhận</th>
        <th style="text-align:right;">Còn lại</th>
        <th style="text-align:right;">Đơn giá dự kiến</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row"><span>Tổng dự kiến:</span><span>${escapeHtml(formatVnd(totalEstimatedAmount))}</span></div>
  </div>
  <div class="signatures">
    <div><p>Người lập đơn</p><span>(Ký, họ tên)</span></div>
    <div><p>Quản lý kho</p><span>(Ký, họ tên)</span></div>
    <div><p>Xác nhận NCC</p><span>(Ký, họ tên)</span></div>
  </div>
  <script>window.onload = function() { window.print(); };</script>
</body>
</html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
}
