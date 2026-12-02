using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Config;

public static class SystemSettingKeys
{
    // Nhóm 1: Nghiệp vụ & Cảnh báo
    public const string NearExpiryWarningDays = "NearExpiryWarningDays";
    public const string PrescriptionValidityDays = "PrescriptionValidityDays";
    public const string InvoiceCancelWindowHours = "InvoiceCancelWindowHours";
    public const string ReturnWindowDays = "ReturnWindowDays";

    // Nhóm 2: Ưu đãi & Khuyến mãi mặc định
    public const string BulkOrderMinimumSubtotal = "BulkOrderMinimumSubtotal";
    public const string BulkOrderDiscountPercent = "BulkOrderDiscountPercent";
    public const string BulkOrderMaxDiscountCap = "BulkOrderMaxDiscountCap";

    // Nhóm 3: AI Quét đơn thuốc (Gemini Vision)
    public const string GeminiApiKey = "GeminiApiKey";
    public const string GeminiModel = "GeminiModel";
    public const string GeminiTimeoutSeconds = "GeminiTimeoutSeconds";
    public const string GeminiEnableDemoFallback = "GeminiEnableDemoFallback";

    // Nhóm 4: Kỹ thuật & Hệ thống
    public const string CommandTimeoutSeconds = "CommandTimeoutSeconds";
    public const string LogDirectory = "LogDirectory";

    // Nhóm 5: Email SMTP & OTP (Email gửi thật, SMS chạy Demo)
    public const string SmtpHost = "SmtpHost";
    public const string SmtpPort = "SmtpPort";
    public const string SmtpUser = "SmtpUser";
    public const string SmtpPassword = "SmtpPassword";
    public const string FromEmail = "FromEmail";
    public const string SmtpUseSsl = "SmtpUseSsl";
    public const string OtpEnableDemoFallback = "OtpEnableDemoFallback";

    // Nhóm 0: Thông tin định danh & Pháp lý nhà thuốc (Chuẩn GPP)
    public const string PharmacyName = "PharmacyName";
    public const string PharmacyAddress = "PharmacyAddress";
    public const string PharmacyHotline = "PharmacyHotline";
    public const string PharmacyEmail = "PharmacyEmail";
    public const string PharmacyLogoUrl = "PharmacyLogoUrl";
    public const string PharmacyTaxCode = "PharmacyTaxCode";
    public const string BusinessLicenseNumber = "BusinessLicenseNumber";
    public const string GppCertificateNumber = "GppCertificateNumber";
    public const string ChiefPharmacistName = "ChiefPharmacistName";

    // Nhóm 6: Quy tắc Kho & Cảnh báo Dược phẩm
    public const string NearExpiryLockDays = "NearExpiryLockDays";
    public const string AllowAdminOverrideNearExpiryLock = "AllowAdminOverrideNearExpiryLock";
    public const string DefaultMinStockThreshold = "DefaultMinStockThreshold";
    public const string DefaultMaxStockThreshold = "DefaultMaxStockThreshold";
    public const string DefaultStockOutStrategy = "DefaultStockOutStrategy";
    public const string StandardUnits = "StandardUnits";
    public const string DoseRoundingMode = "DoseRoundingMode";

    // Nhóm 7: Cấu hình Bán hàng, Giá & Thuế
    public const string RxProfitMarginPercent = "RxProfitMarginPercent";
    public const string OtcProfitMarginPercent = "OtcProfitMarginPercent";
    public const string SupplementProfitMarginPercent = "SupplementProfitMarginPercent";
    public const string CosmeticProfitMarginPercent = "CosmeticProfitMarginPercent";
    public const string AllowStaffManualDiscount = "AllowStaffManualDiscount";
    public const string DrugVatRatePercent = "DrugVatRatePercent";
    public const string MedicalSupplyCosmeticVatRatePercent = "MedicalSupplyCosmeticVatRatePercent";
    public const string RequireOriginalInvoiceForReturn = "RequireOriginalInvoiceForReturn";
    public const string LoyaltyEarnAmountPerPoint = "LoyaltyEarnAmountPerPoint";
    public const string LoyaltyPointRedemptionValue = "LoyaltyPointRedemptionValue";
    public const string MaxLoyaltyRedeemPercent = "MaxLoyaltyRedeemPercent";

    // Nhóm 8: Cấu hình Mẫu in & Thiết bị ngoại vi
    public const string ReceiptPaperSize = "ReceiptPaperSize";
    public const string ReceiptGreetingMessage = "ReceiptGreetingMessage";
    public const string ReceiptUsageNote = "ReceiptUsageNote";
    public const string ShowPaymentQrOnReceipt = "ShowPaymentQrOnReceipt";
    public const string BarcodeLabelSize = "BarcodeLabelSize";
    public const string BarcodeShowDrugName = "BarcodeShowDrugName";
    public const string BarcodeShowCode = "BarcodeShowCode";
    public const string BarcodeShowPrice = "BarcodeShowPrice";
    public const string BarcodeShowExpiryDate = "BarcodeShowExpiryDate";
    public const string ReceiptPrinterPort = "ReceiptPrinterPort";
    public const string BarcodePrinterPort = "BarcodePrinterPort";
    public const string BarcodeScannerPort = "BarcodeScannerPort";
    public const string CashDrawerPort = "CashDrawerPort";

    // Nhóm 9: Bảo mật & Kiểm soát truy cập
    public const string MaxFailedLoginAttempts = "MaxFailedLoginAttempts";
    public const string AccountLockoutDurationMinutes = "AccountLockoutDurationMinutes";
    public const string PasswordMinLength = "PasswordMinLength";
    public const string PasswordRequireUppercase = "PasswordRequireUppercase";
    public const string PasswordRequireDigit = "PasswordRequireDigit";
    public const string PasswordRequireSpecialChar = "PasswordRequireSpecialChar";
    public const string PasswordExpirationDays = "PasswordExpirationDays";
    public const string PasswordHistoryCount = "PasswordHistoryCount";
    public const string RestrictCashierByIpOrDevice = "RestrictCashierByIpOrDevice";
    public const string AllowedCounterIpsOrDevices = "AllowedCounterIpsOrDevices";
    public const string RequireAdmin2FaLogin = "RequireAdmin2FaLogin";
    public const string RequireOtpForHighRiskActions = "RequireOtpForHighRiskActions";
    public const string TwoFactorDeliveryChannel = "TwoFactorDeliveryChannel";

    // Nhóm 10: Nhật ký & Giám sát (Audit Log)
    public const string AuditLogRetentionDays = "AuditLogRetentionDays";
    public const string EnableAnomalyAlerts = "EnableAnomalyAlerts";
    public const string AnomalyAlertChannel = "AnomalyAlertChannel";
    public const string AnomalyAlertRecipient = "AnomalyAlertRecipient";
    public const string AnomalyAlertHighValueCancelThreshold = "AnomalyAlertHighValueCancelThreshold";
    public const string WorkingHoursStart = "WorkingHoursStart";
    public const string WorkingHoursEnd = "WorkingHoursEnd";

    // Nhóm 11: Sao lưu & Phục hồi (Backup & Restore)
    public const string BackupDailyRetentionCount = "BackupDailyRetentionCount";
    public const string BackupWeeklyRetentionCount = "BackupWeeklyRetentionCount";
    public const string BackupEncryptionEnabled = "BackupEncryptionEnabled";
    public const string BackupEncryptionPassword = "BackupEncryptionPassword";
    public const string RestoreRequireSuperAdmin = "RestoreRequireSuperAdmin";
    public const string RestoreRequirePasswordReauth = "RestoreRequirePasswordReauth";
    public const string GoogleDriveAutoUpload = "GoogleDriveAutoUpload";
    public const string GoogleDriveFolderName = "GoogleDriveFolderName";
    public const string GoogleDriveFolderId = "GoogleDriveFolderId";
    public const string GoogleDriveConnectedEmail = "GoogleDriveConnectedEmail";
    public const string GoogleDriveEncryptedRefreshToken = "GoogleDriveEncryptedRefreshToken";
}

public sealed record PharmacyProfileDto(
    string PharmacyName,
    string PharmacyAddress,
    string PharmacyHotline,
    string PharmacyEmail,
    string PharmacyLogoUrl,
    string PharmacyTaxCode,
    string BusinessLicenseNumber,
    string GppCertificateNumber,
    string ChiefPharmacistName);

public sealed record PrintPeripheralsConfigDto(
    string ReceiptPaperSize,
    string ReceiptGreetingMessage,
    string ReceiptUsageNote,
    bool ShowPaymentQrOnReceipt,
    string BarcodeLabelSize,
    bool BarcodeShowDrugName,
    bool BarcodeShowCode,
    bool BarcodeShowPrice,
    bool BarcodeShowExpiryDate,
    string ReceiptPrinterPort,
    string BarcodePrinterPort,
    string BarcodeScannerPort,
    string CashDrawerPort);

public sealed record SystemSettingItemDto(
    string Key,
    string Category,
    string ValueType, // "number" | "text" | "secret" | "boolean" | "select"
    string Label,
    string Unit,
    string Description,
    string Value,
    string DefaultValue,
    int? MinValue,
    int? MaxValue,
    IReadOnlyList<string>? Options,
    bool HasSecretValue,
    string? UpdatedByName,
    DateTime? UpdatedAt);

public sealed record SystemSettingsSnapshotDto(
    IReadOnlyList<SystemSettingItemDto> Items,
    string? LastUpdatedByName,
    DateTime? LastUpdatedAt);

public sealed record UpdateSystemSettingsRequest(
    int NearExpiryWarningDays,
    int PrescriptionValidityDays,
    int InvoiceCancelWindowHours,
    int ReturnWindowDays,
    int? BulkOrderMinimumSubtotal = null,
    int? BulkOrderDiscountPercent = null,
    int? BulkOrderMaxDiscountCap = null,
    int? CommandTimeoutSeconds = null,
    string? LogDirectory = null,
    string? GeminiApiKey = null,
    bool ClearGeminiApiKey = false,
    string? GeminiModel = null,
    int? GeminiTimeoutSeconds = null,
    bool? GeminiEnableDemoFallback = null,
    string? SmtpHost = null,
    int? SmtpPort = null,
    string? SmtpUser = null,
    string? SmtpPassword = null,
    bool ClearSmtpPassword = false,
    string? FromEmail = null,
    bool? SmtpUseSsl = null,
    bool? OtpEnableDemoFallback = null,
    string? PharmacyName = null,
    string? PharmacyAddress = null,
    string? PharmacyHotline = null,
    string? PharmacyEmail = null,
    string? PharmacyLogoUrl = null,
    string? PharmacyTaxCode = null,
    string? BusinessLicenseNumber = null,
    string? GppCertificateNumber = null,
    string? ChiefPharmacistName = null,
    int? NearExpiryLockDays = null,
    bool? AllowAdminOverrideNearExpiryLock = null,
    int? DefaultMinStockThreshold = null,
    int? DefaultMaxStockThreshold = null,
    string? DefaultStockOutStrategy = null,
    string? StandardUnits = null,
    string? DoseRoundingMode = null,
    int? RxProfitMarginPercent = null,
    int? OtcProfitMarginPercent = null,
    int? SupplementProfitMarginPercent = null,
    int? CosmeticProfitMarginPercent = null,
    bool? AllowStaffManualDiscount = null,
    int? DrugVatRatePercent = null,
    int? MedicalSupplyCosmeticVatRatePercent = null,
    bool? RequireOriginalInvoiceForReturn = null,
    int? LoyaltyEarnAmountPerPoint = null,
    int? LoyaltyPointRedemptionValue = null,
    int? MaxLoyaltyRedeemPercent = null,
    string? ReceiptPaperSize = null,
    string? ReceiptGreetingMessage = null,
    string? ReceiptUsageNote = null,
    bool? ShowPaymentQrOnReceipt = null,
    string? BarcodeLabelSize = null,
    bool? BarcodeShowDrugName = null,
    bool? BarcodeShowCode = null,
    bool? BarcodeShowPrice = null,
    bool? BarcodeShowExpiryDate = null,
    string? ReceiptPrinterPort = null,
    string? BarcodePrinterPort = null,
    string? BarcodeScannerPort = null,
    string? CashDrawerPort = null,
    // Nhóm 9: Bảo mật & Kiểm soát truy cập
    int? MaxFailedLoginAttempts = null,
    int? AccountLockoutDurationMinutes = null,
    int? PasswordMinLength = null,
    bool? PasswordRequireUppercase = null,
    bool? PasswordRequireDigit = null,
    bool? PasswordRequireSpecialChar = null,
    int? PasswordExpirationDays = null,
    int? PasswordHistoryCount = null,
    bool? RestrictCashierByIpOrDevice = null,
    string? AllowedCounterIpsOrDevices = null,
    bool? RequireAdmin2FaLogin = null,
    bool? RequireOtpForHighRiskActions = null,
    string? TwoFactorDeliveryChannel = null,
    // Nhóm 10: Nhật ký & Giám sát (Audit Log)
    int? AuditLogRetentionDays = null,
    bool? EnableAnomalyAlerts = null,
    string? AnomalyAlertChannel = null,
    string? AnomalyAlertRecipient = null,
    int? AnomalyAlertHighValueCancelThreshold = null,
    string? WorkingHoursStart = null,
    string? WorkingHoursEnd = null,
    // Nhóm 11: Sao lưu & Phục hồi (Backup & Restore)
    int? BackupDailyRetentionCount = null,
    int? BackupWeeklyRetentionCount = null,
    bool? BackupEncryptionEnabled = null,
    string? BackupEncryptionPassword = null,
    bool ClearBackupEncryptionPassword = false,
    bool? RestoreRequireSuperAdmin = null,
    bool? RestoreRequirePasswordReauth = null,
    bool? GoogleDriveAutoUpload = null,
    string? GoogleDriveFolderName = null);

/// <summary>
/// Dịch vụ Quản lý Toàn bộ Cấu hình Hệ thống cho Admin:
/// - Kiểm tra RBAC (chỉ Admin).
/// - Validate toàn bộ tham số nghiệp vụ, ưu đãi, AI Gemini và kỹ thuật.
/// - Lưu vào dbo.SystemSetting và cập nhật nóng ISystemConfigProvider.
/// </summary>
public sealed class SystemSettingService
{
    private static readonly string[] GeminiModelOptions =
    [
        "gemini-3.5-flash-lite",
        "gemini-2.5-flash",
        "gemini-2.5-pro"
    ];

    private static readonly string[] StockOutStrategyOptions =
    [
        "FEFO",
        "FIFO"
    ];

    private static readonly string[] DoseRoundingModeOptions =
    [
        "ROUND_UP",
        "ROUND_NEAREST",
        "NONE"
    ];

    private static readonly string[] ReceiptPaperSizeOptions =
    [
        "K80",
        "K58",
        "A5"
    ];

    private static readonly string[] BarcodeLabelSizeOptions =
    [
        "35x22",
        "40x30",
        "50x30",
        "30x20"
    ];

    private static readonly string[] TwoFactorDeliveryChannelOptions =
    [
        "EMAIL",
        "SMS",
        "APP"
    ];

    private static readonly string[] AnomalyAlertChannelOptions =
    [
        "EMAIL",
        "TELEGRAM",
        "ZALO"
    ];

    private readonly ISystemSettingRepository _repository;
    private readonly ISystemConfigProvider _configProvider;
    private readonly PharmacyAppConfig _baseConfig;
    private readonly ICurrentUserContext _userContext;
    private readonly IAuditLogService? _auditLogService;

    public SystemSettingService(
        ISystemSettingRepository repository,
        ISystemConfigProvider configProvider,
        PharmacyAppConfig baseConfig,
        ICurrentUserContext userContext,
        IAuditLogService? auditLogService = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(configProvider);
        ArgumentNullException.ThrowIfNull(baseConfig);
        ArgumentNullException.ThrowIfNull(userContext);

        _repository = repository;
        _configProvider = configProvider;
        _baseConfig = baseConfig;
        _userContext = userContext;
        _auditLogService = auditLogService;
    }

    public PharmacyProfileDto GetPharmacyProfile()
    {
        SystemBusinessConfig current = _configProvider.Current;
        return new PharmacyProfileDto(
            PharmacyName: current.PharmacyName,
            PharmacyAddress: current.PharmacyAddress,
            PharmacyHotline: current.PharmacyHotline,
            PharmacyEmail: current.PharmacyEmail,
            PharmacyLogoUrl: current.PharmacyLogoUrl,
            PharmacyTaxCode: current.PharmacyTaxCode,
            BusinessLicenseNumber: current.BusinessLicenseNumber,
            GppCertificateNumber: current.GppCertificateNumber,
            ChiefPharmacistName: current.ChiefPharmacistName);
    }

    public PrintPeripheralsConfigDto GetPrintPeripheralsConfig()
    {
        SystemBusinessConfig current = _configProvider.Current;
        return new PrintPeripheralsConfigDto(
            ReceiptPaperSize: current.ReceiptPaperSize,
            ReceiptGreetingMessage: current.ReceiptGreetingMessage,
            ReceiptUsageNote: current.ReceiptUsageNote,
            ShowPaymentQrOnReceipt: current.ShowPaymentQrOnReceipt,
            BarcodeLabelSize: current.BarcodeLabelSize,
            BarcodeShowDrugName: current.BarcodeShowDrugName,
            BarcodeShowCode: current.BarcodeShowCode,
            BarcodeShowPrice: current.BarcodeShowPrice,
            BarcodeShowExpiryDate: current.BarcodeShowExpiryDate,
            ReceiptPrinterPort: current.ReceiptPrinterPort,
            BarcodePrinterPort: current.BarcodePrinterPort,
            BarcodeScannerPort: current.BarcodeScannerPort,
            CashDrawerPort: current.CashDrawerPort);
    }

    public PharmacyProfileDto UpdatePharmacyLogo(string logoUrl)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        string normalizedUrl = (logoUrl ?? string.Empty).Trim();
        if (normalizedUrl.Length > 500)
        {
            throw new ValidationDomainException("Đường dẫn logo không được vượt quá 500 ký tự.");
        }

        SystemBusinessConfig newConfig = _configProvider.Current with { PharmacyLogoUrl = normalizedUrl };
        DateTime now = DateTime.Now;
        _repository.UpsertMany(
            [new SystemSettingWriteItem(SystemSettingKeys.PharmacyLogoUrl, normalizedUrl, "Đường dẫn tệp logo hiển thị trên giao diện và hóa đơn")],
            actorUserId,
            now);
        _configProvider.UpdateCurrent(newConfig);

        return GetPharmacyProfile();
    }

    public SystemSettingsSnapshotDto GetSettings()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        IReadOnlyList<SystemSettingRecord> dbRecords = _repository.GetAll();
        return BuildSnapshot(_configProvider.Current, dbRecords);
    }

    public SystemSettingsSnapshotDto UpdateSettings(UpdateSystemSettingsRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        SystemBusinessConfig prev = _configProvider.Current;

        int nearExpiry = ValidateRange(request.NearExpiryWarningDays, 1, 365, "Ngưỡng cảnh báo cận hạn (ngày)");
        int prescriptionValidity = ValidateRange(request.PrescriptionValidityDays, 1, 90, "Thời hạn hiệu lực đơn thuốc (ngày)");
        int cancelWindow = ValidateRange(request.InvoiceCancelWindowHours, 1, 720, "Thời hạn hủy chứng từ/hóa đơn (giờ)");
        int returnWindow = ValidateRange(request.ReturnWindowDays, 1, 90, "Thời hạn đổi/trả thuốc (ngày)");

        int bulkMin = ValidateRange(
            request.BulkOrderMinimumSubtotal ?? prev.BulkOrderMinimumSubtotal,
            100_000, 100_000_000, "Đơn tối thiểu hưởng ưu đãi đơn lớn");
        int bulkPercent = ValidateRange(
            request.BulkOrderDiscountPercent ?? prev.BulkOrderDiscountPercent,
            1, 50, "Tỷ lệ giảm giá đơn hàng lớn (%)");
        int bulkCap = ValidateRange(
            request.BulkOrderMaxDiscountCap ?? prev.BulkOrderMaxDiscountCap,
            10_000, 10_000_000, "Mức giảm tối đa đơn hàng lớn");

        int cmdTimeout = ValidateRange(
            request.CommandTimeoutSeconds ?? prev.CommandTimeoutSeconds,
            5, 300, "Thời gian chờ truy vấn SQL (giây)");

        string logDir = string.IsNullOrWhiteSpace(request.LogDirectory)
            ? prev.LogDirectory
            : request.LogDirectory.Trim();
        if (logDir.Length > 150)
        {
            throw new ValidationDomainException("Thư mục lưu log không được vượt quá 150 ký tự.");
        }

        string geminiModel = string.IsNullOrWhiteSpace(request.GeminiModel)
            ? prev.GeminiModel
            : request.GeminiModel.Trim();
        if (geminiModel.Length > 100)
        {
            throw new ValidationDomainException("Tên model Gemini không được vượt quá 100 ký tự.");
        }

        int geminiTimeout = ValidateRange(
            request.GeminiTimeoutSeconds ?? prev.GeminiTimeoutSeconds,
            5, 120, "Thời gian chờ Gemini AI (giây)");

        bool geminiFallback = request.GeminiEnableDemoFallback ?? prev.GeminiEnableDemoFallback;

        string geminiApiKey = request.ClearGeminiApiKey
            ? string.Empty
            : (!string.IsNullOrWhiteSpace(request.GeminiApiKey)
                ? request.GeminiApiKey.Trim()
                : prev.GeminiApiKey);

        string smtpHost = request.SmtpHost is null ? prev.SmtpHost : request.SmtpHost.Trim();
        if (smtpHost.Length > 150)
        {
            throw new ValidationDomainException("Máy chủ SMTP (SmtpHost) không được vượt quá 150 ký tự.");
        }

        int smtpPort = ValidateRange(
            request.SmtpPort ?? prev.SmtpPort,
            1, 65535, "Cổng SMTP (SmtpPort)");

        string smtpUser = request.SmtpUser is null ? prev.SmtpUser : request.SmtpUser.Trim();
        string fromEmail = request.FromEmail is null ? prev.FromEmail : request.FromEmail.Trim();
        string smtpPassword = request.ClearSmtpPassword
            ? string.Empty
            : (!string.IsNullOrWhiteSpace(request.SmtpPassword)
                ? request.SmtpPassword.Trim()
                : prev.SmtpPassword);

        bool smtpUseSsl = request.SmtpUseSsl ?? prev.SmtpUseSsl;
        bool otpDemoFallback = request.OtpEnableDemoFallback ?? prev.OtpEnableDemoFallback;

        string pharmacyName = request.PharmacyName is null ? prev.PharmacyName : request.PharmacyName.Trim();
        if (string.IsNullOrWhiteSpace(pharmacyName))
        {
            throw new ValidationDomainException("Tên nhà thuốc không được để trống.");
        }
        if (pharmacyName.Length > 200)
        {
            throw new ValidationDomainException("Tên nhà thuốc không được vượt quá 200 ký tự.");
        }

        string pharmacyAddress = ValidateOptionalText(request.PharmacyAddress, prev.PharmacyAddress, 300, "Địa chỉ nhà thuốc");
        string pharmacyHotline = ValidateOptionalText(request.PharmacyHotline, prev.PharmacyHotline, 30, "Số điện thoại hotline");
        string pharmacyEmail = ValidateOptionalText(request.PharmacyEmail, prev.PharmacyEmail, 150, "Email nhà thuốc");
        if (!string.IsNullOrEmpty(pharmacyEmail) && (!pharmacyEmail.Contains('@') || !pharmacyEmail.Contains('.')))
        {
            throw new ValidationDomainException("Email nhà thuốc không đúng định dạng hợp lệ.");
        }
        string pharmacyLogoUrl = ValidateOptionalText(request.PharmacyLogoUrl, prev.PharmacyLogoUrl, 500, "Đường dẫn logo");
        string pharmacyTaxCode = ValidateOptionalText(request.PharmacyTaxCode, prev.PharmacyTaxCode, 30, "Mã số thuế");
        string businessLicenseNumber = ValidateOptionalText(request.BusinessLicenseNumber, prev.BusinessLicenseNumber, 50, "Số giấy phép kinh doanh");
        string gppCertificateNumber = ValidateOptionalText(request.GppCertificateNumber, prev.GppCertificateNumber, 50, "Số chứng nhận đạt chuẩn GPP");
        string chiefPharmacistName = ValidateOptionalText(request.ChiefPharmacistName, prev.ChiefPharmacistName, 120, "Tên dược sĩ phụ trách chuyên môn");

        int nearExpiryLockDays = ValidateRange(
            request.NearExpiryLockDays ?? prev.NearExpiryLockDays,
            0, 365, "Ngưỡng khóa xuất bán cận hạn (ngày)");
        if (nearExpiryLockDays > nearExpiry)
        {
            throw new ValidationDomainException(
                "Ngưỡng khóa xuất bán cận hạn phải nhỏ hơn hoặc bằng ngưỡng cảnh báo cận hạn (ngày).");
        }

        bool allowAdminOverrideLock = request.AllowAdminOverrideNearExpiryLock ?? prev.AllowAdminOverrideNearExpiryLock;
        int defaultMinStock = ValidateRange(
            request.DefaultMinStockThreshold ?? prev.DefaultMinStockThreshold,
            0, 100_000, "Định mức tồn kho tối thiểu mặc định");
        int defaultMaxStock = ValidateRange(
            request.DefaultMaxStockThreshold ?? prev.DefaultMaxStockThreshold,
            1, 1_000_000, "Định mức tồn kho tối đa mặc định");
        if (defaultMaxStock <= defaultMinStock)
        {
            throw new ValidationDomainException(
                "Định mức tồn kho tối đa mặc định phải lớn hơn định mức tồn kho tối thiểu mặc định.");
        }

        string stockOutStrategy = string.IsNullOrWhiteSpace(request.DefaultStockOutStrategy)
            ? prev.DefaultStockOutStrategy
            : request.DefaultStockOutStrategy.Trim().ToUpperInvariant();
        if (!StockOutStrategyOptions.Contains(stockOutStrategy, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Quy tắc xuất kho mặc định chỉ hỗ trợ FEFO hoặc FIFO.");
        }

        string rawStandardUnits = request.StandardUnits is null
            ? prev.StandardUnits
            : request.StandardUnits.Trim();
        var unitList = rawStandardUnits
            .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (unitList.Count == 0)
        {
            throw new ValidationDomainException("Danh mục đơn vị tính chuẩn phải có ít nhất 1 đơn vị.");
        }
        string standardUnits = string.Join(",", unitList);
        if (standardUnits.Length > 300)
        {
            throw new ValidationDomainException("Danh mục đơn vị tính chuẩn không được vượt quá 300 ký tự.");
        }

        string doseRoundingMode = string.IsNullOrWhiteSpace(request.DoseRoundingMode)
            ? prev.DoseRoundingMode
            : request.DoseRoundingMode.Trim().ToUpperInvariant();
        if (!DoseRoundingModeOptions.Contains(doseRoundingMode, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Quy tắc làm tròn bán lẻ theo liều chỉ hỗ trợ ROUND_UP, ROUND_NEAREST hoặc NONE.");
        }

        int rxProfitMargin = ValidateRange(
            request.RxProfitMarginPercent ?? prev.RxProfitMarginPercent,
            0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thuốc kê đơn (%)");
        int otcProfitMargin = ValidateRange(
            request.OtcProfitMarginPercent ?? prev.OtcProfitMarginPercent,
            0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thuốc không kê đơn (%)");
        int supplementProfitMargin = ValidateRange(
            request.SupplementProfitMarginPercent ?? prev.SupplementProfitMarginPercent,
            0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thực phẩm chức năng (%)");
        int cosmeticProfitMargin = ValidateRange(
            request.CosmeticProfitMarginPercent ?? prev.CosmeticProfitMarginPercent,
            0, 200, "Tỷ lệ lợi nhuận biên mặc định — Mỹ phẩm (%)");
        bool allowStaffManualDiscount = request.AllowStaffManualDiscount ?? prev.AllowStaffManualDiscount;

        int drugVatRate = ValidateRange(
            request.DrugVatRatePercent ?? prev.DrugVatRatePercent,
            0, 30, "Thuế suất VAT mặc định cho Thuốc (%)");
        int medicalSupplyCosmeticVatRate = ValidateRange(
            request.MedicalSupplyCosmeticVatRatePercent ?? prev.MedicalSupplyCosmeticVatRatePercent,
            0, 30, "Thuế suất VAT mặc định cho Vật tư y tế / Mỹ phẩm (%)");

        bool requireOriginalInvoiceForReturn = request.RequireOriginalInvoiceForReturn ?? prev.RequireOriginalInvoiceForReturn;

        int loyaltyEarnAmountPerPoint = ValidateRange(
            request.LoyaltyEarnAmountPerPoint ?? prev.LoyaltyEarnAmountPerPoint,
            1_000, 1_000_000, "Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)");
        int loyaltyPointRedemptionValue = ValidateRange(
            request.LoyaltyPointRedemptionValue ?? prev.LoyaltyPointRedemptionValue,
            100, 100_000, "Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)");
        int maxLoyaltyRedeemPercent = ValidateRange(
            request.MaxLoyaltyRedeemPercent ?? prev.MaxLoyaltyRedeemPercent,
            0, 100, "Hạn mức dùng điểm tối đa trên hóa đơn (%)");

        string receiptPaperSize = string.IsNullOrWhiteSpace(request.ReceiptPaperSize)
            ? prev.ReceiptPaperSize
            : request.ReceiptPaperSize.Trim().ToUpperInvariant();
        if (!ReceiptPaperSizeOptions.Contains(receiptPaperSize, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Khổ giấy in hóa đơn chỉ hỗ trợ K80, K58 hoặc A5.");
        }

        string receiptGreetingMessage = ValidateOptionalText(
            request.ReceiptGreetingMessage, prev.ReceiptGreetingMessage, 300, "Lời chào trên hóa đơn");
        string receiptUsageNote = ValidateOptionalText(
            request.ReceiptUsageNote, prev.ReceiptUsageNote, 400, "Lưu ý hướng dẫn sử dụng thuốc");
        bool showPaymentQrOnReceipt = request.ShowPaymentQrOnReceipt ?? prev.ShowPaymentQrOnReceipt;

        string barcodeLabelSize = string.IsNullOrWhiteSpace(request.BarcodeLabelSize)
            ? prev.BarcodeLabelSize
            : request.BarcodeLabelSize.Trim().ToLowerInvariant();
        if (!BarcodeLabelSizeOptions.Contains(barcodeLabelSize, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Kích thước tem nhãn mã vạch chỉ hỗ trợ 35x22, 40x30, 50x30 hoặc 30x20 (mm).");
        }

        bool barcodeShowDrugName = request.BarcodeShowDrugName ?? prev.BarcodeShowDrugName;
        bool barcodeShowCode = request.BarcodeShowCode ?? prev.BarcodeShowCode;
        bool barcodeShowPrice = request.BarcodeShowPrice ?? prev.BarcodeShowPrice;
        bool barcodeShowExpiryDate = request.BarcodeShowExpiryDate ?? prev.BarcodeShowExpiryDate;

        string receiptPrinterPort = ValidateRequiredText(
            request.ReceiptPrinterPort, prev.ReceiptPrinterPort, 100, "Cổng kết nối máy in hóa đơn");
        string barcodePrinterPort = ValidateRequiredText(
            request.BarcodePrinterPort, prev.BarcodePrinterPort, 100, "Cổng kết nối máy in tem mã vạch");
        string barcodeScannerPort = ValidateRequiredText(
            request.BarcodeScannerPort, prev.BarcodeScannerPort, 100, "Cổng kết nối máy quét mã vạch");
        string cashDrawerPort = ValidateRequiredText(
            request.CashDrawerPort, prev.CashDrawerPort, 100, "Cổng kết nối ngăn kéo đựng tiền");

        // Nhóm 9: Bảo mật & Kiểm soát truy cập
        int maxFailedLoginAttempts = ValidateRange(
            request.MaxFailedLoginAttempts ?? prev.MaxFailedLoginAttempts,
            1, 20, "Số lần nhập sai mật khẩu tối đa");
        int accountLockoutDurationMinutes = ValidateRange(
            request.AccountLockoutDurationMinutes ?? prev.AccountLockoutDurationMinutes,
            0, 1440, "Thời gian khóa tài khoản tự động (phút)");
        int passwordMinLength = ValidateRange(
            request.PasswordMinLength ?? prev.PasswordMinLength,
            6, 32, "Độ dài mật khẩu tối thiểu");
        bool passwordRequireUppercase = request.PasswordRequireUppercase ?? prev.PasswordRequireUppercase;
        bool passwordRequireDigit = request.PasswordRequireDigit ?? prev.PasswordRequireDigit;
        bool passwordRequireSpecialChar = request.PasswordRequireSpecialChar ?? prev.PasswordRequireSpecialChar;
        int passwordExpirationDays = ValidateRange(
            request.PasswordExpirationDays ?? prev.PasswordExpirationDays,
            0, 365, "Chu kỳ hết hạn mật khẩu (ngày)");
        int passwordHistoryCount = ValidateRange(
            request.PasswordHistoryCount ?? prev.PasswordHistoryCount,
            0, 20, "Số mật khẩu cũ không được trùng lặp");
        bool restrictCashierByIpOrDevice = request.RestrictCashierByIpOrDevice ?? prev.RestrictCashierByIpOrDevice;
        string allowedCounterIpsOrDevices = ValidateOptionalText(
            request.AllowedCounterIpsOrDevices, prev.AllowedCounterIpsOrDevices, 1000, "Danh sách IP / Mã thiết bị quầy được phép");
        if (restrictCashierByIpOrDevice && string.IsNullOrWhiteSpace(allowedCounterIpsOrDevices))
        {
            throw new ValidationDomainException("Vui lòng nhập ít nhất 1 địa chỉ IP hoặc mã thiết bị quầy khi bật giới hạn phạm vi truy cập.");
        }
        bool requireAdmin2FaLogin = request.RequireAdmin2FaLogin ?? prev.RequireAdmin2FaLogin;
        bool requireOtpForHighRiskActions = request.RequireOtpForHighRiskActions ?? prev.RequireOtpForHighRiskActions;
        string twoFactorDeliveryChannel = string.IsNullOrWhiteSpace(request.TwoFactorDeliveryChannel)
            ? prev.TwoFactorDeliveryChannel
            : request.TwoFactorDeliveryChannel.Trim().ToUpperInvariant();
        if (!TwoFactorDeliveryChannelOptions.Contains(twoFactorDeliveryChannel, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Kênh gửi mã OTP 2FA chỉ hỗ trợ EMAIL, SMS hoặc APP.");
        }

        // Nhóm 10: Nhật ký & Giám sát (Audit Log)
        int auditLogRetentionDays = ValidateRange(
            request.AuditLogRetentionDays ?? prev.AuditLogRetentionDays,
            7, 3650, "Thời gian lưu trữ nhật ký hệ thống (ngày)");
        bool enableAnomalyAlerts = request.EnableAnomalyAlerts ?? prev.EnableAnomalyAlerts;
        string anomalyAlertChannel = string.IsNullOrWhiteSpace(request.AnomalyAlertChannel)
            ? prev.AnomalyAlertChannel
            : request.AnomalyAlertChannel.Trim().ToUpperInvariant();
        if (!AnomalyAlertChannelOptions.Contains(anomalyAlertChannel, StringComparer.Ordinal))
        {
            throw new ValidationDomainException("Kênh cảnh báo bất thường chỉ hỗ trợ EMAIL, TELEGRAM hoặc ZALO.");
        }
        string anomalyAlertRecipient = ValidateOptionalText(
            request.AnomalyAlertRecipient, prev.AnomalyAlertRecipient, 250, "Người nhận cảnh báo bất thường");
        int anomalyAlertHighValueCancelThreshold = ValidateRange(
            request.AnomalyAlertHighValueCancelThreshold ?? prev.AnomalyAlertHighValueCancelThreshold,
            100_000, 500_000_000, "Ngưỡng giá trị hủy hóa đơn kích hoạt cảnh báo (VNĐ)");
        string workingHoursStart = ValidateTimeOfDay(
            request.WorkingHoursStart, prev.WorkingHoursStart, "Giờ bắt đầu ca làm việc chuẩn");
        string workingHoursEnd = ValidateTimeOfDay(
            request.WorkingHoursEnd, prev.WorkingHoursEnd, "Giờ kết thúc ca làm việc chuẩn");

        // Nhóm 11: Sao lưu & Phục hồi (Backup & Restore)
        int backupDailyRetentionCount = ValidateRange(
            request.BackupDailyRetentionCount ?? prev.BackupDailyRetentionCount,
            1, 90, "Số bản sao lưu theo ngày giữ lại tối đa");
        int backupWeeklyRetentionCount = ValidateRange(
            request.BackupWeeklyRetentionCount ?? prev.BackupWeeklyRetentionCount,
            0, 52, "Số bản sao lưu theo tuần giữ lại tối đa");
        bool backupEncryptionEnabled = request.BackupEncryptionEnabled ?? prev.BackupEncryptionEnabled;
        string backupEncryptionPassword = request.ClearBackupEncryptionPassword
            ? string.Empty
            : (!string.IsNullOrWhiteSpace(request.BackupEncryptionPassword)
                ? request.BackupEncryptionPassword.Trim()
                : prev.BackupEncryptionPassword);
        if (backupEncryptionPassword.Length > 200)
        {
            throw new ValidationDomainException("Mật khẩu mã hóa file sao lưu không được vượt quá 200 ký tự.");
        }
        bool restoreRequireSuperAdmin = request.RestoreRequireSuperAdmin ?? prev.RestoreRequireSuperAdmin;
        bool restoreRequirePasswordReauth = request.RestoreRequirePasswordReauth ?? prev.RestoreRequirePasswordReauth;
        bool googleDriveAutoUpload = request.GoogleDriveAutoUpload ?? prev.GoogleDriveAutoUpload;
        string googleDriveFolderName = ValidateRequiredText(
            request.GoogleDriveFolderName, prev.GoogleDriveFolderName, 120, "Tên thư mục Google Drive");

        var newConfig = new SystemBusinessConfig(
            NearExpiryWarningDays: nearExpiry,
            PrescriptionValidityDays: prescriptionValidity,
            InvoiceCancelWindowHours: cancelWindow,
            ReturnWindowDays: returnWindow,
            BulkOrderMinimumSubtotal: bulkMin,
            BulkOrderDiscountPercent: bulkPercent,
            BulkOrderMaxDiscountCap: bulkCap,
            CommandTimeoutSeconds: cmdTimeout,
            LogDirectory: logDir,
            GeminiApiKey: geminiApiKey,
            GeminiModel: geminiModel,
            GeminiTimeoutSeconds: geminiTimeout,
            GeminiEnableDemoFallback: geminiFallback,
            SmtpHost: smtpHost,
            SmtpPort: smtpPort,
            SmtpUser: smtpUser,
            SmtpPassword: smtpPassword,
            FromEmail: fromEmail,
            SmtpUseSsl: smtpUseSsl,
            OtpEnableDemoFallback: otpDemoFallback,
            PharmacyName: pharmacyName,
            PharmacyAddress: pharmacyAddress,
            PharmacyHotline: pharmacyHotline,
            PharmacyEmail: pharmacyEmail,
            PharmacyLogoUrl: pharmacyLogoUrl,
            PharmacyTaxCode: pharmacyTaxCode,
            BusinessLicenseNumber: businessLicenseNumber,
            GppCertificateNumber: gppCertificateNumber,
            ChiefPharmacistName: chiefPharmacistName,
            NearExpiryLockDays: nearExpiryLockDays,
            AllowAdminOverrideNearExpiryLock: allowAdminOverrideLock,
            DefaultMinStockThreshold: defaultMinStock,
            DefaultMaxStockThreshold: defaultMaxStock,
            DefaultStockOutStrategy: stockOutStrategy,
            StandardUnits: standardUnits,
            DoseRoundingMode: doseRoundingMode,
            RxProfitMarginPercent: rxProfitMargin,
            OtcProfitMarginPercent: otcProfitMargin,
            SupplementProfitMarginPercent: supplementProfitMargin,
            CosmeticProfitMarginPercent: cosmeticProfitMargin,
            AllowStaffManualDiscount: allowStaffManualDiscount,
            DrugVatRatePercent: drugVatRate,
            MedicalSupplyCosmeticVatRatePercent: medicalSupplyCosmeticVatRate,
            RequireOriginalInvoiceForReturn: requireOriginalInvoiceForReturn,
            LoyaltyEarnAmountPerPoint: loyaltyEarnAmountPerPoint,
            LoyaltyPointRedemptionValue: loyaltyPointRedemptionValue,
            MaxLoyaltyRedeemPercent: maxLoyaltyRedeemPercent,
            ReceiptPaperSize: receiptPaperSize,
            ReceiptGreetingMessage: receiptGreetingMessage,
            ReceiptUsageNote: receiptUsageNote,
            ShowPaymentQrOnReceipt: showPaymentQrOnReceipt,
            BarcodeLabelSize: barcodeLabelSize,
            BarcodeShowDrugName: barcodeShowDrugName,
            BarcodeShowCode: barcodeShowCode,
            BarcodeShowPrice: barcodeShowPrice,
            BarcodeShowExpiryDate: barcodeShowExpiryDate,
            ReceiptPrinterPort: receiptPrinterPort,
            BarcodePrinterPort: barcodePrinterPort,
            BarcodeScannerPort: barcodeScannerPort,
            CashDrawerPort: cashDrawerPort,
            MaxFailedLoginAttempts: maxFailedLoginAttempts,
            AccountLockoutDurationMinutes: accountLockoutDurationMinutes,
            PasswordMinLength: passwordMinLength,
            PasswordRequireUppercase: passwordRequireUppercase,
            PasswordRequireDigit: passwordRequireDigit,
            PasswordRequireSpecialChar: passwordRequireSpecialChar,
            PasswordExpirationDays: passwordExpirationDays,
            PasswordHistoryCount: passwordHistoryCount,
            RestrictCashierByIpOrDevice: restrictCashierByIpOrDevice,
            AllowedCounterIpsOrDevices: allowedCounterIpsOrDevices,
            RequireAdmin2FaLogin: requireAdmin2FaLogin,
            RequireOtpForHighRiskActions: requireOtpForHighRiskActions,
            TwoFactorDeliveryChannel: twoFactorDeliveryChannel,
            AuditLogRetentionDays: auditLogRetentionDays,
            EnableAnomalyAlerts: enableAnomalyAlerts,
            AnomalyAlertChannel: anomalyAlertChannel,
            AnomalyAlertRecipient: anomalyAlertRecipient,
            AnomalyAlertHighValueCancelThreshold: anomalyAlertHighValueCancelThreshold,
            WorkingHoursStart: workingHoursStart,
            WorkingHoursEnd: workingHoursEnd,
            BackupDailyRetentionCount: backupDailyRetentionCount,
            BackupWeeklyRetentionCount: backupWeeklyRetentionCount,
            BackupEncryptionEnabled: backupEncryptionEnabled,
            BackupEncryptionPassword: backupEncryptionPassword,
            RestoreRequireSuperAdmin: restoreRequireSuperAdmin,
            RestoreRequirePasswordReauth: restoreRequirePasswordReauth,
            GoogleDriveAutoUpload: googleDriveAutoUpload,
            GoogleDriveFolderName: googleDriveFolderName,
            GoogleDriveFolderId: prev.GoogleDriveFolderId,
            GoogleDriveConnectedEmail: prev.GoogleDriveConnectedEmail,
            GoogleDriveEncryptedRefreshToken: prev.GoogleDriveEncryptedRefreshToken);

        DateTime now = DateTime.Now;
        IReadOnlyList<SystemSettingWriteItem> writes = BuildWriteItems(newConfig);
        _repository.UpsertMany(writes, actorUserId, now);
        _configProvider.UpdateCurrent(newConfig);
        _auditLogService?.Record(
            "SYSTEM_SETTINGS_UPDATED",
            "INFO",
            $"Cập nhật cấu hình hệ thống ({writes.Count} tham số).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        IReadOnlyList<SystemSettingRecord> dbRecords = _repository.GetAll();
        return BuildSnapshot(newConfig, dbRecords);
    }

    public SystemSettingsSnapshotDto ResetToDefaults()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        SystemBusinessConfig defaultConfig = GetDefaultConfig();
        DateTime now = DateTime.Now;
        IReadOnlyList<SystemSettingWriteItem> writes = BuildWriteItems(defaultConfig);
        _repository.UpsertMany(writes, actorUserId, now);
        _configProvider.UpdateCurrent(defaultConfig);

        IReadOnlyList<SystemSettingRecord> dbRecords = _repository.GetAll();
        return BuildSnapshot(defaultConfig, dbRecords);
    }

    private SystemBusinessConfig GetDefaultConfig()
    {
        GeminiAiConfig baseGemini = _baseConfig.EffectiveGeminiAi;
        return new SystemBusinessConfig(
            NearExpiryWarningDays: _baseConfig.NearExpiryWarningDays,
            PrescriptionValidityDays: _baseConfig.PrescriptionValidityDays,
            InvoiceCancelWindowHours: _baseConfig.InvoiceCancelWindowHours,
            ReturnWindowDays: SystemBusinessConfig.DefaultReturnWindowDays,
            BulkOrderMinimumSubtotal: SystemBusinessConfig.DefaultBulkOrderMinimumSubtotal,
            BulkOrderDiscountPercent: SystemBusinessConfig.DefaultBulkOrderDiscountPercent,
            BulkOrderMaxDiscountCap: SystemBusinessConfig.DefaultBulkOrderMaxDiscountCap,
            CommandTimeoutSeconds: _baseConfig.CommandTimeoutSeconds,
            LogDirectory: _baseConfig.LogDirectory,
            GeminiApiKey: baseGemini.ApiKey,
            GeminiModel: baseGemini.Model,
            GeminiTimeoutSeconds: baseGemini.TimeoutSeconds,
            GeminiEnableDemoFallback: baseGemini.EnableDemoFallback);
    }

    private SystemSettingsSnapshotDto BuildSnapshot(
        SystemBusinessConfig current,
        IReadOnlyList<SystemSettingRecord> dbRecords)
    {
        SystemBusinessConfig defaults = GetDefaultConfig();
        var recordByKey = dbRecords.ToDictionary(r => r.SettingKey, StringComparer.OrdinalIgnoreCase);

        List<SystemSettingItemDto> items =
        [
            // Nhóm 0: Thông tin định danh & Pháp lý nhà thuốc (Chuẩn GPP)
            CreateTextItem(
                SystemSettingKeys.PharmacyName, "PHARMACY_PROFILE",
                "Tên nhà thuốc",
                "Tên chính thức của nhà thuốc hiển thị trên thanh bên, màn hình đăng nhập và chứng từ in.",
                current.PharmacyName, defaults.PharmacyName, recordByKey),
            CreateTextItem(
                SystemSettingKeys.PharmacyAddress, "PHARMACY_PROFILE",
                "Địa chỉ nhà thuốc",
                "Địa chỉ kinh doanh đầy đủ hiển thị trên hóa đơn bán lẻ và phiếu chứng từ.",
                current.PharmacyAddress, defaults.PharmacyAddress, recordByKey),
            CreateTextItem(
                SystemSettingKeys.PharmacyHotline, "PHARMACY_PROFILE",
                "Số điện thoại hotline",
                "Số điện thoại hỗ trợ khách hàng và tư vấn dược phẩm in trên hóa đơn.",
                current.PharmacyHotline, defaults.PharmacyHotline, recordByKey),
            CreateTextItem(
                SystemSettingKeys.PharmacyEmail, "PHARMACY_PROFILE",
                "Email liên hệ",
                "Địa chỉ email chính thức của nhà thuốc hiển thị trên chứng từ (nếu có).",
                current.PharmacyEmail, defaults.PharmacyEmail, recordByKey),
            CreateTextItem(
                SystemSettingKeys.PharmacyLogoUrl, "PHARMACY_PROFILE",
                "Logo nhà thuốc",
                "Hình ảnh logo hiển thị trên giao diện phần mềm và đầu trang hóa đơn.",
                current.PharmacyLogoUrl, defaults.PharmacyLogoUrl, recordByKey),
            CreateTextItem(
                SystemSettingKeys.PharmacyTaxCode, "PHARMACY_PROFILE",
                "Mã số thuế (MST)",
                "Mã số thuế doanh nghiệp / hộ kinh doanh in trên hóa đơn và chứng từ.",
                current.PharmacyTaxCode, defaults.PharmacyTaxCode, recordByKey),
            CreateTextItem(
                SystemSettingKeys.BusinessLicenseNumber, "PHARMACY_PROFILE",
                "Số giấy phép kinh doanh",
                "Số Giấy chứng nhận đăng ký kinh doanh / Đăng ký doanh nghiệp.",
                current.BusinessLicenseNumber, defaults.BusinessLicenseNumber, recordByKey),
            CreateTextItem(
                SystemSettingKeys.GppCertificateNumber, "PHARMACY_PROFILE",
                "Số chứng nhận đạt chuẩn GPP",
                "Số Giấy chứng nhận đạt chuẩn Thực hành tốt cơ sở bán lẻ thuốc (GPP).",
                current.GppCertificateNumber, defaults.GppCertificateNumber, recordByKey),
            CreateTextItem(
                SystemSettingKeys.ChiefPharmacistName, "PHARMACY_PROFILE",
                "Dược sĩ phụ trách chuyên môn",
                "Họ và tên Dược sĩ chịu trách nhiệm chuyên môn về dược của cơ sở.",
                current.ChiefPharmacistName, defaults.ChiefPharmacistName, recordByKey),

            // Nhóm 1: Nghiệp vụ & Cảnh báo
            CreateNumberItem(
                SystemSettingKeys.NearExpiryWarningDays, "BUSINESS",
                "Cảnh báo thuốc cận hạn (Báo vàng)", "ngày",
                "Số ngày trước khi hết hạn để hệ thống gắn cờ cảnh báo vàng trên Dashboard, danh sách lô, báo cáo và cảnh báo realtime.",
                current.NearExpiryWarningDays, defaults.NearExpiryWarningDays, 1, 365, recordByKey),

            // Nhóm 6: Quy tắc Kho & Cảnh báo Dược phẩm
            CreateNumberItem(
                SystemSettingKeys.NearExpiryLockDays, "INVENTORY_RULES",
                "Khóa xuất bán thuốc cận hạn (Báo đỏ)", "ngày",
                "Số ngày trước khi hết hạn sẽ tự động báo đỏ và khóa không cho xuất bán tại quầy POS (nhập 0 để chỉ khóa khi đã hết hạn).",
                current.NearExpiryLockDays, defaults.NearExpiryLockDays, 0, 365, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.AllowAdminOverrideNearExpiryLock, "INVENTORY_RULES",
                "Cho phép Admin mở khóa xuất lô cận hạn",
                "Khi bật, tài khoản Admin có thể xác nhận mở khóa xuất bán đối với lô đang bị chặn bởi ngưỡng khóa cận hạn.",
                current.AllowAdminOverrideNearExpiryLock, defaults.AllowAdminOverrideNearExpiryLock, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.DefaultMinStockThreshold, "INVENTORY_RULES",
                "Định mức tồn kho tối thiểu mặc định", "đơn vị",
                "Ngưỡng tồn kho tối thiểu mặc định toàn hệ thống để cảnh báo thiếu hàng và gợi ý nhập hàng.",
                current.DefaultMinStockThreshold, defaults.DefaultMinStockThreshold, 0, 100_000, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.DefaultMaxStockThreshold, "INVENTORY_RULES",
                "Định mức tồn kho tối đa mặc định", "đơn vị",
                "Ngưỡng tồn kho tối đa mặc định toàn hệ thống để cảnh báo tồn dư cao tránh đọng vốn.",
                current.DefaultMaxStockThreshold, defaults.DefaultMaxStockThreshold, 1, 1_000_000, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.DefaultStockOutStrategy, "INVENTORY_RULES",
                "Quy tắc xuất kho mặc định",
                "FEFO: ưu tiên xuất lô có hạn sử dụng gần nhất. FIFO: ưu tiên xuất lô nhập kho trước.",
                current.DefaultStockOutStrategy, defaults.DefaultStockOutStrategy, StockOutStrategyOptions, recordByKey),
            CreateTextItem(
                SystemSettingKeys.StandardUnits, "INVENTORY_RULES",
                "Danh mục đơn vị tính chuẩn",
                "Danh sách đơn vị tính chuẩn phân cách bởi dấu phẩy (VD: Hộp,Vỉ,Viên,Chai,Tuýp) dùng khi khai báo thuốc và quy đổi.",
                current.StandardUnits, defaults.StandardUnits, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.DoseRoundingMode, "INVENTORY_RULES",
                "Quy tắc làm tròn khi bán lẻ theo liều",
                "ROUND_UP: làm tròn lên số nguyên gần nhất. ROUND_NEAREST: làm tròn chuẩn. NONE: không tự làm tròn.",
                current.DoseRoundingMode, defaults.DoseRoundingMode, DoseRoundingModeOptions, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.PrescriptionValidityDays, "BUSINESS",
                "Hiệu lực đơn thuốc", "ngày",
                "Số ngày tối đa đơn thuốc còn giá trị sử dụng kể từ ngày bác sĩ kê đơn.",
                current.PrescriptionValidityDays, defaults.PrescriptionValidityDays, 1, 90, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.InvoiceCancelWindowHours, "BUSINESS",
                "Thời hạn hủy chứng từ đã hoàn tất", "giờ",
                "Khoảng thời gian tối đa kể từ lúc lập chứng từ (Hóa đơn, Phiếu đổi trả, Phiếu chi NCC) mà Admin được phép hủy (BR09/BR13/BR15).",
                current.InvoiceCancelWindowHours, defaults.InvoiceCancelWindowHours, 1, 720, recordByKey),
            // Nhóm 7: Cấu hình Bán hàng, Giá & Thuế
            CreateNumberItem(
                SystemSettingKeys.RxProfitMarginPercent, "SALES_PRICING_TAX",
                "Lợi nhuận biên mặc định — Thuốc kê đơn (Rx)", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thuốc kê đơn.",
                current.RxProfitMarginPercent, defaults.RxProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.OtcProfitMarginPercent, "SALES_PRICING_TAX",
                "Lợi nhuận biên mặc định — Thuốc không kê đơn (OTC)", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thuốc không kê đơn.",
                current.OtcProfitMarginPercent, defaults.OtcProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.SupplementProfitMarginPercent, "SALES_PRICING_TAX",
                "Lợi nhuận biên mặc định — Thực phẩm chức năng", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thực phẩm chức năng.",
                current.SupplementProfitMarginPercent, defaults.SupplementProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.CosmeticProfitMarginPercent, "SALES_PRICING_TAX",
                "Lợi nhuận biên mặc định — Mỹ phẩm", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Mỹ phẩm & chăm sóc cá nhân.",
                current.CosmeticProfitMarginPercent, defaults.CosmeticProfitMarginPercent, 0, 200, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.AllowStaffManualDiscount, "SALES_PRICING_TAX",
                "Cho phép nhân viên tự giảm giá tại quầy (POS)",
                "Khi tắt, nhân viên bán hàng bị khóa quyền tự nhập chiết khấu tay tại quầy và chỉ được áp dụng chương trình khuyến mãi hệ thống.",
                current.AllowStaffManualDiscount, defaults.AllowStaffManualDiscount, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.DrugVatRatePercent, "SALES_PRICING_TAX",
                "Thuế suất VAT mặc định — Thuốc", "%",
                "Mức thuế GTGT (VAT) mặc định áp dụng cho các mặt hàng thuốc (thường là 5%).",
                current.DrugVatRatePercent, defaults.DrugVatRatePercent, 0, 30, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.MedicalSupplyCosmeticVatRatePercent, "SALES_PRICING_TAX",
                "Thuế suất VAT mặc định — Vật tư y tế / Mỹ phẩm", "%",
                "Mức thuế GTGT (VAT) mặc định áp dụng cho vật tư y tế, mỹ phẩm và thực phẩm chức năng (8% hoặc 10%).",
                current.MedicalSupplyCosmeticVatRatePercent, defaults.MedicalSupplyCosmeticVatRatePercent, 0, 30, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.ReturnWindowDays, "SALES_PRICING_TAX",
                "Thời hạn đổi / trả thuốc tối đa", "ngày",
                "Số ngày tối đa khách hàng được phép đổi hoặc trả thuốc kể từ ngày mua trên hóa đơn gốc (BR15).",
                current.ReturnWindowDays, defaults.ReturnWindowDays, 1, 90, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RequireOriginalInvoiceForReturn, "SALES_PRICING_TAX",
                "Bắt buộc kèm hóa đơn gốc khi đổi trả",
                "Yêu cầu khách hàng xuất trình và đối chiếu mã hóa đơn gốc hợp lệ trước khi lập phiếu đổi/trả thuốc.",
                current.RequireOriginalInvoiceForReturn, defaults.RequireOriginalInvoiceForReturn, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.LoyaltyEarnAmountPerPoint, "SALES_PRICING_TAX",
                "Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)", "VNĐ",
                "Số tiền thanh toán cần thiết để khách hàng thân thiết tích lũy được 1 điểm (ví dụ: 10.000đ = 1 điểm).",
                current.LoyaltyEarnAmountPerPoint, defaults.LoyaltyEarnAmountPerPoint, 1_000, 1_000_000, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.LoyaltyPointRedemptionValue, "SALES_PRICING_TAX",
                "Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)", "VNĐ",
                "Số tiền được trừ trực tiếp vào hóa đơn cho mỗi 1 điểm khách hàng sử dụng (ví dụ: 1 điểm = 1.000đ).",
                current.LoyaltyPointRedemptionValue, defaults.LoyaltyPointRedemptionValue, 100, 100_000, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.MaxLoyaltyRedeemPercent, "SALES_PRICING_TAX",
                "Hạn mức dùng điểm trừ trực tiếp vào hóa đơn", "%",
                "Tỷ lệ phần trăm tối đa trên tổng giá trị hóa đơn được phép thanh toán bằng điểm tích lũy.",
                current.MaxLoyaltyRedeemPercent, defaults.MaxLoyaltyRedeemPercent, 0, 100, recordByKey),

            // Nhóm 2: Ưu đãi & Khuyến mãi mặc định
            CreateNumberItem(
                SystemSettingKeys.BulkOrderMinimumSubtotal, "LOYALTY_DISCOUNT",
                "Đơn tối thiểu hưởng ưu đãi đơn lớn", "VNĐ",
                "Giá trị tạm tính tối thiểu của hóa đơn để tự động đủ điều kiện áp dụng chiến lược giảm giá đơn hàng lớn.",
                current.BulkOrderMinimumSubtotal, defaults.BulkOrderMinimumSubtotal, 100_000, 100_000_000, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.BulkOrderDiscountPercent, "LOYALTY_DISCOUNT",
                "Tỷ lệ giảm giá đơn hàng lớn", "%",
                "Phần trăm chiết khấu áp dụng cho chiến lược giảm giá đơn hàng lớn (BULK_ORDER).",
                current.BulkOrderDiscountPercent, defaults.BulkOrderDiscountPercent, 1, 50, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.BulkOrderMaxDiscountCap, "LOYALTY_DISCOUNT",
                "Mức giảm tối đa đơn hàng lớn", "VNĐ",
                "Số tiền giảm giá trần tối đa cho mỗi hóa đơn áp dụng chiến lược đơn hàng lớn.",
                current.BulkOrderMaxDiscountCap, defaults.BulkOrderMaxDiscountCap, 10_000, 10_000_000, recordByKey),

            // Nhóm 3: AI Quét đơn thuốc (Gemini Vision)
            CreateSecretItem(
                SystemSettingKeys.GeminiApiKey, "GEMINI_AI",
                "Google Gemini API Key",
                "Khóa xác thực Google AI Studio cho tính năng nhận diện đơn thuốc bằng hình ảnh (OCR). Để trống nếu giữ nguyên khóa hiện tại.",
                current.GeminiApiKey, defaults.GeminiApiKey, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.GeminiModel, "GEMINI_AI",
                "Model Gemini Vision",
                "Phiên bản mô hình Gemini được gọi khi quét ảnh đơn thuốc tại quầy POS.",
                current.GeminiModel, defaults.GeminiModel, GeminiModelOptions, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.GeminiTimeoutSeconds, "GEMINI_AI",
                "Thời gian chờ Gemini AI", "giây",
                "Thời gian tối đa chờ phản hồi từ Google Gemini API trước khi ngắt kết nối.",
                current.GeminiTimeoutSeconds, defaults.GeminiTimeoutSeconds, 5, 120, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.GeminiEnableDemoFallback, "GEMINI_AI",
                "Chế độ Demo Fallback khi chưa có API Key",
                "Khi bật, hệ thống trả về dữ liệu mẫu minh họa nếu chưa cấu hình Gemini API Key hoặc gọi API lỗi mạng.",
                current.GeminiEnableDemoFallback, defaults.GeminiEnableDemoFallback, recordByKey),

            // Nhóm 4: Kỹ thuật & Hệ thống
            CreateNumberItem(
                SystemSettingKeys.CommandTimeoutSeconds, "SYSTEM",
                "Thời gian chờ truy vấn SQL", "giây",
                "Giới hạn thời gian thực thi mỗi câu lệnh SQL Server trước khi báo lỗi timeout.",
                current.CommandTimeoutSeconds, defaults.CommandTimeoutSeconds, 5, 300, recordByKey),
            CreateTextItem(
                SystemSettingKeys.LogDirectory, "SYSTEM",
                "Thư mục lưu nhật ký hệ thống",
                "Đường dẫn thư mục (tương đối hoặc tuyệt đối) dùng để ghi tệp nhật ký vận hành của máy chủ.",
                current.LogDirectory, defaults.LogDirectory, recordByKey),

            // Nhóm 5: Email SMTP & OTP (Email gửi thật, SMS Demo)
            CreateTextItem(
                SystemSettingKeys.SmtpHost, "EMAIL_SMTP",
                "Máy chủ SMTP (gửi Email thật)",
                "Địa chỉ SMTP Server dùng để gửi OTP thật về Email (Gmail: smtp.gmail.com).",
                current.SmtpHost, defaults.SmtpHost, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.SmtpPort, "EMAIL_SMTP",
                "Cổng kết nối SMTP", "port",
                "Cổng SMTP (587 cho STARTTLS / Gmail, 465 cho SSL, 25 cho SMTP nội bộ).",
                current.SmtpPort, defaults.SmtpPort, 1, 65535, recordByKey),
            CreateTextItem(
                SystemSettingKeys.SmtpUser, "EMAIL_SMTP",
                "Tài khoản Email SMTP",
                "Địa chỉ Gmail / tài khoản SMTP dùng để đăng nhập gửi thư (VD: nhathuoc@gmail.com).",
                current.SmtpUser, defaults.SmtpUser, recordByKey),
            CreateSecretItem(
                SystemSettingKeys.SmtpPassword, "EMAIL_SMTP",
                "Mật khẩu ứng dụng SMTP (App Password)",
                "Mật khẩu ứng dụng 16 ký tự (Google App Password) để gửi email thật. Để trống nếu giữ nguyên mật khẩu hiện tại.",
                current.SmtpPassword, defaults.SmtpPassword, recordByKey),
            CreateTextItem(
                SystemSettingKeys.FromEmail, "EMAIL_SMTP",
                "Email hiển thị người gửi (From)",
                "Địa chỉ email hiển thị ở mục Người gửi (để trống sẽ tự dùng Tài khoản Email SMTP).",
                current.FromEmail, defaults.FromEmail, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.SmtpUseSsl, "EMAIL_SMTP",
                "Bật bảo mật SSL/TLS cho SMTP",
                "Khuyến nghị bật (true) khi gửi qua Gmail (smtp.gmail.com:587).",
                current.SmtpUseSsl, defaults.SmtpUseSsl, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.OtpEnableDemoFallback, "EMAIL_SMTP",
                "Cho phép Demo Fallback khi chưa cấu hình Email (SMS luôn Demo)",
                "Kênh SĐT (SMS) luôn chạy chế độ Demo. Khi bật tùy chọn này, kênh Email cũng sẽ trả về OTP Demo nếu chưa điền SMTP.",
                current.OtpEnableDemoFallback, defaults.OtpEnableDemoFallback, recordByKey),

            // Nhóm 8: Cấu hình Mẫu in & Thiết bị ngoại vi
            CreateSelectItem(
                SystemSettingKeys.ReceiptPaperSize, "PRINT_PERIPHERALS",
                "Khổ giấy in hóa đơn / phiếu (Bill)",
                "Chọn khổ giấy mặc định khi in hóa đơn bán lẻ tại quầy POS: K80 (80mm), K58 (58mm) hoặc A5 (148×210mm).",
                current.ReceiptPaperSize, defaults.ReceiptPaperSize, ReceiptPaperSizeOptions, recordByKey),
            CreateTextItem(
                SystemSettingKeys.ReceiptGreetingMessage, "PRINT_PERIPHERALS",
                "Lời chào cuối hóa đơn / phiếu",
                "Thông điệp cảm ơn hiển thị ở chân trang hóa đơn bán lẻ (có thể để trống nếu không cần in).",
                current.ReceiptGreetingMessage, defaults.ReceiptGreetingMessage, recordByKey),
            CreateTextItem(
                SystemSettingKeys.ReceiptUsageNote, "PRINT_PERIPHERALS",
                "Lưu ý hướng dẫn sử dụng thuốc trên phiếu",
                "Khuyến cáo chuyên môn / hướng dẫn dùng thuốc an toàn in trên hóa đơn cho bệnh nhân.",
                current.ReceiptUsageNote, defaults.ReceiptUsageNote, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.ShowPaymentQrOnReceipt, "PRINT_PERIPHERALS",
                "Hiển thị mã QR thanh toán trên hóa đơn",
                "Khi bật, phiếu in hóa đơn sẽ tự động kèm mã QR VietQR (Napas 247) để khách quét chuyển khoản hoặc đối chiếu.",
                current.ShowPaymentQrOnReceipt, defaults.ShowPaymentQrOnReceipt, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.BarcodeLabelSize, "PRINT_PERIPHERALS",
                "Kích thước tem nhãn mã vạch (Vỉ / Hộp thuốc)",
                "Kích thước chuẩn (mm) của tem nhãn mã vạch dán lên vỉ thuốc hoặc hộp thuốc khi in từ máy in tem.",
                current.BarcodeLabelSize, defaults.BarcodeLabelSize, BarcodeLabelSizeOptions, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.BarcodeShowDrugName, "PRINT_PERIPHERALS",
                "In Tên thuốc trên tem mã vạch",
                "Hiển thị tên thuốc thương mại / hoạt chất trên tem nhãn mã vạch.",
                current.BarcodeShowDrugName, defaults.BarcodeShowDrugName, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.BarcodeShowCode, "PRINT_PERIPHERALS",
                "In Mã vạch (Barcode) trên tem nhãn",
                "Hiển thị vạch mã hóa EAN-13 / Code-128 và dãy số mã vạch trên tem.",
                current.BarcodeShowCode, defaults.BarcodeShowCode, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.BarcodeShowPrice, "PRINT_PERIPHERALS",
                "In Giá bán niêm yết trên tem nhãn",
                "Hiển thị giá bán lẻ (VNĐ) trực tiếp trên tem dán vỉ/hộp thuốc.",
                current.BarcodeShowPrice, defaults.BarcodeShowPrice, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.BarcodeShowExpiryDate, "PRINT_PERIPHERALS",
                "In Hạn sử dụng (HSD) trên tem nhãn",
                "Hiển thị ngày hết hạn của lô thuốc trên tem nhãn để hỗ trợ kiểm soát FEFO.",
                current.BarcodeShowExpiryDate, defaults.BarcodeShowExpiryDate, recordByKey),
            CreateTextItem(
                SystemSettingKeys.ReceiptPrinterPort, "PRINT_PERIPHERALS",
                "Cổng kết nối Máy in hóa đơn",
                "Cổng giao tiếp của máy in bill nhiệt (VD: USB001, COM1, LAN:192.168.1.100:9100 hoặc BROWSER_PRINT).",
                current.ReceiptPrinterPort, defaults.ReceiptPrinterPort, recordByKey),
            CreateTextItem(
                SystemSettingKeys.BarcodePrinterPort, "PRINT_PERIPHERALS",
                "Cổng kết nối Máy in tem mã vạch",
                "Cổng giao tiếp của máy in tem nhãn nhiệt / truyền nhiệt (VD: USB002, COM2, LAN:192.168.1.101:9100).",
                current.BarcodePrinterPort, defaults.BarcodePrinterPort, recordByKey),
            CreateTextItem(
                SystemSettingKeys.BarcodeScannerPort, "PRINT_PERIPHERALS",
                "Cổng kết nối Máy quét mã vạch (Scanner)",
                "Chế độ hoặc cổng nhận dữ liệu từ súng quét mã vạch (VD: HID_KEYBOARD, USB_CDC, COM3).",
                current.BarcodeScannerPort, defaults.BarcodeScannerPort, recordByKey),
            CreateTextItem(
                SystemSettingKeys.CashDrawerPort, "PRINT_PERIPHERALS",
                "Cổng kết nối Ngăn kéo đựng tiền",
                "Cổng kích mở két tiền tự động khi thanh toán tiền mặt (VD: RJ11_PRINTER, COM5, USB_TRIGGER hoặc NONE).",
                current.CashDrawerPort, defaults.CashDrawerPort, recordByKey),

            // Nhóm 9: Bảo mật & Kiểm soát truy cập
            CreateNumberItem(
                SystemSettingKeys.MaxFailedLoginAttempts, "SECURITY_ACCESS",
                "Số lần nhập sai mật khẩu tối đa", "lần",
                "Số lần nhập sai mật khẩu liên tiếp trước khi hệ thống tự động khóa tài khoản để chống dò mật khẩu.",
                current.MaxFailedLoginAttempts, defaults.MaxFailedLoginAttempts, 1, 20, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.AccountLockoutDurationMinutes, "SECURITY_ACCESS",
                "Thời gian khóa tài khoản tự động", "phút",
                "Số phút khóa tài khoản sau khi vượt quá số lần nhập sai (nhập 0 để khóa cứng chờ Admin mở khóa thủ công).",
                current.AccountLockoutDurationMinutes, defaults.AccountLockoutDurationMinutes, 0, 1440, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.PasswordMinLength, "SECURITY_ACCESS",
                "Độ dài mật khẩu tối thiểu", "ký tự",
                "Số ký tự tối thiểu bắt buộc khi tạo mới, đổi hoặc đặt lại mật khẩu tài khoản.",
                current.PasswordMinLength, defaults.PasswordMinLength, 6, 32, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.PasswordRequireUppercase, "SECURITY_ACCESS",
                "Bắt buộc mật khẩu có chữ hoa (A-Z)",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự chữ cái viết hoa.",
                current.PasswordRequireUppercase, defaults.PasswordRequireUppercase, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.PasswordRequireDigit, "SECURITY_ACCESS",
                "Bắt buộc mật khẩu có chữ số (0-9)",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự chữ số.",
                current.PasswordRequireDigit, defaults.PasswordRequireDigit, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.PasswordRequireSpecialChar, "SECURITY_ACCESS",
                "Bắt buộc mật khẩu có ký tự đặc biệt",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự đặc biệt (VD: !@#$%^&*).",
                current.PasswordRequireSpecialChar, defaults.PasswordRequireSpecialChar, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.PasswordExpirationDays, "SECURITY_ACCESS",
                "Chu kỳ hết hạn mật khẩu", "ngày",
                "Số ngày tối đa trước khi người dùng bắt buộc phải đổi mật khẩu định kỳ (nhập 0 để không hết hạn).",
                current.PasswordExpirationDays, defaults.PasswordExpirationDays, 0, 365, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.PasswordHistoryCount, "SECURITY_ACCESS",
                "Số mật khẩu cũ không được trùng lặp", "mật khẩu",
                "Không cho phép đặt lại mật khẩu trùng với N mật khẩu gần nhất đã sử dụng (nhập 0 để tắt).",
                current.PasswordHistoryCount, defaults.PasswordHistoryCount, 0, 20, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RestrictCashierByIpOrDevice, "SECURITY_ACCESS",
                "Giới hạn đăng nhập quầy thu ngân theo IP / Thiết bị",
                "Khi bật, tài khoản Dược sĩ/Thu ngân và Thủ kho chỉ được đăng nhập trên máy tính có IP tĩnh hoặc mã thiết bị (X-Device-Id) thuộc danh sách cho phép.",
                current.RestrictCashierByIpOrDevice, defaults.RestrictCashierByIpOrDevice, recordByKey),
            CreateTextItem(
                SystemSettingKeys.AllowedCounterIpsOrDevices, "SECURITY_ACCESS",
                "Danh sách IP tĩnh / Mã thiết bị quầy được phép",
                "Các địa chỉ IP hoặc mã định danh máy tính tại quầy nhà thuốc, phân cách bởi dấu phẩy (VD: 127.0.0.1,192.168.1.10,COUNTER-POS-01).",
                current.AllowedCounterIpsOrDevices, defaults.AllowedCounterIpsOrDevices, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RequireAdmin2FaLogin, "SECURITY_ACCESS",
                "Bắt buộc xác thực 2FA / OTP khi Admin đăng nhập",
                "Khi bật, tài khoản Quản trị viên (Admin) phải nhập mã OTP xác thực 2 lớp sau khi kiểm tra mật khẩu.",
                current.RequireAdmin2FaLogin, defaults.RequireAdmin2FaLogin, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RequireOtpForHighRiskActions, "SECURITY_ACCESS",
                "Yêu cầu OTP cho thao tác rủi ro cao",
                "Bắt buộc xác thực mã OTP khi xóa dữ liệu nhạy cảm, xuất toàn bộ danh sách khách hàng hoặc thay đổi cấu hình bảo mật.",
                current.RequireOtpForHighRiskActions, defaults.RequireOtpForHighRiskActions, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.TwoFactorDeliveryChannel, "SECURITY_ACCESS",
                "Kênh gửi mã xác thực 2FA / OTP mặc định",
                "Chọn kênh nhận mã OTP 2 lớp: EMAIL (gửi qua SMTP), SMS (tin nhắn điện thoại) hoặc APP (Authenticator).",
                current.TwoFactorDeliveryChannel, defaults.TwoFactorDeliveryChannel, TwoFactorDeliveryChannelOptions, recordByKey),

            // Nhóm 10: Nhật ký & Giám sát (Audit Log)
            CreateNumberItem(
                SystemSettingKeys.AuditLogRetentionDays, "AUDIT_LOG",
                "Thời gian lưu trữ nhật ký hệ thống (Log Retention)", "ngày",
                "Số ngày lưu giữ lịch sử thao tác (đăng nhập, sửa giá thuốc, hủy hóa đơn...) trước khi tự động dọn dẹp để tối ưu cơ sở dữ liệu.",
                current.AuditLogRetentionDays, defaults.AuditLogRetentionDays, 7, 3650, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.EnableAnomalyAlerts, "AUDIT_LOG",
                "Bật cảnh báo bất thường tức thì cho chủ nhà thuốc",
                "Tự động gửi thông báo ngay lập tức khi phát hiện đăng nhập từ thiết bị lạ, hủy hóa đơn giá trị lớn hoặc xuất kho ngoài giờ.",
                current.EnableAnomalyAlerts, defaults.EnableAnomalyAlerts, recordByKey),
            CreateSelectItem(
                SystemSettingKeys.AnomalyAlertChannel, "AUDIT_LOG",
                "Kênh gửi cảnh báo bất thường",
                "Kênh nhận thông báo bảo mật & vận hành bất thường cho chủ nhà thuốc (EMAIL, TELEGRAM hoặc ZALO).",
                current.AnomalyAlertChannel, defaults.AnomalyAlertChannel, AnomalyAlertChannelOptions, recordByKey),
            CreateTextItem(
                SystemSettingKeys.AnomalyAlertRecipient, "AUDIT_LOG",
                "Địa chỉ / ID nhận cảnh báo bất thường",
                "Email chủ nhà thuốc, Telegram Chat ID hoặc SĐT/Zalo OA nhận thông báo cảnh báo tức thì.",
                current.AnomalyAlertRecipient, defaults.AnomalyAlertRecipient, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.AnomalyAlertHighValueCancelThreshold, "AUDIT_LOG",
                "Ngưỡng hủy hóa đơn giá trị lớn kích hoạt cảnh báo", "VNĐ",
                "Khi có thao tác hủy hóa đơn có tổng tiền từ mức này trở lên, hệ thống sẽ phát cảnh báo bất thường ngay lập tức.",
                current.AnomalyAlertHighValueCancelThreshold, defaults.AnomalyAlertHighValueCancelThreshold, 100_000, 500_000_000, recordByKey),
            CreateTextItem(
                SystemSettingKeys.WorkingHoursStart, "AUDIT_LOG",
                "Giờ bắt đầu ca làm việc chuẩn (HH:mm)",
                "Mốc giờ mở cửa nhà thuốc (VD: 07:00). Thao tác xuất kho trước giờ này sẽ bị gắn cờ cảnh báo ngoài giờ.",
                current.WorkingHoursStart, defaults.WorkingHoursStart, recordByKey),
            CreateTextItem(
                SystemSettingKeys.WorkingHoursEnd, "AUDIT_LOG",
                "Giờ kết thúc ca làm việc chuẩn (HH:mm)",
                "Mốc giờ đóng cửa nhà thuốc (VD: 22:00). Thao tác xuất kho sau giờ này sẽ bị gắn cờ cảnh báo ngoài giờ.",
                current.WorkingHoursEnd, defaults.WorkingHoursEnd, recordByKey),

            // Nhóm 11: Sao lưu & Phục hồi (Backup & Restore)
            CreateNumberItem(
                SystemSettingKeys.BackupDailyRetentionCount, "BACKUP_RESTORE",
                "Số bản sao lưu theo ngày giữ lại tối đa", "bản",
                "Chính sách xoay vòng (Backup Retention): tự động xóa các bản sao lưu ngày quá cũ vượt quá số lượng này.",
                current.BackupDailyRetentionCount, defaults.BackupDailyRetentionCount, 1, 90, recordByKey),
            CreateNumberItem(
                SystemSettingKeys.BackupWeeklyRetentionCount, "BACKUP_RESTORE",
                "Số bản sao lưu theo tuần giữ lại tối đa", "bản",
                "Số bản sao lưu tổng hợp theo tuần được giữ lại để dự phòng dài hạn (nhập 0 nếu chỉ xoay vòng theo ngày).",
                current.BackupWeeklyRetentionCount, defaults.BackupWeeklyRetentionCount, 0, 52, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.BackupEncryptionEnabled, "BACKUP_RESTORE",
                "Bật mã hóa mật khẩu file sao lưu (AES-256)",
                "Mã hóa tệp tin backup để bảo vệ dữ liệu bệnh nhân và doanh thu nếu tệp bị lộ ra ngoài.",
                current.BackupEncryptionEnabled, defaults.BackupEncryptionEnabled, recordByKey),
            CreateSecretItem(
                SystemSettingKeys.BackupEncryptionPassword, "BACKUP_RESTORE",
                "Mật khẩu bảo vệ / mã hóa tệp sao lưu",
                "Mật khẩu dùng để mã hóa khi tạo bản sao lưu và giải mã khi phục hồi. Để trống nếu giữ nguyên mật khẩu hiện tại.",
                current.BackupEncryptionPassword, defaults.BackupEncryptionPassword, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RestoreRequireSuperAdmin, "BACKUP_RESTORE",
                "Chỉ cho phép Super Admin chạy Phục hồi (Restore)",
                "Ràng buộc chỉ tài khoản Quản trị cấp cao nhất (Super Admin) mới được phép thực hiện thao tác Restore ghi đè toàn bộ dữ liệu.",
                current.RestoreRequireSuperAdmin, defaults.RestoreRequireSuperAdmin, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.RestoreRequirePasswordReauth, "BACKUP_RESTORE",
                "Bắt buộc xác thực lại mật khẩu khi Phục hồi (Restore)",
                "Yêu cầu nhập lại mật khẩu đăng nhập hiện tại để xác nhận trước khi thực thi Restore ghi đè dữ liệu.",
                current.RestoreRequirePasswordReauth, defaults.RestoreRequirePasswordReauth, recordByKey),
            CreateBoolItem(
                SystemSettingKeys.GoogleDriveAutoUpload, "BACKUP_RESTORE",
                "Tự động tải bản sao lưu lên Google Drive",
                "Ngay sau khi tạo bản sao lưu mới, tự động đồng bộ tệp lên thư mục đã kết nối trên Google Drive.",
                current.GoogleDriveAutoUpload, defaults.GoogleDriveAutoUpload, recordByKey),
            CreateTextItem(
                SystemSettingKeys.GoogleDriveFolderName, "BACKUP_RESTORE",
                "Tên thư mục lưu trữ trên Google Drive",
                "Tên thư mục dùng để chứa các bản sao lưu trên Google Drive (mặc định: PharmCare_Backups).",
                current.GoogleDriveFolderName, defaults.GoogleDriveFolderName, recordByKey)
        ];

        SystemSettingRecord? latest = dbRecords
            .OrderByDescending(r => r.UpdatedAt)
            .FirstOrDefault();

        return new SystemSettingsSnapshotDto(
            Items: items,
            LastUpdatedByName: latest?.UpdatedByName,
            LastUpdatedAt: latest?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateNumberItem(
        string key, string category, string label, string unit, string description,
        int value, int defaultValue, int minValue, int maxValue,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(
            Key: key, Category: category, ValueType: "number", Label: label, Unit: unit,
            Description: description, Value: value.ToString(), DefaultValue: defaultValue.ToString(),
            MinValue: minValue, MaxValue: maxValue, Options: null, HasSecretValue: false,
            UpdatedByName: rec?.UpdatedByName, UpdatedAt: rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateTextItem(
        string key, string category, string label, string description,
        string value, string defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(
            Key: key, Category: category, ValueType: "text", Label: label, Unit: string.Empty,
            Description: description, Value: value, DefaultValue: defaultValue,
            MinValue: null, MaxValue: null, Options: null, HasSecretValue: false,
            UpdatedByName: rec?.UpdatedByName, UpdatedAt: rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateSecretItem(
        string key, string category, string label, string description,
        string value, string defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        bool hasSecret = !string.IsNullOrWhiteSpace(value);
        string masked = hasSecret
            ? (value.Length <= 8 ? "••••••••" : $"{value[..4]}••••{value[^4..]}")
            : string.Empty;

        return new SystemSettingItemDto(
            Key: key, Category: category, ValueType: "secret", Label: label, Unit: string.Empty,
            Description: description, Value: masked, DefaultValue: string.IsNullOrWhiteSpace(defaultValue) ? "(Trống)" : "Đã cấu hình",
            MinValue: null, MaxValue: null, Options: null, HasSecretValue: hasSecret,
            UpdatedByName: rec?.UpdatedByName, UpdatedAt: rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateSelectItem(
        string key, string category, string label, string description,
        string value, string defaultValue, IReadOnlyList<string> options,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(
            Key: key, Category: category, ValueType: "select", Label: label, Unit: string.Empty,
            Description: description, Value: value, DefaultValue: defaultValue,
            MinValue: null, MaxValue: null, Options: options, HasSecretValue: false,
            UpdatedByName: rec?.UpdatedByName, UpdatedAt: rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateBoolItem(
        string key, string category, string label, string description,
        bool value, bool defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(
            Key: key, Category: category, ValueType: "boolean", Label: label, Unit: string.Empty,
            Description: description, Value: value ? "true" : "false", DefaultValue: defaultValue ? "true" : "false",
            MinValue: null, MaxValue: null, Options: null, HasSecretValue: false,
            UpdatedByName: rec?.UpdatedByName, UpdatedAt: rec?.UpdatedAt);
    }

    private static IReadOnlyList<SystemSettingWriteItem> BuildWriteItems(SystemBusinessConfig config)
    {
        return
        [
            new SystemSettingWriteItem(SystemSettingKeys.NearExpiryWarningDays, config.NearExpiryWarningDays.ToString(), "Số ngày cảnh báo thuốc cận hạn sử dụng"),
            new SystemSettingWriteItem(SystemSettingKeys.PrescriptionValidityDays, config.PrescriptionValidityDays.ToString(), "Số ngày hiệu lực tối đa của đơn thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.InvoiceCancelWindowHours, config.InvoiceCancelWindowHours.ToString(), "Thời hạn tối đa (giờ) cho phép Admin hủy chứng từ"),
            new SystemSettingWriteItem(SystemSettingKeys.ReturnWindowDays, config.ReturnWindowDays.ToString(), "Số ngày tối đa cho phép đổi/trả thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.BulkOrderMinimumSubtotal, config.BulkOrderMinimumSubtotal.ToString(), "Giá trị đơn tối thiểu áp dụng ưu đãi đơn lớn"),
            new SystemSettingWriteItem(SystemSettingKeys.BulkOrderDiscountPercent, config.BulkOrderDiscountPercent.ToString(), "Tỷ lệ giảm giá (%) đơn hàng lớn"),
            new SystemSettingWriteItem(SystemSettingKeys.BulkOrderMaxDiscountCap, config.BulkOrderMaxDiscountCap.ToString(), "Mức giảm giá tối đa đơn hàng lớn"),
            new SystemSettingWriteItem(SystemSettingKeys.CommandTimeoutSeconds, config.CommandTimeoutSeconds.ToString(), "Thời gian chờ thực thi câu lệnh SQL (giây)"),
            new SystemSettingWriteItem(SystemSettingKeys.LogDirectory, config.LogDirectory, "Thư mục lưu nhật ký vận hành"),
            new SystemSettingWriteItem(SystemSettingKeys.GeminiApiKey, config.GeminiApiKey, "API Key Google Gemini Vision OCR"),
            new SystemSettingWriteItem(SystemSettingKeys.GeminiModel, config.GeminiModel, "Tên model Gemini Vision OCR"),
            new SystemSettingWriteItem(SystemSettingKeys.GeminiTimeoutSeconds, config.GeminiTimeoutSeconds.ToString(), "Thời gian chờ phản hồi Gemini AI (giây)"),
            new SystemSettingWriteItem(SystemSettingKeys.GeminiEnableDemoFallback, config.GeminiEnableDemoFallback ? "true" : "false", "Bật chế độ Demo Fallback khi chưa có Gemini API Key"),
            new SystemSettingWriteItem(SystemSettingKeys.SmtpHost, config.SmtpHost, "Máy chủ SMTP gửi Email OTP thật"),
            new SystemSettingWriteItem(SystemSettingKeys.SmtpPort, config.SmtpPort.ToString(), "Cổng SMTP"),
            new SystemSettingWriteItem(SystemSettingKeys.SmtpUser, config.SmtpUser, "Tài khoản đăng nhập SMTP"),
            new SystemSettingWriteItem(SystemSettingKeys.SmtpPassword, config.SmtpPassword, "Mật khẩu ứng dụng SMTP"),
            new SystemSettingWriteItem(SystemSettingKeys.FromEmail, config.FromEmail, "Email hiển thị người gửi"),
            new SystemSettingWriteItem(SystemSettingKeys.SmtpUseSsl, config.SmtpUseSsl ? "true" : "false", "Bật SSL/TLS cho SMTP"),
            new SystemSettingWriteItem(SystemSettingKeys.OtpEnableDemoFallback, config.OtpEnableDemoFallback ? "true" : "false", "Bật Demo Fallback cho Email khi chưa cấu hình SMTP (SMS luôn Demo)"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyName, config.PharmacyName, "Tên hiển thị chính thức của nhà thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyAddress, config.PharmacyAddress, "Địa chỉ nhà thuốc in trên hóa đơn"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyHotline, config.PharmacyHotline, "Số điện thoại hotline hỗ trợ khách hàng"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyEmail, config.PharmacyEmail, "Email liên hệ chính thức của nhà thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyLogoUrl, config.PharmacyLogoUrl, "Đường dẫn logo nhà thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.PharmacyTaxCode, config.PharmacyTaxCode, "Mã số thuế nhà thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.BusinessLicenseNumber, config.BusinessLicenseNumber, "Số giấy phép kinh doanh"),
            new SystemSettingWriteItem(SystemSettingKeys.GppCertificateNumber, config.GppCertificateNumber, "Số chứng nhận đạt chuẩn GPP"),
            new SystemSettingWriteItem(SystemSettingKeys.ChiefPharmacistName, config.ChiefPharmacistName, "Họ tên dược sĩ phụ trách chuyên môn"),
            new SystemSettingWriteItem(SystemSettingKeys.NearExpiryLockDays, config.NearExpiryLockDays.ToString(), "Số ngày khóa xuất bán trước khi hết hạn (0 = chỉ khóa khi hết hạn)"),
            new SystemSettingWriteItem(SystemSettingKeys.AllowAdminOverrideNearExpiryLock, config.AllowAdminOverrideNearExpiryLock ? "true" : "false", "Cho phép Admin mở khóa xuất lô cận hạn"),
            new SystemSettingWriteItem(SystemSettingKeys.DefaultMinStockThreshold, config.DefaultMinStockThreshold.ToString(), "Định mức tồn kho tối thiểu mặc định"),
            new SystemSettingWriteItem(SystemSettingKeys.DefaultMaxStockThreshold, config.DefaultMaxStockThreshold.ToString(), "Định mức tồn kho tối đa mặc định"),
            new SystemSettingWriteItem(SystemSettingKeys.DefaultStockOutStrategy, config.DefaultStockOutStrategy, "Quy tắc xuất kho mặc định (FEFO/FIFO)"),
            new SystemSettingWriteItem(SystemSettingKeys.StandardUnits, config.StandardUnits, "Danh mục đơn vị tính chuẩn"),
            new SystemSettingWriteItem(SystemSettingKeys.DoseRoundingMode, config.DoseRoundingMode, "Quy tắc làm tròn số lẻ khi bán lẻ theo liều"),
            new SystemSettingWriteItem(SystemSettingKeys.RxProfitMarginPercent, config.RxProfitMarginPercent.ToString(), "Tỷ lệ lợi nhuận biên mặc định - Thuốc kê đơn (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.OtcProfitMarginPercent, config.OtcProfitMarginPercent.ToString(), "Tỷ lệ lợi nhuận biên mặc định - Thuốc không kê đơn (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.SupplementProfitMarginPercent, config.SupplementProfitMarginPercent.ToString(), "Tỷ lệ lợi nhuận biên mặc định - Thực phẩm chức năng (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.CosmeticProfitMarginPercent, config.CosmeticProfitMarginPercent.ToString(), "Tỷ lệ lợi nhuận biên mặc định - Mỹ phẩm (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.AllowStaffManualDiscount, config.AllowStaffManualDiscount ? "true" : "false", "Cho phép nhân viên tự giảm giá tại quầy POS"),
            new SystemSettingWriteItem(SystemSettingKeys.DrugVatRatePercent, config.DrugVatRatePercent.ToString(), "Thuế suất VAT mặc định cho Thuốc (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.MedicalSupplyCosmeticVatRatePercent, config.MedicalSupplyCosmeticVatRatePercent.ToString(), "Thuế suất VAT mặc định cho Vật tư y tế / Mỹ phẩm (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.RequireOriginalInvoiceForReturn, config.RequireOriginalInvoiceForReturn ? "true" : "false", "Bắt buộc kèm hóa đơn gốc khi đổi/trả thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.LoyaltyEarnAmountPerPoint, config.LoyaltyEarnAmountPerPoint.ToString(), "Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)"),
            new SystemSettingWriteItem(SystemSettingKeys.LoyaltyPointRedemptionValue, config.LoyaltyPointRedemptionValue.ToString(), "Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)"),
            new SystemSettingWriteItem(SystemSettingKeys.MaxLoyaltyRedeemPercent, config.MaxLoyaltyRedeemPercent.ToString(), "Hạn mức tối đa dùng điểm trừ trực tiếp vào hóa đơn (%)"),
            new SystemSettingWriteItem(SystemSettingKeys.ReceiptPaperSize, config.ReceiptPaperSize, "Khổ giấy in hóa đơn mặc định (K80, K58, A5)"),
            new SystemSettingWriteItem(SystemSettingKeys.ReceiptGreetingMessage, config.ReceiptGreetingMessage, "Lời chào hiển thị cuối hóa đơn"),
            new SystemSettingWriteItem(SystemSettingKeys.ReceiptUsageNote, config.ReceiptUsageNote, "Lưu ý hướng dẫn sử dụng thuốc trên hóa đơn"),
            new SystemSettingWriteItem(SystemSettingKeys.ShowPaymentQrOnReceipt, config.ShowPaymentQrOnReceipt ? "true" : "false", "Hiển thị mã QR thanh toán VietQR trên hóa đơn"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeLabelSize, config.BarcodeLabelSize, "Kích thước tem nhãn mã vạch dán vỉ/hộp thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeShowDrugName, config.BarcodeShowDrugName ? "true" : "false", "Hiển thị tên thuốc trên tem mã vạch"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeShowCode, config.BarcodeShowCode ? "true" : "false", "Hiển thị mã vạch trên tem nhãn"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeShowPrice, config.BarcodeShowPrice ? "true" : "false", "Hiển thị giá bán trên tem nhãn"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeShowExpiryDate, config.BarcodeShowExpiryDate ? "true" : "false", "Hiển thị hạn sử dụng trên tem nhãn"),
            new SystemSettingWriteItem(SystemSettingKeys.ReceiptPrinterPort, config.ReceiptPrinterPort, "Cổng kết nối máy in hóa đơn"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodePrinterPort, config.BarcodePrinterPort, "Cổng kết nối máy in tem mã vạch"),
            new SystemSettingWriteItem(SystemSettingKeys.BarcodeScannerPort, config.BarcodeScannerPort, "Cổng kết nối máy quét mã vạch"),
            new SystemSettingWriteItem(SystemSettingKeys.CashDrawerPort, config.CashDrawerPort, "Cổng kết nối ngăn kéo đựng tiền"),
            new SystemSettingWriteItem(SystemSettingKeys.MaxFailedLoginAttempts, config.MaxFailedLoginAttempts.ToString(), "Số lần nhập sai mật khẩu tối đa trước khi khóa tài khoản"),
            new SystemSettingWriteItem(SystemSettingKeys.AccountLockoutDurationMinutes, config.AccountLockoutDurationMinutes.ToString(), "Thời gian khóa tài khoản tự động (phút, 0 = chờ Admin mở khóa)"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordMinLength, config.PasswordMinLength.ToString(), "Độ dài mật khẩu tối thiểu"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordRequireUppercase, config.PasswordRequireUppercase ? "true" : "false", "Bắt buộc mật khẩu có chữ hoa"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordRequireDigit, config.PasswordRequireDigit ? "true" : "false", "Bắt buộc mật khẩu có chữ số"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordRequireSpecialChar, config.PasswordRequireSpecialChar ? "true" : "false", "Bắt buộc mật khẩu có ký tự đặc biệt"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordExpirationDays, config.PasswordExpirationDays.ToString(), "Chu kỳ hết hạn mật khẩu (ngày, 0 = không hết hạn)"),
            new SystemSettingWriteItem(SystemSettingKeys.PasswordHistoryCount, config.PasswordHistoryCount.ToString(), "Số mật khẩu cũ gần nhất không được phép trùng lặp"),
            new SystemSettingWriteItem(SystemSettingKeys.RestrictCashierByIpOrDevice, config.RestrictCashierByIpOrDevice ? "true" : "false", "Giới hạn đăng nhập nhân viên theo IP / thiết bị quầy"),
            new SystemSettingWriteItem(SystemSettingKeys.AllowedCounterIpsOrDevices, config.AllowedCounterIpsOrDevices, "Danh sách IP tĩnh / mã thiết bị quầy được phép đăng nhập"),
            new SystemSettingWriteItem(SystemSettingKeys.RequireAdmin2FaLogin, config.RequireAdmin2FaLogin ? "true" : "false", "Bắt buộc 2FA/OTP khi Admin đăng nhập"),
            new SystemSettingWriteItem(SystemSettingKeys.RequireOtpForHighRiskActions, config.RequireOtpForHighRiskActions ? "true" : "false", "Yêu cầu OTP khi thực hiện thao tác rủi ro cao"),
            new SystemSettingWriteItem(SystemSettingKeys.TwoFactorDeliveryChannel, config.TwoFactorDeliveryChannel, "Kênh gửi mã OTP 2FA (EMAIL, SMS, APP)"),
            new SystemSettingWriteItem(SystemSettingKeys.AuditLogRetentionDays, config.AuditLogRetentionDays.ToString(), "Số ngày lưu giữ nhật ký hệ thống trước khi tự động dọn dẹp"),
            new SystemSettingWriteItem(SystemSettingKeys.EnableAnomalyAlerts, config.EnableAnomalyAlerts ? "true" : "false", "Bật cảnh báo bất thường tức thì cho chủ nhà thuốc"),
            new SystemSettingWriteItem(SystemSettingKeys.AnomalyAlertChannel, config.AnomalyAlertChannel, "Kênh gửi cảnh báo bất thường (EMAIL, TELEGRAM, ZALO)"),
            new SystemSettingWriteItem(SystemSettingKeys.AnomalyAlertRecipient, config.AnomalyAlertRecipient, "Địa chỉ / ID nhận cảnh báo bất thường"),
            new SystemSettingWriteItem(SystemSettingKeys.AnomalyAlertHighValueCancelThreshold, config.AnomalyAlertHighValueCancelThreshold.ToString(), "Ngưỡng giá trị hủy hóa đơn kích hoạt cảnh báo bất thường (VNĐ)"),
            new SystemSettingWriteItem(SystemSettingKeys.WorkingHoursStart, config.WorkingHoursStart, "Giờ bắt đầu ca làm việc chuẩn (HH:mm)"),
            new SystemSettingWriteItem(SystemSettingKeys.WorkingHoursEnd, config.WorkingHoursEnd, "Giờ kết thúc ca làm việc chuẩn (HH:mm)"),
            new SystemSettingWriteItem(SystemSettingKeys.BackupDailyRetentionCount, config.BackupDailyRetentionCount.ToString(), "Số bản sao lưu theo ngày giữ lại tối đa"),
            new SystemSettingWriteItem(SystemSettingKeys.BackupWeeklyRetentionCount, config.BackupWeeklyRetentionCount.ToString(), "Số bản sao lưu theo tuần giữ lại tối đa"),
            new SystemSettingWriteItem(SystemSettingKeys.BackupEncryptionEnabled, config.BackupEncryptionEnabled ? "true" : "false", "Bật mã hóa mật khẩu file sao lưu"),
            new SystemSettingWriteItem(SystemSettingKeys.BackupEncryptionPassword, config.BackupEncryptionPassword, "Mật khẩu mã hóa tệp sao lưu"),
            new SystemSettingWriteItem(SystemSettingKeys.RestoreRequireSuperAdmin, config.RestoreRequireSuperAdmin ? "true" : "false", "Chỉ cho phép Super Admin chạy Restore"),
            new SystemSettingWriteItem(SystemSettingKeys.RestoreRequirePasswordReauth, config.RestoreRequirePasswordReauth ? "true" : "false", "Bắt buộc xác thực lại mật khẩu khi chạy Restore"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveAutoUpload, config.GoogleDriveAutoUpload ? "true" : "false", "Tự động tải bản sao lưu lên Google Drive sau khi tạo"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveFolderName, config.GoogleDriveFolderName, "Tên thư mục lưu trữ bản sao lưu trên Google Drive"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveFolderId, config.GoogleDriveFolderId, "ID thư mục lưu trữ trên Google Drive"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveConnectedEmail, config.GoogleDriveConnectedEmail, "Email tài khoản Google đã liên kết"),
            new SystemSettingWriteItem(SystemSettingKeys.GoogleDriveEncryptedRefreshToken, config.GoogleDriveEncryptedRefreshToken, "Refresh Token OAuth 2.0 đã mã hóa của Google Drive")
        ];
    }

    private static string ValidateTimeOfDay(string? incoming, string fallback, string fieldName)
    {
        if (incoming is null)
        {
            return fallback;
        }

        string trimmed = incoming.Trim();
        if (!TimeOnly.TryParseExact(trimmed, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out TimeOnly parsed))
        {
            throw new ValidationDomainException($"{fieldName} phải có định dạng HH:mm hợp lệ (ví dụ: 07:00 hoặc 22:00).");
        }

        return parsed.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string ValidateRequiredText(string? incoming, string fallback, int maxLength, string fieldName)
    {
        if (incoming is null)
        {
            return fallback;
        }

        string trimmed = incoming.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new ValidationDomainException($"{fieldName} không được để trống.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    private static string ValidateOptionalText(string? incoming, string fallback, int maxLength, string fieldName)
    {
        if (incoming is null)
        {
            return fallback;
        }

        string trimmed = incoming.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    private static int ValidateRange(int value, int min, int max, string fieldName)
    {
        if (value < min || value > max)
        {
            throw new ValidationDomainException(
                $"{fieldName} phải nằm trong khoảng từ {min} đến {max}.");
        }

        return value;
    }
}
