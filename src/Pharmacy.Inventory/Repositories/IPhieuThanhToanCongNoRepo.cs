using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Phiếu thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf).
/// </summary>
public interface IPhieuThanhToanCongNoRepo
{
    PhieuThanhToanCongNo? GetById(int paymentId, IUnitOfWork? uow = null);
    PhieuThanhToanCongNo? GetByCode(string paymentCode, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuThanhToanCongNo> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    IReadOnlyDictionary<int, decimal> GetCompletedPaidTotalsBySupplier(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
        IUnitOfWork? uow = null);

    int Add(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null);
    void Update(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null);
}
