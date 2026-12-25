using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.WebApi.DieuKhien;

[ApiController]
[Route("api/xac-thuc")]
public sealed class XacThucController : ControllerBase
{
    public sealed record YeuCauDangNhap(string TenDangNhap, string MatKhau);
    public sealed record YeuCauDoiMatKhau(string MatKhauHienTai, string MatKhauMoi);
    public sealed record PhienNguoiDungDto(
        int IdNguoiDung,
        string TenDangNhap,
        string HoTen,
        VaiTroNguoiDung VaiTro);

    private readonly DichVuXacThucNguoiDung _dichVuXacThuc;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public XacThucController(DichVuXacThucNguoiDung dichVuXacThuc, INguoiDungHienTai nguoiDungHienTai)
    {
        _dichVuXacThuc = dichVuXacThuc;
        _nguoiDungHienTai = nguoiDungHienTai;
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("dang-nhap")]
    public async Task<ActionResult<PhienNguoiDungDto>> DangNhap([FromBody] YeuCauDangNhap yeuCau)
    {
        NguoiDung nguoiDung = _dichVuXacThuc.DangNhap(yeuCau.TenDangNhap, yeuCau.MatKhau);
        await DangNhapCookieAsync(nguoiDung);
        return Ok(new PhienNguoiDungDto(
            nguoiDung.Id,
            nguoiDung.TenDangNhap,
            nguoiDung.HoTen,
            nguoiDung.VaiTro));
    }

    [Authorize]
    [HttpPost("dang-xuat")]
    public async Task<IActionResult> DangXuat()
    {
        _dichVuXacThuc.DangXuat();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { thongBao = "Đăng xuất thành công." });
    }

    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("toi")]
    public ActionResult<PhienNguoiDungDto> LayThongTinToi()
    {
        if (!_nguoiDungHienTai.DaDangNhap || _nguoiDungHienTai.IdNguoiDung is null || _nguoiDungHienTai.VaiTro is null)
        {
            return Unauthorized();
        }

        NguoiDung nguoiDung = _dichVuXacThuc.LayHoSoNguoiDungHienTai();
        return Ok(new PhienNguoiDungDto(
            nguoiDung.Id,
            nguoiDung.TenDangNhap,
            nguoiDung.HoTen,
            nguoiDung.VaiTro));
    }

    [Authorize]
    [EnableRateLimiting("auth-login")]
    [HttpPost("doi-mat-khau")]
    public IActionResult DoiMatKhau([FromBody] YeuCauDoiMatKhau yeuCau)
    {
        _dichVuXacThuc.DoiMatKhauCaNhan(yeuCau.MatKhauHienTai, yeuCau.MatKhauMoi);
        return Ok(new { thongBao = "Đổi mật khẩu cá nhân thành công." });
    }

    private async Task DangNhapCookieAsync(NguoiDung nguoiDung)
    {
        var danhSachClaim = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, nguoiDung.Id.ToString()),
            new(ClaimTypes.Name, nguoiDung.TenDangNhap),
            new("HoTen", nguoiDung.HoTen),
            new(ClaimTypes.Role, nguoiDung.VaiTro.ToString())
        };

        var dinhDanh = new ClaimsIdentity(danhSachClaim, CookieAuthenticationDefaults.AuthenticationScheme);
        var chuThe = new ClaimsPrincipal(dinhDanh);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            chuThe,
            new AuthenticationProperties { IsPersistent = true });
    }
}
