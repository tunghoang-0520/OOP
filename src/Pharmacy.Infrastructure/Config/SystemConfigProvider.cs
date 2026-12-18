using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Bộ cung cấp cấu hình toàn hệ thống đang hiệu lực tại runtime (thread-safe, hỗ trợ hot-reload).
/// </summary>
public sealed class SystemConfigProvider : ISystemConfigProvider
{
    private SystemBusinessConfig _current;
    private readonly object _sync = new();

    public SystemConfigProvider(SystemBusinessConfig initialConfig)
    {
        ArgumentNullException.ThrowIfNull(initialConfig);
        _current = initialConfig;
    }

    public SystemBusinessConfig Current
    {
        get
        {
            lock (_sync)
            {
                return _current;
            }
        }
    }

    public void UpdateCurrent(SystemBusinessConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        lock (_sync)
        {
            _current = config;
        }
    }

    public static SystemBusinessConfig BuildInitialConfig(
        PharmacyAppConfig baseConfig,
        IReadOnlyList<SystemSettingRecord> dbSettings)
    {
        ArgumentNullException.ThrowIfNull(baseConfig);
        ArgumentNullException.ThrowIfNull(dbSettings);

        var lookup = dbSettings.ToDictionary(
            s => s.SettingKey,
            s => s.SettingValue,
            StringComparer.OrdinalIgnoreCase);

        return new SystemBusinessConfig(
            NearExpiryWarningDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.NearExpiryWarningDays),
                baseConfig.NearExpiryWarningDays, 1, 365),
            PrescriptionValidityDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PrescriptionValidityDays),
                baseConfig.PrescriptionValidityDays, 1, 90),
            InvoiceCancelWindowHours: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.InvoiceCancelWindowHours),
                baseConfig.InvoiceCancelWindowHours, 1, 720),
            ReturnWindowDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ReturnWindowDays),
                SystemBusinessConfig.DefaultReturnWindowDays, 1, 90),
            BulkOrderMinimumSubtotal: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BulkOrderMinimumSubtotal),
                SystemBusinessConfig.DefaultBulkOrderMinimumSubtotal, 100_000, 100_000_000),
            BulkOrderDiscountPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BulkOrderDiscountPercent),
                SystemBusinessConfig.DefaultBulkOrderDiscountPercent, 1, 50),
            BulkOrderMaxDiscountCap: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BulkOrderMaxDiscountCap),
                SystemBusinessConfig.DefaultBulkOrderMaxDiscountCap, 10_000, 10_000_000),
            CommandTimeoutSeconds: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.CommandTimeoutSeconds),
                baseConfig.CommandTimeoutSeconds, 5, 300),
            LogDirectory: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.LogDirectory),
                baseConfig.LogDirectory),
            SmtpHost: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SmtpHost),
                SystemBusinessConfig.DefaultSmtpHost,
                allowEmpty: true),
            SmtpPort: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SmtpPort),
                SystemBusinessConfig.DefaultSmtpPort, 1, 65535),
            SmtpUser: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SmtpUser),
                string.Empty,
                allowEmpty: true),
            SmtpPassword: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SmtpPassword),
                string.Empty,
                allowEmpty: true),
            FromEmail: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.FromEmail),
                string.Empty,
                allowEmpty: true),
            SmtpUseSsl: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SmtpUseSsl),
                true),
            OtpEnableDemoFallback: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.OtpEnableDemoFallback),
                true),
            PharmacyName: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyName),
                SystemBusinessConfig.DefaultPharmacyName),
            PharmacyAddress: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyAddress),
                SystemBusinessConfig.DefaultPharmacyAddress,
                allowEmpty: true),
            PharmacyHotline: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyHotline),
                SystemBusinessConfig.DefaultPharmacyHotline,
                allowEmpty: true),
            PharmacyEmail: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyEmail),
                string.Empty,
                allowEmpty: true),
            PharmacyLogoUrl: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyLogoUrl),
                string.Empty,
                allowEmpty: true),
            PharmacyTaxCode: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PharmacyTaxCode),
                string.Empty,
                allowEmpty: true),
            BusinessLicenseNumber: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BusinessLicenseNumber),
                string.Empty,
                allowEmpty: true),
            GppCertificateNumber: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.GppCertificateNumber),
                string.Empty,
                allowEmpty: true),
            ChiefPharmacistName: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ChiefPharmacistName),
                string.Empty,
                allowEmpty: true),
            NearExpiryLockDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.NearExpiryLockDays),
                SystemBusinessConfig.DefaultNearExpiryLockDays, 0, 365),
            AllowAdminOverrideNearExpiryLock: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AllowAdminOverrideNearExpiryLock),
                true),
            DefaultMinStockThreshold: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.DefaultMinStockThreshold),
                SystemBusinessConfig.DefaultMinStockThresholdValue, 0, 100_000),
            DefaultMaxStockThreshold: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.DefaultMaxStockThreshold),
                SystemBusinessConfig.DefaultMaxStockThresholdValue, 1, 1_000_000),
            DefaultStockOutStrategy: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.DefaultStockOutStrategy),
                SystemBusinessConfig.DefaultStockOutStrategyValue),
            StandardUnits: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.StandardUnits),
                SystemBusinessConfig.DefaultStandardUnitsValue),
            DoseRoundingMode: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.DoseRoundingMode),
                SystemBusinessConfig.DefaultDoseRoundingModeValue),
            RxProfitMarginPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.RxProfitMarginPercent),
                SystemBusinessConfig.DefaultRxProfitMarginPercent, 0, 200),
            OtcProfitMarginPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.OtcProfitMarginPercent),
                SystemBusinessConfig.DefaultOtcProfitMarginPercent, 0, 200),
            SupplementProfitMarginPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.SupplementProfitMarginPercent),
                SystemBusinessConfig.DefaultSupplementProfitMarginPercent, 0, 200),
            CosmeticProfitMarginPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.CosmeticProfitMarginPercent),
                SystemBusinessConfig.DefaultCosmeticProfitMarginPercent, 0, 200),
            AllowStaffManualDiscount: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AllowStaffManualDiscount),
                SystemBusinessConfig.DefaultAllowStaffManualDiscount),
            DrugVatRatePercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.DrugVatRatePercent),
                SystemBusinessConfig.DefaultDrugVatRatePercent, 0, 30),
            MedicalSupplyCosmeticVatRatePercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.MedicalSupplyCosmeticVatRatePercent),
                SystemBusinessConfig.DefaultMedicalSupplyCosmeticVatRatePercent, 0, 30),
            RequireOriginalInvoiceForReturn: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.RequireOriginalInvoiceForReturn),
                SystemBusinessConfig.DefaultRequireOriginalInvoiceForReturn),
            LoyaltyEarnAmountPerPoint: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.LoyaltyEarnAmountPerPoint),
                SystemBusinessConfig.DefaultLoyaltyEarnAmountPerPoint, 1_000, 1_000_000),
            LoyaltyPointRedemptionValue: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.LoyaltyPointRedemptionValue),
                SystemBusinessConfig.DefaultLoyaltyPointRedemptionValue, 100, 100_000),
            MaxLoyaltyRedeemPercent: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.MaxLoyaltyRedeemPercent),
                SystemBusinessConfig.DefaultMaxLoyaltyRedeemPercent, 0, 100),
            ReceiptPaperSize: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ReceiptPaperSize),
                SystemBusinessConfig.DefaultReceiptPaperSize),
            ReceiptGreetingMessage: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ReceiptGreetingMessage),
                SystemBusinessConfig.DefaultReceiptGreetingMessage,
                allowEmpty: true),
            ReceiptUsageNote: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ReceiptUsageNote),
                SystemBusinessConfig.DefaultReceiptUsageNote,
                allowEmpty: true),
            ShowPaymentQrOnReceipt: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ShowPaymentQrOnReceipt),
                SystemBusinessConfig.DefaultShowPaymentQrOnReceipt),
            BarcodeLabelSize: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeLabelSize),
                SystemBusinessConfig.DefaultBarcodeLabelSize),
            BarcodeShowDrugName: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeShowDrugName),
                SystemBusinessConfig.DefaultBarcodeShowDrugName),
            BarcodeShowCode: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeShowCode),
                SystemBusinessConfig.DefaultBarcodeShowCode),
            BarcodeShowPrice: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeShowPrice),
                SystemBusinessConfig.DefaultBarcodeShowPrice),
            BarcodeShowExpiryDate: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeShowExpiryDate),
                SystemBusinessConfig.DefaultBarcodeShowExpiryDate),
            ReceiptPrinterPort: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.ReceiptPrinterPort),
                SystemBusinessConfig.DefaultReceiptPrinterPort),
            BarcodePrinterPort: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodePrinterPort),
                SystemBusinessConfig.DefaultBarcodePrinterPort),
            BarcodeScannerPort: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.BarcodeScannerPort),
                SystemBusinessConfig.DefaultBarcodeScannerPort),
            CashDrawerPort: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.CashDrawerPort),
                SystemBusinessConfig.DefaultCashDrawerPort),
            // Nhóm 9: Bảo mật & Kiểm soát truy cập
            MaxFailedLoginAttempts: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.MaxFailedLoginAttempts),
                SystemBusinessConfig.DefaultMaxFailedLoginAttempts, 1, 20),
            AccountLockoutDurationMinutes: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AccountLockoutDurationMinutes),
                SystemBusinessConfig.DefaultAccountLockoutDurationMinutes, 0, 1440),
            PasswordMinLength: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordMinLength),
                SystemBusinessConfig.DefaultPasswordMinLength, 6, 32),
            PasswordRequireUppercase: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordRequireUppercase),
                SystemBusinessConfig.DefaultPasswordRequireUppercase),
            PasswordRequireDigit: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordRequireDigit),
                SystemBusinessConfig.DefaultPasswordRequireDigit),
            PasswordRequireSpecialChar: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordRequireSpecialChar),
                SystemBusinessConfig.DefaultPasswordRequireSpecialChar),
            PasswordExpirationDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordExpirationDays),
                SystemBusinessConfig.DefaultPasswordExpirationDays, 0, 365),
            PasswordHistoryCount: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.PasswordHistoryCount),
                SystemBusinessConfig.DefaultPasswordHistoryCount, 0, 20),
            RestrictCashierByIpOrDevice: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.RestrictCashierByIpOrDevice),
                SystemBusinessConfig.DefaultRestrictCashierByIpOrDevice),
            AllowedCounterIpsOrDevices: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AllowedCounterIpsOrDevices),
                SystemBusinessConfig.DefaultAllowedCounterIpsOrDevices,
                allowEmpty: true),
            RequireAdmin2FaLogin: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.RequireAdmin2FaLogin),
                SystemBusinessConfig.DefaultRequireAdmin2FaLogin),
            RequireOtpForHighRiskActions: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.RequireOtpForHighRiskActions),
                SystemBusinessConfig.DefaultRequireOtpForHighRiskActions),
            TwoFactorDeliveryChannel: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.TwoFactorDeliveryChannel),
                SystemBusinessConfig.DefaultTwoFactorDeliveryChannel),
            // Nhóm 10: Nhật ký & Giám sát (Audit Log)
            AuditLogRetentionDays: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AuditLogRetentionDays),
                SystemBusinessConfig.DefaultAuditLogRetentionDays, 7, 3650),
            EnableAnomalyAlerts: ParseBoolOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.EnableAnomalyAlerts),
                SystemBusinessConfig.DefaultEnableAnomalyAlerts),
            AnomalyAlertChannel: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AnomalyAlertChannel),
                SystemBusinessConfig.DefaultAnomalyAlertChannel),
            AnomalyAlertRecipient: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AnomalyAlertRecipient),
                string.Empty,
                allowEmpty: true),
            AnomalyAlertHighValueCancelThreshold: ParseIntOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.AnomalyAlertHighValueCancelThreshold),
                SystemBusinessConfig.DefaultAnomalyAlertHighValueCancelThreshold, 100_000, 500_000_000),
            WorkingHoursStart: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.WorkingHoursStart),
                SystemBusinessConfig.DefaultWorkingHoursStart),
            WorkingHoursEnd: ParseStringOrDefault(
                lookup.GetValueOrDefault(SystemSettingKeys.WorkingHoursEnd),
                SystemBusinessConfig.DefaultWorkingHoursEnd));
    }

    private static int ParseIntOrDefault(string? raw, int fallback, int min, int max)
    {
        if (int.TryParse(raw, out int parsed) && parsed >= min && parsed <= max)
        {
            return parsed;
        }

        return fallback;
    }

    private static bool ParseBoolOrDefault(string? raw, bool fallback)
    {
        return bool.TryParse(raw, out bool parsed) ? parsed : fallback;
    }

    private static string ParseStringOrDefault(string? raw, string fallback, bool allowEmpty = false)
    {
        if (raw is null)
        {
            return fallback;
        }

        string trimmed = raw.Trim();
        if (!allowEmpty && string.IsNullOrWhiteSpace(trimmed))
        {
            return fallback;
        }

        return trimmed;
    }
}
