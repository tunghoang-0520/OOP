import { Plus, Search } from 'lucide-react';
import { dinhDangNgay, dinhDangSo, dichTrangThaiChungTu } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { usePhieuNhapKho } from './nhapKho/usePhieuNhapKho';
import { HopThoaiChiTietPhieuNhap } from './nhapKho/HopThoaiChiTietPhieuNhap';
import type { PhieuNhapDto } from './nhapKho/kieuPhieuNhap';

function computeReceiptTotal(r: PhieuNhapDto): number {
  if (r.tongTienNhap !== undefined && r.tongTienNhap !== null) {
    return r.tongTienNhap;
  }
  const subtotal = r.danhSachChiTiet.reduce((sum, i) => sum + i.soLuong * i.donGiaNhap, 0);
  return (subtotal - (r.soTienChietKhau ?? 0)) + (r.soTienVat ?? 0);
}

export function TrangPhieuNhapKho() {
  const state = usePhieuNhapKho();
  const {
    detailModalOpen, setDetailModalOpen,
    filterFrom, setFilterFrom, filterTo, setFilterTo, filterStatus, setFilterStatus,
    filterSupplierId, setFilterSupplierId, filterKeyword, setFilterKeyword,
    selectedId, suppliers, isLoading, supplierMap, filteredReceipts,
    startNew, selectReceipt,
  } = state;

  const columns: CotBangDuLieu<PhieuNhapDto>[] = [
    {
      khoa: 'code', tieuDe: 'Mã Phiếu',
      giaTriLoc: (r) => r.maPhieuNhap, goiYLoc: 'Tìm mã phiếu...',
      hienThi: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.maPhieuNhap}</span>,
    },
    {
      khoa: 'supplier', tieuDe: 'Nhà cung cấp',
      giaTriLoc: (r) => supplierMap.get(r.idNhaCungCap) || `NCC #${r.idNhaCungCap}`, goiYLoc: 'Tìm nhà cung cấp...',
      hienThi: (r) => <span className="text-xs font-medium">{supplierMap.get(r.idNhaCungCap) || `NCC #${r.idNhaCungCap}`}</span>,
    },
    {
      khoa: 'date', tieuDe: 'Ngày lập',
      giaTriLoc: (r) => dinhDangNgay(r.ngayLap), goiYLoc: 'Tìm ngày (dd/MM/yyyy)...',
      hienThi: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{dinhDangNgay(r.ngayLap)}</span>,
    },
    {
      khoa: 'total', tieuDe: 'Tổng tiền (VNĐ)', canLe: 'right',
      hienThi: (r) => <span className="font-mono-data font-bold whitespace-nowrap">{dinhDangSo(computeReceiptTotal(r))}</span>,
    },
    {
      khoa: 'status', tieuDe: 'Trạng thái',
      giaTriLoc: (r) => dichTrangThaiChungTu(r.trangThai), goiYLoc: 'Tìm trạng thái...',
      hienThi: (r) => <NhanTrangThai nhan={dichTrangThaiChungTu(r.trangThai)} sacThai={r.trangThai === 'HoanTat' ? 'safe' : r.trangThai === 'DaHuy' ? 'danger' : 'mint'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Nhập kho</h2>
        <button type="button" onClick={() => { startNew(); setDetailModalOpen(true); }} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
          <Plus className="w-4 h-4" /> Tạo phiếu nhập mới
        </button>
      </div>

      <div className="space-y-4 animate-fade-slide-in">
        <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal">
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input type="text" value={filterKeyword} onChange={(e) => setFilterKeyword(e.target.value)} placeholder="Tìm mã phiếu, tên NCC..." className="h-9 pl-8 pr-3 w-52 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
          </div>
          <OChonNgayVi giaTri={filterFrom} khiThayDoi={setFilterFrom} lopCss="w-36" />
          <span className="text-xs text-outline">đến</span>
          <OChonNgayVi giaTri={filterTo} khiThayDoi={setFilterTo} lopCss="w-36" />
          <select value={filterSupplierId} onChange={(e) => setFilterSupplierId(e.target.value)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[200px] transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
            <option value="">Tất cả nhà cung cấp</option>
            {suppliers.map((s) => <option key={s.id} value={s.id}>{s.tenNhaCungCap}</option>)}
          </select>
          <select value={filterStatus} onChange={(e) => setFilterStatus(e.target.value)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
            <option value="">Tất cả trạng thái</option>
            <option value="Nhap">Nháp</option>
            <option value="HoanTat">Hoàn tất</option>
            <option value="DaHuy">Đã hủy</option>
          </select>
          <span className="text-[11px] text-outline ml-auto">Nhấp vào một phiếu để xem chi tiết</span>
        </div>

        <BangDuLieu
          cacCot={columns}
          duLieu={filteredReceipts}
          khoaDong={(r) => r.id}
          dangTai={isLoading}
          khiNhanDong={selectReceipt}
          lopDong={(r) => (selectedId === r.id && detailModalOpen ? 'bg-secondary-fixed/25' : '')}
          kichThuocTrang={12}
          hienThiChanBang={(rows) => {
            const completed = rows.filter((r) => r.trangThai === 'HoanTat');
            const total = completed.reduce((sum, r) => sum + computeReceiptTotal(r), 0);
            return (
              <tr>
                <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">Tổng tiền (Trạng thái Hoàn tất: {completed.length} phiếu)</td>
                <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">{dinhDangSo(total)}</td>
                <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
              </tr>
            );
          }}
        />

        <HopThoaiChiTietPhieuNhap state={state} />
      </div>
    </div>
  );
}
