using System.Text.Json;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Đối tượng cấu hình bất biến dùng chung cho toàn bộ ứng dụng TV1 ↔ TV2.
/// </summary>
public sealed record PharmacyAppConfig(
    string ConnectionString,
    int NearExpiryWarningDays,
    int InvoiceCancelWindowHours,
    int CommandTimeoutSeconds,
    string LogDirectory,
    string SourceFilePath,
    string VietQrBankBin = "",
    string VietQrBankShortName = "",
    string VietQrAccountNumber = "",
    string VietQrAccountName = "",
    string? VietQrTransferPrefix = null);

/// <summary>
/// Bộ nạp cấu hình duy nhất đọc từ tệp appsettings.json (0 hard-code chuỗi kết nối hay đường dẫn máy).
/// </summary>
public static class AppConfigLoader
{
    public const string DefaultConfigFileName = "appsettings.json";
    public const string ConfigPathEnvironmentVariable = "PHARMACY_CONFIG_PATH";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>
    /// Nạp và kiểm tra hợp lệ toàn bộ cấu hình ứng dụng từ tệp JSON.
    /// </summary>
    public static PharmacyAppConfig Load(string? configFilePath = null)
    {
        string resolvedPath = ResolveConfigFilePath(configFilePath);

        if (!File.Exists(resolvedPath))
        {
            throw new DataAccessException(
                $"Không tìm thấy tệp cấu hình '{resolvedPath}'. " +
                "Vui lòng sao chép 'appsettings.example.json' thành 'appsettings.json' và điền chuỗi kết nối 'ConnectionStrings:PharmacyDb'.");
        }

        RawAppSettingsRoot? root;
        try
        {
            string json = File.ReadAllText(resolvedPath);
            root = JsonSerializer.Deserialize<RawAppSettingsRoot>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new DataAccessException(
                $"Tệp cấu hình '{resolvedPath}' có định dạng JSON không hợp lệ: {ex.Message}",
                ex);
        }
        catch (IOException ex)
        {
            throw new DataAccessException(
                $"Không thể đọc tệp cấu hình '{resolvedPath}': {ex.Message}",
                ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new DataAccessException(
                $"Không có quyền truy cập tệp cấu hình '{resolvedPath}': {ex.Message}",
                ex);
        }

        string? connectionString = root?.ConnectionStrings?.PharmacyDb?.Trim();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new DataAccessException(
                $"Thiếu chuỗi kết nối bắt buộc 'ConnectionStrings:PharmacyDb' trong tệp cấu hình '{resolvedPath}'.");
        }

        RawAppSettingsSection appSection = root?.AppSettings ?? new RawAppSettingsSection();

        int nearExpiryWarningDays = ValidatePositive(appSection.NearExpiryWarningDays ?? 30, "AppSettings:NearExpiryWarningDays");
        int invoiceCancelWindowHours = ValidatePositive(appSection.InvoiceCancelWindowHours ?? 24, "AppSettings:InvoiceCancelWindowHours");
        int commandTimeoutSeconds = ValidatePositive(appSection.CommandTimeoutSeconds ?? 30, "AppSettings:CommandTimeoutSeconds");
        string logDirectory = string.IsNullOrWhiteSpace(appSection.LogDirectory)
            ? "logs"
            : appSection.LogDirectory.Trim();

        RawVietQrSection vietQrSection = root?.VietQr ?? new RawVietQrSection();

        return new PharmacyAppConfig(
            ConnectionString: connectionString,
            NearExpiryWarningDays: nearExpiryWarningDays,
            InvoiceCancelWindowHours: invoiceCancelWindowHours,
            CommandTimeoutSeconds: commandTimeoutSeconds,
            LogDirectory: logDirectory,
            SourceFilePath: resolvedPath,
            VietQrBankBin: vietQrSection.BankBin?.Trim() ?? string.Empty,
            VietQrBankShortName: vietQrSection.BankShortName?.Trim() ?? string.Empty,
            VietQrAccountNumber: vietQrSection.AccountNumber?.Trim() ?? string.Empty,
            VietQrAccountName: vietQrSection.AccountName?.Trim() ?? string.Empty,
            VietQrTransferPrefix: string.IsNullOrWhiteSpace(vietQrSection.TransferPrefix)
                ? null
                : vietQrSection.TransferPrefix.Trim());
    }

    /// <summary>
    /// Đọc trực tiếp chuỗi kết nối cơ sở dữ liệu duy nhất từ appsettings.json.
    /// </summary>
    public static string GetConnectionString(string? configFilePath = null)
    {
        return Load(configFilePath).ConnectionString;
    }

    /// <summary>
    /// Xác định đường dẫn tệp cấu hình theo thứ tự ưu tiên:
    /// (1) tham số truyền vào, (2) biến môi trường PHARMACY_CONFIG_PATH,
    /// (3) thư mục chạy AppContext.BaseDirectory, (4) thư mục làm việc hiện tại.
    /// </summary>
    public static string ResolveConfigFilePath(string? explicitPath = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath.Trim());
        }

        string? envPath = Environment.GetEnvironmentVariable(ConfigPathEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            return Path.GetFullPath(envPath.Trim());
        }

        string baseDirCandidate = Path.Combine(AppContext.BaseDirectory, DefaultConfigFileName);
        if (File.Exists(baseDirCandidate))
        {
            return baseDirCandidate;
        }

        string currentDirCandidate = Path.Combine(Directory.GetCurrentDirectory(), DefaultConfigFileName);
        if (File.Exists(currentDirCandidate))
        {
            return currentDirCandidate;
        }

        return baseDirCandidate;
    }

    private static int ValidatePositive(int value, string settingName)
    {
        if (value <= 0)
        {
            throw new DataAccessException($"Tham số cấu hình '{settingName}' phải lớn hơn 0 (giá trị hiện tại: {value}).");
        }

        return value;
    }

    private sealed class RawAppSettingsRoot
    {
        public RawConnectionStringsSection? ConnectionStrings { get; init; }
        public RawAppSettingsSection? AppSettings { get; init; }
        public RawVietQrSection? VietQr { get; init; }
    }

    private sealed class RawVietQrSection
    {
        public string? BankBin { get; init; }
        public string? BankShortName { get; init; }
        public string? AccountNumber { get; init; }
        public string? AccountName { get; init; }
        public string? TransferPrefix { get; init; }
    }

    private sealed class RawConnectionStringsSection
    {
        public string? PharmacyDb { get; init; }
    }

    private sealed class RawAppSettingsSection
    {
        public int? NearExpiryWarningDays { get; init; }
        public int? InvoiceCancelWindowHours { get; init; }
        public int? CommandTimeoutSeconds { get; init; }
        public string? LogDirectory { get; init; }
    }
}
