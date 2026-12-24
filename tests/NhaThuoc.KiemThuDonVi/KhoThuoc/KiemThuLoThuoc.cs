using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.MienNghiepVu;

namespace NhaThuoc.KiemThuDonVi.KhoThuoc;

public sealed class KiemThuLoThuoc
{
    private static readonly DateTime NgayNhapCoDinh = new(2026, 9, 10);
    private static readonly DateTime NgayBanCoDinh = new(2026, 12, 1);

    private static LoThuoc TaoLoThuoc(
        int id = 1,
        int idThuoc = 1,
        string soLo = "LOT-TEST-01",
        DateTime? hanSuDung = null,
        int soLuongBanDau = 50,
        int soLuongTon = 20,
        decimal giaVon = 45_000m,
        TrangThaiLoThuoc trangThai = TrangThaiLoThuoc.DangBan)
    {
        return new LoThuoc(
            idThuoc: idThuoc,
            idPhieuNhap: 1,
            soLo: soLo,
            ngaySanXuat: NgayNhapCoDinh.AddMonths(-6),
            hanSuDung: hanSuDung ?? new DateTime(2027, 6, 30),
            soLuongNhapBanDau: soLuongBanDau,
            soLuongTon: soLuongTon,
            giaVonLichSu: giaVon,
            trangThai: trangThai,
            id: id,
            ngayTao: NgayNhapCoDinh);
    }

    [Fact]
    public void UT01_TruTonKho_KhiSoLuongBangTon_PhaiDuaLoVeKhong()
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(soLuongBanDau: 50, soLuongTon: 20);

        // Act
        lo.TruTonKho(soLuong: 20, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh);

        // Assert
        Assert.Equal(0, lo.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.HetTon, lo.TrangThai);
        Assert.Equal(NgayBanCoDinh, lo.NgayCapNhat);
    }

    [Fact]
    public void UT01_TruTonKho_KhiSoLuongVuotTonMotDonVi_PhaiNemNgoaiLeKhongDuTon()
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(idThuoc: 3, soLuongBanDau: 50, soLuongTon: 20);

        // Act
        NgoaiLeKhongDuTonKho ngoaiLe = Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
            lo.TruTonKho(soLuong: 21, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh));

        // Assert
        Assert.Equal(3, ngoaiLe.IdThuoc);
        Assert.Equal(21, ngoaiLe.SoLuongYeuCau);
        Assert.Equal(20, ngoaiLe.SoLuongKhaDung);
        Assert.Equal(20, lo.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.DangBan, lo.TrangThai);
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("2026-11-30")]
    public void UT02_TruTonKho_KhiLoHetHanTruocHoacBangNgayBan_PhaiNemNgoaiLeQuyTacVaDanhDauHetHan(string chuoiHanSuDung)
    {
        // Arrange
        DateTime hanSuDung = DateTime.ParseExact(chuoiHanSuDung, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        LoThuoc lo = TaoLoThuoc(hanSuDung: hanSuDung, soLuongBanDau: 40, soLuongTon: 15, trangThai: TrangThaiLoThuoc.DangBan);

        // Act
        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            lo.TruTonKho(soLuong: 5, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh));

        // Assert
        Assert.Contains("BR03", ngoaiLe.Message);
        Assert.Equal(TrangThaiLoThuoc.HetHan, lo.TrangThai);
        Assert.Equal(15, lo.SoLuongTon);
    }

    [Theory]
    [InlineData(TrangThaiLoThuoc.HetHan, 10)]
    [InlineData(TrangThaiLoThuoc.DaHuy, 0)]
    public void UT02_TruTonKho_KhiLoDaHuyHoacHetHan_PhaiNemNgoaiLeChuyenTrangThai(
        TrangThaiLoThuoc trangThai,
        int soLuongTon)
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(soLuongBanDau: 40, soLuongTon: soLuongTon, trangThai: trangThai);

        // Act & Assert
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() =>
            lo.TruTonKho(soLuong: 1, ngayBan: NgayBanCoDinh, thoiDiemHienTai: NgayBanCoDinh));
    }

    [Fact]
    public void UT03_HoanTonKho_KhiHopLeTrenLoHetTon_PhaiHoanVaKichHoatLai()
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(soLuongBanDau: 30, soLuongTon: 0, trangThai: TrangThaiLoThuoc.HetTon);
        DateTime thoiDiemHoan = NgayBanCoDinh.AddHours(2);

        // Act
        lo.HoanTonKho(soLuong: 12, thoiDiemHienTai: thoiDiemHoan);

        // Assert
        Assert.Equal(12, lo.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.DangBan, lo.TrangThai);
        Assert.Equal(thoiDiemHoan, lo.NgayCapNhat);
    }

    [Fact]
    public void UT03_HoanTonKho_KhiVuotSoLuongNhapBanDau_PhaiNemNgoaiLeQuyTac()
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(soLuongBanDau: 30, soLuongTon: 20, trangThai: TrangThaiLoThuoc.DangBan);

        // Act
        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            lo.HoanTonKho(soLuong: 11, thoiDiemHienTai: NgayBanCoDinh));

        // Assert
        Assert.Contains("BR05", ngoaiLe.Message);
        Assert.Equal(20, lo.SoLuongTon);
    }

    [Fact]
    public void UT03_HoanTonKho_KhiLoDaHuy_PhaiNemNgoaiLeChuyenTrangThai()
    {
        // Arrange
        LoThuoc lo = TaoLoThuoc(soLuongBanDau: 30, soLuongTon: 0, trangThai: TrangThaiLoThuoc.DaHuy);

        // Act & Assert
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() =>
            lo.HoanTonKho(soLuong: 5, thoiDiemHienTai: NgayBanCoDinh));
    }

    [Fact]
    public void TruNguocTonDaHoan_BaoVeLoDaHuyKhongDuTonVaBienHetTon()
    {
        // Arrange
        DateTime thoiDiemHuy = NgayBanCoDinh.AddHours(2);
        var loDaHuy = TaoLoThuoc(id: 88, soLuongBanDau: 20, soLuongTon: 0, giaVon: 40_000m, trangThai: TrangThaiLoThuoc.DaHuy);
        var loTonThap = TaoLoThuoc(id: 89, soLuongBanDau: 20, soLuongTon: 2, giaVon: 40_000m, trangThai: TrangThaiLoThuoc.DangBan);

        // Act & Assert — Lo da huy bi tu choi
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() => loDaHuy.TruNguocTonDaHoan(1, thoiDiemHuy));

        // Act & Assert — Khong du ton bi tu choi va khong doi SoLuongTon
        Assert.Throws<NgoaiLeKhongDuTonKho>(() => loTonThap.TruNguocTonDaHoan(3, thoiDiemHuy));
        Assert.Equal(2, loTonThap.SoLuongTon);

        // Act & Assert — Bien bang SoLuongTon (2 == 2) chuyen ve 0 & HetTon
        loTonThap.TruNguocTonDaHoan(2, thoiDiemHuy);
        Assert.Equal(0, loTonThap.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.HetTon, loTonThap.TrangThai);
    }
}
