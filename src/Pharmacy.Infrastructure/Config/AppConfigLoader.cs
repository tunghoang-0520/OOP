using System.Text.Json;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Cấu hình tích hợp Google AI Studio (Gemini Vision API) cho nhận diện đơn thuốc.
/// </summary>
public sealed record GeminiAiConfig(
    string ApiKey,
    string Model,
    int TimeoutSeconds,
    bool EnableDemoFallback)
{
    public static GeminiAiConfig Default { get; } = new(string.Empty, "gemini-3.5-flash-lite", 30, true);
}

/// <summary>
/// Cấu hình tích hợp Google Drive API (OAuth 2.0) cho sao lưu và phục hồi đám mây.
/// </summary>
public sealed record GoogleDriveConfig(
    string ClientId,
    string ClientSecret,
    string RedirectUri)
{
    public static GoogleDriveConfig Default { get; } = new(string.Empty, string.Empty, string.Empty);

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret);
}

/// <summary>
/// Đối tượng cấu hình bất biến dùng chung cho toàn bộ ứng dụng TV1 ↔ TV2.
/// </summary>
public sealed record PharmacyAppConfig(
    string ConnectionString,
    int NearExpiryWarningDays,
    int PrescriptionValidityDays,
    int InvoiceCancelWindowHours,
    int CommandTimeoutSeconds,
    string LogDirectory,
    string SourceFilePath,
    GeminiAiConfig? GeminiAi = null,
    GoogleDriveConfig? GoogleDrive = null)
{
    public GeminiAiConfig EffectiveGeminiAi => GeminiAi ?? GeminiAiConfig.Default;
    public GoogleDriveConfig EffectiveGoogleDrive => GoogleDrive ?? GoogleDriveConfig.Default;
}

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
        int prescriptionValidityDays = ValidatePositive(appSection.PrescriptionValidityDays ?? 5, "AppSettings:PrescriptionValidityDays");
        int invoiceCancelWindowHours = ValidatePositive(appSection.InvoiceCancelWindowHours ?? 24, "AppSettings:InvoiceCancelWindowHours");
        int commandTimeoutSeconds = ValidatePositive(appSection.CommandTimeoutSeconds ?? 30, "AppSettings:CommandTimeoutSeconds");
        string logDirectory = string.IsNullOrWhiteSpace(appSection.LogDirectory)
            ? "logs"
            : appSection.LogDirectory.Trim();

        RawGeminiAiSection geminiSection = root?.GeminiAi ?? new RawGeminiAiSection();
        string? envApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(envApiKey))
        {
            envApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.User);
        }
        if (string.IsNullOrWhiteSpace(envApiKey))
        {
            envApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.Machine);
        }
        string geminiApiKey = !string.IsNullOrWhiteSpace(envApiKey)
            ? envApiKey.Trim()
            : (geminiSection.ApiKey?.Trim() ?? string.Empty);
        string geminiModel = string.IsNullOrWhiteSpace(geminiSection.Model)
            ? GeminiAiConfig.Default.Model
            : geminiSection.Model.Trim();
        int geminiTimeoutSeconds = ValidatePositive(
            geminiSection.TimeoutSeconds ?? GeminiAiConfig.Default.TimeoutSeconds,
            "GeminiAi:TimeoutSeconds");
        bool enableDemoFallback = geminiSection.EnableDemoFallback ?? GeminiAiConfig.Default.EnableDemoFallback;

        RawGoogleDriveSection driveSection = root?.GoogleDrive ?? new RawGoogleDriveSection();
        string driveClientId = Environment.GetEnvironmentVariable("GOOGLE_DRIVE_CLIENT_ID")?.Trim()
            ?? driveSection.ClientId?.Trim()
            ?? string.Empty;
        string driveClientSecret = Environment.GetEnvironmentVariable("GOOGLE_DRIVE_CLIENT_SECRET")?.Trim()
            ?? driveSection.ClientSecret?.Trim()
            ?? string.Empty;
        string driveRedirectUri = Environment.GetEnvironmentVariable("GOOGLE_DRIVE_REDIRECT_URI")?.Trim()
            ?? driveSection.RedirectUri?.Trim()
            ?? string.Empty;

        return new PharmacyAppConfig(
            ConnectionString: connectionString,
            NearExpiryWarningDays: nearExpiryWarningDays,
            PrescriptionValidityDays: prescriptionValidityDays,
            InvoiceCancelWindowHours: invoiceCancelWindowHours,
            CommandTimeoutSeconds: commandTimeoutSeconds,
            LogDirectory: logDirectory,
            SourceFilePath: resolvedPath,
            GeminiAi: new GeminiAiConfig(geminiApiKey, geminiModel, geminiTimeoutSeconds, enableDemoFallback),
            GoogleDrive: new GoogleDriveConfig(driveClientId, driveClientSecret, driveRedirectUri));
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
        public RawGeminiAiSection? GeminiAi { get; init; }
        public RawGoogleDriveSection? GoogleDrive { get; init; }
    }

    private sealed class RawConnectionStringsSection
    {
        public string? PharmacyDb { get; init; }
    }

    private sealed class RawAppSettingsSection
    {
        public int? NearExpiryWarningDays { get; init; }
        public int? PrescriptionValidityDays { get; init; }
        public int? InvoiceCancelWindowHours { get; init; }
        public int? CommandTimeoutSeconds { get; init; }
        public string? LogDirectory { get; init; }
    }

    private sealed class RawGeminiAiSection
    {
        public string? ApiKey { get; init; }
        public string? Model { get; init; }
        public int? TimeoutSeconds { get; init; }
        public bool? EnableDemoFallback { get; init; }
    }

    private sealed class RawGoogleDriveSection
    {
        public string? ClientId { get; init; }
        public string? ClientSecret { get; init; }
        public string? RedirectUri { get; init; }
    }
}
