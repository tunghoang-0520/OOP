using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Chiến lược giảm giá theo hạng thành viên khách hàng:
/// CoBan 0%, Bac 3%, Vang 5%, VIP 8% (làm tròn decimal chuẩn MidpointRounding.AwayFromZero).
/// </summary>
public sealed class GiamGiaHangThanhVienStrategy : IChienLuocGiamGiaStrategy
{
    public const string MaChienLuoc = "MEMBER_TIER";
    public const decimal TyLeCoBan = 0.00m;
    public const decimal TyLeHangBac = 0.03m;
    public const decimal TyLeHangVang = 0.05m;
    public const decimal TyLeHangVip = 0.08m;

    public string Ma => MaChienLuoc;
    public string TenHienThi => "Giảm giá theo hạng thành viên (Bạc 3% / Vàng 5% / VIP 8%)";

    public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);

        if (khachHang is null || hoaDon.TamTinh <= 0m)
        {
            return 0m;
        }

        decimal tyLe = LayTyLeTheoHang(khachHang.HangKhachHang);
        if (tyLe <= 0m)
        {
            return 0m;
        }

        decimal tienGiam = Math.Round(hoaDon.TamTinh * tyLe, 0, MidpointRounding.AwayFromZero);
        return Math.Min(tienGiam, hoaDon.TamTinh);
    }

    private static decimal LayTyLeTheoHang(HangKhachHang hang)
    {
        return hang switch
        {
            HangKhachHang.Bac => TyLeHangBac,
            HangKhachHang.Vang => TyLeHangVang,
            HangKhachHang.VIP => TyLeHangVip,
            _ => TyLeCoBan
        };
    }
}
