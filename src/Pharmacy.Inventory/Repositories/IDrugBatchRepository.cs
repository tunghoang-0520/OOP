using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IDrugBatchRepository
{
    DrugBatch? GetById(int batchId, IUnitOfWork? uow = null);
    IReadOnlyList<DrugBatch> GetSellableBatchesByDrugId(int drugId, DateTime saleDate, IUnitOfWork? uow = null);
    IReadOnlyList<DrugBatch> GetByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<DrugBatch> GetBatchesWithStock(IUnitOfWork? uow = null);
    IReadOnlyList<StockBatchReportRow> GetStockReportRows(
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
        IUnitOfWork? uow = null);

    IReadOnlyList<BatchManagementRow> GetBatchManagementRows(
        string? keyword = null,
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
        bool onlyInStock = false,
        IUnitOfWork? uow = null);

    IReadOnlyList<DrugBatch> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null);

    int GetTotalAvailableStock(int drugId, DateTime asOfDate, IUnitOfWork? uow = null);
    int Add(DrugBatch batch, IUnitOfWork? uow = null);
    void Update(DrugBatch batch, IUnitOfWork? uow = null);
    void DeleteByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null);
}
