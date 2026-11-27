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
    PhieuThanhToanCongNo? GetByCode(string maPhieuChi, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuThanhToanCongNo> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null,
        IUnitOfWork? uow = null);

    IReadOnlyDictionary<int, decimal> GetCompletedPaidTotalsBySupplier(
        DateTime fromDate,
        DateTime toDate,
        int? nhaCungCapId = null,
        IUnitOfWork? uow = null);

    int Add(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null);
    void Update(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null);
}
