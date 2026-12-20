using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Hóa đơn bán thuốc &amp; Chi tiết hóa đơn (hỗ trợ BR08, BR09, ACID xuyên PH).
/// </summary>
public interface IInvoiceRepository
{
    Invoice? GetById(int invoiceId, IUnitOfWork? uow = null);
    Invoice? GetByCode(string invoiceCode, IUnitOfWork? uow = null);

    IReadOnlyList<Invoice> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        int? createdByUserId = null,
        DocumentStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    IReadOnlyList<InvoiceManagementSummaryDto> SearchManagementSummaries(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        PaymentMethod? paymentMethod = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    InvoiceManagementDetailDto? GetManagementDetail(int invoiceId, IUnitOfWork? uow = null);

    int Insert(Invoice invoice, IUnitOfWork? uow = null);
    void UpdateStatusAndCancellation(Invoice invoice, IUnitOfWork? uow = null);
}
