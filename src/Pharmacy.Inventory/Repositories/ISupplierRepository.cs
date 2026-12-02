using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Inventory.Repositories;

public interface ISupplierRepository
{
    IReadOnlyList<SupplierGroup> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null);
    SupplierGroup? GetGroupById(int supplierGroupId, IUnitOfWork? uow = null);
    int AddGroup(SupplierGroup supplierGroup, IUnitOfWork? uow = null);
    void UpdateGroup(SupplierGroup supplierGroup, IUnitOfWork? uow = null);

    Supplier? GetById(int supplierId, IUnitOfWork? uow = null);
    Supplier? GetByCode(string supplierCode, IUnitOfWork? uow = null);
    IReadOnlyList<Supplier> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null, int? supplierGroupId = null);
    int Add(Supplier supplier, IUnitOfWork? uow = null);
    void Update(Supplier supplier, IUnitOfWork? uow = null);
}
