namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Tập tham số cấu hình toàn hệ thống, có thể cập nhật nóng bởi Admin.
/// </summary>
public sealed record SystemBusinessConfig(
    int NearExpiryWarningDays,
    int PrescriptionValidityDays,
    int InvoiceCancelWindowHours,
    int ReturnWindowDays,
    int BulkOrderMinimumSubtotal = SystemBusinessConfig.DefaultBulkOrderMinimumSubtotal,
    int BulkOrderDiscountPercent = SystemBusinessConfig.DefaultBulkOrderDiscountPercent,
    int BulkOrderMaxDiscountCap = SystemBusinessConfig.DefaultBulkOrderMaxDiscountCap,
    int CommandTimeoutSeconds = SystemBusinessConfig.DefaultCommandTimeoutSeconds,
    string LogDirectory = SystemBusinessConfig.DefaultLogDirectory,
    string GeminiApiKey = "",
    string GeminiModel = SystemBusinessConfig.DefaultGeminiModel,
    int GeminiTimeoutSeconds = SystemBusinessConfig.DefaultGeminiTimeoutSeconds,
    bool GeminiEnableDemoFallback = true,
    string SmtpHost = SystemBusinessConfig.DefaultSmtpHost,
    int SmtpPort = SystemBusinessConfig.DefaultSmtpPort,
    string SmtpUser = "",
    string SmtpPassword = "",
    string FromEmail = "",
    bool SmtpUseSsl = true,
    bool OtpEnableDemoFallback = true,
    string PharmacyName = SystemBusinessConfig.DefaultPharmacyName,
    string PharmacyAddress = SystemBusinessConfig.DefaultPharmacyAddress,
    string PharmacyHotline = SystemBusinessConfig.DefaultPharmacyHotline,
    string PharmacyEmail = "",
    string PharmacyLogoUrl = "",
    string PharmacyTaxCode = "",
    string BusinessLicenseNumber = "",
    string GppCertificateNumber = "",
    string ChiefPharmacistName = "",
    int NearExpiryLockDays = SystemBusinessConfig.DefaultNearExpiryLockDays,
    bool AllowAdminOverrideNearExpiryLock = true,
    int DefaultMinStockThreshold = SystemBusinessConfig.DefaultMinStockThresholdValue,
    int DefaultMaxStockThreshold = SystemBusinessConfig.DefaultMaxStockThresholdValue,
    string DefaultStockOutStrategy = SystemBusinessConfig.DefaultStockOutStrategyValue,
    string StandardUnits = SystemBusinessConfig.DefaultStandardUnitsValue,
    string DoseRoundingMode = SystemBusinessConfig.DefaultDoseRoundingModeValue,
    int RxProfitMarginPercent = SystemBusinessConfig.DefaultRxProfitMarginPercent,
    int OtcProfitMarginPercent = SystemBusinessConfig.DefaultOtcProfitMarginPercent,
    int SupplementProfitMarginPercent = SystemBusinessConfig.DefaultSupplementProfitMarginPercent,
    int CosmeticProfitMarginPercent = SystemBusinessConfig.DefaultCosmeticProfitMarginPercent,
    bool AllowStaffManualDiscount = SystemBusinessConfig.DefaultAllowStaffManualDiscount,
    int DrugVatRatePercent = SystemBusinessConfig.DefaultDrugVatRatePercent,
    int MedicalSupplyCosmeticVatRatePercent = SystemBusinessConfig.DefaultMedicalSupplyCosmeticVatRatePercent,
    bool RequireOriginalInvoiceForReturn = SystemBusinessConfig.DefaultRequireOriginalInvoiceForReturn,
    int LoyaltyEarnAmountPerPoint = SystemBusinessConfig.DefaultLoyaltyEarnAmountPerPoint,
    int LoyaltyPointRedemptionValue = SystemBusinessConfig.DefaultLoyaltyPointRedemptionValue,
    int MaxLoyaltyRedeemPercent = SystemBusinessConfig.DefaultMaxLoyaltyRedeemPercent,
    string ReceiptPaperSize = SystemBusinessConfig.DefaultReceiptPaperSize,
    string ReceiptGreetingMessage = SystemBusinessConfig.DefaultReceiptGreetingMessage,
    string ReceiptUsageNote = SystemBusinessConfig.DefaultReceiptUsageNote,
    bool ShowPaymentQrOnReceipt = SystemBusinessConfig.DefaultShowPaymentQrOnReceipt,
    string BarcodeLabelSize = SystemBusinessConfig.DefaultBarcodeLabelSize,
    bool BarcodeShowDrugName = SystemBusinessConfig.DefaultBarcodeShowDrugName,
    bool BarcodeShowCode = SystemBusinessConfig.DefaultBarcodeShowCode,
    bool BarcodeShowPrice = SystemBusinessConfig.DefaultBarcodeShowPrice,
    bool BarcodeShowExpiryDate = SystemBusinessConfig.DefaultBarcodeShowExpiryDate,
    string ReceiptPrinterPort = SystemBusinessConfig.DefaultReceiptPrinterPort,
    string BarcodePrinterPort = SystemBusinessConfig.DefaultBarcodePrinterPort,
    string BarcodeScannerPort = SystemBusinessConfig.DefaultBarcodeScannerPort,
    string CashDrawerPort = SystemBusinessConfig.DefaultCashDrawerPort,
    // Nhóm 9: Bảo mật & Kiểm soát truy cập
    int MaxFailedLoginAttempts = SystemBusinessConfig.DefaultMaxFailedLoginAttempts,
    int AccountLockoutDurationMinutes = SystemBusinessConfig.DefaultAccountLockoutDurationMinutes,
    int PasswordMinLength = SystemBusinessConfig.DefaultPasswordMinLength,
    bool PasswordRequireUppercase = SystemBusinessConfig.DefaultPasswordRequireUppercase,
    bool PasswordRequireDigit = SystemBusinessConfig.DefaultPasswordRequireDigit,
    bool PasswordRequireSpecialChar = SystemBusinessConfig.DefaultPasswordRequireSpecialChar,
    int PasswordExpirationDays = SystemBusinessConfig.DefaultPasswordExpirationDays,
    int PasswordHistoryCount = SystemBusinessConfig.DefaultPasswordHistoryCount,
    bool RestrictCashierByIpOrDevice = SystemBusinessConfig.DefaultRestrictCashierByIpOrDevice,
    string AllowedCounterIpsOrDevices = SystemBusinessConfig.DefaultAllowedCounterIpsOrDevices,
    bool RequireAdmin2FaLogin = SystemBusinessConfig.DefaultRequireAdmin2FaLogin,
    bool RequireOtpForHighRiskActions = SystemBusinessConfig.DefaultRequireOtpForHighRiskActions,
    string TwoFactorDeliveryChannel = SystemBusinessConfig.DefaultTwoFactorDeliveryChannel,
    // Nhóm 10: Nhật ký & Giám sát (Audit Log)
    int AuditLogRetentionDays = SystemBusinessConfig.DefaultAuditLogRetentionDays,
    bool EnableAnomalyAlerts = SystemBusinessConfig.DefaultEnableAnomalyAlerts,
    string AnomalyAlertChannel = SystemBusinessConfig.DefaultAnomalyAlertChannel,
    string AnomalyAlertRecipient = "",
    int AnomalyAlertHighValueCancelThreshold = SystemBusinessConfig.DefaultAnomalyAlertHighValueCancelThreshold,
    string WorkingHoursStart = SystemBusinessConfig.DefaultWorkingHoursStart,
    string WorkingHoursEnd = SystemBusinessConfig.DefaultWorkingHoursEnd,
    // Nhóm 11: Sao lưu và Phục hồi (Backup và Restore)
    int BackupDailyRetentionCount = SystemBusinessConfig.DefaultBackupDailyRetentionCount,
    int BackupWeeklyRetentionCount = SystemBusinessConfig.DefaultBackupWeeklyRetentionCount,
    bool BackupEncryptionEnabled = SystemBusinessConfig.DefaultBackupEncryptionEnabled,
    string BackupEncryptionPassword = "",
    bool RestoreRequireSuperAdmin = SystemBusinessConfig.DefaultRestoreRequireSuperAdmin,
    bool RestoreRequirePasswordReauth = SystemBusinessConfig.DefaultRestoreRequirePasswordReauth,
    bool GoogleDriveAutoUpload = SystemBusinessConfig.DefaultGoogleDriveAutoUpload,
    string GoogleDriveFolderName = SystemBusinessConfig.DefaultGoogleDriveFolderName,
    string GoogleDriveFolderId = "",
    string GoogleDriveConnectedEmail = "",
    string GoogleDriveEncryptedRefreshToken = "")
{
    public const int DefaultNearExpiryWarningDays = 30;
    public const int DefaultPrescriptionValidityDays = 5;
    public const int DefaultInvoiceCancelWindowHours = 24;
    public const int DefaultReturnWindowDays = 7;
    public const int DefaultBulkOrderMinimumSubtotal = 1_000_000;
    public const int DefaultBulkOrderDiscountPercent = 5;
    public const int DefaultBulkOrderMaxDiscountCap = 200_000;
    public const int DefaultCommandTimeoutSeconds = 30;
    public const string DefaultLogDirectory = "logs";
    public const string DefaultGeminiModel = "gemini-3.5-flash-lite";
    public const int DefaultGeminiTimeoutSeconds = 20;
    public const string DefaultSmtpHost = "smtp.gmail.com";
    public const int DefaultSmtpPort = 587;
    public const string DefaultPharmacyName = "PharmCare Pro — Nhà thuốc GPP";
    public const string DefaultPharmacyAddress = "Chi nhánh Trung tâm - Hà Nội";
    public const string DefaultPharmacyHotline = "1900 1234";
    public const int DefaultNearExpiryLockDays = 0;
    public const int DefaultMinStockThresholdValue = 20;
    public const int DefaultMaxStockThresholdValue = 500;
    public const string DefaultStockOutStrategyValue = "FEFO";
    public const string DefaultStandardUnitsValue = "Hộp,Vỉ,Viên,Chai,Tuýp,Gói,Ống,Lọ";
    public const string DefaultDoseRoundingModeValue = "ROUND_UP";
    public const int DefaultRxProfitMarginPercent = 15;
    public const int DefaultOtcProfitMarginPercent = 20;
    public const int DefaultSupplementProfitMarginPercent = 25;
    public const int DefaultCosmeticProfitMarginPercent = 30;
    public const bool DefaultAllowStaffManualDiscount = false;
    public const int DefaultDrugVatRatePercent = 5;
    public const int DefaultMedicalSupplyCosmeticVatRatePercent = 8;
    public const bool DefaultRequireOriginalInvoiceForReturn = true;
    public const int DefaultLoyaltyEarnAmountPerPoint = 10_000;
    public const int DefaultLoyaltyPointRedemptionValue = 1_000;
    public const int DefaultMaxLoyaltyRedeemPercent = 50;
    public const string DefaultReceiptPaperSize = "K80";
    public const string DefaultReceiptGreetingMessage = "Cảm ơn Quý khách đã tin tưởng Nhà thuốc! Chúc Quý khách mau khỏe.";
    public const string DefaultReceiptUsageNote = "Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.";
    public const bool DefaultShowPaymentQrOnReceipt = true;
    public const string DefaultBarcodeLabelSize = "35x22";
    public const bool DefaultBarcodeShowDrugName = true;
    public const bool DefaultBarcodeShowCode = true;
    public const bool DefaultBarcodeShowPrice = true;
    public const bool DefaultBarcodeShowExpiryDate = true;
    public const string DefaultReceiptPrinterPort = "USB001";
    public const string DefaultBarcodePrinterPort = "USB002";
    public const string DefaultBarcodeScannerPort = "HID_KEYBOARD";
    public const string DefaultCashDrawerPort = "RJ11_PRINTER";
    public const int DefaultMaxFailedLoginAttempts = 5;
    public const int DefaultAccountLockoutDurationMinutes = 15;
    public const int DefaultPasswordMinLength = 8;
    public const bool DefaultPasswordRequireUppercase = true;
    public const bool DefaultPasswordRequireDigit = true;
    public const bool DefaultPasswordRequireSpecialChar = true;
    public const int DefaultPasswordExpirationDays = 90;
    public const int DefaultPasswordHistoryCount = 3;
    public const bool DefaultRestrictCashierByIpOrDevice = false;
    public const string DefaultAllowedCounterIpsOrDevices = "127.0.0.1,::1";
    public const bool DefaultRequireAdmin2FaLogin = false;
    public const bool DefaultRequireOtpForHighRiskActions = true;
    public const string DefaultTwoFactorDeliveryChannel = "EMAIL";
    public const int DefaultAuditLogRetentionDays = 180;
    public const bool DefaultEnableAnomalyAlerts = true;
    public const string DefaultAnomalyAlertChannel = "EMAIL";
    public const int DefaultAnomalyAlertHighValueCancelThreshold = 2_000_000;
    public const string DefaultWorkingHoursStart = "07:00";
    public const string DefaultWorkingHoursEnd = "22:00";
    public const int DefaultBackupDailyRetentionCount = 7;
    public const int DefaultBackupWeeklyRetentionCount = 4;
    public const bool DefaultBackupEncryptionEnabled = true;
    public const bool DefaultRestoreRequireSuperAdmin = true;
    public const bool DefaultRestoreRequirePasswordReauth = true;
    public const bool DefaultGoogleDriveAutoUpload = true;
    public const string DefaultGoogleDriveFolderName = "PharmCare_Backups";

    public static SystemBusinessConfig Default { get; } = new(
        DefaultNearExpiryWarningDays,
        DefaultPrescriptionValidityDays,
        DefaultInvoiceCancelWindowHours,
        DefaultReturnWindowDays);
}

/// <summary>
/// Nguồn cung cấp cấu hình đang hiệu lực tại runtime (thread-safe, hỗ trợ hot-reload).
/// </summary>
public interface ISystemConfigProvider
{
    SystemBusinessConfig Current { get; }

    void UpdateCurrent(SystemBusinessConfig config);
}
