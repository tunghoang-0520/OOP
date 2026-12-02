using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Config;

public sealed record BackupFileInfoDto(
    string FileName,
    string Scope,           // FULL_DB | CONFIG
    string BackupType,      // DAILY | WEEKLY | PRE_RESTORE
    string StorageLocation, // LOCAL | GOOGLE_DRIVE | BOTH
    string? DriveFileId,
    bool IsEncrypted,
    long SizeBytes,
    DateTime CreatedAt);

public sealed record BackupSnapshotListDto(
    IReadOnlyList<BackupFileInfoDto> Files,
    int DailyRetentionCount,
    int WeeklyRetentionCount,
    bool EncryptionEnabled,
    bool HasEncryptionPassword,
    bool RestoreRequireSuperAdmin,
    bool RestoreRequirePasswordReauth,
    GoogleDriveStatusDto GoogleDrive);

public sealed record BackupExecutionResultDto(
    BackupFileInfoDto CreatedFile,
    int PrunedOldFilesCount,
    bool UploadedToGoogleDrive,
    string? GoogleDriveWarning,
    DateTime ExecutedAt);

public sealed record RestoreExecutionResultDto(
    string RestoredFileName,
    string Scope,
    int RestoredSettingsCount,
    string? PreRestoreBackupFileName,
    string RestoredByUsername,
    DateTime ExecutedAt);

public sealed record DeleteBackupResultDto(
    string FileName,
    bool DeletedLocal,
    bool DeletedGoogleDrive,
    DateTime ExecutedAt);

public sealed record BackupDownloadPayload(
    Stream Stream,
    string FileName,
    string ContentType,
    string? TempFileToCleanup);

/// <summary>
/// Dịch vụ Sao lưu và Phục hồi (Backup và Restore):
/// - Hỗ trợ Full Database SQL Server (.bak.zip / .bak.zip.enc) và Cấu hình hệ thống (.json / .json.enc).
/// - Đồng bộ Google Drive API v3 (OAuth 2.0), hỗ trợ Download, Upload, Delete.
/// - Chính sách xoay vòng (Daily/Weekly Retention), mã hóa AES-256, Pre-restore snapshot và kiểm soát Super Admin.
/// </summary>
public sealed class BackupRestoreService
{
    private const string TextEncryptedHeader = "PHARMCARE_ENC_V1:";
    private static readonly byte[] BinaryEncryptedHeader = Encoding.ASCII.GetBytes("PHARMCARE_BIN_ENC_V1:");
    private const int MaxPreRestoreSnapshotsToKeep = 3;

    private static readonly string[] AllowedBackupExtensions =
    [
        ".bak.zip.enc",
        ".bak.zip",
        ".json.enc",
        ".json"
    ];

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
            ? new DirectoryInfo(_backupDirectory)
                .GetFiles("backup-*")
                .Where(f => IsAllowedBackupFileName(f.Name))
                .ToList()
            : [];

        IReadOnlyList<GoogleDriveFileInfo> driveFiles = [];
        GoogleDriveStatusDto driveStatus = _googleDriveStorage?.GetStatus()
            ?? new GoogleDriveStatusDto(false, false, string.Empty, config.GoogleDriveFolderName, string.Empty, config.GoogleDriveAutoUpload);

        if (_googleDriveStorage is not null && driveStatus.IsConnected)
        {
            try
            {
                driveFiles = await _googleDriveStorage.ListFilesAsync(cancellationToken);
            }
            catch
            {
                driveFiles = [];
            }
        }

        var merged = new Dictionary<string, BackupFileInfoDto>(StringComparer.OrdinalIgnoreCase);

        foreach (FileInfo f in localFiles)
        {
            (string scope, string backupType, bool isEncrypted) = ClassifyFileName(f.Name);
            merged[f.Name] = new BackupFileInfoDto(
                FileName: f.Name,
                Scope: scope,
                BackupType: backupType,
                StorageLocation: "LOCAL",
                DriveFileId: null,
                IsEncrypted: isEncrypted,
                SizeBytes: f.Length,
                CreatedAt: f.CreationTime);
        }

        foreach (GoogleDriveFileInfo df in driveFiles)
        {
            if (!IsAllowedBackupFileName(df.FileName))
            {
                continue;
            }

            if (merged.TryGetValue(df.FileName, out BackupFileInfoDto? existing))
            {
                merged[df.FileName] = existing with
                {
                    StorageLocation = "BOTH",
                    DriveFileId = df.DriveFileId
                };
            }
            else
            {
                (string scope, string backupType, bool isEncrypted) = ClassifyFileName(df.FileName);
                merged[df.FileName] = new BackupFileInfoDto(
                    FileName: df.FileName,
                    Scope: scope,
                    BackupType: backupType,
                    StorageLocation: "GOOGLE_DRIVE",
                    DriveFileId: df.DriveFileId,
                    IsEncrypted: isEncrypted,
                    SizeBytes: df.SizeBytes,
                    CreatedAt: df.CreatedAt);
            }
        }

        List<BackupFileInfoDto> ordered = merged.Values
            .OrderByDescending(f => f.CreatedAt)
            .ToList();

        return new BackupSnapshotListDto(
            Files: ordered,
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
        string normalizedScope = NormalizeScope(scope);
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

        string typeToken = normalizedType switch
        {
            "WEEKLY" => "weekly",
            "PRE_RESTORE" => "prerestore",
            _ => "daily"
        };

        string fileName = $"{prefix}-{typeToken}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
        string fullPath = Path.Combine(_backupDirectory, fileName);

        if (normalizedScope == "FULL_DB")
        {
            await CreateFullDatabaseBackupFileAsync(fullPath, encrypt, config.BackupEncryptionPassword, cancellationToken);
        }
        else
        {
            CreateConfigBackupFile(fullPath, normalizedType, actorUserId, encrypt, config.BackupEncryptionPassword);
        }

        int pruned = ApplyLocalRetentionPolicy(config.BackupDailyRetentionCount, config.BackupWeeklyRetentionCount);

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
                await ApplyDriveRetentionPolicyAsync(config.BackupDailyRetentionCount, config.BackupWeeklyRetentionCount, cancellationToken);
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
            CreatedFile: new BackupFileInfoDto(
                FileName: fileInfo.Name,
                Scope: normalizedScope,
                BackupType: normalizedType,
                StorageLocation: uploadedToDrive ? "BOTH" : "LOCAL",
                DriveFileId: driveFileId,
                IsEncrypted: encrypt,
                SizeBytes: fileInfo.Length,
                CreatedAt: fileInfo.CreationTime),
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

        ValidateSafeFileName(fileName);

        SystemBusinessConfig config = _configProvider.Current;
        User actor = _userRepo.GetById(actorUserId)
            ?? throw new BusinessRuleException("Không tìm thấy thông tin tài khoản đang thực hiện.");

        if (config.RestoreRequireSuperAdmin && !IsSuperAdmin(actor))
        {
            _auditLogService?.RecordAnomaly(
                "UNAUTHORIZED_RESTORE_ATTEMPT",
                $"Tài khoản '{actor.Username}' không phải Super Admin đã cố gắng chạy Phục hồi (Restore) tệp '{fileName}'.",
                actorUserId: actor.Id,
                actorUsername: actor.Username);
            throw new UnauthorizedAccessDomainException(
                [UserRole.Admin],
                actor.Role,
                "Chính sách bảo mật chỉ cho phép tài khoản cấp cao nhất (Super Admin) thực hiện Phục hồi dữ liệu (Restore).");
        }

        if (config.RestoreRequirePasswordReauth)
        {
            if (string.IsNullOrWhiteSpace(currentAccountPassword))
            {
                throw new ValidationDomainException("Vui lòng nhập lại mật khẩu tài khoản hiện tại để xác thực thao tác Phục hồi (Restore).");
            }

            if (!actor.VerifyPassword(currentAccountPassword, _passwordHasher))
            {
                _auditLogService?.RecordAnomaly(
                    "FAILED_RESTORE_REAUTH",
                    $"Xác thực lại mật khẩu thất bại khi chạy Restore tệp '{fileName}' bởi '{actor.Username}'.",
                    actorUserId: actor.Id,
                    actorUsername: actor.Username);
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    actor.Role,
                    "Mật khẩu xác thực lại không chính xác. Đã hủy thao tác Restore.");
            }
        }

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

            // Tạo bản sao lưu dự phòng pre-restore trước khi ghi đè dữ liệu
            BackupExecutionResultDto preRestore = await CreateBackupInternalAsync(
                scope: scope,
                backupType: "PRE_RESTORE",
                actorUserId: actor.Id,
                uploadToDrive: false,
                cancellationToken: cancellationToken);

            int restoredSettingsCount = 0;
            if (scope == "FULL_DB")
            {
                await RestoreFullDatabaseFromFileAsync(sourcePath, backupDecryptionPassword, config, cancellationToken);
            }
            else
            {
                restoredSettingsCount = RestoreConfigFromFile(sourcePath, backupDecryptionPassword, config, actorUserId);
            }

            // Nạp lại cấu hình runtime từ DB sau khi phục hồi
            IReadOnlyList<SystemSettingRecord> latestSettings = _settingRepo.GetAll();
            _configProvider.UpdateCurrent(SystemConfigProvider.BuildInitialConfig(_appConfig, latestSettings));

            _auditLogService?.Record(
                "BACKUP_RESTORED",
                "CRITICAL",
                $"Đã phục hồi (Restore {scope}) từ '{fileName}'. Bản dự phòng trước khi Restore: '{preRestore.CreatedFile.FileName}'.",
                actorUserId: actor.Id,
                actorUsername: actor.Username);

            return new RestoreExecutionResultDto(
                RestoredFileName: fileName,
                Scope: scope,
                RestoredSettingsCount: restoredSettingsCount,
                PreRestoreBackupFileName: preRestore.CreatedFile.FileName,
                RestoredByUsername: actor.Username,
                ExecutedAt: DateTime.Now);
        }
        finally
        {
            TryDeleteFile(downloadedTempPath);
        }
    }

    public async Task<BackupDownloadPayload> OpenBackupForDownloadAsync(
        string fileName,
        string? driveFileId = null,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        ValidateSafeFileName(fileName);

        string localPath = Path.Combine(_backupDirectory, fileName);
        string contentType = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? "application/json"
            : "application/octet-stream";

        if (File.Exists(localPath))
        {
            var stream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return new BackupDownloadPayload(stream, fileName, contentType, null);
        }

        if (!string.IsNullOrWhiteSpace(driveFileId) && _googleDriveStorage is not null)
        {
            Directory.CreateDirectory(_backupDirectory);
            string tempPath = Path.Combine(Path.GetTempPath(), $"pharmcare-dl-{Guid.NewGuid():N}-{fileName}");
            await _googleDriveStorage.DownloadFileAsync(driveFileId, tempPath, cancellationToken);
            var stream = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return new BackupDownloadPayload(stream, fileName, contentType, tempPath);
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
        ValidateSafeFileName(safeName);

        if (!IsAllowedBackupFileName(safeName))
        {
            throw new ValidationDomainException(
                "Định dạng tệp sao lưu không hợp lệ. Chỉ chấp nhận .bak.zip, .bak.zip.enc, .json hoặc .json.enc.");
        }

        Directory.CreateDirectory(_backupDirectory);

        string finalName = safeName.StartsWith("backup-", StringComparison.OrdinalIgnoreCase)
            ? safeName
            : $"backup-db-daily-{DateTime.Now:yyyyMMdd-HHmmss}-{safeName}";

        string destPath = Path.Combine(_backupDirectory, finalName);
        if (File.Exists(destPath))
        {
            string stamp = Guid.NewGuid().ToString("N")[..6];
            finalName = InsertSuffixBeforeExtension(finalName, $"-{stamp}");
            destPath = Path.Combine(_backupDirectory, finalName);
        }

        await using (var fs = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await contentStream.CopyToAsync(fs, cancellationToken);
        }

        var fi = new FileInfo(destPath);
        if (fi.Length == 0)
        {
            TryDeleteFile(destPath);
            throw new ValidationDomainException("Tệp sao lưu tải lên bị rỗng.");
        }

        (string scope, string backupType, bool isEncrypted) = ClassifyFileName(fi.Name);

        _auditLogService?.Record(
            "BACKUP_UPLOADED",
            "INFO",
            $"Đã tải lên tệp sao lưu '{fi.Name}' ({fi.Length} bytes).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return new BackupFileInfoDto(
            FileName: fi.Name,
            Scope: scope,
            BackupType: backupType,
            StorageLocation: "LOCAL",
            DriveFileId: null,
            IsEncrypted: isEncrypted,
            SizeBytes: fi.Length,
            CreatedAt: fi.CreationTime);
    }

    public async Task<DeleteBackupResultDto> DeleteBackupAsync(
        string fileName,
        string? driveFileId = null,
        CancellationToken cancellationToken = default)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        ValidateSafeFileName(fileName);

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

        _auditLogService?.Record(
            "BACKUP_DELETED",
            "WARNING",
            $"Đã xóa bản sao lưu '{fileName}' (Local: {deletedLocal}, Google Drive: {deletedDrive}).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return new DeleteBackupResultDto(fileName, deletedLocal, deletedDrive, DateTime.Now);
    }

    private void CreateConfigBackupFile(
        string destinationPath,
        string normalizedType,
        int actorUserId,
        bool encrypt,
        string encryptionPassword)
    {
        IReadOnlyList<SystemSettingRecord> settings = _settingRepo.GetAll();
        var payload = new
        {
            CreatedAt = DateTime.Now,
            CreatedBy = _userContext.Username ?? $"user#{actorUserId}",
            BackupType = normalizedType,
            Settings = settings
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        string content = encrypt
            ? EncryptString(json, encryptionPassword)
            : json;

        File.WriteAllText(destinationPath, content, Encoding.UTF8);
    }

    private async Task CreateFullDatabaseBackupFileAsync(
        string destinationPath,
        bool encrypt,
        string encryptionPassword,
        CancellationToken cancellationToken)
    {
        var connBuilder = new SqlConnectionStringBuilder(_appConfig.ConnectionString);
        string databaseName = string.IsNullOrWhiteSpace(connBuilder.InitialCatalog)
            ? "PharmacyManagementDB"
            : connBuilder.InitialCatalog;

        string stagingDir = await ResolveSqlStagingDirectoryAsync(connBuilder, cancellationToken);
        string rawBakPath = Path.Combine(stagingDir, $"pharmcare-stage-{Guid.NewGuid():N}.bak");
        string tempZipPath = Path.Combine(Path.GetTempPath(), $"pharmcare-stage-{Guid.NewGuid():N}.zip");

        try
        {
            var masterBuilder = new SqlConnectionStringBuilder(_appConfig.ConnectionString)
            {
                InitialCatalog = "master"
            };

            await using (var conn = new SqlConnection(masterBuilder.ConnectionString))
            {
                await conn.OpenAsync(cancellationToken);
                string escapedDb = databaseName.Replace("]", "]]");
                string sql = $"BACKUP DATABASE [{escapedDb}] TO DISK = @bakPath WITH INIT, FORMAT, NAME = @backupName;";
                await using var cmd = new SqlCommand(sql, conn)
                {
                    CommandTimeout = Math.Max(_appConfig.CommandTimeoutSeconds, 300)
                };
                cmd.Parameters.AddWithValue("@bakPath", rawBakPath);
                cmd.Parameters.AddWithValue("@backupName", $"PharmCare Full Backup {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            if (!File.Exists(rawBakPath))
            {
                throw new BusinessRuleException(
                    $"SQL Server đã chạy lệnh BACKUP nhưng ứng dụng không truy cập được tệp '{rawBakPath}'. Vui lòng kiểm tra quyền thư mục.");
            }

            using (var zipStream = new FileStream(tempZipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(rawBakPath, $"{databaseName}.bak", CompressionLevel.Optimal);
            }

            if (encrypt)
            {
                await EncryptFileAsync(tempZipPath, destinationPath, encryptionPassword, cancellationToken);
            }
            else
            {
                File.Move(tempZipPath, destinationPath, overwrite: true);
            }
        }
        finally
        {
            TryDeleteFile(rawBakPath);
            TryDeleteFile(tempZipPath);
        }
    }

    private int RestoreConfigFromFile(
        string sourcePath,
        string? backupDecryptionPassword,
        SystemBusinessConfig config,
        int actorUserId)
    {
        string raw = File.ReadAllText(sourcePath, Encoding.UTF8);
        string json;
        if (raw.StartsWith(TextEncryptedHeader, StringComparison.Ordinal))
        {
            string password = ResolveDecryptionPassword(backupDecryptionPassword, config);
            json = DecryptString(raw, password);
        }
        else
        {
            json = raw;
        }

        using JsonDocument doc = JsonDocument.Parse(json);
        int restoredCount = 0;
        if (doc.RootElement.TryGetProperty("Settings", out JsonElement settingsElement) &&
            settingsElement.ValueKind == JsonValueKind.Array)
        {
            var items = new List<SystemSettingWriteItem>();
            foreach (JsonElement item in settingsElement.EnumerateArray())
            {
                string? key = item.GetProperty("SettingKey").GetString();
                string? val = item.GetProperty("SettingValue").GetString();
                string? desc = item.TryGetProperty("Description", out JsonElement descProp) ? descProp.GetString() : null;
                if (!string.IsNullOrWhiteSpace(key) && val is not null)
                {
                    items.Add(new SystemSettingWriteItem(key, val, desc));
                }
            }

            if (items.Count > 0)
            {
                _settingRepo.UpsertMany(items, actorUserId, DateTime.Now);
                restoredCount = items.Count;
            }
        }

        return restoredCount;
    }

    private async Task RestoreFullDatabaseFromFileAsync(
        string sourcePath,
        string? backupDecryptionPassword,
        SystemBusinessConfig config,
        CancellationToken cancellationToken)
    {
        var connBuilder = new SqlConnectionStringBuilder(_appConfig.ConnectionString);
        string databaseName = string.IsNullOrWhiteSpace(connBuilder.InitialCatalog)
            ? "PharmacyManagementDB"
            : connBuilder.InitialCatalog;

        string stagingDir = await ResolveSqlStagingDirectoryAsync(connBuilder, cancellationToken);
        string tempZipPath = Path.Combine(Path.GetTempPath(), $"pharmcare-restore-{Guid.NewGuid():N}.zip");
        string rawBakPath = Path.Combine(stagingDir, $"pharmcare-restore-{Guid.NewGuid():N}.bak");

        try
        {
            if (IsBinaryEncryptedFile(sourcePath))
            {
                string password = ResolveDecryptionPassword(backupDecryptionPassword, config);
                await DecryptFileAsync(sourcePath, tempZipPath, password, cancellationToken);
            }
            else
            {
                File.Copy(sourcePath, tempZipPath, overwrite: true);
            }

            using (var archive = ZipFile.OpenRead(tempZipPath))
            {
                ZipArchiveEntry? bakEntry = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                    ?? archive.Entries.FirstOrDefault();

                if (bakEntry is null)
                {
                    throw new ValidationDomainException("Tệp sao lưu .zip không chứa tệp .bak hợp lệ.");
                }

                bakEntry.ExtractToFile(rawBakPath, overwrite: true);
            }

            SqlConnection.ClearAllPools();

            var masterBuilder = new SqlConnectionStringBuilder(_appConfig.ConnectionString)
            {
                InitialCatalog = "master"
            };

            string escapedDb = databaseName.Replace("]", "]]");
            await using var conn = new SqlConnection(masterBuilder.ConnectionString);
            await conn.OpenAsync(cancellationToken);

            try
            {
                await using (var singleUserCmd = new SqlCommand(
                    $"ALTER DATABASE [{escapedDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;", conn)
                {
                    CommandTimeout = Math.Max(_appConfig.CommandTimeoutSeconds, 120)
                })
                {
                    await singleUserCmd.ExecuteNonQueryAsync(cancellationToken);
                }

                await using (var restoreCmd = new SqlCommand(
                    $"RESTORE DATABASE [{escapedDb}] FROM DISK = @bakPath WITH REPLACE;", conn)
                {
                    CommandTimeout = Math.Max(_appConfig.CommandTimeoutSeconds, 300)
                })
                {
                    restoreCmd.Parameters.AddWithValue("@bakPath", rawBakPath);
                    await restoreCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }
            finally
            {
                await using var multiUserCmd = new SqlCommand(
                    $"IF DB_ID(@dbName) IS NOT NULL ALTER DATABASE [{escapedDb}] SET MULTI_USER;", conn)
                {
                    CommandTimeout = 60
                };
                multiUserCmd.Parameters.AddWithValue("@dbName", databaseName);
                await multiUserCmd.ExecuteNonQueryAsync(CancellationToken.None);
                SqlConnection.ClearAllPools();
            }
        }
        finally
        {
            TryDeleteFile(tempZipPath);
            TryDeleteFile(rawBakPath);
        }
    }

    private async Task<string> ResolveSqlStagingDirectoryAsync(
        SqlConnectionStringBuilder connBuilder,
        CancellationToken cancellationToken)
    {
        try
        {
            var masterBuilder = new SqlConnectionStringBuilder(connBuilder.ConnectionString)
            {
                InitialCatalog = "master"
            };
            await using var conn = new SqlConnection(masterBuilder.ConnectionString);
            await conn.OpenAsync(cancellationToken);
            await using var cmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500));", conn);
            object? result = await cmd.ExecuteScalarAsync(cancellationToken);
            string? sqlBackupPath = result as string;
            if (!string.IsNullOrWhiteSpace(sqlBackupPath) && Directory.Exists(sqlBackupPath))
            {
                return sqlBackupPath;
            }
        }
        catch
        {
            // Fall back to app backup directory below.
        }

        Directory.CreateDirectory(_backupDirectory);
        return Path.GetFullPath(_backupDirectory);
    }

    public static (string Scope, string BackupType, bool IsEncrypted) ClassifyFileName(string fileName)
    {
        string scope = fileName.Contains(".bak.", StringComparison.OrdinalIgnoreCase) ||
                       fileName.StartsWith("backup-db-", StringComparison.OrdinalIgnoreCase)
            ? "FULL_DB"
            : "CONFIG";

        string backupType = fileName.Contains("-weekly-", StringComparison.OrdinalIgnoreCase)
            ? "WEEKLY"
            : fileName.Contains("-prerestore-", StringComparison.OrdinalIgnoreCase)
                ? "PRE_RESTORE"
                : "DAILY";

        bool isEncrypted = fileName.EndsWith(".enc", StringComparison.OrdinalIgnoreCase);
        return (scope, backupType, isEncrypted);
    }

    public static bool IsAllowedBackupFileName(string fileName)
    {
        return AllowedBackupExtensions.Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    private int ApplyLocalRetentionPolicy(int dailyLimit, int weeklyLimit)
    {
        if (!Directory.Exists(_backupDirectory))
        {
            return 0;
        }

        var allFiles = new DirectoryInfo(_backupDirectory)
            .GetFiles("backup-*")
            .Where(f => IsAllowedBackupFileName(f.Name))
            .OrderByDescending(f => f.CreationTimeUtc)
            .ToList();

        int pruned = 0;
        var dailyFiles = allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "DAILY").ToList();
        var weeklyFiles = allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "WEEKLY").ToList();
        var preRestoreFiles = allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "PRE_RESTORE").ToList();

        foreach (FileInfo oldDaily in dailyFiles.Skip(Math.Max(1, dailyLimit)))
        {
            oldDaily.Delete();
            pruned++;
        }

        foreach (FileInfo oldWeekly in weeklyFiles.Skip(Math.Max(0, weeklyLimit)))
        {
            oldWeekly.Delete();
            pruned++;
        }

        foreach (FileInfo oldPre in preRestoreFiles.Skip(MaxPreRestoreSnapshotsToKeep))
        {
            oldPre.Delete();
            pruned++;
        }

        return pruned;
    }

    private async Task ApplyDriveRetentionPolicyAsync(int dailyLimit, int weeklyLimit, CancellationToken cancellationToken)
    {
        if (_googleDriveStorage is null)
        {
            return;
        }

        IReadOnlyList<GoogleDriveFileInfo> driveFiles = await _googleDriveStorage.ListFilesAsync(cancellationToken);
        var ordered = driveFiles.OrderByDescending(f => f.CreatedAt).ToList();

        var dailyFiles = ordered.Where(f => ClassifyFileName(f.FileName).BackupType == "DAILY").ToList();
        var weeklyFiles = ordered.Where(f => ClassifyFileName(f.FileName).BackupType == "WEEKLY").ToList();

        foreach (GoogleDriveFileInfo oldDaily in dailyFiles.Skip(Math.Max(1, dailyLimit)))
        {
            await _googleDriveStorage.DeleteFileAsync(oldDaily.DriveFileId, cancellationToken);
        }

        foreach (GoogleDriveFileInfo oldWeekly in weeklyFiles.Skip(Math.Max(0, weeklyLimit)))
        {
            await _googleDriveStorage.DeleteFileAsync(oldWeekly.DriveFileId, cancellationToken);
        }
    }

    private static string ResolveDecryptionPassword(string? backupDecryptionPassword, SystemBusinessConfig config)
    {
        string password = !string.IsNullOrWhiteSpace(backupDecryptionPassword)
            ? backupDecryptionPassword.Trim()
            : config.BackupEncryptionPassword;

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationDomainException("Tệp sao lưu đã được mã hóa. Vui lòng nhập mật khẩu giải mã tệp backup.");
        }

        return password;
    }

    private static string NormalizeScope(string? scope)
    {
        return string.Equals(scope, "CONFIG", StringComparison.OrdinalIgnoreCase)
            ? "CONFIG"
            : "FULL_DB";
    }

    private static string NormalizeBackupType(string? backupType)
    {
        if (string.Equals(backupType, "WEEKLY", StringComparison.OrdinalIgnoreCase))
        {
            return "WEEKLY";
        }

        if (string.Equals(backupType, "PRE_RESTORE", StringComparison.OrdinalIgnoreCase))
        {
            return "PRE_RESTORE";
        }

        return "DAILY";
    }

    private static void ValidateSafeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            fileName.Contains("..") ||
            fileName.Contains('/') ||
            fileName.Contains('\\'))
        {
            throw new ValidationDomainException("Tên tệp sao lưu không hợp lệ.");
        }
    }

    private static string InsertSuffixBeforeExtension(string fileName, string suffix)
    {
        foreach (string ext in AllowedBackupExtensions)
        {
            if (fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
            {
                string stem = fileName[..^ext.Length];
                return stem + suffix + ext;
            }
        }

        return fileName + suffix;
    }

    private static bool IsSuperAdmin(User user)
    {
        return user.Role == UserRole.Admin &&
               (user.Id == 1 ||
                string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(user.Username, "superadmin", StringComparison.OrdinalIgnoreCase));
    }

    private static void TryDeleteFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort temp cleanup.
        }
    }

    public static async Task EncryptFileAsync(
        string inputFilePath,
        string outputFilePath,
        string password,
        CancellationToken cancellationToken = default)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        await using var outStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await outStream.WriteAsync(BinaryEncryptedHeader, cancellationToken);
        await outStream.WriteAsync(salt, cancellationToken);
        await outStream.WriteAsync(aes.IV, cancellationToken);

        await using var crypto = new CryptoStream(outStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await using var inStream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        await inStream.CopyToAsync(crypto, cancellationToken);
        await crypto.FlushFinalBlockAsync(cancellationToken);
    }

    public static async Task DecryptFileAsync(
        string inputFilePath,
        string outputFilePath,
        string password,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var inStream = new FileStream(inputFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] headerBuf = new byte[BinaryEncryptedHeader.Length];
            await inStream.ReadExactlyAsync(headerBuf, cancellationToken);
            if (!headerBuf.AsSpan().SequenceEqual(BinaryEncryptedHeader))
            {
                throw new ValidationDomainException("Định dạng tệp sao lưu mã hóa không hợp lệ.");
            }

            byte[] salt = new byte[16];
            byte[] iv = new byte[16];
            await inStream.ReadExactlyAsync(salt, cancellationToken);
            await inStream.ReadExactlyAsync(iv, cancellationToken);

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            await using var crypto = new CryptoStream(inStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
            await using var outStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await crypto.CopyToAsync(outStream, cancellationToken);
        }
        catch (ValidationDomainException)
        {
            throw;
        }
        catch (Exception)
        {
            TryDeleteFile(outputFilePath);
            throw new ValidationDomainException("Mật khẩu giải mã file sao lưu không chính xác hoặc tệp đã bị hỏng.");
        }
    }

    private static bool IsBinaryEncryptedFile(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (fs.Length < BinaryEncryptedHeader.Length)
        {
            return false;
        }

        byte[] header = new byte[BinaryEncryptedHeader.Length];
        int read = fs.Read(header, 0, header.Length);
        return read == BinaryEncryptedHeader.Length && header.AsSpan().SequenceEqual(BinaryEncryptedHeader);
    }

    public static string EncryptString(string plainText, string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using MemoryStream ms = new();
        ms.Write(salt, 0, salt.Length);
        ms.Write(aes.IV, 0, aes.IV.Length);
        using (var crypto = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
        using (var writer = new StreamWriter(crypto, Encoding.UTF8))
        {
            writer.Write(plainText);
        }

        return TextEncryptedHeader + Convert.ToBase64String(ms.ToArray());
    }

    public static string DecryptString(string cipherPayload, string password)
    {
        try
        {
            string base64 = cipherPayload[TextEncryptedHeader.Length..];
            byte[] allBytes = Convert.FromBase64String(base64);
            byte[] salt = allBytes[..16];
            byte[] iv = allBytes[16..32];
            byte[] cipherBytes = allBytes[32..];

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var ms = new MemoryStream(cipherBytes);
            using var crypto = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var reader = new StreamReader(crypto, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch (Exception)
        {
            throw new ValidationDomainException("Mật khẩu giải mã file sao lưu không chính xác hoặc tệp đã bị hỏng.");
        }
    }
}
