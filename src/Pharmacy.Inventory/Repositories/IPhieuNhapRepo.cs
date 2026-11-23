using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IPhieuNhapRepo
{
    PhieuNhap? GetById(int phieuNhapId, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuNhap> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null,
        IUnitOfWork? uow = null);

    int Add(PhieuNhap phieuNhap, IUnitOfWork? uow = null);
    void Update(PhieuNhap phieuNhap, IUnitOfWork? uow = null);
    IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? nhaCungCapId = null,
        IUnitOfWork? uow = null);
}
