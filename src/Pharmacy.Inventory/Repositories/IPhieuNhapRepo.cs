using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IPhieuNhapRepo
{
    PhieuNhap? GetById(int importReceiptId, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuNhap> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Add(PhieuNhap importReceipt, IUnitOfWork? uow = null);
    void Update(PhieuNhap importReceipt, IUnitOfWork? uow = null);
    IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
        IUnitOfWork? uow = null);
}
