using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Inventory.Repositories;

public interface ISupplierRepository
{
    Supplier? GetById(int supplierId, IUnitOfWork? uow = null);
    Supplier? GetByCode(string supplierCode, IUnitOfWork? uow = null);
    IReadOnlyList<Supplier> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null);
    int Add(Supplier supplier, IUnitOfWork? uow = null);
    void Update(Supplier supplier, IUnitOfWork? uow = null);
}
