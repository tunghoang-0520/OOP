namespace Pharmacy.Infrastructure.Config;

public static class SystemSettingKeys
{
    public const string NearExpiryWarningDays = "NearExpiryWarningDays";
    public const string PrescriptionValidityDays = "PrescriptionValidityDays";
    public const string InvoiceCancelWindowHours = "InvoiceCancelWindowHours";
    public const string ReturnWindowDays = "ReturnWindowDays";

    public const string BulkOrderMinimumSubtotal = "BulkOrderMinimumSubtotal";
    public const string BulkOrderDiscountPercent = "BulkOrderDiscountPercent";
    public const string BulkOrderMaxDiscountCap = "BulkOrderMaxDiscountCap";

    public const string GeminiApiKey = "GeminiApiKey";
    public const string GeminiModel = "GeminiModel";
    public const string GeminiTimeoutSeconds = "GeminiTimeoutSeconds";
    public const string GeminiEnableDemoFallback = "GeminiEnableDemoFallback";

    public const string CommandTimeoutSeconds = "CommandTimeoutSeconds";
    public const string LogDirectory = "LogDirectory";

    public const string SmtpHost = "SmtpHost";
    public const string SmtpPort = "SmtpPort";
    public const string SmtpUser = "SmtpUser";
    public const string SmtpPassword = "SmtpPassword";
    public const string FromEmail = "FromEmail";
    public const string SmtpUseSsl = "SmtpUseSsl";
    public const string OtpEnableDemoFallback = "OtpEnableDemoFallback";

    public const string PharmacyName = "PharmacyName";
    public const string PharmacyAddress = "PharmacyAddress";
    public const string PharmacyHotline = "PharmacyHotline";
    public const string PharmacyEmail = "PharmacyEmail";
    public const string PharmacyLogoUrl = "PharmacyLogoUrl";
    public const string PharmacyTaxCode = "PharmacyTaxCode";
    public const string BusinessLicenseNumber = "BusinessLicenseNumber";
    public const string GppCertificateNumber = "GppCertificateNumber";
    public const string ChiefPharmacistName = "ChiefPharmacistName";

    public const string NearExpiryLockDays = "NearExpiryLockDays";
    public const string AllowAdminOverrideNearExpiryLock = "AllowAdminOverrideNearExpiryLock";
    public const string DefaultMinStockThreshold = "DefaultMinStockThreshold";
    public const string DefaultMaxStockThreshold = "DefaultMaxStockThreshold";
    public const string DefaultStockOutStrategy = "DefaultStockOutStrategy";
    public const string StandardUnits = "StandardUnits";
    public const string DoseRoundingMode = "DoseRoundingMode";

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

    public const string AuditLogRetentionDays = "AuditLogRetentionDays";
    public const string EnableAnomalyAlerts = "EnableAnomalyAlerts";
    public const string AnomalyAlertChannel = "AnomalyAlertChannel";
    public const string AnomalyAlertRecipient = "AnomalyAlertRecipient";
    public const string AnomalyAlertHighValueCancelThreshold = "AnomalyAlertHighValueCancelThreshold";
    public const string WorkingHoursStart = "WorkingHoursStart";
    public const string WorkingHoursEnd = "WorkingHoursEnd";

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
