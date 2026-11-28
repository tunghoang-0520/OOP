using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.ReturnReceipt &amp; dbo.ReturnReceiptItem (BFD 4.3, BR15).
/// </summary>
public interface IReturnReceiptRepository
{
    ReturnReceipt? GetById(int returnDocumentId, IUnitOfWork? uow = null);
    ReturnReceipt? GetByCode(string returnDocumentCode, IUnitOfWork? uow = null);
    IReadOnlyList<ReturnReceipt> GetByOriginalInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null);

    /// <summary>
    /// Tổng hợp số lượng đã trả (của các phiếu đổi trả Completed) theo từng LoThuocId trên một hóa đơn gốc (0 N+1).
    /// </summary>
    IReadOnlyDictionary<int, int> GetReturnedQuantitiesByInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null);

    IReadOnlyList<ReturnReceipt> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? originalInvoiceId = null,
        ReturnExchangeType? transactionType = null,
        DocumentStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    int Insert(ReturnReceipt returnDoc, IUnitOfWork? uow = null);
    void UpdateStatus(ReturnReceipt returnDoc, IUnitOfWork? uow = null);
}
