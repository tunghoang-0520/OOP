using NhaThuoc.DungChung.HopDong;
using NhaThuoc.HaTang.CauHinh;

namespace NhaThuoc.KiemThuTichHop.HeThong;

public sealed class KiemThuTachBaoCaoMaTranPhanQuyen
{
    [Fact]
    public void IT16_DanhSachMacDinh_TachBaoCaoThanhKhoVaDoanhThu_KhongDoiTenHoacDuongDan()
    {
        // Arrange
        IReadOnlyList<MucMaTranPhanQuyen> macDinh = DichVuMaTranPhanQuyen.DanhSachMacDinh;

        // Act
        var baoCaoKho = macDinh
            .Where(muc => string.Equals(muc.TenNhom, "Báo cáo Kho", StringComparison.Ordinal))
            .ToList();
        var baoCaoDoanhThu = macDinh
            .Where(muc => string.Equals(muc.TenNhom, "Báo cáo Doanh Thu", StringComparison.Ordinal))
            .ToList();
        var nhomCu = macDinh
            .Where(muc => string.Equals(muc.TenNhom, "Báo cáo", StringComparison.Ordinal)
                || string.Equals(muc.TenNhom, "Báo cáo thống kê", StringComparison.Ordinal))
            .ToList();

        // Assert
        Assert.Empty(nhomCu);

        Assert.Equal(
            new[] { "reports-inventory", "reports-procurement" },
            baoCaoKho.Select(muc => muc.MaChucNang).ToArray());
        Assert.Equal(
            new[] { "/reports/inventory", "/reports/procurement" },
            baoCaoKho.Select(muc => muc.DuongDan).ToArray());
        Assert.Equal(
            new[] { "Báo cáo Tồn kho (/reports/inventory)", "Báo cáo Nhập hàng (/reports/procurement)" },
            baoCaoKho.Select(muc => muc.TenChucNang).ToArray());

        Assert.Equal(
            new[] { "reports-revenue", "reports-prescriptions", "reports-profit" },
            baoCaoDoanhThu.Select(muc => muc.MaChucNang).ToArray());
        Assert.Equal(
            new[] { "/reports/revenue", "/reports/prescriptions", "/reports/profit" },
            baoCaoDoanhThu.Select(muc => muc.DuongDan).ToArray());
        Assert.Equal(
            new[]
            {
                "Báo cáo Doanh thu (/reports/revenue)",
                "Báo cáo Đơn thuốc (/reports/prescriptions)",
                "Báo cáo Lợi nhuận (/reports/profit)"
            },
            baoCaoDoanhThu.Select(muc => muc.TenChucNang).ToArray());
    }

    [Fact]
    public void IT17_XayDungDanhSachBanDau_NhomBaoCaoCuDaLuu_DiChuyenSangNhomMoiVaGiuQuyen()
    {
        // Arrange
        var danhSachDbCu = new List<MucMaTranPhanQuyen>
        {
            new("reports-inventory", "Báo cáo", "Báo cáo Tồn kho (/reports/inventory)", "/reports/inventory", "Toàn quyền", "Xem", null),
            new("reports-revenue", "Báo cáo", "Báo cáo Doanh thu (/reports/revenue)", "/reports/revenue", "Toàn quyền", null, "Toàn quyền")
        };

        // Act
        IReadOnlyList<MucMaTranPhanQuyen> ketQuaGop = BoCungCapMaTranPhanQuyen.TaoDanhSachBanDau(
            DichVuMaTranPhanQuyen.DanhSachMacDinh,
            danhSachDbCu);

        // Assert
        MucMaTranPhanQuyen tonKho = ketQuaGop.Single(muc => muc.MaChucNang == "reports-inventory");
        MucMaTranPhanQuyen doanhThu = ketQuaGop.Single(muc => muc.MaChucNang == "reports-revenue");

        Assert.Equal("Báo cáo Kho", tonKho.TenNhom);
        Assert.Equal("Xem", tonKho.QuyenThuKho);

        Assert.Equal("Báo cáo Doanh Thu", doanhThu.TenNhom);
        Assert.Equal("Toàn quyền", doanhThu.QuyenDuocSi);
    }
}
