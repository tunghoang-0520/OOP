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
    public sealed record UpdateProfileRequest(string FullName, string? PhoneNumber, string? Email, string? Address);
    public sealed record UserSessionDto(
        int UserId,
        string Username,
        string FullName,
        UserRole Role);
    public sealed record UserProfileDto(
        int UserId,
        string UserCode,
        string Username,
        string FullName,
        UserRole Role,
        string? PhoneNumber,
        string? Email,
        string? Address);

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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("profile")]
    public ActionResult<UserProfileDto> GetProfile()
    {
        User user = _authUserService.GetCurrentUserProfile();
        return Ok(ToProfileDto(user));
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        User user = _authUserService.UpdateOwnProfile(
            request.FullName,
            request.PhoneNumber,
            request.Email,
            request.Address);

        await SignInCookieAsync(user);
        return Ok(ToProfileDto(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public IActionResult ChangePassword([FromBody] ChangePasswordRequest request)
    {
        _authUserService.ChangeOwnPassword(request.CurrentPassword, request.NewPassword);
        return Ok(new { message = "Đổi mật khẩu cá nhân thành công." });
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

    private static UserProfileDto ToProfileDto(User user) =>
        new(
            user.Id,
            user.UserCode,
            user.Username,
            user.FullName,
            user.Role,
            user.PhoneNumber,
            user.Email,
            user.Address);
}
