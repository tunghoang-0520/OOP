using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    public sealed record CreateUserRequest(
        string UserCode,
        string Username,
        string Password,
        string FullName,
        UserRole Role,
        string? PhoneNumber,
        string? Email,
        string? Address);

    public sealed record UpdateUserRequest(
        string FullName,
        UserRole Role,
        string? PhoneNumber,
        string? Email,
        string? Address);

    public sealed record ResetPasswordRequest(string NewPassword);

    private readonly AuthUserService _authUserService;

    public UsersController(AuthUserService authUserService)
    {
        _authUserService = authUserService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<User>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] UserRole? role = null,
        [FromQuery] bool? isActive = null)
    {
        return Ok(_authUserService.SearchUsers(keyword, role, isActive));
    }

    [HttpPost]
    public ActionResult<User> Create([FromBody] CreateUserRequest request)
    {
        User user = _authUserService.CreateUser(
            request.UserCode,
            request.Username,
            request.Password,
            request.FullName,
            request.Role,
            request.PhoneNumber,
            request.Email,
            request.Address);
        return Ok(user);
    }

    [HttpPut("{id:int}")]
    public ActionResult<User> Update(int id, [FromBody] UpdateUserRequest request)
    {
        User user = _authUserService.UpdateUser(
            id,
            request.FullName,
            request.Role,
            request.PhoneNumber,
            request.Email,
            request.Address);
        return Ok(user);
    }

    [HttpPost("{id:int}/reset-password")]
    public IActionResult ResetPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        _authUserService.ResetUserPassword(id, request.NewPassword);
        return Ok(new { message = "Đặt lại mật khẩu thành công." });
    }

    [HttpPost("{id:int}/lock")]
    public ActionResult<User> Lock(int id)
    {
        return Ok(_authUserService.LockUser(id));
    }

    [HttpPost("{id:int}/unlock")]
    public ActionResult<User> Unlock(int id)
    {
        return Ok(_authUserService.UnlockUser(id));
    }
}
