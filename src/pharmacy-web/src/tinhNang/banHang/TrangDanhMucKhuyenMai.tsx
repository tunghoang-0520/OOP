import type { CSSProperties } from 'react';
import { Check, Copy, Plus, Search } from 'lucide-react';
import { dinhDangNgay, dinhDangTienVnd } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { ThanhTienDoLuotDung } from './khuyenMai/ONhapKhuyenMai';
import { HopThoaiKhuyenMai } from './khuyenMai/HopThoaiKhuyenMai';
import { useDanhMucKhuyenMai } from './khuyenMai/useDanhMucKhuyenMai';
import type { KhuyenMaiDto } from './khuyenMai/kieuKhuyenMai';

export function TrangDanhMucKhuyenMai() {
  const qlkm = useDanhMucKhuyenMai();

  const cacCot: CotBangDuLieu<KhuyenMaiDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã CTKM',
      hienThi: (khuyenMai) => (
        <div className="inline-flex items-center gap-1.5 group">
          <span className="font-mono-data text-sm font-bold text-primary">{khuyenMai.maKhuyenMai}</span>
          <button
            type="button"
            title="Sao chép mã"
            onClick={(suKien) => {
              suKien.stopPropagation();
              qlkm.saoChepMaKhuyenMai(khuyenMai.maKhuyenMai);
            }}
            className="p-1 rounded hover:bg-surface-container text-outline hover:text-primary opacity-70 group-hover:opacity-100 transition-all cursor-pointer"
          >
            {qlkm.maDaSaoChep === khuyenMai.maKhuyenMai ? (
              <Check className="w-3.5 h-3.5 text-emerald-600" />
            ) : (
              <Copy className="w-3.5 h-3.5" />
            )}
          </button>
        </div>
      ),
    },
    {
      khoa: 'name',
      tieuDe: 'Tên chương trình',
      hienThi: (khuyenMai) => (
        <div>
          <div className="text-sm font-semibold text-on-surface">{khuyenMai.tenChuongTrinh}</div>
          <div className="text-xs text-outline">Đơn tối thiểu: {dinhDangTienVnd(khuyenMai.donHangToiThieu)}</div>
        </div>
      ),
    },
    {
      khoa: 'val',
      tieuDe: 'Mức giảm',
      canLe: 'right',
      hienThi: (khuyenMai) => (
        <span className="font-mono-data text-sm font-bold text-tertiary">
          {khuyenMai.loaiGiamGia === 'PhanTram'
            ? `${khuyenMai.giaTriGiam}%`
            : dinhDangTienVnd(khuyenMai.giaTriGiam)}
        </span>
      ),
    },
    {
      khoa: 'usage',
      tieuDe: 'Lượt dùng',
      hienThi: (khuyenMai) => (
        <ThanhTienDoLuotDung
          soLuotDaDung={khuyenMai.soLuotDaDung ?? 0}
          gioiHanLuotDung={khuyenMai.gioiHanLuotDung}
        />
      ),
    },
    {
      khoa: 'period',
      tieuDe: 'Hiệu lực',
      hienThi: (khuyenMai) => (
        <span className="font-mono-data text-sm">
          {dinhDangNgay(khuyenMai.ngayBatDau)} → {dinhDangNgay(khuyenMai.ngayKetThuc)}
        </span>
      ),
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (khuyenMai) => (
        <NhanTrangThai
          nhan={khuyenMai.dangHoatDong ? 'Đang chạy' : 'Tạm ngưng'}
          sacThai={khuyenMai.dangHoatDong ? 'safe' : 'neutral'}
        />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Khuyến mãi</h2>
        </div>
        {qlkm.laQuanTriVien && (
          <button
            type="button"
            onClick={qlkm.batDauTaoMoi}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
          >
            <Plus className="w-4 h-4" />
            <span>Thêm khuyến mãi</span>
          </button>
        )}
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={qlkm.tuKhoa}
            onChange={(suKien) => qlkm.setTuKhoa(suKien.target.value)}
            placeholder="Tìm mã hoặc tên chương trình khuyến mãi..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={qlkm.locTrangThai}
          onChange={(suKien) => qlkm.setLocTrangThai(suKien.target.value as 'all' | 'active' | 'inactive')}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="all">Tất cả trạng thái</option>
          <option value="active">Đang chạy</option>
          <option value="inactive">Tạm ngưng</option>
        </select>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={qlkm.danhSachKhuyenMai}
          khoaDong={(khuyenMai) => khuyenMai.id}
          dangTai={qlkm.dangTai}
          khiNhanDong={qlkm.chonKhuyenMai}
          lopDong={(khuyenMai) =>
            qlkm.idDangChon === khuyenMai.id && qlkm.dangMoHopThoaiBieuMau ? 'bg-secondary-fixed/25' : ''
          }
        />
      </div>

      <HopThoaiKhuyenMai
        dangMo={qlkm.dangMoHopThoaiBieuMau}
        khiDong={() => qlkm.setDangMoHopThoaiBieuMau(false)}
        dangMoHopThoaiXoa={qlkm.dangMoHopThoaiXoa}
        khiMoHopThoaiXoa={() => qlkm.setDangMoHopThoaiXoa(true)}
        khiDongHopThoaiXoa={() => qlkm.setDangMoHopThoaiXoa(false)}
        laQuanTriVien={qlkm.laQuanTriVien}
        idDangChon={qlkm.idDangChon}
        khuyenMaiDangChon={qlkm.khuyenMaiDangChon}
        maDaSaoChep={qlkm.maDaSaoChep}
        maKhuyenMai={qlkm.maKhuyenMai}
        khiThayDoiMaKhuyenMai={qlkm.setMaKhuyenMai}
        tenChuongTrinh={qlkm.tenChuongTrinh}
        khiThayDoiTenChuongTrinh={qlkm.setTenChuongTrinh}
        loaiGiamGia={qlkm.loaiGiamGia}
        khiThayDoiLoaiGiamGia={qlkm.setLoaiGiamGia}
        giaTriGiam={qlkm.giaTriGiam}
        khiThayDoiGiaTriGiam={qlkm.setGiaTriGiam}
        giamToiDa={qlkm.giamToiDa}
        khiThayDoiGiamToiDa={qlkm.setGiamToiDa}
        donHangToiThieu={qlkm.donHangToiThieu}
        khiThayDoiDonHangToiThieu={qlkm.setDonHangToiThieu}
        ngayBatDau={qlkm.ngayBatDau}
        khiThayDoiNgayBatDau={qlkm.setNgayBatDau}
        ngayKetThuc={qlkm.ngayKetThuc}
        khiThayDoiNgayKetThuc={qlkm.setNgayKetThuc}
        moTa={qlkm.moTa}
        khiThayDoiMoTa={qlkm.setMoTa}
        gioiHanLuotDung={qlkm.gioiHanLuotDung}
        khiThayDoiGioiHanLuotDung={qlkm.setGioiHanLuotDung}
        trangThaiHoatDongDangChon={qlkm.trangThaiHoatDongDangChon}
        loiBieuMau={qlkm.loiBieuMau}
        dangLuu={qlkm.thaoTacLuu.isPending}
        dangXoa={qlkm.thaoTacXoa.isPending}
        khiSaoChepMa={qlkm.saoChepMaKhuyenMai}
        khiTuSinhMa={qlkm.tuSinhMaKhuyenMai}
        khiLuu={() => qlkm.thaoTacLuu.mutate()}
        khiDoiTrangThai={() =>
          qlkm.idDangChon &&
          qlkm.thaoTacDoiTrangThai.mutate({
            id: qlkm.idDangChon,
            trangThaiMoi: !qlkm.trangThaiHoatDongDangChon,
          })
        }
        khiXacNhanXoa={() => qlkm.idDangChon && qlkm.thaoTacXoa.mutate(qlkm.idDangChon)}
      />
    </div>
  );
}
