using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Inventory.Repositories;

public interface INhaCungCapRepo
{
    NhaCungCap? GetById(int supplierId, IUnitOfWork? uow = null);
    NhaCungCap? GetByCode(string supplierCode, IUnitOfWork? uow = null);
    IReadOnlyList<NhaCungCap> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null);
    int Add(NhaCungCap supplier, IUnitOfWork? uow = null);
    void Update(NhaCungCap supplier, IUnitOfWork? uow = null);
}
