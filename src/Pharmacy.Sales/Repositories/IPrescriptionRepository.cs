using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Đơn thuốc bác sĩ (Rx) &amp; Chi tiết đơn thuốc (hỗ trợ BR06).
/// </summary>
public interface IPrescriptionRepository
{
    Prescription? GetById(int prescriptionId, IUnitOfWork? uow = null);
    Prescription? GetByCode(string prescriptionCode, IUnitOfWork? uow = null);

    IReadOnlyList<Prescription> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        PrescriptionStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    int Insert(Prescription prescription, IUnitOfWork? uow = null);
    void Update(Prescription prescription, IUnitOfWork? uow = null);

    void UpdateStatus(
        int prescriptionId,
        PrescriptionStatus status,
        string? notes,
        DateTime updatedAt,
        IUnitOfWork? uow = null);
}
