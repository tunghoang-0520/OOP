using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IDisposalReceiptRepository
{
    DisposalReceipt? GetById(int disposalReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<DisposalReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Add(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null);
    void Update(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null);
}
