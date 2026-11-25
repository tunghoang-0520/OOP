using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IPhieuXuatHuyRepo
{
    PhieuXuatHuy? GetById(int phieuXuatHuyId, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuXuatHuy> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? trangThai = null,
        IUnitOfWork? uow = null);

    int Add(PhieuXuatHuy phieuXuatHuy, IUnitOfWork? uow = null);
    void Update(PhieuXuatHuy phieuXuatHuy, IUnitOfWork? uow = null);
}
