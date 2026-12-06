using System.Collections.Concurrent;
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
    public sealed record CreateBackupRequest(string Scope = "FULL_DB", string BackupType = "DAILY");
    public sealed record RestoreBackupRequest(
        string FileName,
        string? DriveFileId = null,
        string? CurrentAccountPassword = null,
        string? BackupDecryptionPassword = null);
    public sealed record GoogleDriveAuthUrlResponse(string AuthUrl);

    private sealed record PendingDriveOAuthState(int ActorUserId, string ReturnOrigin, string RedirectUri, DateTimeOffset ExpiresAt);
    private static readonly ConcurrentDictionary<string, PendingDriveOAuthState> PendingDriveStates = new();

    private static readonly HashSet<string> AllowedLogoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    private const long MaxLogoFileSizeBytes = 2 * 1024 * 1024;
    private const long MaxBackupUploadBytes = 500L * 1024 * 1024;

    private readonly SystemSettingService _systemSettingService;
    private readonly IAuditLogService _auditLogService;
    private readonly BackupRestoreService _backupRestoreService;
    private readonly IGoogleDriveBackupStorage _googleDriveStorage;
    private readonly IWebHostEnvironment _environment;
    private readonly ICurrentUserContext _userContext;

    public SystemSettingsController(
        SystemSettingService systemSettingService,
        IAuditLogService auditLogService,
        BackupRestoreService backupRestoreService,
        IGoogleDriveBackupStorage googleDriveStorage,
        IWebHostEnvironment environment,
        ICurrentUserContext userContext)
    {
        _systemSettingService = systemSettingService;
        _auditLogService = auditLogService;
        _backupRestoreService = backupRestoreService;
        _googleDriveStorage = googleDriveStorage;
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

    [RbacFeature("backup-restore")]
    [HttpGet("backups")]
    public async Task<ActionResult<BackupSnapshotListDto>> ListBackups(CancellationToken cancellationToken)
    {
        return Ok(await _backupRestoreService.ListBackupsAsync(cancellationToken));
    }

    [RbacFeature("backup-restore")]
    [HttpPost("backups")]
    public async Task<ActionResult<BackupExecutionResultDto>> CreateBackup(
        [FromBody] CreateBackupRequest? request,
        CancellationToken cancellationToken)
    {
        return Ok(await _backupRestoreService.CreateBackupAsync(
            request?.Scope ?? "FULL_DB",
            request?.BackupType ?? "DAILY",
            cancellationToken));
    }

    [RbacFeature("backup-restore")]
    [HttpPost("backups/restore")]
    public async Task<ActionResult<RestoreExecutionResultDto>> RestoreBackup(
        [FromBody] RestoreBackupRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _backupRestoreService.RestoreBackupAsync(
            request.FileName,
            request.DriveFileId,
            request.CurrentAccountPassword,
            request.BackupDecryptionPassword,
            cancellationToken));
    }

    [RbacFeature("backup-restore")]
    [HttpGet("backups/download")]
    public async Task<IActionResult> DownloadBackup(
        [FromQuery] string fileName,
        [FromQuery] string? driveFileId,
        CancellationToken cancellationToken)
    {
        BackupDownloadPayload payload = await _backupRestoreService.OpenBackupForDownloadAsync(
            fileName,
            driveFileId,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(payload.TempFileToCleanup))
        {
            string tempPath = payload.TempFileToCleanup;
            HttpContext.Response.OnCompleted(() =>
            {
                try
                {
                    if (System.IO.File.Exists(tempPath))
                    {
                        System.IO.File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Best-effort temp cleanup.
                }

                return Task.CompletedTask;
            });
        }

        return File(payload.Stream, payload.ContentType, payload.FileName);
    }

    [RbacFeature("backup-restore")]
    [HttpPost("backups/upload")]
    [RequestSizeLimit(MaxBackupUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxBackupUploadBytes)]
    public async Task<ActionResult<BackupFileInfoDto>> UploadBackup(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp sao lưu để tải lên.");
        }

        await using Stream stream = file.OpenReadStream();
        BackupFileInfoDto created = await _backupRestoreService.UploadBackupAsync(stream, file.FileName, cancellationToken);
        return Ok(created);
    }

    [RbacFeature("backup-restore")]
    [HttpDelete("backups")]
    public async Task<ActionResult<DeleteBackupResultDto>> DeleteBackup(
        [FromQuery] string fileName,
        [FromQuery] string? driveFileId,
        CancellationToken cancellationToken)
    {
        return Ok(await _backupRestoreService.DeleteBackupAsync(fileName, driveFileId, cancellationToken));
    }

    [HttpGet("backups/google-drive/auth-url")]
    public ActionResult<GoogleDriveAuthUrlResponse> GetGoogleDriveAuthUrl([FromQuery] string? returnOrigin)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        CleanupExpiredDriveStates();

        string callbackUri = Url.Action(nameof(GoogleDriveOAuthCallback), "SystemSettings", null, Request.Scheme, Request.Host.Value)
            ?? $"{Request.Scheme}://{Request.Host}/api/system-settings/backups/google-drive/callback";

        string origin = !string.IsNullOrWhiteSpace(returnOrigin)
            ? returnOrigin.Trim().TrimEnd('/')
            : $"{Request.Scheme}://{Request.Host}";

        string state = Guid.NewGuid().ToString("N");
        PendingDriveStates[state] = new PendingDriveOAuthState(
            ActorUserId: actorUserId,
            ReturnOrigin: origin,
            RedirectUri: callbackUri,
            ExpiresAt: DateTimeOffset.UtcNow.AddMinutes(10));

        string authUrl = _googleDriveStorage.BuildAuthorizationUrl(callbackUri, state);
        return Ok(new GoogleDriveAuthUrlResponse(authUrl));
    }

    [AllowAnonymous]
    [HttpGet("backups/google-drive/callback")]
    public async Task<IActionResult> GoogleDriveOAuthCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken cancellationToken)
    {
        string fallbackRedirect = "/backup-restore";
        if (string.IsNullOrWhiteSpace(state) || !PendingDriveStates.TryRemove(state, out PendingDriveOAuthState? pending) || pending.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return Redirect($"{fallbackRedirect}?gdrive=error&reason=invalid_state");
        }

        string targetBase = $"{pending.ReturnOrigin}/backup-restore";
        if (!string.IsNullOrWhiteSpace(error))
        {
            return Redirect($"{targetBase}?gdrive=error&reason={Uri.EscapeDataString(error)}");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Redirect($"{targetBase}?gdrive=error&reason=missing_code");
        }

        try
        {
            GoogleDriveStatusDto status = await _googleDriveStorage.CompleteAuthorizationAsync(
                code,
                pending.RedirectUri,
                pending.ActorUserId,
                cancellationToken);

            _auditLogService.Record(
                "GOOGLE_DRIVE_CONNECTED",
                "INFO",
                $"Đã kết nối Google Drive ({status.ConnectedEmail}) vào thư mục '{status.FolderName}'.",
                actorUserId: pending.ActorUserId);

            return Redirect($"{targetBase}?gdrive=connected");
        }
        catch (Exception ex)
        {
            return Redirect($"{targetBase}?gdrive=error&reason={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [HttpPost("backups/google-drive/disconnect")]
    public async Task<ActionResult<GoogleDriveStatusDto>> DisconnectGoogleDrive(CancellationToken cancellationToken)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        await _googleDriveStorage.DisconnectAsync(actorUserId, cancellationToken);
        _auditLogService.Record(
            "GOOGLE_DRIVE_DISCONNECTED",
            "WARNING",
            "Đã ngắt kết nối tài khoản Google Drive khỏi hệ thống sao lưu.",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return Ok(_googleDriveStorage.GetStatus());
    }

    private static void CleanupExpiredDriveStates()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        foreach (KeyValuePair<string, PendingDriveOAuthState> kvp in PendingDriveStates)
        {
            if (kvp.Value.ExpiresAt < now)
            {
                PendingDriveStates.TryRemove(kvp.Key, out _);
            }
        }
    }
}
