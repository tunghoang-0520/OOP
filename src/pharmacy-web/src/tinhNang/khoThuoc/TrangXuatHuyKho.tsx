import type { CSSProperties } from 'react';
import { ClipboardCheck, Plus, Search, Trash2 } from 'lucide-react';
import { gopLop } from '../../thuVien/gopLop';
import { dinhDangNgay, dinhDangSo, dichTrangThaiChungTu } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { LoiApi } from '../../thuVien/khachHangApi';
import { getDisposalTypeMeta, type DisposalReceiptDto } from './xuatHuy/kieuXuatHuy';
import { useStockDisposal } from './xuatHuy/useXuatHuyKho';
import { StockCountPanel } from './xuatHuy/BangKiemKeKho';
import { DisposalDraftModal } from './xuatHuy/HopThoaiPhieuXuatHuy';

export function StockDisposalPage() {
  const state = useStockDisposal();
  const {
    activeTab, setActiveTab, selectedId, disposalModalOpen,
    disposalSearch, setDisposalSearch, loadingDisposals, disposalsError, isDisposalsError, filteredDisposals,
    startNewDisposal, selectDisposal,
  } = state;

  const disposalColumns: CotBangDuLieu<DisposalReceiptDto>[] = [
    {
      khoa: 'code', tieuDe: 'Mã Biên Bản',
      giaTriLoc: (r) => r.maPhieuXuatHuy, goiYLoc: 'Tìm mã biên bản...',
      hienThi: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.maPhieuXuatHuy}</span>,
    },
    {
      khoa: 'type', tieuDe: 'Loại xuất',
      giaTriLoc: (r) => getDisposalTypeMeta(r.loaiXuatHuy).label, goiYLoc: 'Tìm loại xuất...',
      hienThi: (r) => { const meta = getDisposalTypeMeta(r.loaiXuatHuy); return <NhanTrangThai nhan={meta.label} sacThai={meta.tone} />; },
    },
    {
      khoa: 'date', tieuDe: 'Ngày lập',
      giaTriLoc: (r) => dinhDangNgay(r.ngayLap), goiYLoc: 'Tìm ngày (dd/MM/yyyy)...',
      hienThi: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{dinhDangNgay(r.ngayLap)}</span>,
    },
    {
      khoa: 'loss', tieuDe: 'Thiệt hại (VNĐ)', canLe: 'right',
      hienThi: (r) => <span className="font-mono-data font-bold text-error whitespace-nowrap">{dinhDangSo(r.danhSachChiTiet.reduce((sum, i) => sum + i.soLuongXuatHuy * i.giaVonLichSu, 0))}</span>,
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
        <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc</h2>
      </div>

      <div
        className="flex flex-wrap items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => setActiveTab('count')}
          className={gopLop(
            'inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'count'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70',
          )}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>1. Kiểm kê Tồn kho theo Lô</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('disposal')}
          className={gopLop(
            'inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'disposal'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70',
          )}
        >
          <Trash2 className="w-4 h-4" />
          <span>2. Biên bản Xuất hủy (Admin duyệt)</span>
        </button>
      </div>

      {activeTab === 'count' ? (
        <StockCountPanel state={state} />
      ) : (
        <div key="disposal" className="space-y-4 animate-fade-slide-in">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 shadow-clinical animate-intro-reveal">
            <div className="flex flex-wrap items-center gap-3">
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input type="text" value={disposalSearch} onChange={(e) => setDisposalSearch(e.target.value)} placeholder="Tìm mã biên bản, lý do..." className="h-9 pl-8 pr-3 w-60 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              </div>
              <span className="text-[11px] text-outline">Nhấp vào một biên bản để xem chi tiết hoặc duyệt xuất hủy</span>
            </div>
            <button type="button" onClick={startNewDisposal} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
              <Plus className="w-4 h-4" /> Lập biên bản mới
            </button>
          </div>

          {isDisposalsError && (
            <BieuNguLoiBieuMau thongBao={
                disposalsError instanceof LoiApi || disposalsError instanceof Error
                  ? disposalsError.message
                  : 'Không thể tải danh sách biên bản xuất hủy.'
              }
            />
          )}

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
            <BangDuLieu
              cacCot={disposalColumns}
              duLieu={filteredDisposals}
              khoaDong={(r) => r.id}
              dangTai={loadingDisposals}
              khiNhanDong={selectDisposal}
              lopDong={(r) => (selectedId === r.id && disposalModalOpen ? 'bg-secondary-fixed/25' : '')}
              kichThuocTrang={12}
              hienThiChanBang={(rows) => {
                const completed = rows.filter((r) => r.trangThai === 'HoanTat');
                const total = completed.reduce((sum, r) => sum + r.danhSachChiTiet.reduce((s, i) => s + i.soLuongXuatHuy * i.giaVonLichSu, 0), 0);
                return (
                  <tr>
                    <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">Tổng thiệt hại (Trạng thái Hoàn tất: {completed.length} biên bản)</td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold text-error whitespace-nowrap">{dinhDangSo(total)}</td>
                    <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
                  </tr>
                );
              }}
            />
          </div>

          <DisposalDraftModal state={state} />
        </div>
      )}
    </div>
  );
}
