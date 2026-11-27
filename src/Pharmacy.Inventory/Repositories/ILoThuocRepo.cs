using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface ILoThuocRepo
{
    LoThuoc? GetById(int loThuocId, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetSellableBatchesByDrugId(int thuocId, DateTime saleDate, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetByPhieuNhapId(int phieuNhapId, IUnitOfWork? uow = null);
    IReadOnlyList<LoThuoc> GetBatchesWithStock(IUnitOfWork? uow = null);
    IReadOnlyList<StockBatchReportRow> GetStockReportRows(
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        IUnitOfWork? uow = null);

    IReadOnlyList<BatchManagementRow> GetBatchManagementRows(
        string? keyword = null,
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        bool onlyInStock = false,
        IUnitOfWork? uow = null);

    IReadOnlyList<LoThuoc> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null);

    int GetTotalAvailableStock(int thuocId, DateTime asOfDate, IUnitOfWork? uow = null);
    int Add(LoThuoc loThuoc, IUnitOfWork? uow = null);
    void Update(LoThuoc loThuoc, IUnitOfWork? uow = null);
    void DeleteByPhieuNhapId(int phieuNhapId, IUnitOfWork? uow = null);
}
