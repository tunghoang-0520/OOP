using Moq;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests AAA cho KhachHang (UT17: BR10 biên thăng hạng 99→100)
/// và GoF Strategy IChienLuocGiamGiaStrategy + BoChonChienLuocGiamGia (UT18: độ chính xác decimal &amp; biên 999,999 vs 1,000,000).
/// </summary>
public sealed class KiemThuKhachHangVaChienLuocGiamGia
{
    [Fact]
    public void UT17_KhachHang_DiemVaBienHangThanhVien_ThucThiBR10()
    {
        // Arrange — Khách hàng ở đúng biên dưới 99 điểm (CoBan)
        var khachHang = new KhachHang(
            maKhachHang: "KH-UT17",
            hoTen: "Phạm Hoàng Dũng",
            soDienThoai: "0912345678",
            diemTichLuy: 99,
            id: 4);

        // Act & Assert 1 — BVA số tiền < 10,000đ (9,999đ -> 0 điểm) vẫn giữ 99 điểm CoBan
        int diemCongKhong = khachHang.TichDiem(9_999m);
        Assert.Equal(0, diemCongKhong);
        Assert.Equal(99, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.CoBan, khachHang.HangKhachHang);

        // Act & Assert 2 — BVA biên 99 → 100 điểm (thanh toán 10,000đ -> +1 điểm) tự động thăng hạng Bac
        int diemCongMot = khachHang.TichDiem(10_000m);
        Assert.Equal(1, diemCongMot);
        Assert.Equal(100, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khachHang.HangKhachHang);

        // Act & Assert 3 — BVA thăng hạng Vang (500) và VIP (1000)
        khachHang.TichDiem(4_000_000m); // +400 -> 500
        Assert.Equal(500, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.Vang, khachHang.HangKhachHang);

        khachHang.TichDiem(5_000_000m); // +500 -> 1000
        Assert.Equal(1000, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.VIP, khachHang.HangKhachHang);

        // Act & Assert 4 — Trừ 1 điểm khi hủy đơn (1000 -> 999 hạ xuống Vang) và trừ vượt điểm hiện có không bao giờ âm
        int diemTruMot = khachHang.TruDiem(1);
        Assert.Equal(1, diemTruMot);
        Assert.Equal(999, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.Vang, khachHang.HangKhachHang);

        int diemTruConLai = khachHang.TruDiem(5_000);
        Assert.Equal(999, diemTruConLai);
        Assert.Equal(0, khachHang.DiemTichLuy);
        Assert.Equal(HangKhachHang.CoBan, khachHang.HangKhachHang);
    }

    [Fact]
    public void UT18_CacChienLuocGiamGia_TinhChinhXacDecimalVaCacBien()
    {
        // Arrange
        var khongGiam = new KhongGiamGiaStrategy();
        var giamTheoHang = new GiamGiaHangThanhVienStrategy();
        var giamDonLon = new GiamGiaDonLonStrategy();
        var boChon = new BoChonChienLuocGiamGia([khongGiam, giamTheoHang, giamDonLon]);

        var khachCoBan = new KhachHang("KH-STD", "KH CoBan", diemTichLuy: 50);
        var khachBac = new KhachHang("KH-SLV", "KH Bac", diemTichLuy: 100);
        var khachVang = new KhachHang("KH-GLD", "KH Vang", diemTichLuy: 500);
        var khachVip = new KhachHang("KH-VIP", "KH VIP", diemTichLuy: 1000);

        var hoaDonGiua = TaoHoaDonNhapVoiTamTinh("HD-UT18-MID", 333_350m);
        var hoaDonVang = TaoHoaDonNhapVoiTamTinh("HD-UT18-GLD", 440_000m);
        var hoaDonVip = TaoHoaDonNhapVoiTamTinh("HD-UT18-VIP", 1_290_000m);
        var hoaDonDuoiDonLon = TaoHoaDonNhapVoiTamTinh("HD-UT18-999999", 999_999m);
        var hoaDonDungDonLon = TaoHoaDonNhapVoiTamTinh("HD-UT18-1M", 1_000_000m);
        var hoaDonVuotTran = TaoHoaDonNhapVoiTamTinh("HD-UT18-5M", 5_000_000m);

        // Act & Assert 1 — KhongGiamGiaStrategy
        Assert.Equal(0m, khongGiam.TinhGiamGia(hoaDonVip, khachVip));

        // Act & Assert 2 — GiamGiaHangThanhVienStrategy (làm tròn decimal chuẩn MidpointRounding.AwayFromZero)
        // 333,350 * 3% = 10,000.5 -> AwayFromZero = 10,001 VNĐ
        Assert.Equal(0m, giamTheoHang.TinhGiamGia(hoaDonGiua, khachHang: null));
        Assert.Equal(0m, giamTheoHang.TinhGiamGia(hoaDonGiua, khachCoBan));
        Assert.Equal(10_001m, giamTheoHang.TinhGiamGia(hoaDonGiua, khachBac));
        Assert.Equal(22_000m, giamTheoHang.TinhGiamGia(hoaDonVang, khachVang));      // 440,000 * 5% = 22,000
        Assert.Equal(103_200m, giamTheoHang.TinhGiamGia(hoaDonVip, khachVip));      // 1,290,000 * 8% = 103,200

        // Act & Assert 3 — GiamGiaDonLonStrategy BVA: 999,999 -> 0; 1,000,000 -> 50,000; 5,000,000 (250k) -> trần 200,000
        Assert.Equal(0m, giamDonLon.TinhGiamGia(hoaDonDuoiDonLon, null));
        Assert.Equal(50_000m, giamDonLon.TinhGiamGia(hoaDonDungDonLon, null));
        Assert.Equal(200_000m, giamDonLon.TinhGiamGia(hoaDonVuotTran, null));

        // Act & Assert 4 — BoChonChienLuocGiamGia (OCP dynamic lookup)
        Assert.Equal(3, boChon.LayTatCaChienLuoc().Count);
        Assert.Same(khongGiam, boChon.ChonChienLuoc(null));
        Assert.Same(giamTheoHang, boChon.ChonChienLuoc("member_tier"));
        Assert.Same(giamDonLon, boChon.ChonChienLuoc("BULK_ORDER"));
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() => boChon.ChonChienLuoc("UNKNOWN_CODE"));
    }

    [Fact]
    public void DichVuKhachHang_LayTheoSoDienThoaiVaTaoNhanh_HoatDongVaChanTrungSoDienThoai()
    {
        // Arrange
        var nguCanh = new Mock<INguoiDungHienTai>();
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.DaDangNhap).Returns(true);
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.IdNguoiDung).Returns(1);
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.VaiTro).Returns(VaiTroNguoiDung.DuocSi);

        var khachHienCo = new KhachHang("KH001", "Nguyễn Văn A", soDienThoai: "0911222333", id: 10);
        var khoKhachHang = new Mock<IKhoKhachHang>();
        khoKhachHang.Setup(kho => kho.LayTheoSoDienThoai("0911222333", null)).Returns(khachHienCo);
        khoKhachHang.Setup(kho => kho.LayTheoSoDienThoai("0988777666", null)).Returns((KhachHang?)null);
        khoKhachHang.Setup(kho => kho.LayTheoMa(It.IsAny<string>(), null)).Returns((KhachHang?)null);
        khoKhachHang.Setup(kho => kho.ThemMoi(It.IsAny<KhachHang>(), null)).Returns(11);

        var dichVu = new DichVuKhachHang(khoKhachHang.Object, nguCanh.Object);

        // Act & Assert 1: LayTheoSoDienThoai tìm thấy khách hiện có
        KhachHang? timThay = dichVu.LayTheoSoDienThoai(" 0911222333 ");
        Assert.NotNull(timThay);
        Assert.Equal(10, timThay.Id);

        // Act & Assert 2: TaoNhanhTheoSoDienThoai tạo khách hàng mới
        KhachHang khachMoi = dichVu.TaoNhanhTheoSoDienThoai("0988777666", "Trần Thị B");
        Assert.Equal("0988777666", khachMoi.SoDienThoai);
        Assert.Equal("Trần Thị B", khachMoi.HoTen);
        Assert.StartsWith("KH", khachMoi.MaKhachHang);
        khoKhachHang.Verify(kho => kho.ThemMoi(It.IsAny<KhachHang>(), null), Times.Once);

        // Act & Assert 3: TaoNhanhTheoSoDienThoai chặn trùng số điện thoại
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => dichVu.TaoNhanhTheoSoDienThoai("0911222333", "Khách trùng"));
    }

    [Fact]
    public void DichVuKhachHang_CapNhatKhachHang_GiuNguyenTruongKhongTruyenVaCapNhatHoacXoaDiUng()
    {
        // Arrange
        var nguCanh = new Mock<INguoiDungHienTai>();
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.DaDangNhap).Returns(true);
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.IdNguoiDung).Returns(1);
        nguCanh.SetupGet(nguCanhGia => nguCanhGia.VaiTro).Returns(VaiTroNguoiDung.DuocSi);

        var ngaySinh = new DateTime(1990, 5, 15);
        var khachHang = new KhachHang(
            maKhachHang: "KH-PRESERVE",
            hoTen: "Nguyễn Văn Cũ",
            soDienThoai: "0901112223",
            diemTichLuy: 250,
            dangHoatDong: true,
            ngayTao: new DateTime(2026, 1, 1),
            ngaySinh: ngaySinh,
            gioiTinh: 1,
            diaChi: "123 Lê Lợi, Q.1",
            soCccd: "079090001234",
            soTheBhyt: "DN4790123456789",
            ghiChuDiUng: "Dị ứng Penicillin",
            id: 42);

        var khoKhachHang = new Mock<IKhoKhachHang>();
        khoKhachHang.Setup(kho => kho.LayTheoId(42, null)).Returns(khachHang);

        var dichVu = new DichVuKhachHang(khoKhachHang.Object, nguCanh.Object);

        // Act 1 — Cập nhật chỉ Họ tên, SĐT và Tiền sử dị ứng (các trường còn lại null)
        KhachHang daCapNhat = dichVu.CapNhatKhachHang(
            idKhachHang: 42,
            hoTen: "Nguyễn Văn Mới",
            soDienThoai: "0909998887",
            ghiChuDiUng: "  Dị ứng Aspirin  ");

        // Assert 1 — Giữ nguyên CCCD, BHYT, địa chỉ
        Assert.Equal("Nguyễn Văn Mới", daCapNhat.HoTen);
        Assert.Equal("0909998887", daCapNhat.SoDienThoai);
        Assert.Equal("Dị ứng Aspirin", daCapNhat.GhiChuDiUng);
        Assert.Equal(ngaySinh, daCapNhat.NgaySinh);
        Assert.Equal((byte)1, daCapNhat.GioiTinh);
        Assert.Equal("123 Lê Lợi, Q.1", daCapNhat.DiaChi);
        Assert.Equal("079090001234", daCapNhat.SoCccd);
        Assert.Equal("DN4790123456789", daCapNhat.SoTheBhyt);

        // Act 2 — Xóa trắng tiền sử dị ứng bằng chuỗi rỗng
        KhachHang daXoaDiUng = dichVu.CapNhatKhachHang(
            idKhachHang: 42,
            hoTen: "Nguyễn Văn Mới",
            soDienThoai: "0909998887",
            ghiChuDiUng: "");

        // Assert 2 — GhiChuDiUng về null, các trường hành chính vẫn được bảo toàn
        Assert.Null(daXoaDiUng.GhiChuDiUng);
        Assert.Equal("123 Lê Lợi, Q.1", daXoaDiUng.DiaChi);
        Assert.Equal("079090001234", daXoaDiUng.SoCccd);
        Assert.Equal("DN4790123456789", daXoaDiUng.SoTheBhyt);
        khoKhachHang.Verify(kho => kho.CapNhat(khachHang, null), Times.Exactly(2));
    }

    private static HoaDon TaoHoaDonNhapVoiTamTinh(string maHoaDon, decimal tamTinh)
    {
        var ngayBan = new DateTime(2026, 11, 20, 11, 0, 0);
        var hoaDon = new HoaDon(maHoaDon, ngayBan, idNguoiLap: 3);
        hoaDon.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 1, soLuong: 1, donGiaBanLichSu: tamTinh, giaVonLichSu: 0m, thoiDiemHienTai: ngayBan);
        return hoaDon;
    }
}
