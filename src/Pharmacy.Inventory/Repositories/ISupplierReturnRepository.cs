using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface ISupplierReturnRepository
{
    SupplierReturnReceipt? GetById(int id, IUnitOfWork? uow = null);
    SupplierReturnReceipt? GetByCode(string returnCode, IUnitOfWork? uow = null);
    IReadOnlyList<SupplierReturnReceipt> Search(
        int? supplierId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Insert(SupplierReturnReceipt receipt, IUnitOfWork? uow = null);
    void Update(SupplierReturnReceipt receipt, IUnitOfWork? uow = null);
}
