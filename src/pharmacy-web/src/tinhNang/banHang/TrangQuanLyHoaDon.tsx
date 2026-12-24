import type { CSSProperties } from 'react';
import {
  Ban,
  CheckCircle2,
  Eye,
  FileText,
  Printer,
  RotateCcw,
  Search,
  Wallet,
  XCircle,
} from 'lucide-react';
import {
  dinhDangNgayGio,
  dinhDangSo,
  dinhDangTienVnd,
  dichTrangThaiChungTu,
  dichPhuongThucThanhToan,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { HopThoaiHoaDon } from './hoaDon/HopThoaiHoaDon';
import { useQuanLyHoaDon } from './hoaDon/useQuanLyHoaDon';
import type { TomTatQuanLyHoaDonDto } from './hoaDon/kieuHoaDon';

export function TrangQuanLyHoaDon() {
  const qlhd = useQuanLyHoaDon();

  const cacCot: CotBangDuLieu<TomTatQuanLyHoaDonDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã Hóa đơn',
      hienThi: (hoaDon) => <span className="font-mono-data font-bold text-primary">{hoaDon.maHoaDon}</span>,
    },
    {
      khoa: 'date',
      tieuDe: 'Ngày lập',
      hienThi: (hoaDon) => <span className="font-mono-data text-xs">{dinhDangNgayGio(hoaDon.ngayLap)}</span>,
    },
    {
      khoa: 'customer',
      tieuDe: 'Khách hàng',
      hienThi: (hoaDon) => (
        <div className="text-xs">
          <div className="font-semibold text-on-surface">{hoaDon.tenKhachHang}</div>
          {hoaDon.soDienThoaiKhachHang && (
            <div className="text-outline font-mono-data">{hoaDon.soDienThoaiKhachHang}</div>
          )}
        </div>
      ),
    },
    {
      khoa: 'staff',
      tieuDe: 'Người bán',
      hienThi: (hoaDon) => <div className="text-xs font-medium text-on-surface">{hoaDon.tenNguoiLap}</div>,
    },
    {
      khoa: 'payment',
      tieuDe: 'Thanh toán',
      hienThi: (hoaDon) => <span className="text-xs">{dichPhuongThucThanhToan(hoaDon.phuongThucThanhToan)}</span>,
    },
    {
      khoa: 'total',
      tieuDe: 'Tổng tiền',
      canLe: 'right',
      hienThi: (hoaDon) => (
        <div className="text-right">
          <div className="font-mono-data font-bold text-xs">{dinhDangTienVnd(hoaDon.tongThanhToan)}</div>
          {hoaDon.soTienGiam > 0 && (
            <div className="text-[11px] text-emerald-700 font-mono-data">
              -{dinhDangTienVnd(hoaDon.soTienGiam)}
            </div>
          )}
        </div>
      ),
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (hoaDon) => (
        <NhanTrangThai
          nhan={dichTrangThaiChungTu(hoaDon.trangThai)}
          sacThai={hoaDon.trangThai === 'HoanTat' ? 'safe' : hoaDon.trangThai === 'DaHuy' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      khoa: 'actions',
      tieuDe: 'Thao tác',
      canLe: 'center',
      hienThi: (hoaDon) => (
        <div className="inline-flex items-center gap-1">
          <button
            type="button"
            title="Xem chi tiết"
            onClick={() => qlhd.setIdHoaDonChiTiet(hoaDon.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 transition-colors cursor-pointer"
          >
            <Eye className="w-3.5 h-3.5" /> Chi tiết
          </button>
          <button
            type="button"
            title="In lại hóa đơn"
            onClick={() => qlhd.setIdHoaDonIn(hoaDon.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-surface-low text-on-surface text-xs font-semibold hover:bg-surface-high transition-colors cursor-pointer"
          >
            <Printer className="w-3.5 h-3.5" />
          </button>
          {hoaDon.trangThai === 'HoanTat' && (
            <button
              type="button"
              title="Lập phiếu Trả hàng"
              onClick={() => qlhd.dieuHuong('/returns', { state: { originalInvoiceId: hoaDon.id } })}
              className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-sky-50 text-sky-700 text-xs font-semibold hover:bg-sky-100 transition-colors cursor-pointer"
            >
              <RotateCcw className="w-3.5 h-3.5" /> Trả hàng
            </button>
          )}
          {qlhd.laQuanTriVien && hoaDon.trangThai === 'HoanTat' && (
            <button
              type="button"
              title="Hủy hóa đơn (≤ 24h)"
              onClick={() => qlhd.moHopThoaiHuy(hoaDon)}
              className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 transition-colors cursor-pointer"
            >
              <Ban className="w-3.5 h-3.5" /> Hủy
            </button>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Quản lý Hóa đơn Bán thuốc
          </h2>
          <p className="text-xs text-on-surface-variant">
            Tra cứu chứng từ bán lẻ, kiểm tra chi tiết xuất kho FEFO, in lại hóa đơn, trả hàng và hủy hóa đơn trong 24h
          </p>
        </div>
        <button
          type="button"
          onClick={() => qlhd.dieuHuong('/pos')}
          className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
        >
          <FileText className="w-4 h-4" /> Lập hóa đơn POS mới
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Tổng hóa đơn</div>
            <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <FileText className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">
            {dinhDangSo(qlhd.chiSoKpi.tongSo)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Theo bộ lọc hiện tại</div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '120ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Đã hoàn tất</div>
            <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <CheckCircle2 className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">
            {dinhDangSo(qlhd.chiSoKpi.soHoanTat)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Hóa đơn hợp lệ</div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '180ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Doanh thu thực thu</div>
            <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <Wallet className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-primary mt-1">
            {dinhDangTienVnd(qlhd.chiSoKpi.tongDoanhThu)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Tổng thanh toán hoàn tất</div>
        </div>

        <div
          className={`group card-elevated p-3.5 hover:-translate-y-0.5 hover:shadow-md animate-intro-reveal ${
            qlhd.chiSoKpi.soDaHuy > 0 ? 'hover:border-error/40' : 'hover:border-primary/40'
          }`}
          style={{ '--stagger-delay': '240ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Đã hủy</div>
            <div
              className={`w-7 h-7 rounded-lg flex items-center justify-center transition-transform duration-200 group-hover:scale-110 ${
                qlhd.chiSoKpi.soDaHuy > 0 ? 'bg-error/10 text-error' : 'bg-primary/10 text-primary'
              }`}
            >
              <XCircle className="w-3.5 h-3.5" />
            </div>
          </div>
          <div
            className={`font-mono-data text-2xl font-bold mt-1 ${
              qlhd.chiSoKpi.soDaHuy > 0 ? 'text-error' : 'text-on-surface'
            }`}
          >
            {dinhDangSo(qlhd.chiSoKpi.soDaHuy)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Hoàn tồn kho FEFO</div>
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '260ms' } as CSSProperties}
      >
        <OChonNgayVi
          giaTri={qlhd.tuNgay}
          khiThayDoi={qlhd.setTuNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <span className="text-xs text-outline">đến</span>
        <OChonNgayVi
          giaTri={qlhd.denNgay}
          khiThayDoi={qlhd.setDenNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <select
          value={qlhd.locTrangThai}
          onChange={(suKien) => qlhd.setLocTrangThai(suKien.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="HoanTat">Hoàn tất</option>
          <option value="DaHuy">Đã hủy</option>
          <option value="Nhap">Nháp</option>
        </select>
        <select
          value={qlhd.locThanhToan}
          onChange={(suKien) => qlhd.setLocThanhToan(suKien.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả PTTT</option>
          <option value="TienMat">Tiền mặt</option>
          <option value="ChuyenKhoan">Chuyển khoản</option>
        </select>
        <div className="relative flex-1 min-w-[200px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={qlhd.tuKhoa}
            onChange={(suKien) => qlhd.setTuKhoa(suKien.target.value)}
            placeholder="Tìm mã hóa đơn, tên hoặc SĐT khách hàng..."
            className="w-full h-9 pl-8 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '300ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={qlhd.danhSachHoaDon}
          khoaDong={(hoaDon) => hoaDon.id}
          dangTai={qlhd.dangTai}
          vanBanRong="Không tìm thấy hóa đơn nào phù hợp với bộ lọc."
        />
      </div>

      <HopThoaiHoaDon
        idHoaDonChiTiet={qlhd.idHoaDonChiTiet}
        khiDongChiTiet={() => qlhd.setIdHoaDonChiTiet(null)}
        idHoaDonIn={qlhd.idHoaDonIn}
        khiDongIn={() => qlhd.setIdHoaDonIn(null)}
        khiChuyenSangIn={(idHoaDon) => {
          qlhd.setIdHoaDonChiTiet(null);
          qlhd.setIdHoaDonIn(idHoaDon);
        }}
        chiTietHoaDon={qlhd.chiTietHoaDon}
        dangTaiChiTiet={qlhd.dangTaiChiTiet}
        hoSoNhaThuoc={qlhd.hoSoNhaThuoc}
        hoaDonCanHuy={qlhd.hoaDonCanHuy}
        lyDoHuy={qlhd.lyDoHuy}
        loiHuy={qlhd.loiHuy}
        dangHuy={qlhd.thaoTacHuy.isPending}
        khiThayDoiLyDoHuy={qlhd.setLyDoHuy}
        khiDongHuy={() => qlhd.setHoaDonCanHuy(null)}
        khiXacNhanHuy={qlhd.xacNhanHuy}
      />
    </div>
  );
}
