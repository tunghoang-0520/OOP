using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng ghi/thay đổi tồn kho theo FEFO do TV1 cung cấp cho TV2 (tách riêng theo ISP).
/// </summary>
public interface IInventoryService
{
    /// <summary>
    /// Phân bổ và trừ tồn kho các lô Active theo thứ tự HSD gần nhất (FEFO) trong cùng transaction.
    /// </summary>
    IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(int drugId, int quantity, DateTime saleDate, IUnitOfWork uow);

    /// <summary>
    /// Phân bổ và trừ tồn kho theo cấu hình FEFO/FIFO, hỗ trợ Admin mở khóa lô cận hạn khi được phép.
    /// </summary>
    IReadOnlyList<BatchAllocationResult> AllocateAndDeductFefo(
        int drugId,
        int quantity,
        DateTime saleDate,
        IUnitOfWork uow,
        bool overrideNearExpiryLock)
        => AllocateAndDeductFefo(drugId, quantity, saleDate, uow);

    /// <summary>
    /// Hoàn tồn kho về đúng từng lô thuốc khi hủy hóa đơn hoặc đổi trả trong cùng transaction.
    /// </summary>
    void RestoreBatchStock(IReadOnlyList<BatchRestoreRequest> items, IUnitOfWork uow);

    /// <summary>
    /// Trừ ngược tồn kho trên đúng từng lô thuốc cụ thể trong cùng transaction
    /// (dùng khi Admin hủy phiếu đổi trả đã hoàn kho trước đó — BR15).
    /// </summary>
    void DeductSpecificBatchStock(IReadOnlyList<BatchDeductRequest> items, DateTime referenceDate, IUnitOfWork uow);

    /// <summary>
    /// Ghi nhận hàng trả lại bị lỗi/hư hỏng vào phiếu chờ xuất hủy (Draft DisposalReceipt)
    /// trong cùng transaction mà không cộng ngược vào tồn kho bán lẻ (BR15).
    /// </summary>
    void RecordDefectiveReturnForDisposal(
        string returnDocumentCode,
        IReadOnlyList<BatchRestoreRequest> defectiveItems,
        int actorUserId,
        DateTime returnDate,
        IUnitOfWork uow);
}
