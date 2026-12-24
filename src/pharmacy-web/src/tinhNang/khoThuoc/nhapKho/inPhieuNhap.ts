import { toast } from 'sonner';
import { dinhDangNgay, dinhDangSo, dinhDangTienVnd, dichTrangThaiChungTu, type TrangThaiChungTu } from '../../../thuVien/dinhDang';
import { escapeHtml, type DrugDto, type WorkingImportLine } from './kieuPhieuNhap';

export function printImportReceipt(params: {
  lines: WorkingImportLine[];
  drugMap: Map<number, DrugDto>;
  supplierName: string;
  receiptCode: string;
  documentDate: string;
  currentStatus: TrangThaiChungTu;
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

  const win = window.open('', '_blank', 'width=920,height=720');
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
    return;
  }

  const rowsHtml = params.lines
    .map((l, idx) => {
      const drug = params.drugMap.get(l.idThuoc);
      const drugLabel = drug ? `${drug.maThuoc} - ${drug.tenThuoc}` : `Thuốc #${l.idThuoc}`;
      return `<tr>
        <td style="text-align:center;">${idx + 1}</td>
        <td>${escapeHtml(drugLabel)}</td>
        <td style="font-family:monospace;">${escapeHtml(l.soLo)}</td>
        <td style="text-align:center;">${escapeHtml(dinhDangNgay(l.ngaySanXuat))}</td>
        <td style="text-align:center;">${escapeHtml(dinhDangNgay(l.hanSuDung))}</td>
        <td style="text-align:right;">${escapeHtml(dinhDangSo(l.soLuong))}</td>
        <td style="text-align:right;">${escapeHtml(dinhDangTienVnd(l.donGiaNhap))}</td>
        <td style="text-align:right;font-weight:600;">${escapeHtml(dinhDangTienVnd(l.soLuong * l.donGiaNhap))}</td>
      </tr>`;
    })
    .join('');

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" />
    <title>Phiếu nhập kho - ${escapeHtml(params.receiptCode)}</title><style>
      body{font-family:Arial,sans-serif;color:#111827;margin:24px;font-size:13px}h1{text-align:center;margin:0 0 4px;font-size:20px;letter-spacing:.5px}
      .subtitle{text-align:center;color:#4b5563;margin-bottom:18px;font-size:12px}
      .meta{display:grid;grid-template-columns:1fr 1fr;gap:8px 24px;margin-bottom:16px;padding:12px;border:1px solid #d1d5db;border-radius:6px}
      .meta div span{color:#4b5563}table{width:100%;border-collapse:collapse;margin-bottom:16px}th,td{border:1px solid #d1d5db;padding:6px 8px}
      th{background:#f3f4f6;text-align:left;font-size:11px;text-transform:uppercase}.summary{width:340px;margin-left:auto;border:1px solid #d1d5db;border-radius:6px;padding:10px 14px}
      .summary-row{display:flex;justify-content:space-between;padding:3px 0}.summary-total{border-top:1px solid #9ca3af;margin-top:6px;padding-top:6px;font-weight:700;font-size:14px}
      .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:36px}.signatures div p{margin-bottom:56px;font-weight:600}
      @media print{body{margin:12px}}
    </style></head><body>
      <h1>PHIẾU NHẬP KHO</h1>
      <div class="subtitle">Trạng thái: ${escapeHtml(dichTrangThaiChungTu(params.currentStatus))}</div>
      <div class="meta">
        <div><span>Mã phiếu:</span> <strong>${escapeHtml(params.receiptCode)}</strong></div>
        <div><span>Ngày nhập:</span> <strong>${escapeHtml(dinhDangNgay(params.documentDate))}</strong></div>
        <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(params.supplierName)}</strong></div>
        <div><span>Ghi chú:</span> ${escapeHtml(params.notes || '—')}</div>
      </div>
      <table><thead><tr><th style="text-align:center;width:40px;">STT</th><th>Thuốc</th><th>Số lô</th><th style="text-align:center;">NSX</th><th style="text-align:center;">HSD</th><th style="text-align:right;">SL</th><th style="text-align:right;">Đơn giá</th><th style="text-align:right;">Thành tiền</th></tr></thead><tbody>${rowsHtml}</tbody></table>
      <div class="summary">
        <div class="summary-row"><span>Tạm tính:</span><span>${escapeHtml(dinhDangTienVnd(params.subtotal))}</span></div>
        <div class="summary-row"><span>Chiết khấu:</span><span>-${escapeHtml(dinhDangTienVnd(params.effectiveDiscount))}</span></div>
        <div class="summary-row"><span>VAT (${params.effectiveVatPercent}%):</span><span>${escapeHtml(dinhDangTienVnd(params.vatAmount))}</span></div>
        <div class="summary-row summary-total"><span>Tổng thanh toán:</span><span>${escapeHtml(dinhDangTienVnd(params.totalImportAmount))}</span></div>
        <div class="summary-row"><span>Tiền trả ngay NCC:</span><span>${escapeHtml(dinhDangTienVnd(params.effectivePaid))}</span></div>
        <div class="summary-row"><span>Cộng vào công nợ NCC:</span><strong>${escapeHtml(dinhDangTienVnd(params.debtAdded))}</strong></div>
      </div>
      <div class="signatures"><div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div><div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div><div><p>Đại diện NCC</p><span>(Ký, họ tên)</span></div></div>
      <script>window.onload = function() { window.print(); };</script>
    </body></html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
}
