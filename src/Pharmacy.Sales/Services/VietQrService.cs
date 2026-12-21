using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Thông tin tài khoản ngân hàng VietQR đọc từ cấu hình ngoài appsettings.json.
/// </summary>
public sealed record VietQrAccountInfo(
    string BankBin,
    string BankShortName,
    string AccountNumber,
    string AccountName,
    string? TransferPrefix);

/// <summary>
/// Dịch vụ sinh mã VietQR động cho POS dựa trên cấu hình ngoài appsettings.json (không cần bảng DB riêng).
/// </summary>
public sealed class VietQrService
{
    private readonly ISystemConfigProvider _configProvider;
    private readonly ICurrentUserContext _userContext;

    public VietQrService(ISystemConfigProvider configProvider, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(configProvider);
        ArgumentNullException.ThrowIfNull(userContext);

        _configProvider = configProvider;
        _userContext = userContext;
    }

    public VietQrAccountInfo? GetCurrentSetting()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        SystemBusinessConfig cfg = _configProvider.Current;
        if (string.IsNullOrWhiteSpace(cfg.VietQrBankBin) ||
            string.IsNullOrWhiteSpace(cfg.VietQrAccountNumber) ||
            string.IsNullOrWhiteSpace(cfg.VietQrAccountName))
        {
            return null;
        }

        return new VietQrAccountInfo(
            BankBin: cfg.VietQrBankBin,
            BankShortName: string.IsNullOrWhiteSpace(cfg.VietQrBankShortName) ? cfg.VietQrBankBin : cfg.VietQrBankShortName,
            AccountNumber: cfg.VietQrAccountNumber,
            AccountName: cfg.VietQrAccountName,
            TransferPrefix: cfg.VietQrTransferPrefix);
    }

    public VietQrPayloadResult GenerateDynamicQr(string invoiceCode, decimal amount)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        VietQrAccountInfo? setting = GetCurrentSetting();
        if (setting is null)
        {
            throw new BusinessRuleException(
                "Chưa cấu hình tài khoản ngân hàng VietQR. Vui lòng thiết lập mục 'VietQr' trong tệp appsettings.json.");
        }

        return VietQrPayloadBuilder.Build(
            setting.BankBin,
            setting.BankShortName,
            setting.AccountNumber,
            setting.AccountName,
            setting.TransferPrefix,
            invoiceCode,
            amount);
    }
}
