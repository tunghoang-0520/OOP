using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KiemThuTichHop.BanHang;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (01_TaoLuocDo_3NF.sql + 02_DuLieuMau_120Plus.sql)
/// kiểm chứng giao dịch nguyên tử ACID xuyên phân hệ TV1 ↔ TV2 cho IT02, IT04 và IT06.
/// </summary>
[Collection(NhomKiemThuTichHopBanHang.Ten)]
public sealed class KiemThuTichHopRollbackAcidBanHang
{
    private readonly CoSoDuLieuKiemThuBanHang _csdl;

    public KiemThuTichHopRollbackAcidBanHang(CoSoDuLieuKiemThuBanHang csdl)
    {
        _csdl = csdl;
    }

    [Fact]
    public void IT02_HuyHoaDonHoanTat_HoanTonKhoTv1VaTruDiemKhachHangTrenDbThat()
    {
        // Arrange — Nạp sạch Seed Data; HD #8 (HD-202612-001) lập 2026-12-01 09:00,
        // bán Lô #62 (TH062, SL 5, tồn seed 45), KH #2 (KH002, 240 điểm Bac, cộng 22 điểm)
        _csdl.KhoiTaoLaiDuLieuMauSach();

        BanChupHoaDonDb? hoaDonTruoc = _csdl.LayBanChupHoaDon(8);
        BanChupLoThuocDb lo62Truoc = _csdl.LayBanChupLoThuoc(62);
        BanChupKhachHangDb khachTruoc = _csdl.LayBanChupKhachHang(2);

        Assert.NotNull(hoaDonTruoc);
        Assert.Equal("HD-202612-001", hoaDonTruoc.MaHoaDon);
        Assert.Equal(TrangThaiChungTu.HoanTat, hoaDonTruoc.TrangThai);
        Assert.Equal(225_000m, hoaDonTruoc.TongThanhToan);
        Assert.Equal(22, hoaDonTruoc.DiemTichLuyNhanDuoc);
        Assert.Equal(45, lo62Truoc.SoLuongTon);
        Assert.Equal(240, khachTruoc.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khachTruoc.HangKhachHang);

        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi();
        phamVi.DangNhapQuanTriVien();

        var boQuanSatHuy = new BoQuanSatGhiNhan<SuKienHoaDonDaHuy>();
        phamVi.TrucSuKien.DangKy(boQuanSatHuy);

        var thoiDiemHuy = new DateTime(2026, 12, 1, 10, 0, 0); // Sau 1 giờ (<= biên 24h BR09)
        const string lyDo = "Khách yêu cầu trả hàng trong 1 giờ (IT02)";

        // Act — QuanTriVien gọi hủy hóa đơn HoanTat xuyên phân hệ TV2 -> TV1 trên SQL Server thật
        try
        {
            phamVi.DichVuBanHang.HuyHoaDon(idHoaDon: 8, lyDo: lyDo, thoiDiemHuy: thoiDiemHuy);
        }
        finally
        {
            phamVi.TrucSuKien.HuyDangKy(boQuanSatHuy);
        }

        // Assert — Đọc lại từ kết nối SQL độc lập khẳng định Commit đầy đủ cả TV1 và TV2
        BanChupHoaDonDb? hoaDonSau = _csdl.LayBanChupHoaDon(8);
        BanChupLoThuocDb lo62Sau = _csdl.LayBanChupLoThuoc(62);
        BanChupKhachHangDb khachSau = _csdl.LayBanChupKhachHang(2);

        Assert.NotNull(hoaDonSau);
        Assert.Equal(TrangThaiChungTu.DaHuy, hoaDonSau.TrangThai);
        Assert.Equal(1, hoaDonSau.IdNguoiHuy);
        Assert.Equal(thoiDiemHuy, hoaDonSau.ThoiDiemHuy);
        Assert.Equal(lyDo, hoaDonSau.LyDoHuy);

        // Tồn kho từng lô bên TV1 hoàn đủ 45 + 5 = 50
        Assert.Equal(50, lo62Sau.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.DangBan, lo62Sau.TrangThai);

        // Điểm khách hàng giảm chính xác 240 - 22 = 218 (vẫn Bac >= 100)
        Assert.Equal(218, khachSau.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khachSau.HangKhachHang);

        // Observer phát sự kiện đúng 1 lần sau Commit
        SuKienHoaDonDaHuy suKienDaPhat = Assert.Single(boQuanSatHuy.DanhSachSuKien);
        Assert.Equal(8, suKienDaPhat.IdHoaDon);
        Assert.Equal("HD-202612-001", suKienDaPhat.MaHoaDon);
        Assert.Equal(225_000m, suKienDaPhat.TongThanhToan);

        // Kiểm chứng thêm State Guard BR09 trên DB thật: hủy lần 2 phải ném NgoaiLeChuyenTrangThaiKhongHopLe và không hoàn kho đúp
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() =>
            phamVi.DichVuBanHang.HuyHoaDon(idHoaDon: 8, lyDo: "Hủy lặp lần 2", thoiDiemHuy: thoiDiemHuy.AddMinutes(5)));
        Assert.Equal(50, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(218, _csdl.LayBanChupKhachHang(2).DiemTichLuy);
    }

    [Fact]
    public void IT04_HoanTatBanHang_KhiTiemLoiCapNhatDiem_HoanTacTonKhoTv1VaKhongDeLaiBanGhiMoCoi()
    {
        // Arrange — Nạp sạch Seed Data; bán cho KH008 (740đ Vang)
        // TH007 (SL 6 -> trừ Lô #7 tồn 40) và TH008 (SL 4 -> trừ Lô #8 tồn 50).
        // Tiêm KhoKhachHangGiaLapLoi nổ ở bước cuối CapNhatDiemVaHang sau khi TV1 đã trừ kho & TV2 đã ghi HĐ.
        _csdl.KhoiTaoLaiDuLieuMauSach();

        Assert.Equal(40, _csdl.LayBanChupLoThuoc(7).SoLuongTon);
        Assert.Equal(50, _csdl.LayBanChupLoThuoc(8).SoLuongTon);
        Assert.Equal(8, _csdl.LaySoLuongHoaDon());
        Assert.Equal(8, _csdl.LaySoLuongChiTietHoaDon());
        Assert.Equal(740, _csdl.LayBanChupKhachHang(8).DiemTichLuy);

        KhoKhachHangGiaLapLoi? boBocLoi = null;
        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi(khoGoc =>
        {
            boBocLoi = new KhoKhachHangGiaLapLoi(khoGoc, loiKhiCapNhatDiem: true);
            return boBocLoi;
        });
        phamVi.DangNhapDuocSi();

        var boQuanSatHoanTat = new BoQuanSatGhiNhan<SuKienHoaDonHoanTat>();
        phamVi.TrucSuKien.DangKy(boQuanSatHoanTat);

        var thoiDiemBan = new DateTime(2026, 12, 1, 9, 30, 0);

        // Act — Gọi HoanTatBanHang xuyên TV2 -> TV1; bước cuối CapNhatDiemVaHang bị tiêm lỗi NgoaiLeTruyCapDuLieu
        NgoaiLeTruyCapDuLieu ngoaiLe;
        try
        {
            ngoaiLe = Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
                phamVi.ThanhToanFacade.HoanTatBanHang(new YeuCauHoanTatBanHang(
                    MaHoaDon: "HD-IT04-ROLLBACK",
                    DanhSachMatHang:
                    [
                        new YeuCauDongBanHang(IdThuoc: 7, SoLuong: 6),
                        new YeuCauDongBanHang(IdThuoc: 8, SoLuong: 4)
                    ],
                    IdKhachHang: 8,
                    MaChienLuocGiamGia: GiamGiaHangThanhVienStrategy.MaChienLuoc,
                    PhuongThucThanhToan: PhuongThucThanhToan.TienMat,
                    GhiChu: "Kiểm chứng ACID Rollback xuyên phân hệ IT04",
                    NgayBan: thoiDiemBan)));
        }
        finally
        {
            phamVi.TrucSuKien.HuyDangKy(boQuanSatHoanTat);
        }

        // Assert — Xác nhận lỗi được tiêm đúng bước cuối và toàn bộ giao dịch đã Rollback sạch
        Assert.Contains("FAULT_INJECTION", ngoaiLe.Message);
        Assert.NotNull(boBocLoi);
        Assert.Equal(1, boBocLoi.SoLanTiemLoi);
        Assert.False(phamVi.DonViCongViec.DangCoGiaoDich);

        // Kiểm tra trực tiếp trên kết nối SQL độc lập: 0 dòng mồ côi, tồn TV1 & KhachHang giữ nguyên 100%
        Assert.Equal(40, _csdl.LayBanChupLoThuoc(7).SoLuongTon);
        Assert.Equal(50, _csdl.LayBanChupLoThuoc(8).SoLuongTon);
        Assert.Equal(8, _csdl.LaySoLuongHoaDon());
        Assert.Equal(8, _csdl.LaySoLuongChiTietHoaDon());
        Assert.False(_csdl.TonTaiMaHoaDon("HD-IT04-ROLLBACK"));

        BanChupKhachHangDb khachSau = _csdl.LayBanChupKhachHang(8);
        Assert.Equal(740, khachSau.DiemTichLuy);
        Assert.Equal(HangKhachHang.Vang, khachSau.HangKhachHang);

        // Không phát sự kiện khi Transaction thất bại
        Assert.Empty(boQuanSatHoanTat.DanhSachSuKien);
    }

    [Fact]
    public void IT06_HuyHoaDon_KhiTiemLoiCapNhatDiem_HoanTacTrangThaiHoaDonVaTonKhoTv1()
    {
        // Arrange — Nạp sạch Seed Data; hủy HD #8 (HoanTat) với KhoKhachHangGiaLapLoi nổ ở bước trừ điểm KH
        _csdl.KhoiTaoLaiDuLieuMauSach();

        Assert.Equal(TrangThaiChungTu.HoanTat, _csdl.LayBanChupHoaDon(8)!.TrangThai);
        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);
        Assert.Equal(240, _csdl.LayBanChupKhachHang(2).DiemTichLuy);

        KhoKhachHangGiaLapLoi? boBocLoi = null;
        using PhamViKiemThuBanHang phamVi = _csdl.TaoPhamVi(khoGoc =>
        {
            boBocLoi = new KhoKhachHangGiaLapLoi(khoGoc, loiKhiCapNhatDiem: true);
            return boBocLoi;
        });
        phamVi.DangNhapQuanTriVien();

        var boQuanSatHuy = new BoQuanSatGhiNhan<SuKienHoaDonDaHuy>();
        phamVi.TrucSuKien.DangKy(boQuanSatHuy);

        // Act
        NgoaiLeTruyCapDuLieu ngoaiLe;
        try
        {
            ngoaiLe = Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
                phamVi.DichVuBanHang.HuyHoaDon(
                    idHoaDon: 8,
                    lyDo: "Kiểm chứng ACID Rollback hủy hóa đơn IT06",
                    thoiDiemHuy: new DateTime(2026, 12, 1, 10, 0, 0)));
        }
        finally
        {
            phamVi.TrucSuKien.HuyDangKy(boQuanSatHuy);
        }

        // Assert — Xác nhận lỗi tiêm đúng bước cuối CapNhatDiemVaHang và Rollback sạch 100%
        Assert.Contains("FAULT_INJECTION", ngoaiLe.Message);
        Assert.NotNull(boBocLoi);
        Assert.Equal(1, boBocLoi.SoLanTiemLoi);
        Assert.False(phamVi.DonViCongViec.DangCoGiaoDich);

        // Đọc lại từ SQL Server độc lập: HoaDon giữ nguyên HoanTat, tồn kho TV1 không bị cộng đúp, điểm KH giữ nguyên
        BanChupHoaDonDb hoaDonSau = _csdl.LayBanChupHoaDon(8)!;
        Assert.Equal(TrangThaiChungTu.HoanTat, hoaDonSau.TrangThai);
        Assert.Null(hoaDonSau.IdNguoiHuy);
        Assert.Null(hoaDonSau.ThoiDiemHuy);
        Assert.Null(hoaDonSau.LyDoHuy);

        Assert.Equal(45, _csdl.LayBanChupLoThuoc(62).SoLuongTon);

        BanChupKhachHangDb khachSau = _csdl.LayBanChupKhachHang(2);
        Assert.Equal(240, khachSau.DiemTichLuy);
        Assert.Equal(HangKhachHang.Bac, khachSau.HangKhachHang);

        Assert.Empty(boQuanSatHuy.DanhSachSuKien);
    }

    private sealed class BoQuanSatGhiNhan<TSuKien> : IBoQuanSatSuKien<TSuKien>
    {
        public List<TSuKien> DanhSachSuKien { get; } = [];

        public void XuLy(TSuKien suKienMien) => DanhSachSuKien.Add(suKienMien);
    }
}
