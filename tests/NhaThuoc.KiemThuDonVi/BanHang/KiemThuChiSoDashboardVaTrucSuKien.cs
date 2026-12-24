using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.SuKien;

namespace NhaThuoc.KiemThuDonVi.BanHang;

public sealed class KiemThuChiSoDashboardVaTrucSuKien
{
    [Fact]
    public void QuanSatDashboardObserver_TheoDoiHoanTatDoiTraVaPhanBietHuyNhapVoiHoanTat()
    {
        // Arrange
        var trucSuKien = new TrucSuKienNhaThuoc();
        using var boQuanSat = new QuanSatDashboardObserver(trucSuKien);
        var thoiDiem = new DateTime(2026, 12, 1, 10, 0, 0);

        // Act & Assert — Hóa đơn hoàn tất & đổi trả điều chỉnh doanh thu thuần
        trucSuKien.PhatSuKien(new SuKienHoaDonHoanTat(1, "HD-001", null, 500_000m, thoiDiem));
        trucSuKien.PhatSuKien(new SuKienPhieuDoiTraHoanTat(10, "PDT-001", 1, null, 120_000m, true, thoiDiem.AddMinutes(5)));
        Assert.Equal(380_000m, boQuanSat.LayBanChup().DoanhThuThuanPhien);

        trucSuKien.PhatSuKien(new SuKienPhieuDoiTraDaHuy(10, "PDT-001", 1, 120_000m, thoiDiem.AddMinutes(10), DaHoanTatTruocDo: true));
        Assert.Equal(500_000m, boQuanSat.LayBanChup().DoanhThuThuanPhien);

        // Act & Assert — Hủy hóa đơn Nhap không được trừ oan doanh thu phiên
        trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(2, "HD-DRAFT", null, 300_000m, thoiDiem.AddMinutes(12), "Hủy nháp", DaHoanTatTruocDo: false));
        BanChupChiSoDashboard sauHuyNhap = boQuanSat.LayBanChup();
        Assert.Equal(0m, sauHuyNhap.TongTienDaHuy);
        Assert.Equal(500_000m, sauHuyNhap.DoanhThuThuanPhien);

        // Act & Assert — Hủy hóa đơn HoanTat mới cộng vào TongTienDaHuy và trừ DoanhThuThuanPhien
        trucSuKien.PhatSuKien(new SuKienHoaDonDaHuy(1, "HD-001", null, 500_000m, thoiDiem.AddMinutes(15), "Khách trả", DaHoanTatTruocDo: true));
        BanChupChiSoDashboard sauHuyHoanTat = boQuanSat.LayBanChup();
        Assert.Equal(500_000m, sauHuyHoanTat.TongTienDaHuy);
        Assert.Equal(0m, sauHuyHoanTat.DoanhThuThuanPhien);

        // Act & Assert — HuyDangKy gỡ đăng ký toàn bộ loại sự kiện
        boQuanSat.HuyDangKy();
        Assert.Equal(0, trucSuKien.LaySoNguoiDangKy<SuKienHoaDonHoanTat>());
        Assert.Equal(0, trucSuKien.LaySoNguoiDangKy<SuKienHoaDonDaHuy>());
        Assert.Equal(0, trucSuKien.LaySoNguoiDangKy<SuKienPhieuDoiTraHoanTat>());
        Assert.Equal(0, trucSuKien.LaySoNguoiDangKy<SuKienPhieuDoiTraDaHuy>());
    }

    [Fact]
    public void TrucSuKienNhaThuoc_KhiMotBoQuanSatNemLoi_CoLapLoiVaTiepTucThongBaoCacBoQuanSatKhac()
    {
        // Arrange
        var trucSuKien = new TrucSuKienNhaThuoc();
        var boQuanSatLoi = new BoQuanSatNemLoi<SuKienHoaDonHoanTat>();
        var boQuanSatTot = new BoQuanSatGhiNhan<SuKienHoaDonHoanTat>();

        trucSuKien.DangKy(boQuanSatLoi);
        trucSuKien.DangKy(boQuanSatTot);

        var suKien = new SuKienHoaDonHoanTat(99, "HD-099", null, 150_000m, new DateTime(2026, 12, 1, 11, 0, 0));

        // Act
        Exception? ngoaiLe = Record.Exception(() => trucSuKien.PhatSuKien(suKien));

        // Assert
        Assert.Null(ngoaiLe);
        Assert.Single(boQuanSatTot.DanhSachSuKien);
        Assert.Equal(99, boQuanSatTot.DanhSachSuKien[0].IdHoaDon);
    }

    private sealed class BoQuanSatNemLoi<TSuKien> : IBoQuanSatSuKien<TSuKien>
    {
        public void XuLy(TSuKien suKienMien) => throw new InvalidOperationException("Simulated observer failure");
    }

    private sealed class BoQuanSatGhiNhan<TSuKien> : IBoQuanSatSuKien<TSuKien>
    {
        public List<TSuKien> DanhSachSuKien { get; } = [];
        public void XuLy(TSuKien suKienMien) => DanhSachSuKien.Add(suKienMien);
    }
}
