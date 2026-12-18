using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;

namespace Pharmacy.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    public sealed record LoginRequest(string Username, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public sealed record RequestPasswordResetOtpRequest(string Username, OtpChannel Channel);
    public sealed record ResetPasswordWithOtpRequest(string Username, string OtpCode, string NewPassword);
    public sealed record UserSessionDto(
        int UserId,
        string Username,
        string FullName,
        UserRole Role);

    private readonly AuthUserService _authUserService;
    private readonly ICurrentUserContext _userContext;

    public AuthController(AuthUserService authUserService, ICurrentUserContext userContext)
    {
        _authUserService = authUserService;
        _userContext = userContext;
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("login")]
    public async Task<ActionResult<UserSessionDto>> Login([FromBody] LoginRequest request)
    {
        User user = _authUserService.Login(request.Username, request.Password);
        await SignInCookieAsync(user);
        return Ok(new UserSessionDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Role));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        _authUserService.Logout();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Đăng xuất thành công." });
    }

    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("me")]
    public ActionResult<UserSessionDto> Me()
    {
        if (!_userContext.IsAuthenticated || _userContext.UserId is null || _userContext.Role is null)
        {
            return Unauthorized();
        }

        User user = _authUserService.GetCurrentUserProfile();
        return Ok(new UserSessionDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Role));
    }

    [Authorize]
    [HttpPost("change-password")]
    public IActionResult ChangePassword([FromBody] ChangePasswordRequest request)
    {
        _authUserService.ChangeOwnPassword(request.CurrentPassword, request.NewPassword);
        return Ok(new { message = "Đổi mật khẩu cá nhân thành công." });
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("forgot-password/request-otp")]
    public ActionResult<OtpRequestResult> RequestPasswordResetOtp([FromBody] RequestPasswordResetOtpRequest request)
    {
        OtpRequestResult result = _authUserService.RequestPasswordResetOtp(request.Username, request.Channel);
        return Ok(result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("forgot-password/reset")]
    public IActionResult ResetPasswordWithOtp([FromBody] ResetPasswordWithOtpRequest request)
    {
        _authUserService.ResetPasswordWithOtp(request.Username, request.OtpCode, request.NewPassword);
        return Ok(new { message = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại." });
    }

    private async Task SignInCookieAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("FullName", user.FullName),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });
    }
}
