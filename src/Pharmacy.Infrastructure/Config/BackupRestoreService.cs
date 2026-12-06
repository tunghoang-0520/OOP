using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Config;

// Điều phối Backup/Restore (Full DB & Config), đồng bộ Google Drive và kiểm soát Super Admin
public sealed class BackupRestoreService
{
    private readonly ISystemSettingRepository _settingRepo;
    private readonly ISystemConfigProvider _configProvider;
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _userContext;
    private readonly PharmacyAppConfig _appConfig;
    private readonly IAuditLogService? _auditLogService;
    private readonly IGoogleDriveBackupStorage? _googleDriveStorage;
    private readonly string _backupDirectory;

    public BackupRestoreService(
        ISystemSettingRepository settingRepo,
        ISystemConfigProvider configProvider,
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        ICurrentUserContext userContext,
        PharmacyAppConfig appConfig,
        IAuditLogService? auditLogService = null,
        IGoogleDriveBackupStorage? googleDriveStorage = null,
        string? backupDirectoryOverride = null)
    {
        _settingRepo = settingRepo ?? throw new ArgumentNullException(nameof(settingRepo));
        _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
        _userRepo = userRepo ?? throw new ArgumentNullException(nameof(userRepo));
        _passwordHasher = passwordHasher ?? throw new ArgumentNullException(nameof(passwordHasher));
        _userContext = userContext ?? throw new ArgumentNullException(nameof(userContext));
        _appConfig = appConfig ?? throw new ArgumentNullException(nameof(appConfig));
        _auditLogService = auditLogService;
        _googleDriveStorage = googleDriveStorage;
        _backupDirectory = string.IsNullOrWhiteSpace(backupDirectoryOverride)
            ? Path.Combine(appConfig.LogDirectory, "backups")
            : backupDirectoryOverride;
    }

    public async Task<BackupSnapshotListDto> ListBackupsAsync(CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        SystemBusinessConfig config = _configProvider.Current;

        var localFiles = Directory.Exists(_backupDirectory)
            ? new DirectoryInfo(_backupDirectory).GetFiles("backup-*").Where(f => IsAllowedBackupFileName(f.Name)).ToList()
            : [];

        IReadOnlyList<GoogleDriveFileInfo> driveFiles = [];
        GoogleDriveStatusDto driveStatus = _googleDriveStorage?.GetStatus()
            ?? new GoogleDriveStatusDto(false, false, string.Empty, config.GoogleDriveFolderName, string.Empty, config.GoogleDriveAutoUpload);

        if (_googleDriveStorage is not null && driveStatus.IsConnected)
        {
            try { driveFiles = await _googleDriveStorage.ListFilesAsync(cancellationToken); }
            catch { driveFiles = []; }
        }

        var merged = new Dictionary<string, BackupFileInfoDto>(StringComparer.OrdinalIgnoreCase);

        foreach (FileInfo f in localFiles)
        {
            (string scope, string backupType, bool isEncrypted) = ClassifyFileName(f.Name);
            merged[f.Name] = new BackupFileInfoDto(f.Name, scope, backupType, "LOCAL", null, isEncrypted, f.Length, f.CreationTime);
        }

        foreach (GoogleDriveFileInfo df in driveFiles.Where(d => IsAllowedBackupFileName(d.FileName)))
        {
            if (merged.TryGetValue(df.FileName, out BackupFileInfoDto? existing))
            {
                merged[df.FileName] = existing with { StorageLocation = "BOTH", DriveFileId = df.DriveFileId };
            }
            else
            {
                (string scope, string backupType, bool isEncrypted) = ClassifyFileName(df.FileName);
                merged[df.FileName] = new BackupFileInfoDto(df.FileName, scope, backupType, "GOOGLE_DRIVE", df.DriveFileId, isEncrypted, df.SizeBytes, df.CreatedAt);
            }
        }

        return new BackupSnapshotListDto(
            Files: merged.Values.OrderByDescending(f => f.CreatedAt).ToList(),
            DailyRetentionCount: config.BackupDailyRetentionCount,
            WeeklyRetentionCount: config.BackupWeeklyRetentionCount,
            EncryptionEnabled: config.BackupEncryptionEnabled,
            HasEncryptionPassword: !string.IsNullOrWhiteSpace(config.BackupEncryptionPassword),
            RestoreRequireSuperAdmin: config.RestoreRequireSuperAdmin,
            RestoreRequirePasswordReauth: config.RestoreRequirePasswordReauth,
            GoogleDrive: driveStatus);
    }

    public Task<BackupExecutionResultDto> CreateBackupAsync(
        string scope = "FULL_DB",
        string backupType = "DAILY",
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        return CreateBackupInternalAsync(scope, backupType, actorUserId, uploadToDrive: true, cancellationToken);
    }

    private async Task<BackupExecutionResultDto> CreateBackupInternalAsync(
        string scope,
        string backupType,
        int actorUserId,
        bool uploadToDrive,
        CancellationToken cancellationToken)
    {
        SystemBusinessConfig config = _configProvider.Current;
        string normalizedScope = string.Equals(scope, "CONFIG", StringComparison.OrdinalIgnoreCase) ? "CONFIG" : "FULL_DB";
        string normalizedType = NormalizeBackupType(backupType);

        if (config.BackupEncryptionEnabled && string.IsNullOrWhiteSpace(config.BackupEncryptionPassword))
        {
            throw new ValidationDomainException(
                "Đã bật mã hóa file sao lưu nhưng chưa thiết lập mật khẩu bảo vệ. Vui lòng nhập mật khẩu mã hóa trong cấu hình.");
        }

        Directory.CreateDirectory(_backupDirectory);

        bool encrypt = config.BackupEncryptionEnabled;
        string prefix = normalizedScope == "FULL_DB" ? "backup-db" : "backup-cfg";
        string ext = normalizedScope == "FULL_DB"
            ? (encrypt ? ".bak.zip.enc" : ".bak.zip")
            : (encrypt ? ".json.enc" : ".json");
        string typeToken = normalizedType switch { "WEEKLY" => "weekly", "PRE_RESTORE" => "prerestore", _ => "daily" };

        string fileName = $"{prefix}-{typeToken}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
        string fullPath = Path.Combine(_backupDirectory, fileName);

        if (normalizedScope == "FULL_DB")
        {
            await BackupSqlExecutor.CreateFullDatabaseBackupFileAsync(_appConfig, _backupDirectory, fullPath, encrypt, config.BackupEncryptionPassword, cancellationToken);
        }
        else
        {
            string createdBy = _userContext.Username ?? $"user#{actorUserId}";
            BackupSqlExecutor.CreateConfigBackupFile(_settingRepo, createdBy, fullPath, normalizedType, encrypt, config.BackupEncryptionPassword);
        }

        int pruned = BackupRetentionPolicyHelper.ApplyLocalRetentionPolicy(_backupDirectory, config.BackupDailyRetentionCount, config.BackupWeeklyRetentionCount);

        bool uploadedToDrive = false;
        string? driveFileId = null;
        string? driveWarning = null;

        if (uploadToDrive && config.GoogleDriveAutoUpload && _googleDriveStorage is not null && _googleDriveStorage.GetStatus().IsConnected)
        {
            try
            {
                GoogleDriveFileInfo uploaded = await _googleDriveStorage.UploadFileAsync(fullPath, fileName, cancellationToken);
                uploadedToDrive = true;
                driveFileId = uploaded.DriveFileId;
                await BackupRetentionPolicyHelper.ApplyDriveRetentionPolicyAsync(_googleDriveStorage, config.BackupDailyRetentionCount, config.BackupWeeklyRetentionCount, cancellationToken);
            }
            catch (Exception ex)
            {
                driveWarning = $"Đã lưu cục bộ nhưng tải lên Google Drive thất bại: {ex.Message}";
            }
        }

        var fileInfo = new FileInfo(fullPath);

        _auditLogService?.Record(
            "BACKUP_CREATED",
            "INFO",
            $"Tạo bản sao lưu {normalizedScope} '{fileName}' (Mã hóa: {(encrypt ? "AES-256" : "Không")}, Drive: {(uploadedToDrive ? "Đã đồng bộ" : "Chưa")}, Dọn {pruned} bản cũ).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return new BackupExecutionResultDto(
            CreatedFile: new BackupFileInfoDto(fileInfo.Name, normalizedScope, normalizedType, uploadedToDrive ? "BOTH" : "LOCAL", driveFileId, encrypt, fileInfo.Length, fileInfo.CreationTime),
            PrunedOldFilesCount: pruned,
            UploadedToGoogleDrive: uploadedToDrive,
            GoogleDriveWarning: driveWarning,
            ExecutedAt: DateTime.Now);
    }

    public async Task<RestoreExecutionResultDto> RestoreBackupAsync(
        string fileName,
        string? driveFileId = null,
        string? currentAccountPassword = null,
        string? backupDecryptionPassword = null,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        BackupRetentionPolicyHelper.ValidateSafeFileName(fileName);

        SystemBusinessConfig config = _configProvider.Current;
        User actor = AuthorizeRestoreActor(actorUserId, fileName, currentAccountPassword, config);

        (string scope, _, _) = ClassifyFileName(fileName);
        string localPath = Path.Combine(_backupDirectory, fileName);
        string? downloadedTempPath = null;

        try
        {
            string sourcePath = localPath;
            if (!File.Exists(sourcePath))
            {
                if (string.IsNullOrWhiteSpace(driveFileId) || _googleDriveStorage is null)
                {
                    throw new BusinessRuleException($"Không tìm thấy tệp sao lưu '{fileName}'.");
                }

                Directory.CreateDirectory(_backupDirectory);
                downloadedTempPath = Path.Combine(_backupDirectory, $"tmp-restore-{Guid.NewGuid():N}-{fileName}");
                await _googleDriveStorage.DownloadFileAsync(driveFileId, downloadedTempPath, cancellationToken);
                sourcePath = downloadedTempPath;
            }

            // Tạo bản dự phòng pre-restore trước khi ghi đè dữ liệu
            BackupExecutionResultDto preRestore = await CreateBackupInternalAsync(scope, "PRE_RESTORE", actor.Id, uploadToDrive: false, cancellationToken);

            int restoredSettingsCount = 0;
            if (scope == "FULL_DB")
            {
                await BackupSqlExecutor.RestoreFullDatabaseFromFileAsync(_appConfig, _backupDirectory, sourcePath, backupDecryptionPassword, config, cancellationToken);
            }
            else
            {
                restoredSettingsCount = BackupSqlExecutor.RestoreConfigFromFile(_settingRepo, sourcePath, backupDecryptionPassword, config, actorUserId);
            }

            _configProvider.UpdateCurrent(SystemConfigProvider.BuildInitialConfig(_appConfig, _settingRepo.GetAll()));

            _auditLogService?.Record(
                "BACKUP_RESTORED",
                "CRITICAL",
                $"Đã phục hồi (Restore {scope}) từ '{fileName}'. Bản dự phòng trước khi Restore: '{preRestore.CreatedFile.FileName}'.",
                actorUserId: actor.Id,
                actorUsername: actor.Username);

            return new RestoreExecutionResultDto(fileName, scope, restoredSettingsCount, preRestore.CreatedFile.FileName, actor.Username, DateTime.Now);
        }
        finally
        {
            BackupRetentionPolicyHelper.TryDeleteFile(downloadedTempPath);
        }
    }

    public async Task<BackupDownloadPayload> OpenBackupForDownloadAsync(
        string fileName,
        string? driveFileId = null,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        BackupRetentionPolicyHelper.ValidateSafeFileName(fileName);

        string localPath = Path.Combine(_backupDirectory, fileName);
        string contentType = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? "application/json" : "application/octet-stream";

        if (File.Exists(localPath))
        {
            return new BackupDownloadPayload(new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read), fileName, contentType, null);
        }

        if (!string.IsNullOrWhiteSpace(driveFileId) && _googleDriveStorage is not null)
        {
            Directory.CreateDirectory(_backupDirectory);
            string tempPath = Path.Combine(Path.GetTempPath(), $"pharmcare-dl-{Guid.NewGuid():N}-{fileName}");
            await _googleDriveStorage.DownloadFileAsync(driveFileId, tempPath, cancellationToken);
            return new BackupDownloadPayload(new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read), fileName, contentType, tempPath);
        }

        throw new BusinessRuleException($"Không tìm thấy tệp sao lưu '{fileName}' để tải xuống.");
    }

    public async Task<BackupFileInfoDto> UploadBackupAsync(
        Stream contentStream,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        string safeName = Path.GetFileName(originalFileName?.Trim() ?? string.Empty);
        BackupRetentionPolicyHelper.ValidateSafeFileName(safeName);

        if (!IsAllowedBackupFileName(safeName))
        {
            throw new ValidationDomainException("Định dạng tệp sao lưu không hợp lệ. Chỉ chấp nhận .bak.zip, .bak.zip.enc, .json hoặc .json.enc.");
        }

        Directory.CreateDirectory(_backupDirectory);
        string finalName = safeName.StartsWith("backup-", StringComparison.OrdinalIgnoreCase)
            ? safeName
            : $"backup-db-daily-{DateTime.Now:yyyyMMdd-HHmmss}-{safeName}";

        string destPath = Path.Combine(_backupDirectory, finalName);
        if (File.Exists(destPath))
        {
            finalName = BackupRetentionPolicyHelper.InsertSuffixBeforeExtension(finalName, $"-{Guid.NewGuid().ToString("N")[..6]}");
            destPath = Path.Combine(_backupDirectory, finalName);
        }

        await using (var fs = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await contentStream.CopyToAsync(fs, cancellationToken);
        }

        var fi = new FileInfo(destPath);
        if (fi.Length == 0)
        {
            BackupRetentionPolicyHelper.TryDeleteFile(destPath);
            throw new ValidationDomainException("Tệp sao lưu tải lên bị rỗng.");
        }

        (string scope, string backupType, bool isEncrypted) = ClassifyFileName(fi.Name);
        _auditLogService?.Record("BACKUP_UPLOADED", "INFO", $"Đã tải lên tệp sao lưu '{fi.Name}' ({fi.Length} bytes).", actorUserId, _userContext.Username);

        return new BackupFileInfoDto(fi.Name, scope, backupType, "LOCAL", null, isEncrypted, fi.Length, fi.CreationTime);
    }

    public async Task<DeleteBackupResultDto> DeleteBackupAsync(
        string fileName,
        string? driveFileId = null,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        BackupRetentionPolicyHelper.ValidateSafeFileName(fileName);

        bool deletedLocal = false;
        bool deletedDrive = false;

        string localPath = Path.Combine(_backupDirectory, fileName);
        if (File.Exists(localPath))
        {
            File.Delete(localPath);
            deletedLocal = true;
        }

        if (!string.IsNullOrWhiteSpace(driveFileId) && _googleDriveStorage is not null && _googleDriveStorage.GetStatus().IsConnected)
        {
            await _googleDriveStorage.DeleteFileAsync(driveFileId, cancellationToken);
            deletedDrive = true;
        }

        if (!deletedLocal && !deletedDrive)
        {
            throw new BusinessRuleException($"Không tìm thấy tệp sao lưu '{fileName}' để xóa.");
        }

        _auditLogService?.Record("BACKUP_DELETED", "WARNING", $"Đã xóa bản sao lưu '{fileName}' (Local: {deletedLocal}, Google Drive: {deletedDrive}).", actorUserId, _userContext.Username);
        return new DeleteBackupResultDto(fileName, deletedLocal, deletedDrive, DateTime.Now);
    }

    private User AuthorizeRestoreActor(int actorUserId, string fileName, string? currentAccountPassword, SystemBusinessConfig config)
    {
        User actor = _userRepo.GetById(actorUserId)
            ?? throw new BusinessRuleException("Không tìm thấy thông tin tài khoản đang thực hiện.");

        bool isSuperAdmin = actor.Role == UserRole.Admin &&
            (actor.Id == 1 || string.Equals(actor.Username, "admin", StringComparison.OrdinalIgnoreCase) || string.Equals(actor.Username, "superadmin", StringComparison.OrdinalIgnoreCase));

        if (config.RestoreRequireSuperAdmin && !isSuperAdmin)
        {
            _auditLogService?.RecordAnomaly("UNAUTHORIZED_RESTORE_ATTEMPT", $"Tài khoản '{actor.Username}' không phải Super Admin đã cố gắng chạy Phục hồi (Restore) tệp '{fileName}'.", actor.Id, actor.Username);
            throw new UnauthorizedAccessDomainException([UserRole.Admin], actor.Role, "Chính sách bảo mật chỉ cho phép tài khoản cấp cao nhất (Super Admin) thực hiện Phục hồi dữ liệu (Restore).");
        }

        if (config.RestoreRequirePasswordReauth)
        {
            if (string.IsNullOrWhiteSpace(currentAccountPassword))
            {
                throw new ValidationDomainException("Vui lòng nhập lại mật khẩu tài khoản hiện tại để xác thực thao tác Phục hồi (Restore).");
            }

            if (!actor.VerifyPassword(currentAccountPassword, _passwordHasher))
            {
                _auditLogService?.RecordAnomaly("FAILED_RESTORE_REAUTH", $"Xác thực lại mật khẩu thất bại khi chạy Restore tệp '{fileName}' bởi '{actor.Username}'.", actor.Id, actor.Username);
                throw new UnauthorizedAccessDomainException([UserRole.Admin], actor.Role, "Mật khẩu xác thực lại không chính xác. Đã hủy thao tác Restore.");
            }
        }

        return actor;
    }

    private static string NormalizeBackupType(string? backupType)
    {
        if (string.Equals(backupType, "WEEKLY", StringComparison.OrdinalIgnoreCase)) return "WEEKLY";
        if (string.Equals(backupType, "PRE_RESTORE", StringComparison.OrdinalIgnoreCase)) return "PRE_RESTORE";
        return "DAILY";
    }

    public static (string Scope, string BackupType, bool IsEncrypted) ClassifyFileName(string fileName)
        => BackupRetentionPolicyHelper.ClassifyFileName(fileName);

    public static bool IsAllowedBackupFileName(string fileName)
        => BackupRetentionPolicyHelper.IsAllowedBackupFileName(fileName);

    public static Task EncryptFileAsync(string inputFilePath, string outputFilePath, string password, CancellationToken cancellationToken = default)
        => BackupEncryptionHelper.EncryptFileAsync(inputFilePath, outputFilePath, password, cancellationToken);

    public static Task DecryptFileAsync(string inputFilePath, string outputFilePath, string password, CancellationToken cancellationToken = default)
        => BackupEncryptionHelper.DecryptFileAsync(inputFilePath, outputFilePath, password, cancellationToken);

    public static string EncryptString(string plainText, string password)
        => BackupEncryptionHelper.EncryptString(plainText, password);

    public static string DecryptString(string cipherPayload, string password)
        => BackupEncryptionHelper.DecryptString(cipherPayload, password);
}
