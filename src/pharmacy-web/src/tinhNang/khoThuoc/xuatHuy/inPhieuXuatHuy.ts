import { toast } from 'sonner';
import { dinhDangNgay, dinhDangSo, dinhDangTienVnd, dichTrangThaiChungTu, type TrangThaiChungTu } from '../../../thuVien/dinhDang';
import { thoatKyTuHtml, layThongTinLoaiXuatHuy, type LoCoTheXuatHuyDto, type DongPhieuXuatHuy, type LoaiXuatHuy, type DongKiemKeKho } from './kieuXuatHuy';

function openPrintWindow(title: string, html: string, width: number) {
  const win = window.open('', '_blank', `width=${width},height=720`);
  if (!win) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép cửa sổ bật lên.');
    return;
  }
  win.document.open();
  win.document.write(html.replace('<title></title>', () => `<title>${thoatKyTuHtml(title)}</title>`));
  win.document.close();
  win.focus();
  setTimeout(() => win.print(), 250);
}

export function inBienBanKiemKe(countRows: DongKiemKeKho[], countRefDate: string, inspectorName: string) {
  if (countRows.length === 0) {
    toast.info('Không có dữ liệu lô thuốc để in biên bản kiểm kê.');
    return;
  }

  const matchedCount = countRows.filter((r) => r.soLuongThucTe === r.soLuongSoSach).length;
  const varianceCount = countRows.length - matchedCount;
  const totalVarianceValue = countRows.reduce((sum, r) => sum + (r.soLuongThucTe - r.soLuongSoSach) * r.giaVonLichSu, 0);

  const rowsHtml = countRows
    .map((r, idx) => {
      const diff = r.soLuongThucTe - r.soLuongSoSach;
      const diffValue = diff * r.giaVonLichSu;
      const diffText = diff > 0 ? `+${dinhDangSo(diff)}` : dinhDangSo(diff);
      const diffColor = diff < 0 ? '#dc2626' : diff > 0 ? '#059669' : '#374151';
      return `<tr>
        <td style="text-align:center;">${idx + 1}</td>
        <td style="font-family:monospace;">${thoatKyTuHtml(r.maThuoc)}</td>
        <td>${thoatKyTuHtml(r.tenThuoc)}</td>
        <td style="font-family:monospace;font-weight:600;">${thoatKyTuHtml(r.soLo)}</td>
        <td style="font-family:monospace;text-align:center;">${thoatKyTuHtml(dinhDangNgay(r.hanSuDung))}</td>
        <td style="text-align:right;font-family:monospace;">${thoatKyTuHtml(dinhDangSo(r.soLuongSoSach))}</td>
        <td style="text-align:right;font-family:monospace;font-weight:600;">${thoatKyTuHtml(dinhDangSo(r.soLuongThucTe))}</td>
        <td style="text-align:right;font-family:monospace;font-weight:700;color:${diffColor};">${thoatKyTuHtml(diffText)}</td>
        <td style="text-align:right;font-family:monospace;">${thoatKyTuHtml(dinhDangTienVnd(r.giaVonLichSu))}</td>
        <td style="text-align:right;font-family:monospace;font-weight:600;color:${diffColor};">${thoatKyTuHtml(dinhDangTienVnd(diffValue))}</td>
        <td>${thoatKyTuHtml(r.ghiChu || '—')}</td>
      </tr>`;
    })
    .join('');

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" /><title></title><style>
    body{font-family:Arial,sans-serif;color:#111827;margin:24px;font-size:12px}.header{text-align:center;margin-bottom:16px}
    .pharmacy{font-size:13px;font-weight:700;color:#0f766e;letter-spacing:.5px}h1{margin:4px 0;font-size:19px}
    .subtitle{color:#4b5563;font-size:12px}.meta{display:grid;grid-template-columns:1fr 1fr;gap:6px 24px;margin-bottom:14px;padding:10px 14px;border:1px solid #d1d5db;border-radius:6px}
    .meta div span{color:#4b5563}table{width:100%;border-collapse:collapse;margin-bottom:14px}th,td{border:1px solid #d1d5db;padding:5px 7px}
    th{background:#f3f4f6;text-align:left;font-size:10px;text-transform:uppercase}.summary{width:380px;margin-left:auto;border:1px solid #d1d5db;border-radius:6px;padding:8px 12px}
    .summary-row{display:flex;justify-content:space-between;padding:3px 0}.summary-total{border-top:1px solid #9ca3af;margin-top:4px;padding-top:6px;font-weight:700;font-size:13px}
    .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:32px}.signatures div p{margin-bottom:56px;font-weight:600}
    @media print{body{margin:10px}}
  </style></head><body>
    <div class="header"><div class="pharmacy">PharmCare Pro</div><h1>BIÊN BẢN KIỂM KÊ TỒN KHO THEO LÔ</h1>
    <div class="subtitle">Ngày kiểm kê: ${thoatKyTuHtml(dinhDangNgay(countRefDate))}</div></div>
    <div class="meta">
      <div><span>Người kiểm kê:</span> <strong>${thoatKyTuHtml(inspectorName)}</strong></div>
      <div><span>Tổng số lô kiểm kê:</span> <strong>${thoatKyTuHtml(dinhDangSo(countRows.length))} lô</strong></div>
      <div><span>Số lô khớp sổ sách:</span> <strong>${thoatKyTuHtml(dinhDangSo(matchedCount))} lô</strong></div>
      <div><span>Số lô có chênh lệch:</span> <strong>${thoatKyTuHtml(dinhDangSo(varianceCount))} lô</strong></div>
    </div>
    <table><thead><tr><th style="text-align:center;width:34px;">STT</th><th>Mã thuốc</th><th>Tên thuốc</th><th>Số lô</th><th style="text-align:center;">HSD</th><th style="text-align:right;">Tồn sổ sách</th><th style="text-align:right;">SL thực tế</th><th style="text-align:right;">Chênh lệch</th><th style="text-align:right;">Đơn giá vốn</th><th style="text-align:right;">Giá trị lệch</th><th>Ghi chú</th></tr></thead><tbody>${rowsHtml}</tbody></table>
    <div class="summary"><div class="summary-row summary-total"><span>Tổng giá trị chênh lệch:</span><span>${thoatKyTuHtml(dinhDangTienVnd(totalVarianceValue))}</span></div></div>
    <div class="signatures"><div><p>Người kiểm kê</p><span>(Ký, họ tên)</span></div><div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div><div><p>Quản lý nhà thuốc</p><span>(Ký, họ tên)</span></div></div>
  </body></html>`;

  openPrintWindow(`Biên bản kiểm kê tồn kho - ${dinhDangNgay(countRefDate)}`, html, 1020);
}

export function inPhieuXuatHuy(params: {
  lines: DongPhieuXuatHuy[];
  batchMap: Map<number, LoCoTheXuatHuyDto>;
  disposalCode: string;
  documentDate: string;
  disposalType: LoaiXuatHuy;
  currentStatus: TrangThaiChungTu;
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

  const typeMeta = layThongTinLoaiXuatHuy(params.disposalType);
  const rowsHtml = params.lines
    .map((l, idx) => {
      const b = params.batchMap.get(l.idLoThuoc);
      const lineValue = l.soLuongXuatHuy * l.giaVonLichSu;
      return `<tr>
        <td style="text-align:center;">${idx + 1}</td>
        <td style="font-family:monospace;">${thoatKyTuHtml(b?.maThuoc || '—')}</td>
        <td>${thoatKyTuHtml(b?.tenThuoc || `Lô #${l.idLoThuoc}`)}</td>
        <td style="text-align:center;">${thoatKyTuHtml(b?.donViTinh || '—')}</td>
        <td style="font-family:monospace;font-weight:600;">${thoatKyTuHtml(b?.soLo || `#${l.idLoThuoc}`)}</td>
        <td style="font-family:monospace;text-align:center;">${thoatKyTuHtml(b?.hanSuDung ? dinhDangNgay(b.hanSuDung) : '—')}</td>
        <td style="text-align:right;font-family:monospace;font-weight:600;">${thoatKyTuHtml(dinhDangSo(l.soLuongXuatHuy))}</td>
        <td style="text-align:right;font-family:monospace;">${thoatKyTuHtml(dinhDangTienVnd(l.giaVonLichSu))}</td>
        <td style="text-align:right;font-family:monospace;font-weight:700;">${thoatKyTuHtml(dinhDangTienVnd(lineValue))}</td>
      </tr>`;
    })
    .join('');

  const html = `<!doctype html><html lang="vi"><head><meta charset="utf-8" /><title></title><style>
    body{font-family:Arial,sans-serif;color:#111827;margin:24px;font-size:13px}.header{text-align:center;margin-bottom:16px}
    .pharmacy{font-size:13px;font-weight:700;color:#0f766e;letter-spacing:.5px}h1{margin:4px 0;font-size:20px}
    .subtitle{color:#4b5563;font-size:12px}.meta{display:grid;grid-template-columns:1fr 1fr;gap:8px 24px;margin-bottom:16px;padding:12px;border:1px solid #d1d5db;border-radius:6px}
    .meta div span{color:#4b5563}table{width:100%;border-collapse:collapse;margin-bottom:16px}th,td{border:1px solid #d1d5db;padding:6px 8px}
    th{background:#f3f4f6;text-align:left;font-size:11px;text-transform:uppercase}.summary{width:340px;margin-left:auto;border:1px solid #d1d5db;border-radius:6px;padding:10px 14px}
    .summary-row{display:flex;justify-content:space-between;padding:3px 0}.summary-total{border-top:1px solid #9ca3af;margin-top:6px;padding-top:6px;font-weight:700;font-size:14px}
    .signatures{display:grid;grid-template-columns:repeat(3,1fr);text-align:center;margin-top:36px}.signatures div p{margin-bottom:56px;font-weight:600}
    @media print{body{margin:12px}}
  </style></head><body>
    <div class="header"><div class="pharmacy">PharmCare Pro</div><h1>BIÊN BẢN XUẤT HỦY / XUẤT KHÁC</h1>
    <div class="subtitle">Trạng thái: ${thoatKyTuHtml(dichTrangThaiChungTu(params.currentStatus))}</div></div>
    <div class="meta">
      <div><span>Mã biên bản:</span> <strong>${thoatKyTuHtml(params.disposalCode)}</strong></div>
      <div><span>Ngày lập:</span> <strong>${thoatKyTuHtml(dinhDangNgay(params.documentDate))}</strong></div>
      <div><span>Loại xuất:</span> <strong>${thoatKyTuHtml(typeMeta.label)}</strong></div>
      <div><span>Người lập / Người duyệt:</span> <strong>${thoatKyTuHtml(params.creatorName)} / ${thoatKyTuHtml(params.approverName)}</strong></div>
      <div><span>Lý do:</span> <strong>${thoatKyTuHtml(params.reason)}</strong></div>
      <div><span>Ghi chú:</span> ${thoatKyTuHtml(params.notes || '—')}</div>
    </div>
    <table><thead><tr><th style="text-align:center;width:36px;">STT</th><th>Mã thuốc</th><th>Tên thuốc</th><th style="text-align:center;">ĐVT</th><th>Số lô</th><th style="text-align:center;">HSD</th><th style="text-align:right;">SL xuất</th><th style="text-align:right;">Giá vốn</th><th style="text-align:right;">Thành tiền</th></tr></thead><tbody>${rowsHtml}</tbody></table>
    <div class="summary"><div class="summary-row summary-total"><span>Tổng giá trị xuất / thiệt hại:</span><span>${thoatKyTuHtml(dinhDangTienVnd(params.totalLoss))}</span></div></div>
    <div class="signatures"><div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div><div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div><div><p>Người duyệt / Hội đồng</p><span>(Ký, họ tên)</span></div></div>
  </body></html>`;

  openPrintWindow(`Biên bản xuất kho / hủy thuốc - ${params.disposalCode}`, html, 960);
}
