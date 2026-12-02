using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Đơn thuốc mẫu &amp; Chi tiết thuốc mẫu (BFD 2.6).
/// </summary>
public interface IPrescriptionTemplateRepository
{
    PrescriptionTemplate? GetById(int templateId, IUnitOfWork? uow = null);
    PrescriptionTemplate? GetByCode(string templateCode, IUnitOfWork? uow = null);

    IReadOnlyList<PrescriptionTemplate> Search(
        string? keyword = null,
        bool? isActive = null,
        IUnitOfWork? uow = null);

    int Insert(PrescriptionTemplate template, IUnitOfWork? uow = null);
    void Update(PrescriptionTemplate template, IUnitOfWork? uow = null);
}
