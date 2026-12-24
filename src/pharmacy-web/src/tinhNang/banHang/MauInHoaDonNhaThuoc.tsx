import { toast } from 'sonner';
import {
  dinhDangNgayGio,
  dinhDangSo,
  dinhDangTienVnd,
  dichPhuongThucThanhToan,
} from '../../thuVien/dinhDang';

export interface DongHoaDonInDuoc {
  tenThuoc: string;
  thongTinLo?: string;
  donViTinh?: string;
  soLuong: number;
  donGia: number;
  thanhTien: number;
}

export interface DuLieuHoaDonInDuoc {
  maHoaDon: string;
  ngayLap: string;
  laBanSao?: boolean;
  tenNhaThuoc: string;
  diaChiNhaThuoc?: string;
  duongDayNongNhaThuoc?: string;
  maSoThueNhaThuoc?: string;
  soChungNhanGpp?: string;
  tenDuocSiPhuTrach?: string;
  tenKhachHang: string;
  soDienThoaiKhachHang?: string;
  tenThuNgan?: string;
  phuongThucThanhToan?: string | number;
  tamTinh: number;
  soTienGiam: number;
  tienThueVat?: number;
  tongThanhToan: number;
  ghiChuSuDung?: string;
  loiChao?: string;
  danhSachMatHang: DongHoaDonInDuoc[];
}

export function MauInHoaDonNhaThuoc({
  duLieu,
  maPhanTu = 'pharmacy-print-receipt',
}: {
  duLieu: DuLieuHoaDonInDuoc;
  maPhanTu?: string;
}) {
  const tongSoLuong = duLieu.danhSachMatHang.reduce((tong, matHang) => tong + matHang.soLuong, 0);
  const thongTinPhapLy = [
    duLieu.maSoThueNhaThuoc ? `MST: ${duLieu.maSoThueNhaThuoc}` : '',
    duLieu.soChungNhanGpp ? `GPP: ${duLieu.soChungNhanGpp}` : '',
  ]
    .filter(Boolean)
    .join(' • ');

  return (
    <div
      id={maPhanTu}
      className="receipt-sheet max-w-[360px] mx-auto p-4 border border-border-hairline rounded-lg space-y-2.5 bg-white text-slate-900 text-xs"
    >
      <div className="hdr text-center border-b border-dashed border-slate-400 pb-2 space-y-0.5">
        <div className="shop-name font-extrabold uppercase text-sm tracking-wide">
          {duLieu.tenNhaThuoc || 'NHÀ THUỐC GPP'}
        </div>
        {duLieu.diaChiNhaThuoc && (
          <div className="shop-meta text-[11px] text-slate-600">Đ/c: {duLieu.diaChiNhaThuoc}</div>
        )}
        {duLieu.duongDayNongNhaThuoc && (
          <div className="shop-meta text-[11px] text-slate-600">ĐT: {duLieu.duongDayNongNhaThuoc}</div>
        )}
        {thongTinPhapLy && (
          <div className="shop-meta text-[10px] text-slate-500">{thongTinPhapLy}</div>
        )}
      </div>

      <div className="text-center">
        <div className="inv-title font-extrabold text-sm uppercase tracking-wide">
          HÓA ĐƠN BÁN HÀNG{duLieu.laBanSao ? ' (IN LẠI)' : ''}
        </div>
        <div className="inv-sub text-[11px] text-slate-600">
          Số HĐ: <strong className="font-mono-data text-slate-900">{duLieu.maHoaDon}</strong> |{' '}
          {dinhDangNgayGio(duLieu.ngayLap)}
        </div>
      </div>

      <div className="meta border-y border-dashed border-slate-300 py-1.5 text-[11px] space-y-0.5">
        <div>
          <strong>Khách hàng:</strong> {duLieu.tenKhachHang || 'Khách lẻ'}
          {duLieu.soDienThoaiKhachHang ? ` (${duLieu.soDienThoaiKhachHang})` : ''}
        </div>
        <div>
          <strong>Thu ngân:</strong> {duLieu.tenThuNgan || duLieu.tenDuocSiPhuTrach || 'Dược sĩ quầy'}
        </div>
      </div>

      <table className="w-full border-collapse text-[11px]">
        <thead>
          <tr className="border-y border-slate-900 text-slate-800">
            <th className="py-1 text-left font-bold">Đơn giá</th>
            <th className="py-1 text-center font-bold">SL</th>
            <th className="py-1 text-right font-bold">Thành tiền</th>
          </tr>
        </thead>
        <tbody>
          {duLieu.danhSachMatHang.map((matHang, chiSo) => (
            <tr key={chiSo} className="item-row border-b border-dashed border-slate-300">
              <td colSpan={3} className="py-1.5">
                <div className="drug-name font-semibold">
                  {chiSo + 1}. {matHang.tenThuoc}
                </div>
                {matHang.thongTinLo && (
                  <div className="batch-info text-[10px] text-slate-500">{matHang.thongTinLo}</div>
                )}
                <div className="item-nums flex justify-between font-mono-data text-[10.5px] mt-0.5">
                  <span>{dinhDangTienVnd(matHang.donGia)}</span>
                  <span>
                    {dinhDangSo(matHang.soLuong)} {matHang.donViTinh || ''}
                  </span>
                  <span className="font-bold">{dinhDangTienVnd(matHang.thanhTien)}</span>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="summary border-t border-slate-900 pt-1.5 space-y-1 text-[11px]">
        <div className="sum-row flex justify-between">
          <span>Tổng số lượng ({duLieu.danhSachMatHang.length} mặt hàng):</span>
          <span className="font-mono-data">{dinhDangSo(tongSoLuong)}</span>
        </div>
        <div className="sum-row flex justify-between">
          <span>Tổng tiền hàng:</span>
          <span className="font-mono-data">{dinhDangTienVnd(duLieu.tamTinh)}</span>
        </div>
        {duLieu.soTienGiam > 0 && (
          <div className="sum-row flex justify-between text-emerald-700">
            <span>Chiết khấu:</span>
            <span className="font-mono-data">-{dinhDangTienVnd(duLieu.soTienGiam)}</span>
          </div>
        )}
        {duLieu.tienThueVat !== undefined && duLieu.tienThueVat > 0 && (
          <div className="sum-row flex justify-between text-slate-500">
            <span>Thuế GTGT (đã gồm):</span>
            <span className="font-mono-data">{dinhDangTienVnd(Math.round(duLieu.tienThueVat))}</span>
          </div>
        )}
        <div className="sum-row sum-grand flex justify-between font-extrabold text-sm pt-1 border-t border-dashed border-slate-400">
          <span>Tổng thanh toán:</span>
          <span className="font-mono-data text-primary">{dinhDangTienVnd(duLieu.tongThanhToan)}</span>
        </div>
        <div className="sum-row flex justify-between text-[11px] text-slate-600">
          <span>Thanh toán:</span>
          <span className="font-semibold text-slate-900">
            {duLieu.phuongThucThanhToan !== undefined
              ? dichPhuongThucThanhToan(duLieu.phuongThucThanhToan as never)
              : 'Tiền mặt'}
          </span>
        </div>
      </div>

      <div className="usage-box p-2 rounded border border-dashed border-slate-400 bg-slate-50 text-[10.5px] leading-snug">
        <strong>Lưu ý HDSD:</strong>{' '}
        {duLieu.ghiChuSuDung?.trim() ||
          'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.'}
      </div>

      <div className="thanks text-center text-[11px] italic text-slate-600 pt-1">
        {duLieu.loiChao?.trim() || 'Cảm ơn quý khách và hẹn gặp lại!'}
      </div>
    </div>
  );
}

export function inHoaDonNhaThuoc(maPhanTu: string, tieuDe: string): void {
  const phanTu = document.getElementById(maPhanTu);
  if (!phanTu) {
    toast.error('Không tìm thấy nội dung hóa đơn để in.');
    return;
  }

  const cuaSoIn = window.open('', '_blank', 'width=420,height=720');
  if (!cuaSoIn) {
    toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup để in hóa đơn.');
    return;
  }

  const tieuDeAnToan = tieuDe
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;');

  const noiDungHtml = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>${tieuDeAnToan}</title>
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
  ${phanTu.outerHTML}
</body>
</html>`;

  cuaSoIn.document.open();
  cuaSoIn.document.write(noiDungHtml);
  cuaSoIn.document.close();
  cuaSoIn.focus();
  setTimeout(() => {
    cuaSoIn.print();
  }, 200);
}
