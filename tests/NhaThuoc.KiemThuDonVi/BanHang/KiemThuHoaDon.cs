using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests AAA cho thực thể Rich Domain HoaDon (UT11–UT14: BR08, BR09, Cross-Module LSP).
/// 0 phụ thuộc DB, dùng hằng số decimal tính tay (5/5 Test Quality Gates).
/// </summary>
public sealed class KiemThuHoaDon
{
    private static readonly DateTime ThoiDiemBanGoc = new(2026, 11, 20, 10, 0, 0);

    [Fact]
    public void UT11_HoaDon_TinhTongVaLoiNhuanGop_KhopVoiSoLieuTinhTay()
    {
        // Arrange — 2 dòng thuốc với giá bán & giá vốn lịch sử khác nhau:
        // Dòng 1: 3 * 240,000 = 720,000 (vốn: 3 * 170,000 = 510,000)
        // Dòng 2: 5 * 25,000  = 125,000 (vốn: 5 * 15,000  = 75,000)
        // Tạm tính = 845,000; Giảm giá = 45,000 -> Tổng thanh toán = 800,000; COGS = 585,000 -> Lợi nhuận gộp = 215,000
        var hoaDon = new HoaDon(
            maHoaDon: "HD-UT11-001",
            ngayLap: ThoiDiemBanGoc,
            idNguoiLap: 3,
            idKhachHang: 2,
            phuongThucThanhToan: PhuongThucThanhToan.ChuyenKhoan);

        // Act
        hoaDon.ThemDongChiTiet(idThuoc: 8, idLoThuoc: 4, soLuong: 3, donGiaBanLichSu: 240_000m, giaVonLichSu: 170_000m, thoiDiemHienTai: ThoiDiemBanGoc);
        hoaDon.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 1, soLuong: 5, donGiaBanLichSu: 25_000m, giaVonLichSu: 15_000m, thoiDiemHienTai: ThoiDiemBanGoc);
        hoaDon.ApDungSoTienGiam(45_000m, "MEMBER_TIER", ThoiDiemBanGoc);
        hoaDon.HoanTat(diemThuong: 80, thoiDiemHienTai: ThoiDiemBanGoc);

        ChungTuCoSo chungTuDaHinh = hoaDon;
        TomTatSoCaiChungTu soCai = chungTuDaHinh.LayTomTatSoCai();

        // Assert — đối chiếu hằng số tính tay tuyệt đối (không chép công thức sản phẩm)
        Assert.Equal(2, hoaDon.ChiTiet.Count);
        Assert.Equal(845_000m, hoaDon.TamTinh);
        Assert.Equal(45_000m, hoaDon.SoTienGiam);
        Assert.Equal(800_000m, hoaDon.TongThanhToan);
        Assert.Equal(585_000m, hoaDon.TinhTongGiaVon());
        Assert.Equal(215_000m, hoaDon.TinhLoiNhuanGop());
        Assert.Equal(80, hoaDon.DiemTichLuyNhanDuoc);
        Assert.Equal(TrangThaiChungTu.HoanTat, hoaDon.TrangThai);

        // Kiểm chứng hợp đồng LSP qua lớp cha ChungTuCoSo (0 cast)
        Assert.Equal("HD", chungTuDaHinh.MaLoaiChungTu);
        Assert.Equal(800_000m, chungTuDaHinh.TinhTongTien());
        Assert.Equal(2, soCai.SoDongChiTiet);
        Assert.Equal(800_000m, soCai.TongTien);
        Assert.Equal(TrangThaiChungTu.HoanTat, soCai.TrangThai);
    }

    [Fact]
    public void UT12_HoaDon_ApDungSoTienGiam_TuChoiSoAmVaVuotTamTinh()
    {
        // Arrange — Tạm tính = 4 * 50,000 = 200,000 VNĐ
        var hoaDon = new HoaDon("HD-UT12-001", ThoiDiemBanGoc, idNguoiLap: 3);
        hoaDon.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 1, soLuong: 4, donGiaBanLichSu: 50_000m, giaVonLichSu: 30_000m, thoiDiemHienTai: ThoiDiemBanGoc);

        // Act & Assert — BVA dưới 0 (-1) bị chặn bằng NgoaiLeDuLieuKhongHopLe
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() => hoaDon.ApDungSoTienGiam(-1m, "NONE", ThoiDiemBanGoc));

        // Act & Assert — BVA vượt tạm tính (200,001 = TamTinh + 1) bị chặn bằng NgoaiLeQuyTacNghiepVu (BR08)
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => hoaDon.ApDungSoTienGiam(200_001m, "BULK_ORDER", ThoiDiemBanGoc));

        // Act & Assert — Biên trên hợp lệ (giảm tối đa bằng đúng tạm tính = 200,000) -> TongThanhToan = 0
        hoaDon.ApDungSoTienGiam(200_000m, "PROMO_FULL", ThoiDiemBanGoc);
        Assert.Equal(200_000m, hoaDon.SoTienGiam);
        Assert.Equal(0m, hoaDon.TongThanhToan);

        // Act & Assert — Biên dưới hợp lệ (giảm 0) -> TongThanhToan = 200,000
        hoaDon.ApDungSoTienGiam(0m, "NONE", ThoiDiemBanGoc);
        Assert.Equal(0m, hoaDon.SoTienGiam);
        Assert.Equal(200_000m, hoaDon.TongThanhToan);
    }

    [Fact]
    public void UT13_HoaDon_Huy_KhiDaHuyRoi_NemNgoaiLeChuyenTrangThai()
    {
        // Arrange
        var hoaDon = new HoaDon("HD-UT13-001", ThoiDiemBanGoc, idNguoiLap: 3);
        hoaDon.ThemDongChiTiet(idThuoc: 2, idLoThuoc: 2, soLuong: 2, donGiaBanLichSu: 32_000m, giaVonLichSu: 21_000m, thoiDiemHienTai: ThoiDiemBanGoc);
        hoaDon.HoanTat(diemThuong: 0, thoiDiemHienTai: ThoiDiemBanGoc);

        DateTime thoiDiemHuyLanDau = ThoiDiemBanGoc.AddHours(2);
        hoaDon.Huy(VaiTroNguoiDung.QuanTriVien, idNguoiThucHien: 1, thoiDiemHuy: thoiDiemHuyLanDau, lyDo: "Khách yêu cầu hủy trong ngày");

        // Act & Assert — State Guard BR09 cấm hủy lần thứ hai
        NgoaiLeChuyenTrangThaiKhongHopLe ngoaiLe = Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() =>
            hoaDon.Huy(VaiTroNguoiDung.QuanTriVien, idNguoiThucHien: 1, thoiDiemHuy: thoiDiemHuyLanDau.AddMinutes(5), lyDo: "Hủy lặp lần 2"));

        Assert.Equal("DaHuy", ngoaiLe.TrangThaiHienTai);
        Assert.Equal(TrangThaiChungTu.DaHuy, hoaDon.TrangThai);
        Assert.Equal("Khách yêu cầu hủy trong ngày", hoaDon.LyDoHuy);
    }

    [Fact]
    public void UT14_HoaDon_Huy_ThucThiBien24GioVaVaiTroQuanTriVien()
    {
        // Arrange — 3 hóa đơn HoanTat giống hệt nhau để test độc lập các giá trị biên 24h01p vs 24h00p & 23h59p
        var hoaDonQuaHan = TaoHoaDonHoanTat("HD-UT14-OVERDUE", ThoiDiemBanGoc);
        var hoaDonDungBien24h = TaoHoaDonHoanTat("HD-UT14-EXACT24H", ThoiDiemBanGoc);
        var hoaDonTrongHan = TaoHoaDonHoanTat("HD-UT14-23H59", ThoiDiemBanGoc);

        // Act & Assert 1 — DuocSi không được hủy hóa đơn HoanTat (dù chỉ sau 1 giờ)
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            hoaDonQuaHan.Huy(VaiTroNguoiDung.DuocSi, idNguoiThucHien: 3, thoiDiemHuy: ThoiDiemBanGoc.AddHours(1), lyDo: "DS tự hủy"));
        Assert.Equal(TrangThaiChungTu.HoanTat, hoaDonQuaHan.TrangThai);

        // Act & Assert 2 — BVA quá hạn 1 phút (24 giờ 01 phút) -> chặn bằng NgoaiLeQuyTacNghiepVu (BR09)
        DateTime thoiDiemQuaHan = ThoiDiemBanGoc.AddHours(24).AddMinutes(1);
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            hoaDonQuaHan.Huy(VaiTroNguoiDung.QuanTriVien, idNguoiThucHien: 1, thoiDiemHuy: thoiDiemQuaHan, lyDo: "Quá hạn 24h01p"));
        Assert.Equal(TrangThaiChungTu.HoanTat, hoaDonQuaHan.TrangThai);

        // Act & Assert 3 — BVA sát biên trong hạn (23 giờ 59 phút) -> cho phép QuanTriVien hủy
        DateTime thoiDiemTrongHan = ThoiDiemBanGoc.AddHours(23).AddMinutes(59);
        hoaDonTrongHan.Huy(VaiTroNguoiDung.QuanTriVien, idNguoiThucHien: 1, thoiDiemHuy: thoiDiemTrongHan, lyDo: "Hủy ở 23h59p");
        Assert.Equal(TrangThaiChungTu.DaHuy, hoaDonTrongHan.TrangThai);
        Assert.Equal(1, hoaDonTrongHan.IdNguoiHuy);
        Assert.Equal(thoiDiemTrongHan, hoaDonTrongHan.ThoiDiemHuy);

        // Act & Assert 4 — BVA đúng mốc 24 giờ 00 phút -> vẫn hợp lệ
        DateTime thoiDiemDungBien = ThoiDiemBanGoc.AddHours(24);
        hoaDonDungBien24h.Huy(VaiTroNguoiDung.QuanTriVien, idNguoiThucHien: 1, thoiDiemHuy: thoiDiemDungBien, lyDo: "Hủy đúng mốc 24h00p");
        Assert.Equal(TrangThaiChungTu.DaHuy, hoaDonDungBien24h.TrangThai);
    }

    private static HoaDon TaoHoaDonHoanTat(string maHoaDon, DateTime ngayBan)
    {
        var hoaDon = new HoaDon(maHoaDon, ngayBan, idNguoiLap: 3, idKhachHang: 2);
        hoaDon.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 1, soLuong: 4, donGiaBanLichSu: 25_000m, giaVonLichSu: 15_000m, thoiDiemHienTai: ngayBan);
        hoaDon.HoanTat(diemThuong: 10, thoiDiemHienTai: ngayBan);
        return hoaDon;
    }
}
