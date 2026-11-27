using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IImportReceiptRepository
{
    ImportReceipt? GetById(int importReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<ImportReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Add(ImportReceipt importReceipt, IUnitOfWork? uow = null);
    void Update(ImportReceipt importReceipt, IUnitOfWork? uow = null);
    IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
        IUnitOfWork? uow = null);
}
