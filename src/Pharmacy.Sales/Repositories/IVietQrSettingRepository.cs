using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất cấu hình tài khoản ngân hàng VietQR mặc định.
/// </summary>
public interface IVietQrSettingRepository
{
    VietQrSetting? GetCurrent(IUnitOfWork? uow = null);
    VietQrSetting Upsert(VietQrSetting setting, IUnitOfWork? uow = null);
}
