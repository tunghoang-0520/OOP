using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuDonVi.KhoThuoc;

public sealed class KiemThuBoPhanBoFefo
{
    private static readonly DateTime NgayBanCoDinh = new(2026, 12, 1);

    private static LoThuoc TaoLoThuoc(
        int id,
        int idThuoc,
        string soLo,
        DateTime hanSuDung,
        int soLuongBanDau,
        int soLuongTon,
        decimal giaVon,
        TrangThaiLoThuoc trangThai = TrangThaiLoThuoc.DangBan)
    {
        return new LoThuoc(
            idThuoc: idThuoc,
            idPhieuNhap: 1,
            soLo: soLo,
            ngaySanXuat: new DateTime(2026, 1, 1),
            hanSuDung: hanSuDung,
            soLuongNhapBanDau: soLuongBanDau,
            soLuongTon: soLuongTon,
            giaVonLichSu: giaVon,
            trangThai: trangThai,
            id: id,
            ngayTao: new DateTime(2026, 9, 1));
    }

    [Fact]
    public void UT04_PhanBo_KhiMotLoHopLeSomNhatDuSoLuong_PhaiBoQuaLoHetHanVaTruLoSomNhat()
    {
        // Arrange
        var boPhanBo = new BoPhanBoFefo();
        LoThuoc loHetHan = TaoLoThuoc(1, 1, "LOT-EXP", new DateTime(2026, 11, 20), 40, 20, 40_000m, TrangThaiLoThuoc.DangBan);
        LoThuoc loMuonHon = TaoLoThuoc(2, 1, "LOT-LATER", new DateTime(2027, 8, 15), 100, 80, 46_000m);
        LoThuoc loSomNhat = TaoLoThuoc(3, 1, "LOT-EARLIEST", new DateTime(2026, 12, 20), 50, 30, 44_000m);
        LoThuoc loThuocKhac = TaoLoThuoc(4, 2, "LOT-OTHER", new DateTime(2026, 12, 10), 50, 50, 30_000m);

        // Act
        IReadOnlyList<KetQuaPhanBoLo> ketQua = boPhanBo.PhanBo(
            idThuoc: 1,
            soLuongYeuCau: 15,
            ngayBan: NgayBanCoDinh,
            danhSachLoUngVien: [loMuonHon, loHetHan, loThuocKhac, loSomNhat],
            thoiDiemHienTai: NgayBanCoDinh);

        // Assert
        KetQuaPhanBoLo loDuocPhanBo = Assert.Single(ketQua);
        Assert.Equal(3, loDuocPhanBo.IdLoThuoc);
        Assert.Equal("LOT-EARLIEST", loDuocPhanBo.SoLo);
        Assert.Equal(15, loDuocPhanBo.SoLuongPhanBo);
        Assert.Equal(44_000m, loDuocPhanBo.GiaVonLichSu);

        Assert.Equal(15, loSomNhat.SoLuongTon);
        Assert.Equal(80, loMuonHon.SoLuongTon);
        Assert.Equal(20, loHetHan.SoLuongTon);
        Assert.Equal(50, loThuocKhac.SoLuongTon);
    }

    [Fact]
    public void UT05_PhanBo_KhiTachQuaHaiLoDungBienTongTon_PhaiTuanThuFefoVaCanCaHaiLo()
    {
        // Arrange
        var boPhanBo = new BoPhanBoFefo();
        LoThuoc loHanThuNhat = TaoLoThuoc(10, 4, "LOT-FEFO-1", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        LoThuoc loHanThuHai = TaoLoThuoc(11, 4, "LOT-FEFO-2", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act (requested == 18 + 22 == 40 exact total boundary to kill >= -> > mutation)
        IReadOnlyList<KetQuaPhanBoLo> ketQua = boPhanBo.PhanBo(
            idThuoc: 4,
            soLuongYeuCau: 40,
            ngayBan: NgayBanCoDinh,
            danhSachLoUngVien: [loHanThuHai, loHanThuNhat],
            thoiDiemHienTai: NgayBanCoDinh);

        // Assert
        Assert.Equal(2, ketQua.Count);
        Assert.Equal(10, ketQua[0].IdLoThuoc);
        Assert.Equal(18, ketQua[0].SoLuongPhanBo);
        Assert.Equal(38_000m, ketQua[0].GiaVonLichSu);

        Assert.Equal(11, ketQua[1].IdLoThuoc);
        Assert.Equal(22, ketQua[1].SoLuongPhanBo);
        Assert.Equal(39_000m, ketQua[1].GiaVonLichSu);

        Assert.Equal(0, loHanThuNhat.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.HetTon, loHanThuNhat.TrangThai);
        Assert.Equal(0, loHanThuHai.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.HetTon, loHanThuHai.TrangThai);
    }

    [Fact]
    public void UT05_PhanBo_KhiTongTonThieuMotDonVi_PhaiNemNgoaiLeKhongDuTonVaKhongSuaLo()
    {
        // Arrange
        var boPhanBo = new BoPhanBoFefo();
        LoThuoc loA = TaoLoThuoc(20, 4, "LOT-A", new DateTime(2026, 12, 22), 60, 18, 38_000m);
        LoThuoc loB = TaoLoThuoc(21, 4, "LOT-B", new DateTime(2027, 8, 15), 80, 22, 39_000m);

        // Act
        NgoaiLeKhongDuTonKho ngoaiLe = Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
            boPhanBo.PhanBo(
                idThuoc: 4,
                soLuongYeuCau: 41,
                ngayBan: NgayBanCoDinh,
                danhSachLoUngVien: [loA, loB],
                thoiDiemHienTai: NgayBanCoDinh));

        // Assert
        Assert.Equal(4, ngoaiLe.IdThuoc);
        Assert.Equal(41, ngoaiLe.SoLuongYeuCau);
        Assert.Equal(40, ngoaiLe.SoLuongKhaDung);
        Assert.Equal(18, loA.SoLuongTon);
        Assert.Equal(22, loB.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.DangBan, loA.TrangThai);
        Assert.Equal(TrangThaiLoThuoc.DangBan, loB.TrangThai);
    }
}
