using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ cấu hình tài khoản ngân hàng VietQR và sinh mã QR động cho POS.
/// </summary>
public sealed class VietQrService
{
    private readonly IVietQrSettingRepository _repository;
    private readonly ICurrentUserContext _userContext;

    public VietQrService(IVietQrSettingRepository repository, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(userContext);

        _repository = repository;
        _userContext = userContext;
    }

    public VietQrSetting? GetCurrentSetting()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _repository.GetCurrent();
    }

    public VietQrSetting SaveSetting(
        string bankBin,
        string bankShortName,
        string accountNumber,
        string accountName,
        string? transferPrefix)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        VietQrSetting? existing = _repository.GetCurrent();
        if (existing is null)
        {
            var created = new VietQrSetting(
                bankBin: bankBin,
                bankShortName: bankShortName,
                accountNumber: accountNumber,
                accountName: accountName,
                transferPrefix: transferPrefix,
                updatedByUserId: _userContext.UserId);
            return _repository.Upsert(created);
        }

        existing.Update(
            bankBin: bankBin,
            bankShortName: bankShortName,
            accountNumber: accountNumber,
            accountName: accountName,
            transferPrefix: transferPrefix,
            updatedByUserId: _userContext.UserId);
        return _repository.Upsert(existing);
    }

    public VietQrPayloadResult GenerateDynamicQr(string invoiceCode, decimal amount)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        VietQrSetting? setting = _repository.GetCurrent();
        if (setting is null)
        {
            throw new BusinessRuleException(
                "Chưa cấu hình tài khoản ngân hàng VietQR. Vui lòng liên hệ Quản trị viên (Admin) thiết lập tại mục Cài đặt VietQR.");
        }

        return VietQrPayloadBuilder.Build(setting, invoiceCode, amount);
    }
}
