using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

// Phân loại tên tệp, kiểm tra an toàn đường dẫn và xoay vòng bản sao lưu cũ (Retention Policy)
internal static class BackupRetentionPolicyHelper
{
    private const int MaxPreRestoreSnapshotsToKeep = 3;

    private static readonly string[] AllowedBackupExtensions =
    [
        ".bak.zip.enc",
        ".bak.zip",
        ".json.enc",
        ".json"
    ];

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
        => AllowedBackupExtensions.Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));

    public static int ApplyLocalRetentionPolicy(string backupDirectory, int dailyLimit, int weeklyLimit)
    {
        if (!Directory.Exists(backupDirectory))
        {
            return 0;
        }

        var allFiles = new DirectoryInfo(backupDirectory)
            .GetFiles("backup-*")
            .Where(f => IsAllowedBackupFileName(f.Name))
            .OrderByDescending(f => f.CreationTimeUtc)
            .ToList();

        int pruned = 0;
        foreach (FileInfo oldDaily in allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "DAILY").Skip(Math.Max(1, dailyLimit)))
        {
            oldDaily.Delete();
            pruned++;
        }

        foreach (FileInfo oldWeekly in allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "WEEKLY").Skip(Math.Max(0, weeklyLimit)))
        {
            oldWeekly.Delete();
            pruned++;
        }

        foreach (FileInfo oldPre in allFiles.Where(f => ClassifyFileName(f.Name).BackupType == "PRE_RESTORE").Skip(MaxPreRestoreSnapshotsToKeep))
        {
            oldPre.Delete();
            pruned++;
        }

        return pruned;
    }

    public static async Task ApplyDriveRetentionPolicyAsync(
        IGoogleDriveBackupStorage? googleDriveStorage,
        int dailyLimit,
        int weeklyLimit,
        CancellationToken cancellationToken)
    {
        if (googleDriveStorage is null)
        {
            return;
        }

        IReadOnlyList<GoogleDriveFileInfo> driveFiles = await googleDriveStorage.ListFilesAsync(cancellationToken);
        var ordered = driveFiles.OrderByDescending(f => f.CreatedAt).ToList();

        foreach (GoogleDriveFileInfo oldDaily in ordered.Where(f => ClassifyFileName(f.FileName).BackupType == "DAILY").Skip(Math.Max(1, dailyLimit)))
        {
            await googleDriveStorage.DeleteFileAsync(oldDaily.DriveFileId, cancellationToken);
        }

        foreach (GoogleDriveFileInfo oldWeekly in ordered.Where(f => ClassifyFileName(f.FileName).BackupType == "WEEKLY").Skip(Math.Max(0, weeklyLimit)))
        {
            await googleDriveStorage.DeleteFileAsync(oldWeekly.DriveFileId, cancellationToken);
        }
    }

    public static void ValidateSafeFileName(string fileName)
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

    public static string InsertSuffixBeforeExtension(string fileName, string suffix)
    {
        foreach (string ext in AllowedBackupExtensions)
        {
            if (fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
            {
                return fileName[..^ext.Length] + suffix + ext;
            }
        }

        return fileName + suffix;
    }

    public static void TryDeleteFile(string? path)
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
            // Dọn tệp tạm không chặn luồng chính
        }
    }
}
