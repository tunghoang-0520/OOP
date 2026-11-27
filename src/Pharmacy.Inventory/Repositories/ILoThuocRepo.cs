using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface ILoThuocRepo
{
    LoThuoc? GetById(int batchId, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetSellableBatchesByDrugId(int drugId, DateTime saleDate, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetBatchesWithStock(IUnitOfWork? uow = null);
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

    IReadOnlyList<LoThuoc> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null);

    int GetTotalAvailableStock(int drugId, DateTime asOfDate, IUnitOfWork? uow = null);
    int Add(LoThuoc batch, IUnitOfWork? uow = null);
    void Update(LoThuoc batch, IUnitOfWork? uow = null);
    void DeleteByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null);
}
