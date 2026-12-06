using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Config;

// Quản lý cấu hình hệ thống: kiểm tra quyền Admin, validate, lưu DB và cập nhật ISystemConfigProvider
public sealed class SystemSettingService
{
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
        _repository.UpsertMany(
            [new SystemSettingWriteItem(SystemSettingKeys.PharmacyLogoUrl, normalizedUrl, "Đường dẫn tệp logo hiển thị trên giao diện và hóa đơn")],
            actorUserId,
            DateTime.Now);
        _configProvider.UpdateCurrent(newConfig);

        return GetPharmacyProfile();
    }

    public SystemSettingsSnapshotDto GetSettings()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return SystemSettingSnapshotBuilder.BuildSnapshot(_configProvider.Current, GetDefaultConfig(), _repository.GetAll());
    }

    public SystemSettingsSnapshotDto UpdateSettings(UpdateSystemSettingsRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(request);

        SystemBusinessConfig newConfig = SystemSettingValidator.BuildValidatedConfig(request, _configProvider.Current);
        IReadOnlyList<SystemSettingWriteItem> writes = SystemSettingWriteMapper.BuildWriteItems(newConfig);

        _repository.UpsertMany(writes, actorUserId, DateTime.Now);
        _configProvider.UpdateCurrent(newConfig);
        _auditLogService?.Record(
            "SYSTEM_SETTINGS_UPDATED",
            "INFO",
            $"Cập nhật cấu hình hệ thống ({writes.Count} tham số).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return SystemSettingSnapshotBuilder.BuildSnapshot(newConfig, GetDefaultConfig(), _repository.GetAll());
    }

    public SystemSettingsSnapshotDto ResetToDefaults()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        SystemBusinessConfig defaultConfig = GetDefaultConfig();
        IReadOnlyList<SystemSettingWriteItem> writes = SystemSettingWriteMapper.BuildWriteItems(defaultConfig);

        _repository.UpsertMany(writes, actorUserId, DateTime.Now);
        _configProvider.UpdateCurrent(defaultConfig);

        return SystemSettingSnapshotBuilder.BuildSnapshot(defaultConfig, defaultConfig, _repository.GetAll());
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
}
