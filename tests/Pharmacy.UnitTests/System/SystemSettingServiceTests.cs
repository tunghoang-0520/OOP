using Moq;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Configuration;

public sealed class SystemSettingServiceTests
{
    private static PharmacyAppConfig CreateBaseConfig() => new(
        ConnectionString: "Server=.;Database=Test;Trusted_Connection=True;",
        NearExpiryWarningDays: 30,
        PrescriptionValidityDays: 5,
        InvoiceCancelWindowHours: 24,
        CommandTimeoutSeconds: 30,
        LogDirectory: "logs",
        SourceFilePath: "appsettings.json");

    private static ICurrentUserContext CreateUserContext(UserRole role, int userId = 1)
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(x => x.IsAuthenticated).Returns(true);
        mock.SetupGet(x => x.UserId).Returns(userId);
        mock.SetupGet(x => x.Role).Returns(role);
        return mock.Object;
    }

    [Fact]
    public void GetSettings_ThrowsUnauthorized_WhenUserIsNotAdmin()
    {
        var repo = new Mock<ISystemSettingRepository>();
        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Pharmacist, 2));

        Assert.Throws<UnauthorizedAccessDomainException>(() => service.GetSettings());
    }

    [Fact]
    public void UpdateSettings_UpdatesProviderImmediately_AndPersists()
    {
        var stored = new List<SystemSettingRecord>();
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());
        repo.Setup(r => r.UpsertMany(It.IsAny<IReadOnlyList<SystemSettingWriteItem>>(), 1, It.IsAny<DateTime>()))
            .Callback<IReadOnlyList<SystemSettingWriteItem>, int, DateTime>((items, uid, now) =>
            {
                stored.Clear();
                foreach (var item in items)
                {
                    stored.Add(new SystemSettingRecord(item.SettingKey, item.SettingValue, item.Description, uid, "Admin Test", now));
                }
            });

        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        var snapshot = service.UpdateSettings(new UpdateSystemSettingsRequest(
            NearExpiryWarningDays: 45,
            PrescriptionValidityDays: 7,
            InvoiceCancelWindowHours: 48,
            ReturnWindowDays: 14));

        Assert.Equal(45, provider.Current.NearExpiryWarningDays);
        Assert.Equal(7, provider.Current.PrescriptionValidityDays);
        Assert.Equal(48, provider.Current.InvoiceCancelWindowHours);
        Assert.Equal(14, provider.Current.ReturnWindowDays);
        Assert.Equal(88, snapshot.Items.Count);
        Assert.Equal("Admin Test", snapshot.LastUpdatedByName);
    }

    [Theory]
    [InlineData(0, 5, 24, 7)]
    [InlineData(366, 5, 24, 7)]
    [InlineData(30, 0, 24, 7)]
    [InlineData(30, 5, 721, 7)]
    [InlineData(30, 5, 24, 91)]
    public void UpdateSettings_ThrowsValidation_WhenOutOfRange(
        int nearExpiry,
        int prescriptionValidity,
        int cancelWindow,
        int returnWindow)
    {
        var repo = new Mock<ISystemSettingRepository>();
        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        Assert.Throws<ValidationDomainException>(() =>
            service.UpdateSettings(new UpdateSystemSettingsRequest(
                nearExpiry,
                prescriptionValidity,
                cancelWindow,
                returnWindow)));
    }

    [Fact]
    public void ResetToDefaults_RestoresBaseConfigAndUpdatesProvider()
    {
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns([]);

        var provider = new SystemConfigProvider(new SystemBusinessConfig(60, 10, 72, 15));
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        service.ResetToDefaults();

        Assert.Equal(30, provider.Current.NearExpiryWarningDays);
        Assert.Equal(5, provider.Current.PrescriptionValidityDays);
        Assert.Equal(24, provider.Current.InvoiceCancelWindowHours);
        Assert.Equal(7, provider.Current.ReturnWindowDays);
        repo.Verify(r => r.UpsertMany(It.Is<IReadOnlyList<SystemSettingWriteItem>>(w => w.Count == 91), 1, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public void UpdateSettings_UpdatesPharmacyProfileAndGppLegalInfo()
    {
        var stored = new List<SystemSettingRecord>();
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());
        repo.Setup(r => r.UpsertMany(It.IsAny<IReadOnlyList<SystemSettingWriteItem>>(), 1, It.IsAny<DateTime>()));

        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        service.UpdateSettings(new UpdateSystemSettingsRequest(
            NearExpiryWarningDays: 30,
            PrescriptionValidityDays: 5,
            InvoiceCancelWindowHours: 24,
            ReturnWindowDays: 7,
            PharmacyName: "Nhà thuốc An Khang",
            PharmacyAddress: "123 Lê Lợi, Q1, TP.HCM",
            PharmacyHotline: "028 3822 9999",
            PharmacyEmail: "lienhe@ankhang.vn",
            PharmacyLogoUrl: "/uploads/logo/test.png",
            PharmacyTaxCode: "0312345678",
            BusinessLicenseNumber: "41A8012345",
            GppCertificateNumber: "GPP-2026-001",
            ChiefPharmacistName: "DS. Nguyễn Văn A"));

        var profile = service.GetPharmacyProfile();
        Assert.Equal("Nhà thuốc An Khang", profile.PharmacyName);
        Assert.Equal("123 Lê Lợi, Q1, TP.HCM", profile.PharmacyAddress);
        Assert.Equal("028 3822 9999", profile.PharmacyHotline);
        Assert.Equal("lienhe@ankhang.vn", profile.PharmacyEmail);
        Assert.Equal("/uploads/logo/test.png", profile.PharmacyLogoUrl);
        Assert.Equal("0312345678", profile.PharmacyTaxCode);
        Assert.Equal("41A8012345", profile.BusinessLicenseNumber);
        Assert.Equal("GPP-2026-001", profile.GppCertificateNumber);
        Assert.Equal("DS. Nguyễn Văn A", profile.ChiefPharmacistName);
    }

    [Fact]
    public void InvoiceCancel_RespectsCustomCancelWindowHours()
    {
        var docDate = new DateTime(2026, 12, 1, 8, 0, 0);
        var invoice = new Invoice(
            invoiceCode: "HD-001",
            documentDate: docDate,
            createdByUserId: 1,
            paymentMethod: PaymentMethod.Cash);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 1, historicalUnitPrice: 10000m, historicalCostPrice: 8000m, now: docDate);
        invoice.Complete(0, docDate);

        // Sau 30 giờ: vượt quá 24h mặc định nhưng hợp lệ với cấu hình 48h
        invoice.Cancel(UserRole.Admin, 1, docDate.AddHours(30), "Khách đổi ý", maxCancelWindowHours: 48);
        Assert.Equal(DocumentStatus.Cancelled, invoice.Status);
    }

    [Fact]
    public void ReturnReceipt_EnsureWithinReturnWindow_RespectsCustomReturnWindowDays()
    {
        var invoiceDate = new DateTime(2026, 12, 1, 9, 0, 0);
        var returnDoc = new ReturnReceipt(
            returnDocumentCode: "DT-001",
            originalInvoiceId: 1,
            documentDate: invoiceDate.AddDays(10),
            createdByUserId: 1,
            transactionType: ReturnExchangeType.Return,
            reason: "Đổi thuốc");

        Assert.Throws<BusinessRuleException>(() => returnDoc.EnsureWithinReturnWindow(invoiceDate, maxReturnWindowDays: 7));
        returnDoc.EnsureWithinReturnWindow(invoiceDate, maxReturnWindowDays: 14);
    }

    [Fact]
    public void UpdateSettings_UpdatesSalesPricingTaxAndLoyaltySettings()
    {
        var stored = new List<SystemSettingRecord>();
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());
        repo.Setup(r => r.UpsertMany(It.IsAny<IReadOnlyList<SystemSettingWriteItem>>(), 1, It.IsAny<DateTime>()));

        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        var snapshot = service.UpdateSettings(new UpdateSystemSettingsRequest(
            NearExpiryWarningDays: 30,
            PrescriptionValidityDays: 5,
            InvoiceCancelWindowHours: 24,
            ReturnWindowDays: 10,
            RxProfitMarginPercent: 12,
            OtcProfitMarginPercent: 18,
            SupplementProfitMarginPercent: 28,
            CosmeticProfitMarginPercent: 35,
            AllowStaffManualDiscount: true,
            DrugVatRatePercent: 5,
            MedicalSupplyCosmeticVatRatePercent: 10,
            RequireOriginalInvoiceForReturn: true,
            LoyaltyEarnAmountPerPoint: 20_000,
            LoyaltyPointRedemptionValue: 2_000,
            MaxLoyaltyRedeemPercent: 40));

        Assert.Equal(12, provider.Current.RxProfitMarginPercent);
        Assert.Equal(18, provider.Current.OtcProfitMarginPercent);
        Assert.Equal(28, provider.Current.SupplementProfitMarginPercent);
        Assert.Equal(35, provider.Current.CosmeticProfitMarginPercent);
        Assert.True(provider.Current.AllowStaffManualDiscount);
        Assert.Equal(5, provider.Current.DrugVatRatePercent);
        Assert.Equal(10, provider.Current.MedicalSupplyCosmeticVatRatePercent);
        Assert.True(provider.Current.RequireOriginalInvoiceForReturn);
        Assert.Equal(20_000, provider.Current.LoyaltyEarnAmountPerPoint);
        Assert.Equal(2_000, provider.Current.LoyaltyPointRedemptionValue);
        Assert.Equal(40, provider.Current.MaxLoyaltyRedeemPercent);
        Assert.Equal(12, snapshot.Items.Count(i => i.Category == "SALES_PRICING_TAX"));
    }

    [Theory]
    [InlineData(-1, 5, 10_000, 50)]
    [InlineData(201, 5, 10_000, 50)]
    [InlineData(15, 31, 10_000, 50)]
    [InlineData(15, 5, 500, 50)]
    [InlineData(15, 5, 10_000, 101)]
    public void UpdateSettings_ThrowsValidation_WhenSalesPricingTaxOutOfRange(
        int rxMargin,
        int drugVat,
        int earnAmountPerPoint,
        int maxRedeemPercent)
    {
        var repo = new Mock<ISystemSettingRepository>();
        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        Assert.Throws<ValidationDomainException>(() =>
            service.UpdateSettings(new UpdateSystemSettingsRequest(
                NearExpiryWarningDays: 30,
                PrescriptionValidityDays: 5,
                InvoiceCancelWindowHours: 24,
                ReturnWindowDays: 7,
                RxProfitMarginPercent: rxMargin,
                DrugVatRatePercent: drugVat,
                LoyaltyEarnAmountPerPoint: earnAmountPerPoint,
                MaxLoyaltyRedeemPercent: maxRedeemPercent)));
    }

    [Fact]
    public void Customer_EarnPoints_UsesConfiguredAmountPerPoint()
    {
        var customer = new Customer("KH-001", "Nguyễn Văn B", "0901234567");
        int earned = customer.EarnPoints(100_000m, amountPerPoint: 20_000m);

        Assert.Equal(5, earned);
        Assert.Equal(5, customer.LoyaltyPoints);
    }

    [Fact]
    public void UpdateSettings_UpdatesPrintAndPeripheralsConfig_AndAllowsPharmacistRead()
    {
        var stored = new List<SystemSettingRecord>();
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());
        repo.Setup(r => r.UpsertMany(It.IsAny<IReadOnlyList<SystemSettingWriteItem>>(), 1, It.IsAny<DateTime>()));

        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var adminService = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        var snapshot = adminService.UpdateSettings(new UpdateSystemSettingsRequest(
            NearExpiryWarningDays: 30,
            PrescriptionValidityDays: 5,
            InvoiceCancelWindowHours: 24,
            ReturnWindowDays: 7,
            ReceiptPaperSize: "K58",
            ReceiptGreetingMessage: "Cảm ơn Quý khách!",
            ReceiptUsageNote: "Uống sau khi ăn 30 phút.",
            ShowPaymentQrOnReceipt: false,
            BarcodeLabelSize: "50x30",
            BarcodeShowDrugName: true,
            BarcodeShowCode: true,
            BarcodeShowPrice: false,
            BarcodeShowExpiryDate: true,
            ReceiptPrinterPort: "COM1",
            BarcodePrinterPort: "LAN:192.168.1.101:9100",
            BarcodeScannerPort: "COM3",
            CashDrawerPort: "USB_TRIGGER"));

        Assert.Equal(13, snapshot.Items.Count(i => i.Category == "PRINT_PERIPHERALS"));

        var pharmacistService = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Pharmacist, 2));

        var printConfig = pharmacistService.GetPrintPeripheralsConfig();
        Assert.Equal("K58", printConfig.ReceiptPaperSize);
        Assert.Equal("Cảm ơn Quý khách!", printConfig.ReceiptGreetingMessage);
        Assert.Equal("Uống sau khi ăn 30 phút.", printConfig.ReceiptUsageNote);
        Assert.False(printConfig.ShowPaymentQrOnReceipt);
        Assert.Equal("50x30", printConfig.BarcodeLabelSize);
        Assert.True(printConfig.BarcodeShowDrugName);
        Assert.True(printConfig.BarcodeShowCode);
        Assert.False(printConfig.BarcodeShowPrice);
        Assert.True(printConfig.BarcodeShowExpiryDate);
        Assert.Equal("COM1", printConfig.ReceiptPrinterPort);
        Assert.Equal("LAN:192.168.1.101:9100", printConfig.BarcodePrinterPort);
        Assert.Equal("COM3", printConfig.BarcodeScannerPort);
        Assert.Equal("USB_TRIGGER", printConfig.CashDrawerPort);
    }

    [Theory]
    [InlineData("A4", "35x22", "USB001")]
    [InlineData("K80", "99x99", "USB001")]
    [InlineData("K80", "35x22", "   ")]
    public void UpdateSettings_ThrowsValidation_WhenPrintOrPeripheralInvalid(
        string paperSize,
        string labelSize,
        string receiptPrinterPort)
    {
        var repo = new Mock<ISystemSettingRepository>();
        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        Assert.Throws<ValidationDomainException>(() =>
            service.UpdateSettings(new UpdateSystemSettingsRequest(
                NearExpiryWarningDays: 30,
                PrescriptionValidityDays: 5,
                InvoiceCancelWindowHours: 24,
                ReturnWindowDays: 7,
                ReceiptPaperSize: paperSize,
                BarcodeLabelSize: labelSize,
                ReceiptPrinterPort: receiptPrinterPort)));
    }

    [Fact]
    public void UpdateSettings_UpdatesSecurityAuditAndBackupSettings()
    {
        var stored = new List<SystemSettingRecord>();
        var repo = new Mock<ISystemSettingRepository>();
        repo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());
        repo.Setup(r => r.UpsertMany(It.IsAny<IReadOnlyList<SystemSettingWriteItem>>(), 1, It.IsAny<DateTime>()));

        var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
        var service = new SystemSettingService(
            repo.Object,
            provider,
            CreateBaseConfig(),
            CreateUserContext(UserRole.Admin, 1));

        var snapshot = service.UpdateSettings(new UpdateSystemSettingsRequest(
            NearExpiryWarningDays: 30,
            PrescriptionValidityDays: 5,
            InvoiceCancelWindowHours: 24,
            ReturnWindowDays: 7,
            MaxFailedLoginAttempts: 3,
            AccountLockoutDurationMinutes: 30,
            PasswordMinLength: 10,
            PasswordRequireUppercase: true,
            PasswordRequireDigit: true,
            PasswordRequireSpecialChar: true,
            PasswordExpirationDays: 60,
            PasswordHistoryCount: 5,
            RestrictCashierByIpOrDevice: true,
            AllowedCounterIpsOrDevices: "192.168.1.10,COUNTER-01",
            RequireAdmin2FaLogin: true,
            RequireOtpForHighRiskActions: true,
            TwoFactorDeliveryChannel: "SMS",
            AuditLogRetentionDays: 365,
            EnableAnomalyAlerts: true,
            AnomalyAlertChannel: "TELEGRAM",
            AnomalyAlertRecipient: "-100123456789",
            AnomalyAlertHighValueCancelThreshold: 5_000_000,
            WorkingHoursStart: "07:30",
            WorkingHoursEnd: "21:30",
            BackupDailyRetentionCount: 14,
            BackupWeeklyRetentionCount: 8,
            BackupEncryptionEnabled: true,
            BackupEncryptionPassword: "SuperSecretBackupKey!1",
            RestoreRequireSuperAdmin: true,
            RestoreRequirePasswordReauth: true));

        Assert.Equal(3, provider.Current.MaxFailedLoginAttempts);
        Assert.Equal(30, provider.Current.AccountLockoutDurationMinutes);
        Assert.Equal(10, provider.Current.PasswordMinLength);
        Assert.Equal(60, provider.Current.PasswordExpirationDays);
        Assert.Equal(5, provider.Current.PasswordHistoryCount);
        Assert.True(provider.Current.RestrictCashierByIpOrDevice);
        Assert.Equal("192.168.1.10,COUNTER-01", provider.Current.AllowedCounterIpsOrDevices);
        Assert.True(provider.Current.RequireAdmin2FaLogin);
        Assert.Equal("SMS", provider.Current.TwoFactorDeliveryChannel);
        Assert.Equal(365, provider.Current.AuditLogRetentionDays);
        Assert.Equal("TELEGRAM", provider.Current.AnomalyAlertChannel);
        Assert.Equal("07:30", provider.Current.WorkingHoursStart);
        Assert.Equal("21:30", provider.Current.WorkingHoursEnd);
        Assert.Equal(14, provider.Current.BackupDailyRetentionCount);
        Assert.Equal(8, provider.Current.BackupWeeklyRetentionCount);
        Assert.True(provider.Current.BackupEncryptionEnabled);
        Assert.Contains(snapshot.Items, i => i.Key == SystemSettingKeys.BackupEncryptionPassword && i.HasSecretValue);
    }
}
