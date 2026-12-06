using System.Globalization;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Config;

internal static class SystemSettingValidator
{
    public static readonly string[] GeminiModelOptions = ["gemini-3.5-flash-lite", "gemini-2.5-flash", "gemini-2.5-pro"];
    public static readonly string[] StockOutStrategyOptions = ["FEFO", "FIFO"];
    public static readonly string[] DoseRoundingModeOptions = ["ROUND_UP", "ROUND_NEAREST", "NONE"];
    public static readonly string[] ReceiptPaperSizeOptions = ["K80", "K58", "A5"];
    public static readonly string[] BarcodeLabelSizeOptions = ["35x22", "40x30", "50x30", "30x20"];
    public static readonly string[] TwoFactorDeliveryChannelOptions = ["EMAIL", "SMS", "APP"];
    public static readonly string[] AnomalyAlertChannelOptions = ["EMAIL", "TELEGRAM", "ZALO"];

    public static SystemBusinessConfig BuildValidatedConfig(
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        SystemBusinessConfig cfg = ApplyCoreAndIntegrationSettings(prev, request, prev);
        cfg = ApplyPharmacyProfileSettings(cfg, request, prev);
        cfg = ApplyInventoryAndSalesSettings(cfg, request, prev);
        cfg = ApplyPrintAndSecuritySettings(cfg, request, prev);
        return ApplyAuditAndBackupSettings(cfg, request, prev);
    }

    private static SystemBusinessConfig ApplyCoreAndIntegrationSettings(
        SystemBusinessConfig cfg,
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        int nearExpiry = ValidateRange(request.NearExpiryWarningDays, 1, 365, "Ngưỡng cảnh báo cận hạn (ngày)");
        int prescriptionValidity = ValidateRange(request.PrescriptionValidityDays, 1, 90, "Thời hạn hiệu lực đơn thuốc (ngày)");
        int cancelWindow = ValidateRange(request.InvoiceCancelWindowHours, 1, 720, "Thời hạn hủy chứng từ/hóa đơn (giờ)");
        int returnWindow = ValidateRange(request.ReturnWindowDays, 1, 90, "Thời hạn đổi/trả thuốc (ngày)");

        int bulkMin = ValidateRange(request.BulkOrderMinimumSubtotal ?? prev.BulkOrderMinimumSubtotal, 100_000, 100_000_000, "Đơn tối thiểu hưởng ưu đãi đơn lớn");
        int bulkPercent = ValidateRange(request.BulkOrderDiscountPercent ?? prev.BulkOrderDiscountPercent, 1, 50, "Tỷ lệ giảm giá đơn hàng lớn (%)");
        int bulkCap = ValidateRange(request.BulkOrderMaxDiscountCap ?? prev.BulkOrderMaxDiscountCap, 10_000, 10_000_000, "Mức giảm tối đa đơn hàng lớn");

        int cmdTimeout = ValidateRange(request.CommandTimeoutSeconds ?? prev.CommandTimeoutSeconds, 5, 300, "Thời gian chờ truy vấn SQL (giây)");
        string logDir = string.IsNullOrWhiteSpace(request.LogDirectory) ? prev.LogDirectory : request.LogDirectory.Trim();
        if (logDir.Length > 150)
        {
            throw new ValidationDomainException("Thư mục lưu log không được vượt quá 150 ký tự.");
        }

        string geminiModel = string.IsNullOrWhiteSpace(request.GeminiModel) ? prev.GeminiModel : request.GeminiModel.Trim();
        if (geminiModel.Length > 100)
        {
            throw new ValidationDomainException("Tên model Gemini không được vượt quá 100 ký tự.");
        }

        int geminiTimeout = ValidateRange(request.GeminiTimeoutSeconds ?? prev.GeminiTimeoutSeconds, 5, 120, "Thời gian chờ Gemini AI (giây)");
        string geminiApiKey = ResolveSecret(request.ClearGeminiApiKey, request.GeminiApiKey, prev.GeminiApiKey);

        string smtpHost = request.SmtpHost is null ? prev.SmtpHost : request.SmtpHost.Trim();
        if (smtpHost.Length > 150)
        {
            throw new ValidationDomainException("Máy chủ SMTP (SmtpHost) không được vượt quá 150 ký tự.");
        }

        int smtpPort = ValidateRange(request.SmtpPort ?? prev.SmtpPort, 1, 65535, "Cổng SMTP (SmtpPort)");
        string smtpUser = request.SmtpUser is null ? prev.SmtpUser : request.SmtpUser.Trim();
        string fromEmail = request.FromEmail is null ? prev.FromEmail : request.FromEmail.Trim();
        string smtpPassword = ResolveSecret(request.ClearSmtpPassword, request.SmtpPassword, prev.SmtpPassword);

        return cfg with
        {
            NearExpiryWarningDays = nearExpiry,
            PrescriptionValidityDays = prescriptionValidity,
            InvoiceCancelWindowHours = cancelWindow,
            ReturnWindowDays = returnWindow,
            BulkOrderMinimumSubtotal = bulkMin,
            BulkOrderDiscountPercent = bulkPercent,
            BulkOrderMaxDiscountCap = bulkCap,
            CommandTimeoutSeconds = cmdTimeout,
            LogDirectory = logDir,
            GeminiApiKey = geminiApiKey,
            GeminiModel = geminiModel,
            GeminiTimeoutSeconds = geminiTimeout,
            GeminiEnableDemoFallback = request.GeminiEnableDemoFallback ?? prev.GeminiEnableDemoFallback,
            SmtpHost = smtpHost,
            SmtpPort = smtpPort,
            SmtpUser = smtpUser,
            SmtpPassword = smtpPassword,
            FromEmail = fromEmail,
            SmtpUseSsl = request.SmtpUseSsl ?? prev.SmtpUseSsl,
            OtpEnableDemoFallback = request.OtpEnableDemoFallback ?? prev.OtpEnableDemoFallback
        };
    }

    private static SystemBusinessConfig ApplyPharmacyProfileSettings(
        SystemBusinessConfig cfg,
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        string pharmacyName = request.PharmacyName is null ? prev.PharmacyName : request.PharmacyName.Trim();
        if (string.IsNullOrWhiteSpace(pharmacyName))
        {
            throw new ValidationDomainException("Tên nhà thuốc không được để trống.");
        }
        if (pharmacyName.Length > 200)
        {
            throw new ValidationDomainException("Tên nhà thuốc không được vượt quá 200 ký tự.");
        }

        string pharmacyEmail = ValidateOptionalText(request.PharmacyEmail, prev.PharmacyEmail, 150, "Email nhà thuốc");
        if (!string.IsNullOrEmpty(pharmacyEmail) && (!pharmacyEmail.Contains('@') || !pharmacyEmail.Contains('.')))
        {
            throw new ValidationDomainException("Email nhà thuốc không đúng định dạng hợp lệ.");
        }

        return cfg with
        {
            PharmacyName = pharmacyName,
            PharmacyAddress = ValidateOptionalText(request.PharmacyAddress, prev.PharmacyAddress, 300, "Địa chỉ nhà thuốc"),
            PharmacyHotline = ValidateOptionalText(request.PharmacyHotline, prev.PharmacyHotline, 30, "Số điện thoại hotline"),
            PharmacyEmail = pharmacyEmail,
            PharmacyLogoUrl = ValidateOptionalText(request.PharmacyLogoUrl, prev.PharmacyLogoUrl, 500, "Đường dẫn logo"),
            PharmacyTaxCode = ValidateOptionalText(request.PharmacyTaxCode, prev.PharmacyTaxCode, 30, "Mã số thuế"),
            BusinessLicenseNumber = ValidateOptionalText(request.BusinessLicenseNumber, prev.BusinessLicenseNumber, 50, "Số giấy phép kinh doanh"),
            GppCertificateNumber = ValidateOptionalText(request.GppCertificateNumber, prev.GppCertificateNumber, 50, "Số chứng nhận đạt chuẩn GPP"),
            ChiefPharmacistName = ValidateOptionalText(request.ChiefPharmacistName, prev.ChiefPharmacistName, 120, "Tên dược sĩ phụ trách chuyên môn")
        };
    }

    private static SystemBusinessConfig ApplyInventoryAndSalesSettings(
        SystemBusinessConfig cfg,
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        int nearExpiryLockDays = ValidateRange(request.NearExpiryLockDays ?? prev.NearExpiryLockDays, 0, 365, "Ngưỡng khóa xuất bán cận hạn (ngày)");
        if (nearExpiryLockDays > cfg.NearExpiryWarningDays)
        {
            throw new ValidationDomainException("Ngưỡng khóa xuất bán cận hạn phải nhỏ hơn hoặc bằng ngưỡng cảnh báo cận hạn (ngày).");
        }

        int defaultMinStock = ValidateRange(request.DefaultMinStockThreshold ?? prev.DefaultMinStockThreshold, 0, 100_000, "Định mức tồn kho tối thiểu mặc định");
        int defaultMaxStock = ValidateRange(request.DefaultMaxStockThreshold ?? prev.DefaultMaxStockThreshold, 1, 1_000_000, "Định mức tồn kho tối đa mặc định");
        if (defaultMaxStock <= defaultMinStock)
        {
            throw new ValidationDomainException("Định mức tồn kho tối đa mặc định phải lớn hơn định mức tồn kho tối thiểu mặc định.");
        }

        string stockOutStrategy = ValidateOption(request.DefaultStockOutStrategy, prev.DefaultStockOutStrategy, StockOutStrategyOptions, uppercase: true, "Quy tắc xuất kho mặc định chỉ hỗ trợ FEFO hoặc FIFO.");
        string standardUnits = NormalizeStandardUnits(request.StandardUnits, prev.StandardUnits);
        string doseRoundingMode = ValidateOption(request.DoseRoundingMode, prev.DoseRoundingMode, DoseRoundingModeOptions, uppercase: true, "Quy tắc làm tròn bán lẻ theo liều chỉ hỗ trợ ROUND_UP, ROUND_NEAREST hoặc NONE.");

        return cfg with
        {
            NearExpiryLockDays = nearExpiryLockDays,
            AllowAdminOverrideNearExpiryLock = request.AllowAdminOverrideNearExpiryLock ?? prev.AllowAdminOverrideNearExpiryLock,
            DefaultMinStockThreshold = defaultMinStock,
            DefaultMaxStockThreshold = defaultMaxStock,
            DefaultStockOutStrategy = stockOutStrategy,
            StandardUnits = standardUnits,
            DoseRoundingMode = doseRoundingMode,
            RxProfitMarginPercent = ValidateRange(request.RxProfitMarginPercent ?? prev.RxProfitMarginPercent, 0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thuốc kê đơn (%)"),
            OtcProfitMarginPercent = ValidateRange(request.OtcProfitMarginPercent ?? prev.OtcProfitMarginPercent, 0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thuốc không kê đơn (%)"),
            SupplementProfitMarginPercent = ValidateRange(request.SupplementProfitMarginPercent ?? prev.SupplementProfitMarginPercent, 0, 200, "Tỷ lệ lợi nhuận biên mặc định — Thực phẩm chức năng (%)"),
            CosmeticProfitMarginPercent = ValidateRange(request.CosmeticProfitMarginPercent ?? prev.CosmeticProfitMarginPercent, 0, 200, "Tỷ lệ lợi nhuận biên mặc định — Mỹ phẩm (%)"),
            AllowStaffManualDiscount = request.AllowStaffManualDiscount ?? prev.AllowStaffManualDiscount,
            DrugVatRatePercent = ValidateRange(request.DrugVatRatePercent ?? prev.DrugVatRatePercent, 0, 30, "Thuế suất VAT mặc định cho Thuốc (%)"),
            MedicalSupplyCosmeticVatRatePercent = ValidateRange(request.MedicalSupplyCosmeticVatRatePercent ?? prev.MedicalSupplyCosmeticVatRatePercent, 0, 30, "Thuế suất VAT mặc định cho Vật tư y tế / Mỹ phẩm (%)"),
            RequireOriginalInvoiceForReturn = request.RequireOriginalInvoiceForReturn ?? prev.RequireOriginalInvoiceForReturn,
            LoyaltyEarnAmountPerPoint = ValidateRange(request.LoyaltyEarnAmountPerPoint ?? prev.LoyaltyEarnAmountPerPoint, 1_000, 1_000_000, "Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)"),
            LoyaltyPointRedemptionValue = ValidateRange(request.LoyaltyPointRedemptionValue ?? prev.LoyaltyPointRedemptionValue, 100, 100_000, "Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)"),
            MaxLoyaltyRedeemPercent = ValidateRange(request.MaxLoyaltyRedeemPercent ?? prev.MaxLoyaltyRedeemPercent, 0, 100, "Hạn mức dùng điểm tối đa trên hóa đơn (%)")
        };
    }

    private static SystemBusinessConfig ApplyPrintAndSecuritySettings(
        SystemBusinessConfig cfg,
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        string receiptPaperSize = ValidateOption(request.ReceiptPaperSize, prev.ReceiptPaperSize, ReceiptPaperSizeOptions, uppercase: true, "Khổ giấy in hóa đơn chỉ hỗ trợ K80, K58 hoặc A5.");
        string barcodeLabelSize = ValidateOption(request.BarcodeLabelSize, prev.BarcodeLabelSize, BarcodeLabelSizeOptions, uppercase: false, "Kích thước tem nhãn mã vạch chỉ hỗ trợ 35x22, 40x30, 50x30 hoặc 30x20 (mm).");

        bool restrictCashierByIpOrDevice = request.RestrictCashierByIpOrDevice ?? prev.RestrictCashierByIpOrDevice;
        string allowedCounterIpsOrDevices = ValidateOptionalText(request.AllowedCounterIpsOrDevices, prev.AllowedCounterIpsOrDevices, 1000, "Danh sách IP / Mã thiết bị quầy được phép");
        if (restrictCashierByIpOrDevice && string.IsNullOrWhiteSpace(allowedCounterIpsOrDevices))
        {
            throw new ValidationDomainException("Vui lòng nhập ít nhất 1 địa chỉ IP hoặc mã thiết bị quầy khi bật giới hạn phạm vi truy cập.");
        }

        string twoFactorDeliveryChannel = ValidateOption(request.TwoFactorDeliveryChannel, prev.TwoFactorDeliveryChannel, TwoFactorDeliveryChannelOptions, uppercase: true, "Kênh gửi mã OTP 2FA chỉ hỗ trợ EMAIL, SMS hoặc APP.");

        return cfg with
        {
            ReceiptPaperSize = receiptPaperSize,
            ReceiptGreetingMessage = ValidateOptionalText(request.ReceiptGreetingMessage, prev.ReceiptGreetingMessage, 300, "Lời chào trên hóa đơn"),
            ReceiptUsageNote = ValidateOptionalText(request.ReceiptUsageNote, prev.ReceiptUsageNote, 400, "Lưu ý hướng dẫn sử dụng thuốc"),
            ShowPaymentQrOnReceipt = request.ShowPaymentQrOnReceipt ?? prev.ShowPaymentQrOnReceipt,
            BarcodeLabelSize = barcodeLabelSize,
            BarcodeShowDrugName = request.BarcodeShowDrugName ?? prev.BarcodeShowDrugName,
            BarcodeShowCode = request.BarcodeShowCode ?? prev.BarcodeShowCode,
            BarcodeShowPrice = request.BarcodeShowPrice ?? prev.BarcodeShowPrice,
            BarcodeShowExpiryDate = request.BarcodeShowExpiryDate ?? prev.BarcodeShowExpiryDate,
            ReceiptPrinterPort = ValidateRequiredText(request.ReceiptPrinterPort, prev.ReceiptPrinterPort, 100, "Cổng kết nối máy in hóa đơn"),
            BarcodePrinterPort = ValidateRequiredText(request.BarcodePrinterPort, prev.BarcodePrinterPort, 100, "Cổng kết nối máy in tem mã vạch"),
            BarcodeScannerPort = ValidateRequiredText(request.BarcodeScannerPort, prev.BarcodeScannerPort, 100, "Cổng kết nối máy quét mã vạch"),
            CashDrawerPort = ValidateRequiredText(request.CashDrawerPort, prev.CashDrawerPort, 100, "Cổng kết nối ngăn kéo đựng tiền"),
            MaxFailedLoginAttempts = ValidateRange(request.MaxFailedLoginAttempts ?? prev.MaxFailedLoginAttempts, 1, 20, "Số lần nhập sai mật khẩu tối đa"),
            AccountLockoutDurationMinutes = ValidateRange(request.AccountLockoutDurationMinutes ?? prev.AccountLockoutDurationMinutes, 0, 1440, "Thời gian khóa tài khoản tự động (phút)"),
            PasswordMinLength = ValidateRange(request.PasswordMinLength ?? prev.PasswordMinLength, 6, 32, "Độ dài mật khẩu tối thiểu"),
            PasswordRequireUppercase = request.PasswordRequireUppercase ?? prev.PasswordRequireUppercase,
            PasswordRequireDigit = request.PasswordRequireDigit ?? prev.PasswordRequireDigit,
            PasswordRequireSpecialChar = request.PasswordRequireSpecialChar ?? prev.PasswordRequireSpecialChar,
            PasswordExpirationDays = ValidateRange(request.PasswordExpirationDays ?? prev.PasswordExpirationDays, 0, 365, "Chu kỳ hết hạn mật khẩu (ngày)"),
            PasswordHistoryCount = ValidateRange(request.PasswordHistoryCount ?? prev.PasswordHistoryCount, 0, 20, "Số mật khẩu cũ không được trùng lặp"),
            RestrictCashierByIpOrDevice = restrictCashierByIpOrDevice,
            AllowedCounterIpsOrDevices = allowedCounterIpsOrDevices,
            RequireAdmin2FaLogin = request.RequireAdmin2FaLogin ?? prev.RequireAdmin2FaLogin,
            RequireOtpForHighRiskActions = request.RequireOtpForHighRiskActions ?? prev.RequireOtpForHighRiskActions,
            TwoFactorDeliveryChannel = twoFactorDeliveryChannel
        };
    }

    private static SystemBusinessConfig ApplyAuditAndBackupSettings(
        SystemBusinessConfig cfg,
        UpdateSystemSettingsRequest request,
        SystemBusinessConfig prev)
    {
        string anomalyAlertChannel = ValidateOption(request.AnomalyAlertChannel, prev.AnomalyAlertChannel, AnomalyAlertChannelOptions, uppercase: true, "Kênh cảnh báo bất thường chỉ hỗ trợ EMAIL, TELEGRAM hoặc ZALO.");
        string backupEncryptionPassword = ResolveSecret(request.ClearBackupEncryptionPassword, request.BackupEncryptionPassword, prev.BackupEncryptionPassword);
        if (backupEncryptionPassword.Length > 200)
        {
            throw new ValidationDomainException("Mật khẩu mã hóa file sao lưu không được vượt quá 200 ký tự.");
        }

        return cfg with
        {
            AuditLogRetentionDays = ValidateRange(request.AuditLogRetentionDays ?? prev.AuditLogRetentionDays, 7, 3650, "Thời gian lưu trữ nhật ký hệ thống (ngày)"),
            EnableAnomalyAlerts = request.EnableAnomalyAlerts ?? prev.EnableAnomalyAlerts,
            AnomalyAlertChannel = anomalyAlertChannel,
            AnomalyAlertRecipient = ValidateOptionalText(request.AnomalyAlertRecipient, prev.AnomalyAlertRecipient, 250, "Người nhận cảnh báo bất thường"),
            AnomalyAlertHighValueCancelThreshold = ValidateRange(request.AnomalyAlertHighValueCancelThreshold ?? prev.AnomalyAlertHighValueCancelThreshold, 100_000, 500_000_000, "Ngưỡng giá trị hủy hóa đơn kích hoạt cảnh báo (VNĐ)"),
            WorkingHoursStart = ValidateTimeOfDay(request.WorkingHoursStart, prev.WorkingHoursStart, "Giờ bắt đầu ca làm việc chuẩn"),
            WorkingHoursEnd = ValidateTimeOfDay(request.WorkingHoursEnd, prev.WorkingHoursEnd, "Giờ kết thúc ca làm việc chuẩn"),
            BackupDailyRetentionCount = ValidateRange(request.BackupDailyRetentionCount ?? prev.BackupDailyRetentionCount, 1, 90, "Số bản sao lưu theo ngày giữ lại tối đa"),
            BackupWeeklyRetentionCount = ValidateRange(request.BackupWeeklyRetentionCount ?? prev.BackupWeeklyRetentionCount, 0, 52, "Số bản sao lưu theo tuần giữ lại tối đa"),
            BackupEncryptionEnabled = request.BackupEncryptionEnabled ?? prev.BackupEncryptionEnabled,
            BackupEncryptionPassword = backupEncryptionPassword,
            RestoreRequireSuperAdmin = request.RestoreRequireSuperAdmin ?? prev.RestoreRequireSuperAdmin,
            RestoreRequirePasswordReauth = request.RestoreRequirePasswordReauth ?? prev.RestoreRequirePasswordReauth,
            GoogleDriveAutoUpload = request.GoogleDriveAutoUpload ?? prev.GoogleDriveAutoUpload,
            GoogleDriveFolderName = ValidateRequiredText(request.GoogleDriveFolderName, prev.GoogleDriveFolderName, 120, "Tên thư mục Google Drive")
        };
    }

    private static string ResolveSecret(bool clear, string? incoming, string previous)
        => clear ? string.Empty : (!string.IsNullOrWhiteSpace(incoming) ? incoming.Trim() : previous);

    private static string ValidateOption(string? incoming, string fallback, string[] allowedOptions, bool uppercase, string errorMessage)
    {
        string normalized = string.IsNullOrWhiteSpace(incoming)
            ? fallback
            : (uppercase ? incoming.Trim().ToUpperInvariant() : incoming.Trim().ToLowerInvariant());
        if (!allowedOptions.Contains(normalized, StringComparer.Ordinal))
        {
            throw new ValidationDomainException(errorMessage);
        }
        return normalized;
    }

    private static string NormalizeStandardUnits(string? incoming, string fallback)
    {
        var unitList = (incoming is null ? fallback : incoming.Trim())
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
        return standardUnits;
    }

    private static string ValidateTimeOfDay(string? incoming, string fallback, string fieldName)
    {
        if (incoming is null) return fallback;
        if (!TimeOnly.TryParseExact(incoming.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly parsed))
        {
            throw new ValidationDomainException($"{fieldName} phải có định dạng HH:mm hợp lệ (ví dụ: 07:00 hoặc 22:00).");
        }
        return parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
    }

    private static string ValidateRequiredText(string? incoming, string fallback, int maxLength, string fieldName)
    {
        if (incoming is null) return fallback;
        string trimmed = incoming.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) throw new ValidationDomainException($"{fieldName} không được để trống.");
        if (trimmed.Length > maxLength) throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        return trimmed;
    }

    private static string ValidateOptionalText(string? incoming, string fallback, int maxLength, string fieldName)
    {
        if (incoming is null) return fallback;
        string trimmed = incoming.Trim();
        if (trimmed.Length > maxLength) throw new ValidationDomainException($"{fieldName} không được vượt quá {maxLength} ký tự.");
        return trimmed;
    }

    private static int ValidateRange(int value, int min, int max, string fieldName)
    {
        if (value < min || value > max) throw new ValidationDomainException($"{fieldName} phải nằm trong khoảng từ {min} đến {max}.");
        return value;
    }
}
