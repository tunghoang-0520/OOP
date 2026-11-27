using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu xuất hủy lô thuốc hết hạn / hỏng.
/// </summary>
public sealed class DisposalReceiptItem : BaseEntity
{
    public int DisposalReceiptId { get; private set; }
    public int BatchId { get; private set; }
    public int DisposedQuantity { get; private set; }
    public decimal HistoricalCostPrice { get; private set; }
    public decimal LossAmount => DisposedQuantity * HistoricalCostPrice;

    public DisposalReceiptItem(
        int batchId,
        int disposedQuantity,
        decimal historicalCostPrice,
        int disposalReceiptId = 0,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (batchId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc xuất hủy phải lớn hơn 0.");
        }

        if (disposalReceiptId < 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy không hợp lệ.");
        }

        if (disposedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (historicalCostPrice <= 0m)
        {
            throw new ValidationDomainException("Đơn giá vốn lịch sử của lô hủy phải lớn hơn 0.");
        }

        DisposalReceiptId = disposalReceiptId;
        BatchId = batchId;
        DisposedQuantity = disposedQuantity;
        HistoricalCostPrice = historicalCostPrice;
    }

    public void UpdateQuantity(int disposedQuantity, DateTime? now = null)
    {
        if (disposedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng xuất hủy phải lớn hơn 0.");
        }

        DisposedQuantity = disposedQuantity;
        MarkUpdated(now);
    }

    internal void AssignDisposalReceiptId(int disposalReceiptId)
    {
        if (disposalReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy gán cho chi tiết phải lớn hơn 0.");
        }

        DisposalReceiptId = disposalReceiptId;
    }
}
