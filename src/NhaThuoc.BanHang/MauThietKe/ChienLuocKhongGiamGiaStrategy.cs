using NhaThuoc.BanHang.MienNghiepVu;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Chiến lược mặc định: không áp dụng giảm giá.
/// </summary>
public sealed class KhongGiamGiaStrategy : IChienLuocGiamGiaStrategy
{
    public const string MaChienLuoc = "NONE";

    public string Ma => MaChienLuoc;
    public string TenHienThi => "Không giảm giá";

    public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);
        return 0m;
    }
}
