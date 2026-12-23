import { toast } from 'sonner';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus, type DocumentStatus } from '../../../lib/formatters';
import { escapeHtml, getDisposalTypeMeta, type DisposableBatchDto, type DisposalLineItem, type DisposalType, type StockCountRow } from './disposalTypes';

const BASE_PRINT_STYLES = `
  *{-webkit-print-color-adjust:exact;print-color-adjust:exact;box-sizing:border-box}
  body{font-family:'Segoe UI',Roboto,Arial,sans-serif;color:#0f172a;margin:0;padding:18px;font-size:11.5px;line-height:1.45;background:#fff}
  .top-bar{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;padding-bottom:12px;border-bottom:2px solid #0f766e}
  .brand{display:flex;gap:10px;align-items:center}
  .brand-mark{width:38px;height:38px;border-radius:8px;background:#0f766e;color:#fff;font-weight:800;font-size:16px;display:flex;align-items:center;justify-content:center;letter-spacing:.5px}
  .pharmacy-name{font-size:14px;font-weight:800;color:#0f766e;text-transform:uppercase;letter-spacing:.4px}
  .pharmacy-sub{font-size:10.5px;color:#475569;margin-top:1px}
  .doc-box{border:1px solid #cbd5e1;border-radius:8px;padding:8px 12px;min-width:215px;background:#f8fafc;font-size:11px}
  .doc-box-row{display:flex;justify-content:space-between;gap:10px;margin:2px 0;align-items:center}
  .title-block{text-align:center;margin:14px 0 12px}
  h1{margin:0;font-size:19px;font-weight:800;letter-spacing:.5px;color:#0f172a}
  .title-sub{font-size:11.5px;color:#475569;margin-top:3px}
  .meta{display:grid;grid-template-columns:1fr 1fr;gap:8px 24px;margin-bottom:13px;padding:10px 14px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc}
  .meta-label{color:#64748b;font-size:10.5px}
  .meta-val{font-weight:600;color:#0f172a}
  table{width:100%;border-collapse:collapse;margin-bottom:14px}
  thead{display:table-header-group}
  tr{page-break-inside:avoid}
  th,td{border:1px solid #cbd5e1;padding:5.5px 7px;vertical-align:middle}
  th{background:#f0fdfa;color:#0f766e;font-size:10px;font-weight:700;text-transform:uppercase;letter-spacing:.3px;text-align:left}
  tbody tr:nth-child(even){background:#f8fafc}
  .c{text-align:center}.r{text-align:right}
  .mono{font-family:'Consolas','Courier New',monospace;font-variant-numeric:tabular-nums}
  .batch{color:#0f766e;font-weight:700}
  .strong{font-weight:700}
  .summary-wrap{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;page-break-inside:avoid}
  .note-box{flex:1;font-size:11px;color:#475569;padding:8px 12px;border:1px dashed #cbd5e1;border-radius:8px}
  .summary{width:350px;border:1px solid #fecaca;border-top:3px solid #dc2626;border-radius:8px;padding:10px 14px;background:#fef2f2}
  .summary-teal{border-color:#99f6e4;border-top-color:#0f766e;background:#f0fdfa}
  .summary-row{display:flex;justify-content:space-between;padding:3px 0;font-size:11.5px}
  .summary-total{border-top:1px dashed #94a3b8;margin-top:5px;padding-top:6px;font-weight:800;font-size:13.5px}
  .sig-date{text-align:right;font-style:italic;color:#475569;font-size:11px;margin-top:18px}
  .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:10px;page-break-inside:avoid}
  .sig-title{font-weight:700;font-size:12px;color:#0f172a;margin:0}
  .sig-hint{font-size:10.5px;color:#64748b;font-style:italic;display:block;margin-bottom:54px}
  .footer-note{margin-top:16px;padding-top:8px;border-top:1px solid #e2e8f0;font-size:10px;color:#64748b;display:flex;justify-content:space-between}
  @media print{body{padding:0}}
`;

function openPrintWindow(title: string, html: string, width: number) {
  const win = window.open('', '_blank', `width=${width},height=760`);
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }
  win.document.open();
  win.document.write(html.replace('<title></title>', `<title>${escapeHtml(title)}</title>`));
  win.document.close();
  win.focus();
  setTimeout(() => win.print(), 250);
}

export function printStockCountReport(countRows: StockCountRow[], countRefDate: string, inspectorName: string) {
  if (countRows.length === 0) {
    toast.info('Không có dữ liệu lô thuốc để in biên bản kiểm kê.');
    return;
  }

  const formattedDate = formatDate(countRefDate);
  const matchedCount = countRows.filter((r) => r.actualQuantity === r.bookQuantity).length;
  const varianceCount = countRows.length - matchedCount;
  const totalVarianceValue = countRows.reduce((sum, r) => sum + (r.actualQuantity - r.bookQuantity) * r.historicalCostPrice, 0);

  const rowsHtml = countRows
    .map((r, idx) => {
      const diff = r.actualQuantity - r.bookQuantity;
      const diffValue = diff * r.historicalCostPrice;
      const diffText = diff > 0 ? `+${formatNumber(diff)}` : formatNumber(diff);
      const diffColor = diff < 0 ? '#b91c1c' : diff > 0 ? '#047857' : '#475569';
      return `<tr>
        <td class="c">${idx + 1}</td>
        <td class="mono">${escapeHtml(r.drugCode)}</td>
        <td><strong>${escapeHtml(r.drugName)}</strong></td>
        <td class="mono batch">${escapeHtml(r.batchNumber)}</td>
        <td class="mono c">${escapeHtml(formatDate(r.expiryDate))}</td>
        <td class="r mono">${escapeHtml(formatNumber(r.bookQuantity))}</td>
        <td class="r mono strong">${escapeHtml(formatNumber(r.actualQuantity))}</td>
        <td class="r mono strong" style="color:${diffColor}">${escapeHtml(diffText)}</td>
        <td class="r mono">${escapeHtml(formatVnd(r.historicalCostPrice))}</td>
        <td class="r mono strong" style="color:${diffColor}">${escapeHtml(formatVnd(diffValue))}</td>
        <td>${escapeHtml(r.note || '—')}</td>
      </tr>`;
    })
    .join('');

  const summaryClass = totalVarianceValue < 0 ? 'summary' : 'summary summary-teal';
  const summaryValueColor = totalVarianceValue < 0 ? '#b91c1c' : totalVarianceValue > 0 ? '#047857' : '#0f766e';

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" /><title></title><style>
    @page{size:A4 landscape;margin:10mm}
    ${BASE_PRINT_STYLES}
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
        <div class="doc-box-row"><span>Loại biểu mẫu:</span><strong>Kiểm kê GPP</strong></div>
        <div class="doc-box-row"><span>Ngày đối chiếu:</span><strong class="mono">${escapeHtml(formattedDate)}</strong></div>
        <div class="doc-box-row"><span>Số lô kiểm tra:</span><strong class="mono">${escapeHtml(formatNumber(countRows.length))} lô</strong></div>
      </div>
    </div>

    <div class="title-block">
      <h1>BIÊN BẢN KIỂM KÊ TỒN KHO THEO LÔ</h1>
      <div class="title-sub">Đối chiếu tồn kho thực tế và sổ sách phần mềm tại ngày ${escapeHtml(formattedDate)}</div>
    </div>

    <div class="meta">
      <div><div class="meta-label">Người kiểm kê</div><div class="meta-val">${escapeHtml(inspectorName)}</div></div>
      <div><div class="meta-label">Tổng số lô kiểm kê</div><div class="meta-val mono">${escapeHtml(formatNumber(countRows.length))} lô</div></div>
      <div><div class="meta-label">Số lô khớp sổ sách</div><div class="meta-val mono" style="color:#047857">${escapeHtml(formatNumber(matchedCount))} lô</div></div>
      <div><div class="meta-label">Số lô có chênh lệch</div><div class="meta-val mono" style="color:${varianceCount > 0 ? '#b91c1c' : '#047857'}">${escapeHtml(formatNumber(varianceCount))} lô</div></div>
    </div>

    <table>
      <thead>
        <tr>
          <th class="c" style="width:34px">STT</th>
          <th style="width:84px">Mã thuốc</th>
          <th>Tên thuốc</th>
          <th style="width:96px">Số lô</th>
          <th class="c" style="width:76px">HSD</th>
          <th class="r" style="width:68px">Sổ sách</th>
          <th class="r" style="width:68px">Thực tế</th>
          <th class="r" style="width:66px">Chênh lệch</th>
          <th class="r" style="width:88px">Đơn giá vốn</th>
          <th class="r" style="width:98px">Giá trị lệch</th>
          <th style="width:120px">Ghi chú</th>
        </tr>
      </thead>
      <tbody>${rowsHtml}</tbody>
    </table>

    <div class="summary-wrap">
      <div class="note-box">
        <strong>Quy trình xử lý chênh lệch:</strong> Các lô có số lượng thực tế thấp hơn sổ sách hoặc đã hết hạn sử dụng phải được lập Biên bản xuất hủy riêng và trình Quản trị viên phê duyệt theo quy tắc kiểm soát kép BR04.
      </div>
      <div class="${summaryClass}">
        <div class="summary-row"><span>Số lô khớp / Lô lệch:</span><span class="mono">${escapeHtml(formatNumber(matchedCount))} / ${escapeHtml(formatNumber(varianceCount))}</span></div>
        <div class="summary-row summary-total"><span>Tổng giá trị chênh lệch:</span><span class="mono" style="color:${summaryValueColor}">${escapeHtml(formatVnd(totalVarianceValue))}</span></div>
      </div>
    </div>

    <div class="sig-date">Ngày ${escapeHtml(formattedDate)}</div>
    <div class="signatures">
      <div><p class="sig-title">Người kiểm kê</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
      <div><p class="sig-title">Thủ kho GPP</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
      <div><p class="sig-title">Quản trị viên</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
    </div>

    <div class="footer-note">
      <span>Mẫu biểu chuẩn GPP • Nhà thuốc PharmCare</span>
      <span>Biên bản kiểm kê ngày ${escapeHtml(formattedDate)}</span>
    </div>
  </body></html>`;

  openPrintWindow(`Biên bản kiểm kê tồn kho - ${formattedDate}`, html, 1080);
}

export function printDisposalReceipt(params: {
  lines: DisposalLineItem[];
  batchMap: Map<number, DisposableBatchDto>;
  disposalCode: string;
  documentDate: string;
  disposalType: DisposalType;
  currentStatus: DocumentStatus;
  reason: string;
  notes: string;
  totalLoss: number;
  creatorName: string;
  approverName: string;
}) {
  if (params.lines.length === 0) {
    toast.info('Biên bản chưa có lô thuốc nào để in.');
    return;
  }

  const formattedDate = formatDate(params.documentDate);
  const typeMeta = getDisposalTypeMeta(params.disposalType);
  const totalQty = params.lines.reduce((sum, l) => sum + l.disposedQuantity, 0);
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
      const b = params.batchMap.get(l.batchId);
      const lineValue = l.disposedQuantity * l.historicalCostPrice;
      return `<tr>
        <td class="c">${idx + 1}</td>
        <td class="mono">${escapeHtml(b?.drugCode || '—')}</td>
        <td><strong>${escapeHtml(b?.drugName || `Lô #${l.batchId}`)}</strong></td>
        <td class="mono batch">${escapeHtml(b?.batchNumber || `#${l.batchId}`)}</td>
        <td class="mono c">${escapeHtml(b?.expiryDate ? formatDate(b.expiryDate) : '—')}</td>
        <td class="r mono strong">${escapeHtml(formatNumber(l.disposedQuantity))}</td>
        <td class="r mono">${escapeHtml(formatVnd(l.historicalCostPrice))}</td>
        <td class="r mono strong" style="color:#b91c1c">${escapeHtml(formatVnd(lineValue))}</td>
      </tr>`;
    })
    .join('');

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" /><title></title><style>
    @page{size:A4 portrait;margin:12mm}
    ${BASE_PRINT_STYLES}
    .status-pill{display:inline-block;padding:1px 8px;border-radius:999px;font-size:10.5px;font-weight:700;background:${statusBg};color:${statusColor};border:1px solid ${statusBorder}}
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
        <div class="doc-box-row"><span>Mã biên bản:</span><strong class="mono">${escapeHtml(params.disposalCode)}</strong></div>
        <div class="doc-box-row"><span>Ngày lập:</span><strong class="mono">${escapeHtml(formattedDate)}</strong></div>
        <div class="doc-box-row" style="margin-top:3px"><span>Trạng thái:</span><span class="status-pill">${escapeHtml(statusLabel)}</span></div>
      </div>
    </div>

    <div class="title-block">
      <h1>BIÊN BẢN XUẤT HỦY / XUẤT KHÁC</h1>
      <div class="title-sub">Quy trình kiểm soát kép BR04 — Xác nhận tiêu hủy / xuất điều chỉnh theo giá vốn lịch sử</div>
    </div>

    <div class="meta">
      <div><div class="meta-label">Loại xuất kho</div><div class="meta-val">${escapeHtml(typeMeta.label)}</div></div>
      <div><div class="meta-label">Người lập / Người duyệt</div><div class="meta-val">${escapeHtml(params.creatorName)} / ${escapeHtml(params.approverName)}</div></div>
      <div><div class="meta-label">Lý do xuất hủy</div><div class="meta-val">${escapeHtml(params.reason)}</div></div>
      <div><div class="meta-label">Ghi chú</div><div class="meta-val" style="font-weight:500">${escapeHtml(params.notes || 'Không có ghi chú')}</div></div>
    </div>

    <table>
      <thead>
        <tr>
          <th class="c" style="width:36px">STT</th>
          <th style="width:84px">Mã thuốc</th>
          <th>Tên thuốc</th>
          <th style="width:98px">Số lô</th>
          <th class="c" style="width:80px">HSD</th>
          <th class="r" style="width:66px">SL xuất</th>
          <th class="r" style="width:94px">Giá vốn</th>
          <th class="r" style="width:108px">Thành tiền</th>
        </tr>
      </thead>
      <tbody>${rowsHtml}</tbody>
    </table>

    <div class="summary-wrap">
      <div class="note-box">
        <strong>Xác nhận kiểm soát kép BR04:</strong> Người lập phiếu không được tự phê duyệt. Biên bản này làm căn cứ ghi giảm tồn kho và hạch toán chi phí thiệt hại theo chuẩn GPP.
      </div>
      <div class="summary">
        <div class="summary-row"><span>Số lô / Tổng SL xuất:</span><span class="mono">${escapeHtml(formatNumber(params.lines.length))} lô / ${escapeHtml(formatNumber(totalQty))} ĐVT</span></div>
        <div class="summary-row summary-total" style="color:#b91c1c"><span>Tổng giá trị thiệt hại:</span><span class="mono">${escapeHtml(formatVnd(params.totalLoss))}</span></div>
      </div>
    </div>

    <div class="sig-date">Ngày ${escapeHtml(formattedDate)}</div>
    <div class="signatures">
      <div><p class="sig-title">Người lập phiếu</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
      <div><p class="sig-title">Thủ kho GPP</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
      <div><p class="sig-title">Quản trị viên / Hội đồng duyệt</p><span class="sig-hint">(Ký, ghi rõ họ tên)</span></div>
    </div>

    <div class="footer-note">
      <span>Mẫu biểu chuẩn GPP • Nhà thuốc PharmCare</span>
      <span>Mã biên bản: ${escapeHtml(params.disposalCode)}</span>
    </div>
  </body></html>`;

  openPrintWindow(`Biên bản xuất kho / hủy thuốc - ${params.disposalCode}`, html, 980);
}
