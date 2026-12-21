using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Bộ cung cấp cấu hình hệ thống đọc duy nhất từ tệp appsettings.json (0 phụ thuộc DB).
/// </summary>
public sealed class SystemConfigProvider : ISystemConfigProvider
{
    public SystemBusinessConfig Current { get; }

    public SystemConfigProvider(SystemBusinessConfig initialConfig)
    {
        ArgumentNullException.ThrowIfNull(initialConfig);
        Current = initialConfig;
    }

    public static SystemBusinessConfig FromAppConfig(PharmacyAppConfig appConfig)
    {
        ArgumentNullException.ThrowIfNull(appConfig);

        return new SystemBusinessConfig(
            NearExpiryWarningDays: appConfig.NearExpiryWarningDays,
            InvoiceCancelWindowHours: appConfig.InvoiceCancelWindowHours,
            ReturnWindowDays: SystemBusinessConfig.DefaultReturnWindowDays,
            CommandTimeoutSeconds: appConfig.CommandTimeoutSeconds,
            LogDirectory: appConfig.LogDirectory,
            VietQrBankBin: appConfig.VietQrBankBin,
            VietQrBankShortName: appConfig.VietQrBankShortName,
            VietQrAccountNumber: appConfig.VietQrAccountNumber,
            VietQrAccountName: appConfig.VietQrAccountName,
            VietQrTransferPrefix: appConfig.VietQrTransferPrefix);
    }
}
