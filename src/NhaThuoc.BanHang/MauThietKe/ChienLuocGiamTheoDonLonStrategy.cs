using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;

namespace NhaThuoc.BanHang.MauThietKe;

/// <summary>
/// Chiến lược giảm giá đơn hàng giá trị lớn:
/// Mặc định áp dụng khi TamTinh >= 1.000.000 VNĐ, giảm 5%, tối đa 200.000 VNĐ (có thể cấu hình động bởi Admin).
/// </summary>
public sealed class GiamGiaDonLonStrategy : IChienLuocGiamGiaStrategy
{
    public const string MaChienLuoc = "BULK_ORDER";
    public const decimal TamTinhToiThieu = 1_000_000m;
    public const decimal TyLeGiam = 0.05m;
    public const decimal GiamToiDa = 200_000m;

    private readonly ICungCapCauHinhHeThong? _cungCapCauHinh;

    public GiamGiaDonLonStrategy(ICungCapCauHinhHeThong? cungCapCauHinh = null)
    {
        _cungCapCauHinh = cungCapCauHinh;
    }

    public string Ma => MaChienLuoc;

    public string TenHienThi
    {
        get
        {
            var cauHinh = _cungCapCauHinh?.HienTai;
            int tamTinhToiThieu = cauHinh?.GiaTriDonHangLonToiThieu ?? (int)TamTinhToiThieu;
            int phanTram = cauHinh?.PhanTramGiamDonHangLon ?? 5;
            int tranGiam = cauHinh?.GiamToiDaDonHangLon ?? (int)GiamToiDa;
            return $"Giảm {phanTram}% đơn hàng lớn (≥ {tamTinhToiThieu:#,##0}đ, tối đa {tranGiam:#,##0}đ)";
        }
    }

    public decimal TinhGiamGia(HoaDon hoaDon, KhachHang? khachHang)
    {
        ArgumentNullException.ThrowIfNull(hoaDon);

        var cauHinh = _cungCapCauHinh?.HienTai;
        decimal tamTinhToiThieu = cauHinh is not null ? cauHinh.GiaTriDonHangLonToiThieu : TamTinhToiThieu;
        int phanTramGiam = cauHinh is not null ? cauHinh.PhanTramGiamDonHangLon : 5;
        decimal tranGiam = cauHinh is not null ? cauHinh.GiamToiDaDonHangLon : GiamToiDa;

        if (tamTinhToiThieu <= 0m || phanTramGiam <= 0 || phanTramGiam > 100 || tranGiam <= 0m)
        {
            return 0m;
        }

        if (hoaDon.TamTinh < tamTinhToiThieu)
        {
            return 0m;
        }

        decimal tyLeGiam = phanTramGiam / 100m;
        decimal giamTho = Math.Round(hoaDon.TamTinh * tyLeGiam, 0, MidpointRounding.AwayFromZero);
        decimal giamSauTran = Math.Min(giamTho, tranGiam);
        return Math.Min(giamSauTran, hoaDon.TamTinh);
    }
}
