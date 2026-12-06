using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

// Thực thi sao lưu & phục hồi SQL Server (.bak.zip) và cấu hình JSON
internal static class BackupSqlExecutor
{
    public static void CreateConfigBackupFile(
        ISystemSettingRepository settingRepo,
        string createdBy,
        string destinationPath,
        string normalizedType,
        bool encrypt,
        string encryptionPassword)
    {
        IReadOnlyList<SystemSettingRecord> settings = settingRepo.GetAll();
        var payload = new
        {
            CreatedAt = DateTime.Now,
            CreatedBy = createdBy,
            BackupType = normalizedType,
            Settings = settings
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        string content = encrypt
            ? BackupEncryptionHelper.EncryptString(json, encryptionPassword)
            : json;

        File.WriteAllText(destinationPath, content, Encoding.UTF8);
    }

    public static int RestoreConfigFromFile(
        ISystemSettingRepository settingRepo,
        string sourcePath,
        string? backupDecryptionPassword,
        SystemBusinessConfig config,
        int actorUserId)
    {
        string raw = File.ReadAllText(sourcePath, Encoding.UTF8);
        string json = raw.StartsWith(BackupEncryptionHelper.TextEncryptedHeader, StringComparison.Ordinal)
            ? BackupEncryptionHelper.DecryptString(raw, BackupEncryptionHelper.ResolveDecryptionPassword(backupDecryptionPassword, config))
            : raw;

        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("Settings", out JsonElement settingsElement) ||
            settingsElement.ValueKind != JsonValueKind.Array)
        {
            return 0;
        }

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

        if (items.Count == 0)
        {
            return 0;
        }

        settingRepo.UpsertMany(items, actorUserId, DateTime.Now);
        return items.Count;
    }

    public static async Task CreateFullDatabaseBackupFileAsync(
        PharmacyAppConfig appConfig,
        string backupDirectory,
        string destinationPath,
        bool encrypt,
        string encryptionPassword,
        CancellationToken cancellationToken)
    {
        var connBuilder = new SqlConnectionStringBuilder(appConfig.ConnectionString);
        string databaseName = string.IsNullOrWhiteSpace(connBuilder.InitialCatalog) ? "PharmacyManagementDB" : connBuilder.InitialCatalog;

        string stagingDir = await ResolveSqlStagingDirectoryAsync(connBuilder, backupDirectory, cancellationToken);
        string rawBakPath = Path.Combine(stagingDir, $"pharmcare-stage-{Guid.NewGuid():N}.bak");
        string tempZipPath = Path.Combine(Path.GetTempPath(), $"pharmcare-stage-{Guid.NewGuid():N}.zip");

        try
        {
            var masterBuilder = new SqlConnectionStringBuilder(appConfig.ConnectionString) { InitialCatalog = "master" };
            await using (var conn = new SqlConnection(masterBuilder.ConnectionString))
            {
                await conn.OpenAsync(cancellationToken);
                string escapedDb = databaseName.Replace("]", "]]");
                string sql = $"BACKUP DATABASE [{escapedDb}] TO DISK = @bakPath WITH INIT, FORMAT, NAME = @backupName;";
                await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = Math.Max(appConfig.CommandTimeoutSeconds, 300) };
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
                await BackupEncryptionHelper.EncryptFileAsync(tempZipPath, destinationPath, encryptionPassword, cancellationToken);
            }
            else
            {
                File.Move(tempZipPath, destinationPath, overwrite: true);
            }
        }
        finally
        {
            BackupRetentionPolicyHelper.TryDeleteFile(rawBakPath);
            BackupRetentionPolicyHelper.TryDeleteFile(tempZipPath);
        }
    }

    public static async Task RestoreFullDatabaseFromFileAsync(
        PharmacyAppConfig appConfig,
        string backupDirectory,
        string sourcePath,
        string? backupDecryptionPassword,
        SystemBusinessConfig config,
        CancellationToken cancellationToken)
    {
        var connBuilder = new SqlConnectionStringBuilder(appConfig.ConnectionString);
        string databaseName = string.IsNullOrWhiteSpace(connBuilder.InitialCatalog) ? "PharmacyManagementDB" : connBuilder.InitialCatalog;

        string stagingDir = await ResolveSqlStagingDirectoryAsync(connBuilder, backupDirectory, cancellationToken);
        string tempZipPath = Path.Combine(Path.GetTempPath(), $"pharmcare-restore-{Guid.NewGuid():N}.zip");
        string rawBakPath = Path.Combine(stagingDir, $"pharmcare-restore-{Guid.NewGuid():N}.bak");

        try
        {
            if (BackupEncryptionHelper.IsBinaryEncryptedFile(sourcePath))
            {
                string password = BackupEncryptionHelper.ResolveDecryptionPassword(backupDecryptionPassword, config);
                await BackupEncryptionHelper.DecryptFileAsync(sourcePath, tempZipPath, password, cancellationToken);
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

            var masterBuilder = new SqlConnectionStringBuilder(appConfig.ConnectionString) { InitialCatalog = "master" };
            string escapedDb = databaseName.Replace("]", "]]");
            await using var conn = new SqlConnection(masterBuilder.ConnectionString);
            await conn.OpenAsync(cancellationToken);

            try
            {
                // Chuyển SINGLE_USER để ngắt kết nối hiện tại trước khi RESTORE REPLACE
                await using (var singleUserCmd = new SqlCommand($"ALTER DATABASE [{escapedDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;", conn)
                {
                    CommandTimeout = Math.Max(appConfig.CommandTimeoutSeconds, 120)
                })
                {
                    await singleUserCmd.ExecuteNonQueryAsync(cancellationToken);
                }

                await using (var restoreCmd = new SqlCommand($"RESTORE DATABASE [{escapedDb}] FROM DISK = @bakPath WITH REPLACE;", conn)
                {
                    CommandTimeout = Math.Max(appConfig.CommandTimeoutSeconds, 300)
                })
                {
                    restoreCmd.Parameters.AddWithValue("@bakPath", rawBakPath);
                    await restoreCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }
            finally
            {
                await using var multiUserCmd = new SqlCommand($"IF DB_ID(@dbName) IS NOT NULL ALTER DATABASE [{escapedDb}] SET MULTI_USER;", conn)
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
            BackupRetentionPolicyHelper.TryDeleteFile(tempZipPath);
            BackupRetentionPolicyHelper.TryDeleteFile(rawBakPath);
        }
    }

    private static async Task<string> ResolveSqlStagingDirectoryAsync(
        SqlConnectionStringBuilder connBuilder,
        string backupDirectory,
        CancellationToken cancellationToken)
    {
        try
        {
            var masterBuilder = new SqlConnectionStringBuilder(connBuilder.ConnectionString) { InitialCatalog = "master" };
            await using var conn = new SqlConnection(masterBuilder.ConnectionString);
            await conn.OpenAsync(cancellationToken);
            await using var cmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500));", conn);
            string? sqlBackupPath = await cmd.ExecuteScalarAsync(cancellationToken) as string;
            if (!string.IsNullOrWhiteSpace(sqlBackupPath) && Directory.Exists(sqlBackupPath))
            {
                return sqlBackupPath;
            }
        }
        catch
        {
            // Fallback về thư mục backup nội bộ
        }

        Directory.CreateDirectory(backupDirectory);
        return Path.GetFullPath(backupDirectory);
    }
}
