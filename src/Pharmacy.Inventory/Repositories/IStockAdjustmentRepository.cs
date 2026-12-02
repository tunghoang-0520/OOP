using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IStockAdjustmentRepository
{
    StockAdjustmentReceipt? GetById(int id, IUnitOfWork? uow = null);
    StockAdjustmentReceipt? GetByCode(string adjustmentCode, IUnitOfWork? uow = null);
    IReadOnlyList<StockAdjustmentReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Add(StockAdjustmentReceipt receipt, IUnitOfWork? uow = null);
}
