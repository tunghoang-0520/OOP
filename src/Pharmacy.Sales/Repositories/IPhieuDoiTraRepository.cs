using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu bảng dbo.PhieuDoiTra &amp; dbo.ChiTietDoiTra (BFD 4.3, BR15).
/// </summary>
public interface IPhieuDoiTraRepository
{
    PhieuDoiTra? GetById(int returnDocumentId, IUnitOfWork? uow = null);
    PhieuDoiTra? GetByCode(string returnDocumentCode, IUnitOfWork? uow = null);
    IReadOnlyList<PhieuDoiTra> GetByOriginalInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null);

    /// <summary>
    /// Tổng hợp số lượng đã trả (của các phiếu đổi trả Completed) theo từng LoThuocId trên một hóa đơn gốc (0 N+1).
    /// </summary>
    IReadOnlyDictionary<int, int> GetReturnedQuantitiesByInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null);

    IReadOnlyList<PhieuDoiTra> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? originalInvoiceId = null,
        ReturnExchangeType? transactionType = null,
        DocumentStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    int Insert(PhieuDoiTra returnDoc, IUnitOfWork? uow = null);
    void UpdateStatus(PhieuDoiTra returnDoc, IUnitOfWork? uow = null);
}
