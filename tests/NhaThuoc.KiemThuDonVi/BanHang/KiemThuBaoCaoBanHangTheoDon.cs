using Moq;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Bộ Unit Tests kiểm chứng Báo cáo Đơn thuốc (BC04) trên DichVuBaoCaoTongHop:
/// kiểm tra biên ngày, bộ lọc rxFilter (RX / OTC / ALL), RBAC và xuất YeuCauXuatBaoCao.
/// </summary>
public sealed class KiemThuBaoCaoBanHangTheoDon
{
    private static NguCanhNguoiDungHienTai TaoNguCanhNguoiDung(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro)
    {
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(idNguoiDung, tenDangNhap, hoTen, vaiTro);
        return nguCanh;
    }

    private static KetQuaBaoCaoDonThuoc TaoKetQuaRong(DateTime tuNgay, DateTime denNgay, string cheDoLoc)
        => new(
            TuNgay: tuNgay,
            DenNgay: denNgay,
            CheDoLoc: cheDoLoc,
            TongSoHoaDon: 0,
            SoHoaDonKeDon: 0,
            SoHoaDonChiOtc: 0,
            TongSoLuongThuocKeDon: 0,
            DoanhThuThuocKeDon: 0m,
            DoanhThuThuocOtc: 0m,
            TyTrongDoanhThuRxPhanTram: 0m,
            ChiTiet: []);

    [Fact]
    public void LayBaoCaoDonThuoc_KhoangNgayKhongHopLe_NemNgoaiLeDuLieu()
    {
        // Arrange
        var khoBaoCaoGia = new Mock<IKhoBaoCaoTongHop>(MockBehavior.Strict);
        var dichVu = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(1, "admin", "Chủ nhà thuốc", VaiTroNguoiDung.QuanTriVien));

        var tuNgay = new DateTime(2026, 12, 2);
        var denNgay = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVu.LayBaoCaoDonThuoc(tuNgay, denNgay, "RX"));

        khoBaoCaoGia.Verify(
            kho => kho.LayBaoCaoDonThuoc(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IDonViCongViec?>()),
            Times.Never);
    }

    [Fact]
    public void LayBaoCaoDonThuoc_BoLocRxKhongHopLe_NemNgoaiLeDuLieu()
    {
        // Arrange
        var khoBaoCaoGia = new Mock<IKhoBaoCaoTongHop>(MockBehavior.Strict);
        var dichVu = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(1, "admin", "Chủ nhà thuốc", VaiTroNguoiDung.QuanTriVien));

        var tuNgay = new DateTime(2026, 9, 1);
        var denNgay = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVu.LayBaoCaoDonThuoc(tuNgay, denNgay, "INVALID"));

        khoBaoCaoGia.Verify(
            kho => kho.LayBaoCaoDonThuoc(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IDonViCongViec?>()),
            Times.Never);
    }

    [Fact]
    public void LayBaoCaoDonThuoc_ChuanHoaBoLocVaChoPhepQuanTriVienVaDuocSi()
    {
        // Arrange
        var tuNgay = new DateTime(2026, 9, 1);
        var denNgay = new DateTime(2026, 12, 1);

        var khoBaoCaoGia = new Mock<IKhoBaoCaoTongHop>(MockBehavior.Strict);
        khoBaoCaoGia.Setup(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "RX", null, null))
            .Returns(TaoKetQuaRong(tuNgay, denNgay, "RX"));
        khoBaoCaoGia.Setup(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "ALL", "amox", null))
            .Returns(TaoKetQuaRong(tuNgay, denNgay, "ALL"));
        khoBaoCaoGia.Setup(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "OTC", null, null))
            .Returns(TaoKetQuaRong(tuNgay, denNgay, "OTC"));

        var dichVuAdmin = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(1, "admin", "Chủ nhà thuốc", VaiTroNguoiDung.QuanTriVien));
        var dichVuDuocSi = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi));

        // Act
        KetQuaBaoCaoDonThuoc adminLowerRx = dichVuAdmin.LayBaoCaoDonThuoc(tuNgay, denNgay, "rx");
        KetQuaBaoCaoDonThuoc adminNullFilter = dichVuAdmin.LayBaoCaoDonThuoc(tuNgay, denNgay, null);
        KetQuaBaoCaoDonThuoc duocSiAll = dichVuDuocSi.LayBaoCaoDonThuoc(tuNgay, denNgay, "all", "amox");
        KetQuaBaoCaoDonThuoc duocSiOtc = dichVuDuocSi.LayBaoCaoDonThuoc(tuNgay, denNgay, "otc");

        // Assert
        Assert.Equal("RX", adminLowerRx.CheDoLoc);
        Assert.Equal("RX", adminNullFilter.CheDoLoc);
        Assert.Equal("ALL", duocSiAll.CheDoLoc);
        Assert.Equal("OTC", duocSiOtc.CheDoLoc);

        khoBaoCaoGia.Verify(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "RX", null, null), Times.Exactly(2));
        khoBaoCaoGia.Verify(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "ALL", "amox", null), Times.Once);
        khoBaoCaoGia.Verify(kho => kho.LayBaoCaoDonThuoc(tuNgay, denNgay, "OTC", null, null), Times.Once);
    }

    [Fact]
    public void LayBaoCaoDonThuoc_ThuKho_NemNgoaiLeKhongCoQuyen()
    {
        // Arrange
        var khoBaoCaoGia = new Mock<IKhoBaoCaoTongHop>(MockBehavior.Strict);
        var dichVuThuKho = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(2, "kho01", "Dược sĩ Kho", VaiTroNguoiDung.ThuKho));

        var tuNgay = new DateTime(2026, 9, 1);
        var denNgay = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuThuKho.LayBaoCaoDonThuoc(tuNgay, denNgay, "RX"));

        khoBaoCaoGia.Verify(
            kho => kho.LayBaoCaoDonThuoc(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IDonViCongViec?>()),
            Times.Never);
    }

    [Fact]
    public void TaoYeuCauXuatBc04_TraVeDungTieuDeCotDongVaTongHop()
    {
        // Arrange
        var khoBaoCaoGia = new Mock<IKhoBaoCaoTongHop>(MockBehavior.Strict);
        var dichVu = new DichVuBaoCaoTongHop(
            khoBaoCaoGia.Object,
            TaoNguCanhNguoiDung(3, "banhang01", "Dược sĩ An", VaiTroNguoiDung.DuocSi));

        var baoCao = new KetQuaBaoCaoDonThuoc(
            TuNgay: new DateTime(2026, 9, 1),
            DenNgay: new DateTime(2026, 12, 1),
            CheDoLoc: "ALL",
            TongSoHoaDon: 7,
            SoHoaDonKeDon: 1,
            SoHoaDonChiOtc: 6,
            TongSoLuongThuocKeDon: 3,
            DoanhThuThuocKeDon: 195_000m,
            DoanhThuThuocOtc: 1_225_000m,
            TyTrongDoanhThuRxPhanTram: 13.73m,
            ChiTiet:
            [
                new DongBaoCaoDonThuoc(
                    IdHoaDon: 1,
                    MaHoaDon: "HD-202610-001",
                    NgayLap: new DateTime(2026, 10, 15, 9, 30, 0),
                    MaKhachHang: "KH001",
                    TenKhachHang: "Nguyễn Văn A",
                    MaNhanVien: "NV003",
                    TenNhanVien: "Dược sĩ An",
                    IdThuoc: 101,
                    MaThuoc: "TH101",
                    TenThuoc: "AMOXICILLIN 500MG DHG 10X10",
                    HoatChat: "Amoxicillin",
                    DonViTinh: "Hộp",
                    SoLo: "LO-2026-101",
                    LaThuocKeDon: true,
                    SoLuong: 3,
                    DonGiaBanLichSu: 65_000m,
                    ThanhTien: 195_000m),
                new DongBaoCaoDonThuoc(
                    IdHoaDon: 2,
                    MaHoaDon: "HD-202610-002",
                    NgayLap: new DateTime(2026, 10, 16, 14, 15, 0),
                    MaKhachHang: null,
                    TenKhachHang: "Khách lẻ",
                    MaNhanVien: "NV003",
                    TenNhanVien: "Dược sĩ An",
                    IdThuoc: 1,
                    MaThuoc: "TH001",
                    TenThuoc: "Paracetamol 500mg",
                    HoatChat: "Paracetamol",
                    DonViTinh: "Hộp",
                    SoLo: "LO-2026-001",
                    LaThuocKeDon: false,
                    SoLuong: 2,
                    DonGiaBanLichSu: 20_000m,
                    ThanhTien: 40_000m)
            ]);

        // Act
        YeuCauXuatBaoCao yeuCauXuat = dichVu.TaoYeuCauXuatBc04(baoCao);

        // Assert
        Assert.Equal("BÁO CÁO ĐƠN THUỐC", yeuCauXuat.TieuDeBaoCao);
        Assert.Equal(13, yeuCauXuat.TieuDeCot.Count);
        Assert.Equal(2, yeuCauXuat.CacDong.Count);
        Assert.Contains("Kê đơn (Rx)", yeuCauXuat.CacDong[0]);
        Assert.Contains("Không kê đơn (OTC)", yeuCauXuat.CacDong[1]);

        Assert.NotNull(yeuCauXuat.TongHopSoLieu);
        IReadOnlyDictionary<string, string> tongHopSoLieu = yeuCauXuat.TongHopSoLieu!;
        Assert.Equal(5, tongHopSoLieu.Count);
        Assert.True(tongHopSoLieu.ContainsKey("Số HĐ có thuốc kê đơn (Rx) / Tổng HĐ"));
        Assert.True(tongHopSoLieu.ContainsKey("Tổng SL thuốc kê đơn (Rx) đã bán"));
        Assert.True(tongHopSoLieu.ContainsKey("Doanh thu thuốc kê đơn (Rx)"));
        Assert.True(tongHopSoLieu.ContainsKey("Doanh thu thuốc không kê đơn (OTC)"));
        Assert.True(tongHopSoLieu.ContainsKey("Tỷ trọng doanh thu Rx"));
    }
}
