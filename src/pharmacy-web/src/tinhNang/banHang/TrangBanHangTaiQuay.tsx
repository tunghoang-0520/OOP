import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { HopThoaiHoaDonPos } from './banHangTaiQuay/HopThoaiHoaDonPos';
import { KhungTimThuocPos } from './banHangTaiQuay/KhungTimThuocPos';
import { BangGioHangPos } from './banHangTaiQuay/BangGioHangPos';
import { KhungKhachHangKhuyenMaiPos } from './banHangTaiQuay/KhungKhachHangKhuyenMaiPos';
import { KhungThanhToanPos } from './banHangTaiQuay/KhungThanhToanPos';
import { useThanhToanPos } from './banHangTaiQuay/useThanhToanPos';

export function TrangBanHangTaiQuay() {
  const trangThai = useThanhToanPos();
  const {
    hoSoNhaThuoc,
    tuKhoaThuoc,
    setTuKhoaThuoc,
    setGhiDeKhuyenMaiThuCong,
    gioHang,
    setGioHang,
    loiBieuMau,
    hoaDonDaHoanTat,
    setHoaDonDaHoanTat,
    quyDoiDonViTheoThuoc,
    quyTacBanHang,
    banDoThuoc,
    danhSachThuocDaLoc,
    themThuocVaoGio,
  } = trangThai;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Bán thuốc</h2>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        <KhungTimThuocPos
          tuKhoaThuoc={tuKhoaThuoc}
          khiThayDoiTuKhoa={setTuKhoaThuoc}
          danhSachThuocDaLoc={danhSachThuocDaLoc}
          quyDoiDonViTheoThuoc={quyDoiDonViTheoThuoc}
          khiThemThuoc={themThuocVaoGio}
        />
        <div className="lg:col-span-5 space-y-4">
          <BangGioHangPos
            gioHang={gioHang}
            setGioHang={setGioHang}
            khiXoaGhiDeKhuyenMai={() => setGhiDeKhuyenMaiThuCong(false)}
            quyDoiDonViTheoThuoc={quyDoiDonViTheoThuoc}
            banDoThuoc={banDoThuoc}
          />
          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 lg:sticky lg:top-20">
            <BieuNguLoiBieuMau thongBao={loiBieuMau} />
            <KhungKhachHangKhuyenMaiPos trangThai={trangThai} />
            <KhungThanhToanPos trangThai={trangThai} />
          </div>
        </div>
      </div>

      <HopThoaiHoaDonPos
        hoaDonDaHoanTat={hoaDonDaHoanTat}
        khiDong={() => setHoaDonDaHoanTat(null)}
        hoSoNhaThuoc={hoSoNhaThuoc}
        quyTacBanHang={quyTacBanHang}
        banDoThuoc={banDoThuoc}
      />
    </div>
  );
}
