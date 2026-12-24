using Moq;
using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Danh mục Khuyến mãi (BFD 2.4 &amp; 4.2, BR14):
/// - UT29: BVA biên ngày bắt đầu/kết thúc, tỷ lệ % (0 / 100 / 101), trần GiamToiDa, DonHangToiThieu,
///         làm tròn decimal AwayFromZero và GiamGiaKhuyenMaiStrategy + BoChonChienLuocGiamGia.
/// - UT30: RBAC tầng Service (chặn DuocSi &amp; ThuKho tạo/sửa/khóa CTKM; cho phép tra cứu)
///         và ThanhToanFacade chặn CTKM hết hạn / bị khóa (BR14) trước khi mở Transaction.
/// </summary>
public sealed class KiemThuKhuyenMai
{
    [Fact]
    public void UT29_KhuyenMai_ThucThiCacBienBR14NgayPhanTramTranVaChienLuocDanhMuc()
    {
        // Arrange — Kiểm tra các biên không hợp lệ của BR14 khi khởi tạo
        var ngayBatDau = new DateTime(2026, 11, 1);
        var ngayKetThuc = new DateTime(2026, 11, 30);

        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => new KhuyenMai(
            "KM-BAD-DATE", "Sai ngày", LoaiGiamGiaKhuyenMai.PhanTram, 10m, null, 0m,
            ngayBatDau: new DateTime(2026, 11, 10), ngayKetThuc: new DateTime(2026, 11, 9)));

        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() => new KhuyenMai(
            "KM-PCT-0", "Tỷ lệ 0%", LoaiGiamGiaKhuyenMai.PhanTram, 0m, null, 0m, ngayBatDau, ngayKetThuc));

        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => new KhuyenMai(
            "KM-PCT-101", "Tỷ lệ 101%", LoaiGiamGiaKhuyenMai.PhanTram, 101m, null, 0m, ngayBatDau, ngayKetThuc));

        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() => new KhuyenMai(
            "KM-BAD-CAP", "Trần 0", LoaiGiamGiaKhuyenMai.PhanTram, 10m, giamToiDa: 0m, 0m, ngayBatDau, ngayKetThuc));

        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() => new KhuyenMai(
            "KM-BAD-MIN", "Đơn tối thiểu âm", LoaiGiamGiaKhuyenMai.SoTienCoDinh, 20_000m, null, donHangToiThieu: -1m, ngayBatDau, ngayKetThuc));

        // Biên hợp lệ 100%
        var giamTronTram = new KhuyenMai(
            "KM-PCT-100", "Biên 100%", LoaiGiamGiaKhuyenMai.PhanTram, 100m, giamToiDa: 50_000m, donHangToiThieu: 0m, ngayBatDau, ngayKetThuc);
        Assert.Equal(50_000m, giamTronTram.TinhSoTienGiam(ngayBatDau, 80_000m));

        // Arrange — CTKM giảm % (15%, tối đa 120,000đ, đơn >= 200,000đ) và CTKM giảm cố định (50,000đ, đơn >= 30,000đ)
        var kmPhanTram = new KhuyenMai(
            maKhuyenMai: "KM-THANG11-15",
            tenChuongTrinh: "Ưu đãi tháng 11 (-15%)",
            loaiGiamGia: LoaiGiamGiaKhuyenMai.PhanTram,
            giaTriGiam: 15m,
            giamToiDa: 120_000m,
            donHangToiThieu: 200_000m,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            dangHoatDong: true,
            id: 1);

        var kmCoDinh = new KhuyenMai(
            maKhuyenMai: "KM-GIAM50K",
            tenChuongTrinh: "Giảm thẳng 50.000đ",
            loaiGiamGia: LoaiGiamGiaKhuyenMai.SoTienCoDinh,
            giaTriGiam: 50_000m,
            giamToiDa: null,
            donHangToiThieu: 30_000m,
            ngayBatDau: ngayBatDau,
            ngayKetThuc: ngayKetThuc,
            dangHoatDong: true,
            id: 2);

        // Act & Assert 1 — BVA biên ngày bắt đầu / kết thúc
        Assert.False(kmPhanTram.CoHieuLucNgay(new DateTime(2026, 10, 31)));
        Assert.Equal(0m, kmPhanTram.TinhSoTienGiam(new DateTime(2026, 10, 31), 500_000m));

        Assert.True(kmPhanTram.CoHieuLucNgay(new DateTime(2026, 11, 1)));
        Assert.True(kmPhanTram.CoHieuLucNgay(new DateTime(2026, 11, 30)));

        Assert.False(kmPhanTram.CoHieuLucNgay(new DateTime(2026, 12, 1)));
        Assert.Equal(0m, kmPhanTram.TinhSoTienGiam(new DateTime(2026, 12, 1), 500_000m));

        // Act & Assert 2 — BVA DonHangToiThieu, làm tròn decimal AwayFromZero & trần GiamToiDa
        Assert.Equal(0m, kmPhanTram.TinhSoTienGiam(ngayBatDau, 199_999m));      // dưới ngưỡng 200k
        Assert.Equal(30_000m, kmPhanTram.TinhSoTienGiam(ngayBatDau, 200_000m)); // 200,000 * 15% = 30,000
        Assert.Equal(30_002m, kmPhanTram.TinhSoTienGiam(ngayBatDau, 200_010m)); // 200,010 * 15% = 30,001.5 -> 30,002
        Assert.Equal(120_000m, kmPhanTram.TinhSoTienGiam(ngayKetThuc, 1_000_000m)); // 150,000 -> trần 120,000

        // Act & Assert 3 — SoTienCoDinh không vượt quá TamTinh
        Assert.Equal(0m, kmCoDinh.TinhSoTienGiam(ngayBatDau, 29_999m));
        Assert.Equal(40_000m, kmCoDinh.TinhSoTienGiam(ngayBatDau, 40_000m)); // không vượt 40,000đ
        Assert.Equal(50_000m, kmCoDinh.TinhSoTienGiam(ngayBatDau, 500_000m));

        // Act & Assert 4 — GiamGiaKhuyenMaiStrategy & BoChonChienLuocGiamGia (song song 3 Strategy OCP)
        var khoKmGia = new Mock<IKhoKhuyenMai>(MockBehavior.Strict);
        khoKmGia.Setup(kho => kho.TimKiem(null, null, true, new DateTime(2026, 11, 15), null))
            .Returns([kmPhanTram, kmCoDinh]);
        khoKmGia.Setup(kho => kho.LayTheoMa("KM-THANG11-15", null)).Returns(kmPhanTram);

        var boChon = new BoChonChienLuocGiamGia(
        [
            new KhongGiamGiaStrategy(),
            new GiamGiaHangThanhVienStrategy(),
            new GiamGiaDonLonStrategy()
        ], khoKmGia.Object);

        Assert.Equal(3, boChon.LayTatCaChienLuoc().Count);
        Assert.Equal(5, boChon.LayTatCaChienLuocKemKhuyenMai(new DateTime(2026, 11, 15)).Count);

        IChienLuocGiamGiaStrategy chienLuocCoTienTo = boChon.ChonChienLuoc("KM:KM-THANG11-15");
        IChienLuocGiamGiaStrategy chienLuocTho = boChon.ChonChienLuoc("KM-THANG11-15");
        Assert.IsType<GiamGiaKhuyenMaiStrategy>(chienLuocCoTienTo);
        Assert.Equal("KM:KM-THANG11-15", chienLuocCoTienTo.Ma);
        Assert.Equal("KM:KM-THANG11-15", chienLuocTho.Ma);

        var hoaDonNhap = new HoaDon("HD-UT29", new DateTime(2026, 11, 15, 10, 0, 0), idNguoiLap: 3);
        hoaDonNhap.ThemDongChiTiet(idThuoc: 1, idLoThuoc: 1, soLuong: 1, donGiaBanLichSu: 500_000m, giaVonLichSu: 300_000m);
        Assert.Equal(75_000m, chienLuocCoTienTo.TinhGiamGia(hoaDonNhap, khachHang: null));
    }

    [Fact]
    public void UT30_DichVuKhuyenMai_VaThanhToanFacade_ThucThiRbacVaHieuLucBR14()
    {
        // Arrange 1 — RBAC trên DichVuKhuyenMai: DuocSi & ThuKho bị chặn Tao/CapNhat/Khoa
        var khoKmGia = new Mock<IKhoKhuyenMai>(MockBehavior.Strict);
        var nguCanhDuocSi = new NguCanhNguoiDungHienTai();
        nguCanhDuocSi.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi);

        var nguCanhThuKho = new NguCanhNguoiDungHienTai();
        nguCanhThuKho.DatNguoiDungHienTai(2, "kho01", "Dược sĩ Kho", VaiTroNguoiDung.ThuKho);

        var nguCanhAdmin = new NguCanhNguoiDungHienTai();
        nguCanhAdmin.DatNguoiDungHienTai(1, "admin", "Chủ nhà thuốc", VaiTroNguoiDung.QuanTriVien);

        var dichVuDuocSi = new DichVuKhuyenMai(khoKmGia.Object, nguCanhDuocSi);
        var dichVuThuKho = new DichVuKhuyenMai(khoKmGia.Object, nguCanhThuKho);
        var dichVuAdmin = new DichVuKhuyenMai(khoKmGia.Object, nguCanhAdmin);

        var ngayBatDau = new DateTime(2026, 11, 1);
        var ngayKetThuc = new DateTime(2026, 12, 31);

        // Act & Assert 1 — Chặn DuocSi & ThuKho ghi dữ liệu
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuDuocSi.TaoKhuyenMai("KM-NEW", "Test", LoaiGiamGiaKhuyenMai.PhanTram, 10m, 100_000m, 0m, ngayBatDau, ngayKetThuc));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuDuocSi.CapNhatKhuyenMai(1, "Test", LoaiGiamGiaKhuyenMai.PhanTram, 10m, 100_000m, 0m, ngayBatDau, ngayKetThuc));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuDuocSi.DatTrangThaiHoatDong(1, false));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuThuKho.TaoKhuyenMai("KM-NEW", "Test", LoaiGiamGiaKhuyenMai.PhanTram, 10m, 100_000m, 0m, ngayBatDau, ngayKetThuc));

        khoKmGia.Verify(kho => kho.ThemMoi(It.IsAny<KhuyenMai>(), It.IsAny<IDonViCongViec?>()), Times.Never);
        khoKmGia.Verify(kho => kho.CapNhat(It.IsAny<KhuyenMai>(), It.IsAny<IDonViCongViec?>()), Times.Never);

        // Act & Assert 2 — DuocSi được phép tra cứu CTKM hiệu lực
        var kmHieuLuc = new KhuyenMai("KM-ACT", "Đang chạy", LoaiGiamGiaKhuyenMai.SoTienCoDinh, 30_000m, null, 200_000m, ngayBatDau, ngayKetThuc, dangHoatDong: true, id: 1);
        khoKmGia.Setup(kho => kho.TimKiem(null, null, true, new DateTime(2026, 11, 20), null)).Returns([kmHieuLuc]);
        IReadOnlyList<KhuyenMai> danhSachHienThi = dichVuDuocSi.LayKhuyenMaiHieuLuc(new DateTime(2026, 11, 20));
        Assert.Single(danhSachHienThi);
        Assert.Equal("KM-ACT", danhSachHienThi[0].MaKhuyenMai);

        // Act & Assert 3 — QuanTriVien tạo thành công & chặn trùng mã
        khoKmGia.Setup(kho => kho.LayTheoMa("KM-WINTER", null)).Returns((KhuyenMai?)null);
        khoKmGia.Setup(kho => kho.ThemMoi(It.IsAny<KhuyenMai>(), null)).Callback<KhuyenMai, IDonViCongViec?>((km, _) => km.GanId(10)).Returns(10);

        KhuyenMai kmMoi = dichVuAdmin.TaoKhuyenMai("km-winter", "Khuyến mãi đông", LoaiGiamGiaKhuyenMai.PhanTram, 12m, 100_000m, 150_000m, ngayBatDau, ngayKetThuc);
        Assert.Equal(10, kmMoi.Id);
        Assert.Equal("KM-WINTER", kmMoi.MaKhuyenMai);

        khoKmGia.Setup(kho => kho.LayTheoMa("KM-ACT", null)).Returns(kmHieuLuc);
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            dichVuAdmin.TaoKhuyenMai("KM-ACT", "Trùng mã", LoaiGiamGiaKhuyenMai.PhanTram, 10m, null, 0m, ngayBatDau, ngayKetThuc));

        // Arrange & Act 4 — ThanhToanFacade chặn CTKM đã hết hạn / bị khóa (BR14) trước khi mở Transaction
        var kmHetHan = new KhuyenMai(
            "KM-EXPIRED", "Hết hạn tháng 9", LoaiGiamGiaKhuyenMai.PhanTram, 15m, 150_000m, 100_000m,
            new DateTime(2026, 9, 1), new DateTime(2026, 9, 30), dangHoatDong: true, id: 3);

        var khoKmFacade = new Mock<IKhoKhuyenMai>(MockBehavior.Strict);
        khoKmFacade.Setup(kho => kho.LayTheoMa("KM-EXPIRED", null)).Returns(kmHetHan);

        var boChon = new BoChonChienLuocGiamGia([new KhongGiamGiaStrategy()], khoKmFacade.Object);
        var dichVuKhoGia = new Mock<IDichVuKho>(MockBehavior.Strict);
        var truyVanKhoGia = new Mock<IDichVuTruyVanKho>(MockBehavior.Strict);
        var khoHoaDonGia = new Mock<IKhoHoaDon>(MockBehavior.Strict);
        var khoKhachHangGia = new Mock<IKhoKhachHang>(MockBehavior.Strict);
        var donViCongViecGia = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);

        var thanhToanFacade = new ThanhToanFacade(
            dichVuKhoGia.Object,
            truyVanKhoGia.Object,
            khoHoaDonGia.Object,
            khoKhachHangGia.Object,
            boChon,
            donViCongViecGia.Object,
            trucSuKienGia.Object,
            nguCanhDuocSi);

        var yeuCauBan = new YeuCauHoanTatBanHang(
            MaHoaDon: "HD-UT30-EXP",
            DanhSachMatHang: [new YeuCauDongBanHang(1, 2)],
            MaChienLuocGiamGia: "KM:KM-EXPIRED",
            NgayBan: new DateTime(2026, 11, 25, 9, 30, 0));

        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => thanhToanFacade.HoanTatBanHang(yeuCauBan));
        Assert.Contains("BR14", ngoaiLe.Message, StringComparison.OrdinalIgnoreCase);
        donViCongViecGia.Verify(donVi => donVi.BatDauGiaoDich(), Times.Never);
        dichVuKhoGia.Verify(
            dichVuKho => dichVuKho.PhanBoVaTruKhoFefo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<IDonViCongViec>()),
            Times.Never);
    }
}
