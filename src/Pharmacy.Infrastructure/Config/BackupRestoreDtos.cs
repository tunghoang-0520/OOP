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
