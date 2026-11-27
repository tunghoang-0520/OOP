using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IPhieuXuatHuyRepo
{
    PhieuXuatHuy? GetById(int disposalReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuXuatHuy> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Add(PhieuXuatHuy disposalReceipt, IUnitOfWork? uow = null);
    void Update(PhieuXuatHuy disposalReceipt, IUnitOfWork? uow = null);
}
