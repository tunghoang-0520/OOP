import { toast } from 'sonner';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus, type DocumentStatus } from '../../../lib/formatters';
import { escapeHtml, type DrugDto, type WorkingImportLine } from './importTypes';

export function printImportReceipt(params: {
  lines: WorkingImportLine[];
  drugMap: Map<number, DrugDto>;
  supplierName: string;
  receiptCode: string;
  documentDate: string;
  currentStatus: DocumentStatus;
  notes: string;
  subtotal: number;
  effectiveDiscount: number;
  effectiveVatPercent: number;
  vatAmount: number;
  totalImportAmount: number;
  effectivePaid: number;
  debtAdded: number;
}) {
  if (params.lines.length === 0) {
    toast.error('Phiếu nhập chưa có dòng thuốc để in.');
    return;
  }

  const win = window.open('', '_blank', 'width=960,height=760');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }

  const totalUnits = params.lines.reduce((sum, l) => sum + l.quantity, 0);
  const statusLabel = translateDocumentStatus(params.currentStatus);
  const statusBg =
    params.currentStatus === 'Completed'
      ? '#ecfdf5'
      : params.currentStatus === 'Cancelled'
        ? '#fef2f2'
        : '#f0fdfa';
  const statusColor =
    params.currentStatus === 'Completed'
      ? '#047857'
      : params.currentStatus === 'Cancelled'
        ? '#b91c1c'
        : '#0f766e';
  const statusBorder =
    params.currentStatus === 'Completed'
      ? '#a7f3d0'
      : params.currentStatus === 'Cancelled'
        ? '#fecaca'
        : '#99f6e4';

  const rowsHtml = params.lines
    .map((l, idx) => {
      const drug = params.drugMap.get(l.drugId);
      const drugLabel = drug ? `${drug.drugCode} - ${drug.drugName}` : `Thuốc #${l.drugId}`;
      return `<tr>
        <td class="c">${idx + 1}</td>
        <td><strong>${escapeHtml(drugLabel)}</strong></td>
        <td class="mono batch">${escapeHtml(l.batchNumber)}</td>
        <td class="c mono">${escapeHtml(formatDate(l.manufactureDate))}</td>
        <td class="c mono">${escapeHtml(formatDate(l.expiryDate))}</td>
        <td class="r mono strong">${escapeHtml(formatNumber(l.quantity))}</td>
        <td class="r mono">${escapeHtml(formatVnd(l.unitImportPrice))}</td>
        <td class="r mono strong">${escapeHtml(formatVnd(l.quantity * l.unitImportPrice))}</td>
      </tr>`;
    })
    .join('');

  const formattedDate = formatDate(params.documentDate);

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" />
    <title>Phiếu nhập kho - ${escapeHtml(params.receiptCode)}</title><style>
      @page{size:A4 portrait;margin:12mm}
      *{-webkit-print-color-adjust:exact;print-color-adjust:exact;box-sizing:border-box}
      body{font-family:'Segoe UI',Roboto,Arial,sans-serif;color:#0f172a;margin:0;padding:18px;font-size:12px;line-height:1.45;background:#fff}
      .top-bar{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding-bottom:12px;border-bottom:2px solid #0f766e}
      .brand{display:flex;gap:10px;align-items:center}
      .brand-mark{width:38px;height:38px;border-radius:8px;background:#0f766e;color:#fff;font-weight:800;font-size:16px;display:flex;align-items:center;justify-content:center;letter-spacing:.5px}
      .pharmacy-name{font-size:14px;font-weight:800;color:#0f766e;text-transform:uppercase;letter-spacing:.4px}
      .pharmacy-sub{font-size:11px;color:#475569;margin-top:1px}
      .doc-box{border:1px solid #cbd5e1;border-radius:8px;padding:8px 12px;min-width:210px;background:#f8fafc;font-size:11px}
      .doc-box-row{display:flex;justify-content:space-between;gap:10px;margin:2px 0}
      .status-pill{display:inline-block;padding:1px 8px;border-radius:999px;font-size:10.5px;font-weight:700;background:${statusBg};color:${statusColor};border:1px solid ${statusBorder}}
      .title-block{text-align:center;margin:16px 0 14px}
      h1{margin:0;font-size:20px;font-weight:800;letter-spacing:.6px;color:#0f172a}
      .title-sub{font-size:11.5px;color:#475569;margin-top:3px}
      .meta{display:grid;grid-template-columns:1fr 1fr;gap:8px 24px;margin-bottom:14px;padding:11px 14px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc}
      .meta-label{color:#64748b;font-size:11px}
      .meta-val{font-weight:600;color:#0f172a}
      table{width:100%;border-collapse:collapse;margin-bottom:14px}
      thead{display:table-header-group}
      tr{page-break-inside:avoid}
      th,td{border:1px solid #cbd5e1;padding:6px 8px;vertical-align:middle}
      th{background:#f0fdfa;color:#0f766e;font-size:10.5px;font-weight:700;text-transform:uppercase;letter-spacing:.3px;text-align:left}
      tbody tr:nth-child(even){background:#f8fafc}
      .c{text-align:center}.r{text-align:right}
      .mono{font-family:'Consolas','Courier New',monospace;font-variant-numeric:tabular-nums}
      .batch{color:#0f766e;font-weight:700}
      .strong{font-weight:700}
      .summary-wrap{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;margin-top:6px;page-break-inside:avoid}
      .note-box{flex:1;font-size:11px;color:#475569;padding:8px 12px;border:1px dashed #cbd5e1;border-radius:8px}
      .summary{width:340px;border:1px solid #99f6e4;border-top:3px solid #0f766e;border-radius:8px;padding:10px 14px;background:#f8fafc}
      .summary-row{display:flex;justify-content:space-between;padding:3px 0;font-size:11.5px}
      .summary-total{border-top:1px dashed #94a3b8;margin-top:5px;padding-top:6px;font-weight:800;font-size:13.5px;color:#0f766e}
      .summary-debt{margin-top:5px;padding:5px 8px;border-radius:6px;background:#fffbeb;border:1px solid #fcd34d;font-weight:700;color:#92400e}
      .sig-date{text-align:right;font-style:italic;color:#475569;font-size:11px;margin-top:20px}
      .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:10px;page-break-inside:avoid}
      .sig-title{font-weight:700;font-size:12px;color:#0f172a;margin:0}
      .sig-hint{font-size:10.5px;color:#64748b;font-style:italic;display:block;margin-bottom:58px}
      .footer-note{margin-top:18px;padding-top:8px;border-top:1px solid #e2e8f0;font-size:10px;color:#64748b;display:flex;justify-content:space-between}
      @media print{body{padding:0}}
    </style></head><body>
      <div class="top-bar">
        <div class="brand">
          <div class="brand-mark">Rx</div>
          <div>
            <div class="pharmacy-name">NHÀ THUỐC GPP PHARMCARE</div>
            <div class="pharmacy-sub">Hệ thống Quản lý Nhà thuốc đạt chuẩn Thực hành tốt (GPP)</div>
            <div class="pharmacy-sub">Hotline: 1900 1080 • Email: khohang@pharmcare.vn</div>
          </div>
        </div>
        <div class="doc-box">
          <div class="doc-box-row"><span>Mã phiếu:</span><strong class="mono">${escapeHtml(params.receiptCode)}</strong></div>
          <div class="doc-box-row"><span>Ngày nhập:</span><strong class="mono">${escapeHtml(formattedDate)}</strong></div>
          <div class="doc-box-row" style="align-items:center;margin-top:4px"><span>Trạng thái:</span><span class="status-pill">${escapeHtml(statusLabel)}</span></div>
        </div>
      </div>

      <div class="title-block">
        <h1>PHIẾU NHẬP KHO</h1>
        <div class="title-sub">Chứng từ ghi nhận nhập lô thuốc &amp; công nợ nhà cung cấp (Ngày ${escapeHtml(formattedDate)})</div>
      </div>

      <div class="meta">
        <div><div class="meta-label">Nhà cung cấp</div><div class="meta-val">${escapeHtml(params.supplierName)}</div></div>
        <div><div class="meta-label">Quy mô lô hàng</div><div class="meta-val">${escapeHtml(formatNumber(params.lines.length))} dòng thuốc • Tổng SL: <span class="mono">${escapeHtml(formatNumber(totalUnits))}</span> ĐVT</div></div>
        <div style="grid-column:1 / -1"><div class="meta-label">Ghi chú chứng từ</div><div class="meta-val" style="font-weight:500">${escapeHtml(params.notes || 'Không có ghi chú')}</div></div>
      </div>

      <table>
        <thead>
          <tr>
            <th class="c" style="width:38px">STT</th>
            <th>Mã &amp; Tên thuốc</th>
            <th style="width:105px">Số lô</th>
            <th class="c" style="width:82px">NSX</th>
            <th class="c" style="width:82px">HSD</th>
            <th class="r" style="width:68px">SL</th>
            <th class="r" style="width:98px">Đơn giá</th>
            <th class="r" style="width:110px">Thành tiền</th>
          </tr>
        </thead>
        <tbody>${rowsHtml}</tbody>
      </table>

      <div class="summary-wrap">
        <div class="note-box">
          <strong>Lưu ý kiểm nhập GPP:</strong> Kiểm tra kỹ số lô, hạn sử dụng, cảm quan bao bì và đối chiếu hóa đơn GTGT trước khi nhập vào kho chính. Chứng từ gốc được lưu trữ tại hồ sơ nhập hàng nhà thuốc.
        </div>
        <div class="summary">
          <div class="summary-row"><span>Tạm tính:</span><span class="mono">${escapeHtml(formatVnd(params.subtotal))}</span></div>
          <div class="summary-row"><span>Chiết khấu:</span><span class="mono" style="color:#047857">-${escapeHtml(formatVnd(params.effectiveDiscount))}</span></div>
          <div class="summary-row"><span>VAT (${params.effectiveVatPercent}%):</span><span class="mono">${escapeHtml(formatVnd(params.vatAmount))}</span></div>
          <div class="summary-row summary-total"><span>Tổng thanh toán:</span><span class="mono">${escapeHtml(formatVnd(params.totalImportAmount))}</span></div>
          <div class="summary-row"><span>Đã trả ngay NCC:</span><span class="mono" style="color:#047857">${escapeHtml(formatVnd(params.effectivePaid))}</span></div>
          <div class="summary-row summary-debt"><span>Cộng vào công nợ NCC:</span><span class="mono">${escapeHtml(formatVnd(params.debtAdded))}</span></div>
        </div>
      </div>

      <div class="sig-date">Ngày ${escapeHtml(formattedDate)}</div>
      <div class="signatures">
        <div><p class="sig-title">Người lập phiếu</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
        <div><p class="sig-title">Thủ kho GPP</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
        <div><p class="sig-title">Quản trị viên / Đại diện NCC</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
      </div>

      <div class="footer-note">
        <span>Mẫu biểu chuẩn GPP • Nhà thuốc PharmCare</span>
        <span>Mã chứng từ: ${escapeHtml(params.receiptCode)}</span>
      </div>
      <script>window.onload = function() { window.print(); };</script>
    </body></html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
}
