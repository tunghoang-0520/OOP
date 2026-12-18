using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/system-settings")]
public sealed class SystemSettingsController : ControllerBase
{
    private static readonly HashSet<string> AllowedLogoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    private const long MaxLogoFileSizeBytes = 2 * 1024 * 1024;

    private readonly SystemSettingService _systemSettingService;
    private readonly IAuditLogService _auditLogService;
    private readonly IWebHostEnvironment _environment;
    private readonly ICurrentUserContext _userContext;

    public SystemSettingsController(
        SystemSettingService systemSettingService,
        IAuditLogService auditLogService,
        IWebHostEnvironment environment,
        ICurrentUserContext userContext)
    {
        _systemSettingService = systemSettingService;
        _auditLogService = auditLogService;
        _environment = environment;
        _userContext = userContext;
    }

    [AllowAnonymous]
    [HttpGet("pharmacy-profile")]
    public ActionResult<PharmacyProfileDto> GetPharmacyProfile()
    {
        return Ok(_systemSettingService.GetPharmacyProfile());
    }

    [HttpGet("print-peripherals")]
    public ActionResult<PrintPeripheralsConfigDto> GetPrintPeripheralsConfig()
    {
        return Ok(_systemSettingService.GetPrintPeripheralsConfig());
    }

    [RbacFeature("system-settings")]
    [HttpGet]
    public ActionResult<SystemSettingsSnapshotDto> GetSettings()
    {
        return Ok(_systemSettingService.GetSettings());
    }

    [RbacFeature("system-settings")]
    [HttpPut]
    public ActionResult<SystemSettingsSnapshotDto> UpdateSettings([FromBody] UpdateSystemSettingsRequest request)
    {
        return Ok(_systemSettingService.UpdateSettings(request));
    }

    [RbacFeature("system-settings")]
    [HttpPost("pharmacy-logo")]
    [RequestSizeLimit(MaxLogoFileSizeBytes)]
    public async Task<ActionResult<PharmacyProfileDto>> UploadPharmacyLogo(IFormFile? file, CancellationToken cancellationToken)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp hình ảnh logo để tải lên.");
        }

        if (file.Length > MaxLogoFileSizeBytes)
        {
            throw new ValidationDomainException("Kích thước logo không được vượt quá 2 MB.");
        }

        string ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedLogoExtensions.Contains(ext))
        {
            throw new ValidationDomainException("Định dạng logo không hợp lệ. Chỉ hỗ trợ PNG, JPG, JPEG hoặc WEBP.");
        }

        string webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        string uploadDir = Path.Combine(webRoot, "uploads", "logo");
        Directory.CreateDirectory(uploadDir);

        string fileName = $"pharmacy-logo-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        string fullPath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        string relativeUrl = $"/uploads/logo/{fileName}";
        return Ok(_systemSettingService.UpdatePharmacyLogo(relativeUrl));
    }

    [RbacFeature("system-settings")]
    [HttpPost("reset")]
    public ActionResult<SystemSettingsSnapshotDto> ResetToDefaults()
    {
        return Ok(_systemSettingService.ResetToDefaults());
    }

    [HttpGet("audit-logs")]
    public ActionResult<AuditLogSnapshotDto> GetAuditLogs([FromQuery] int limit = 50)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return Ok(_auditLogService.GetSnapshot(limit));
    }

    [HttpPost("audit-logs/cleanup")]
    public ActionResult<AuditLogCleanupResultDto> PurgeExpiredAuditLogs()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return Ok(_auditLogService.PurgeExpiredLogs());
    }
}
