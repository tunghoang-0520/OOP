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
    /// Hoàn tồn kho về đúng từng lô thuốc khi hủy hóa đơn hoặc đổi trả trong cùng transaction.
    /// </summary>
    void RestoreBatchStock(IReadOnlyList<BatchRestoreRequest> items, IUnitOfWork uow);
}
