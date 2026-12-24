using System.Security.Claims;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.WebApi.TrungGian;

/// <summary>
/// Đồng bộ Claims từ Cookie HttpOnly sang Scoped INguoiDungHienTai để KiemTraVaiTro tại tầng Service C# hoạt động chuẩn xác.
/// </summary>
public sealed class BoNapNguoiDungHienTaiMiddleware
{
    private readonly RequestDelegate _tiepTheo;

    public BoNapNguoiDungHienTaiMiddleware(RequestDelegate tiepTheo)
    {
        _tiepTheo = tiepTheo;
    }

    public async Task InvokeAsync(HttpContext nguCanh, INguoiDungHienTai nguoiDungHienTai)
    {
        if (nguCanh.User.Identity?.IsAuthenticated == true)
        {
            string? idChuoi = nguCanh.User.FindFirstValue(ClaimTypes.NameIdentifier);
            string? tenDangNhap = nguCanh.User.FindFirstValue(ClaimTypes.Name);
            string? hoTen = nguCanh.User.FindFirstValue("HoTen");
            string? vaiTroChuoi = nguCanh.User.FindFirstValue(ClaimTypes.Role);

            if (int.TryParse(idChuoi, out int idNguoiDung) &&
                !string.IsNullOrWhiteSpace(tenDangNhap) &&
                !string.IsNullOrWhiteSpace(hoTen) &&
                Enum.TryParse<VaiTroNguoiDung>(vaiTroChuoi, ignoreCase: true, out VaiTroNguoiDung vaiTro))
            {
                nguoiDungHienTai.DatNguoiDungHienTai(idNguoiDung, tenDangNhap, hoTen, vaiTro);
            }
            else
            {
                nguoiDungHienTai.XoaPhien();
            }
        }
        else
        {
            nguoiDungHienTai.XoaPhien();
        }

        await _tiepTheo(nguCanh);
    }
}
