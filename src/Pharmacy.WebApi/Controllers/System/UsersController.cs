using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("users")]
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private static readonly HashSet<string> AllowedDegreeImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    private const long MaxDegreeImageSizeBytes = 5 * 1024 * 1024;

    public sealed record CreateUserRequest(
        string? UserCode,
        string Username,
        string Password,
        string FullName,
        UserRole Role = UserRole.Pharmacist,
        string? PhoneNumber = null,
        string? Email = null,
        string? Address = null,
        string? Degree = null,
        string? DegreeNumber = null,
        string? DegreeIssuedBy = null,
        DateTime? DegreeIssuedDate = null,
        string? DegreeImageUrl = null);

    public sealed record UpdateUserRequest(
        string FullName,
        UserRole? Role = null,
        string? PhoneNumber = null,
        string? Email = null,
        string? Address = null,
        string? Degree = null,
        string? DegreeNumber = null,
        string? DegreeIssuedBy = null,
        DateTime? DegreeIssuedDate = null,
        string? DegreeImageUrl = null);

    public sealed record ChangeUserRoleRequest(UserRole Role);
    public sealed record ResetPasswordRequest(string NewPassword);
    public sealed record UploadDegreeImageResponse(string ImageUrl);

    private readonly AuthUserService _authUserService;
    private readonly IWebHostEnvironment _environment;
    private readonly ICurrentUserContext _userContext;

    public UsersController(
        AuthUserService authUserService,
        IWebHostEnvironment environment,
        ICurrentUserContext userContext)
    {
        _authUserService = authUserService;
        _environment = environment;
        _userContext = userContext;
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
            request.UserCode ?? string.Empty,
            request.Username,
            request.Password,
            request.FullName,
            request.Role,
            request.PhoneNumber,
            request.Email,
            request.Address,
            request.Degree,
            request.DegreeNumber,
            request.DegreeIssuedBy,
            request.DegreeIssuedDate,
            request.DegreeImageUrl);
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
            request.Address,
            request.Degree,
            request.DegreeNumber,
            request.DegreeIssuedBy,
            request.DegreeIssuedDate,
            request.DegreeImageUrl);
        return Ok(user);
    }

    [HttpPut("{id:int}/role")]
    public ActionResult<User> ChangeRole(int id, [FromBody] ChangeUserRoleRequest request)
    {
        return Ok(_authUserService.ChangeUserRole(id, request.Role));
    }

    [HttpPost("degree-image")]
    [RequestSizeLimit(MaxDegreeImageSizeBytes)]
    public async Task<ActionResult<UploadDegreeImageResponse>> UploadDegreeImage(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp ảnh bằng cấp hoặc chứng chỉ để tải lên.");
        }

        if (file.Length > MaxDegreeImageSizeBytes)
        {
            throw new ValidationDomainException("Kích thước ảnh bằng cấp/chứng chỉ không được vượt quá 5 MB.");
        }

        string ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedDegreeImageExtensions.Contains(ext))
        {
            throw new ValidationDomainException("Định dạng ảnh không hợp lệ. Chỉ hỗ trợ PNG, JPG, JPEG hoặc WEBP.");
        }

        string webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        string uploadDir = Path.Combine(webRoot, "uploads", "degrees");
        Directory.CreateDirectory(uploadDir);

        string fileName = $"degree-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        string fullPath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return Ok(new UploadDegreeImageResponse($"/uploads/degrees/{fileName}"));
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

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        _authUserService.DeleteUser(id);
        return Ok(new { message = "Xóa tài khoản thành công." });
    }
}
