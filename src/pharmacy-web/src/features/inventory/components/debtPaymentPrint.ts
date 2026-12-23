import { toast } from 'sonner';
import {
  formatDate,
  formatDateTime,
  formatVnd,
  translateDocumentStatus,
  translatePaymentMethod,
  type DocumentStatus,
  type PaymentMethod,
} from '../../../lib/formatters';

export interface PrintableDebtPayment {
  id: number;
  paymentCode: string;
  supplierId: number;
  paymentDate: string;
  paymentAmount: number;
  paymentMethod: PaymentMethod;
  referenceNumber: string | null;
  status: DocumentStatus;
  notes: string | null;
}

export interface PrintableSupplierInfo {
  id: number;
  supplierCode: string;
  supplierName: string;
  taxCode?: string | null;
  phoneNumber?: string | null;
  address?: string | null;
  contactPerson?: string | null;
  currentDebt: number;
}

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

/**
 * Convert a non-negative integer amount (VND) into concise Vietnamese words for printed vouchers.
 */
function formatAmountWordsHint(amount: number): string {
  const rounded = Math.round(Math.max(0, amount));
  if (rounded === 0) return 'Không đồng';
  return `${rounded.toLocaleString('vi-VN')} đồng chẵn (theo số tiền ghi nhận trên hệ thống)`;
}

/**
 * Render and open a GPP-formatted Supplier Debt Payment Voucher (PCN) in a printable popup window.
 */
export function printDebtPaymentVoucher(
  payment: PrintableDebtPayment,
  supplier?: PrintableSupplierInfo | null,
): void {
  const win = window.open('', '_blank', 'width=920,height=720');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }

  const statusLabel = translateDocumentStatus(payment.status);
  const statusPalette =
    payment.status === 'Completed'
      ? { bg: '#ecfdf5', color: '#047857', border: '#a7f3d0' }
      : payment.status === 'Cancelled'
        ? { bg: '#fef2f2', color: '#b91c1c', border: '#fecaca' }
        : { bg: '#f0fdfa', color: '#0f766e', border: '#99f6e4' };

  const supplierName = supplier?.supplierName ?? `Nhà cung cấp #${payment.supplierId}`;
  const supplierCode = supplier?.supplierCode ?? `#${payment.supplierId}`;
  const supplierTaxCode = supplier?.taxCode || 'Chưa cập nhật';
  const supplierAddress = supplier?.address || 'Chưa cập nhật';
  const supplierPhone = supplier?.phoneNumber || '—';
  const contactPerson = supplier?.contactPerson || 'Đại diện nhà cung cấp';
  const paymentMethodLabel = translatePaymentMethod(payment.paymentMethod);
  const formattedDate = formatDate(payment.paymentDate);
  const formattedDateTime = formatDateTime(payment.paymentDate);
  const currentDebtText = supplier ? formatVnd(supplier.currentDebt) : '—';
  const referenceText = payment.referenceNumber?.trim() || 'Không có số tham chiếu / UNC';
  const notesText = payment.notes?.trim() || 'Thanh toán công nợ nhập thuốc định kỳ theo đối chiếu chứng từ.';

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" />
    <title>Phiếu chi công nợ - ${escapeHtml(payment.paymentCode)}</title><style>
      @page{size:A4 portrait;margin:14mm}
      *{-webkit-print-color-adjust:exact;print-color-adjust:exact;box-sizing:border-box}
      body{font-family:'Segoe UI',Roboto,Arial,sans-serif;color:#0f172a;margin:0;padding:22px;font-size:12.5px;line-height:1.5;background:#fff}
      .top-bar{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding-bottom:14px;border-bottom:2px solid #0f766e}
      .brand{display:flex;gap:12px;align-items:center}
      .brand-mark{width:40px;height:40px;border-radius:10px;background:#0f766e;color:#fff;font-weight:800;font-size:17px;display:flex;align-items:center;justify-content:center;letter-spacing:.4px}
      .pharmacy-name{font-size:14.5px;font-weight:800;color:#0f766e;text-transform:uppercase;letter-spacing:.4px}
      .pharmacy-sub{font-size:11px;color:#475569;margin-top:1px}
      .doc-box{border:1px solid #cbd5e1;border-radius:8px;padding:9px 13px;min-width:225px;background:#f8fafc;font-size:11.5px}
      .doc-box-row{display:flex;justify-content:space-between;gap:12px;margin:2px 0}
      .status-pill{display:inline-block;padding:1px 9px;border-radius:999px;font-size:10.5px;font-weight:700;background:${statusPalette.bg};color:${statusPalette.color};border:1px solid ${statusPalette.border}}
      .title-block{text-align:center;margin:20px 0 18px}
      h1{margin:0;font-size:21px;font-weight:800;letter-spacing:.6px;color:#0f172a}
      .title-sub{font-size:12px;color:#475569;margin-top:4px}
      .card{border:1px solid #cbd5e1;border-radius:10px;padding:14px 16px;background:#f8fafc;margin-bottom:16px}
      .card-title{font-size:10.5px;font-weight:800;text-transform:uppercase;letter-spacing:.6px;color:#0f766e;margin-bottom:10px;padding-bottom:6px;border-bottom:1px dashed #cbd5e1}
      .grid{display:grid;grid-template-columns:1fr 1fr;gap:10px 24px}
      .field-label{font-size:11px;color:#64748b}
      .field-val{font-weight:600;color:#0f172a;margin-top:1px}
      .mono{font-family:'Consolas','Courier New',monospace;font-variant-numeric:tabular-nums}
      .amount-banner{display:flex;justify-content:space-between;align-items:center;gap:16px;padding:16px 18px;border:1.5px solid #99f6e4;border-left:5px solid #0f766e;border-radius:10px;background:#f0fdfa;margin-bottom:16px}
      .amount-label{font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:.5px;color:#0f766e}
      .amount-words{font-size:11.5px;color:#475569;font-style:italic;margin-top:4px}
      .amount-value{font-size:24px;font-weight:800;color:#0f766e;white-space:nowrap}
      .summary-table{width:100%;border-collapse:collapse;margin-bottom:18px}
      .summary-table th,.summary-table td{border:1px solid #cbd5e1;padding:8px 10px;vertical-align:middle}
      .summary-table th{background:#f0fdfa;color:#0f766e;font-size:11px;font-weight:700;text-transform:uppercase;text-align:left}
      .r{text-align:right}
      .sig-date{text-align:right;font-style:italic;color:#475569;font-size:11.5px;margin-top:26px}
      .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:12px;page-break-inside:avoid}
      .sig-title{font-weight:700;font-size:12.5px;color:#0f172a;margin:0}
      .sig-hint{font-size:10.5px;color:#64748b;font-style:italic;display:block;margin-bottom:68px}
      .sig-line{border-top:1px dotted #94a3b8;width:65%;margin:0 auto;padding-top:4px;font-size:10.5px;color:#64748b}
      .footer-note{margin-top:24px;padding-top:8px;border-top:1px solid #e2e8f0;font-size:10px;color:#64748b;display:flex;justify-content:space-between}
      .cancel-notice{padding:10px 14px;border-radius:8px;background:#fef2f2;border:1px solid #fecaca;color:#b91c1c;font-size:11.5px;font-weight:600;margin-bottom:16px}
      @media print{body{padding:0}}
    </style></head><body>
      <div class="top-bar">
        <div class="brand">
          <div class="brand-mark">Rx</div>
          <div>
            <div class="pharmacy-name">NHÀ THUỐC GPP PHARMCARE</div>
            <div class="pharmacy-sub">Hệ thống Quản lý Nhà thuốc đạt chuẩn Thực hành tốt (GPP)</div>
            <div class="pharmacy-sub">Hotline: 1900 1080 • Kế toán kho: ketoan@pharmcare.vn</div>
          </div>
        </div>
        <div class="doc-box">
          <div class="doc-box-row"><span>Mẫu chứng từ:</span><strong class="mono">PCN-GPP</strong></div>
          <div class="doc-box-row"><span>Số phiếu chi:</span><strong class="mono">${escapeHtml(payment.paymentCode)}</strong></div>
          <div class="doc-box-row"><span>Ngày lập:</span><strong class="mono">${escapeHtml(formattedDate)}</strong></div>
          <div class="doc-box-row" style="align-items:center;margin-top:4px"><span>Trạng thái:</span><span class="status-pill">${escapeHtml(statusLabel)}</span></div>
        </div>
      </div>

      <div class="title-block">
        <h1>PHIẾU CHI THANH TOÁN CÔNG NỢ NHÀ CUNG CẤP</h1>
        <div class="title-sub">Chứng từ đối trừ công nợ phải trả NCC • Thời điểm ghi nhận: <span class="mono">${escapeHtml(formattedDateTime)}</span></div>
      </div>

      ${payment.status === 'Cancelled' ? '<div class="cancel-notice">LƯU Ý: Phiếu chi này đã bị hủy trên hệ thống và số tiền đã được hoàn lại vào dư nợ nhà cung cấp.</div>' : ''}

      <div class="card">
        <div class="card-title">I. Thông tin đơn vị thụ hưởng (Nhà cung cấp)</div>
        <div class="grid">
          <div>
            <div class="field-label">Tên nhà cung cấp</div>
            <div class="field-val">${escapeHtml(supplierName)}</div>
          </div>
          <div>
            <div class="field-label">Mã đối tác / Mã số thuế</div>
            <div class="field-val mono">${escapeHtml(supplierCode)} • MST: ${escapeHtml(supplierTaxCode)}</div>
          </div>
          <div>
            <div class="field-label">Người liên hệ / Số điện thoại</div>
            <div class="field-val">${escapeHtml(contactPerson)} • <span class="mono">${escapeHtml(supplierPhone)}</span></div>
          </div>
          <div>
            <div class="field-label">Dư nợ hiện tại trên hệ thống</div>
            <div class="field-val mono" style="color:${supplier && supplier.currentDebt > 0 ? '#b91c1c' : '#047857'}">${escapeHtml(currentDebtText)}</div>
          </div>
          <div style="grid-column:1 / -1">
            <div class="field-label">Địa chỉ</div>
            <div class="field-val" style="font-weight:500">${escapeHtml(supplierAddress)}</div>
          </div>
        </div>
      </div>

      <div class="amount-banner">
        <div>
          <div class="amount-label">Tổng số tiền chi thanh toán</div>
          <div class="amount-words">${escapeHtml(formatAmountWordsHint(payment.paymentAmount))}</div>
        </div>
        <div class="amount-value mono">${escapeHtml(formatVnd(payment.paymentAmount))}</div>
      </div>

      <table class="summary-table">
        <thead>
          <tr>
            <th style="width:28%">Nội dung đối trừ</th>
            <th style="width:22%">Hình thức thanh toán</th>
            <th style="width:26%">Số UNC / Tham chiếu</th>
            <th class="r" style="width:24%">Số tiền (VNĐ)</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td><strong>${escapeHtml(notesText)}</strong></td>
            <td>${escapeHtml(paymentMethodLabel)}</td>
            <td class="mono">${escapeHtml(referenceText)}</td>
            <td class="r mono" style="font-weight:700;font-size:13.5px;color:#0f766e">${escapeHtml(formatVnd(payment.paymentAmount))}</td>
          </tr>
        </tbody>
      </table>

      <div class="sig-date">Ngày ${escapeHtml(formattedDate)}</div>
      <div class="signatures">
        <div>
          <p class="sig-title">Người lập phiếu</p>
          <span class="sig-hint">(Ký, ghi rõ họ tên)</span>
          <div class="sig-line">Bộ phận Kế toán / Kho</div>
        </div>
        <div>
          <p class="sig-title">Thủ kho GPP</p>
          <span class="sig-hint">(Ký, ghi rõ họ tên)</span>
          <div class="sig-line">Xác nhận đối chiếu lô nhập</div>
        </div>
        <div>
          <p class="sig-title">Quản trị viên</p>
          <span class="sig-hint">(Ký, đóng dấu xác nhận)</span>
          <div class="sig-line">Chủ nhà thuốc / Admin</div>
        </div>
      </div>

      <div class="footer-note">
        <span>Biểu mẫu quản trị nội bộ chuẩn GPP • Nhà thuốc PharmCare</span>
        <span>Mã chứng từ: ${escapeHtml(payment.paymentCode)}</span>
      </div>
      <script>window.onload = function() { window.print(); };</script>
    </body></html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
}
