using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu kiểm kê điều chỉnh tồn kho (StockAdjustmentReceipt).
/// </summary>
public sealed class StockAdjustmentItem : BaseEntity
{
    public int StockAdjustmentReceiptId { get; private set; }
    public int DrugId { get; private set; }
    public int DrugBatchId { get; private set; }
    public int SystemQuantity { get; private set; }
    public int ActualQuantity { get; private set; }
    public int QuantityDelta { get; private set; }
    public decimal UnitCostPrice { get; private set; }
    public decimal DeltaValue => QuantityDelta * UnitCostPrice;

    public string? DrugCode { get; private set; }
    public string? DrugName { get; private set; }
    public string? BatchNumber { get; private set; }
    public DateTime? ExpiryDate { get; private set; }

    public StockAdjustmentItem(
        int drugId,
        int drugBatchId,
        int systemQuantity,
        int actualQuantity,
        decimal unitCostPrice,
        int stockAdjustmentReceiptId = 0,
        int id = 0,
        string? drugCode = null,
        string? drugName = null,
        string? batchNumber = null,
        DateTime? expiryDate = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc điều chỉnh kiểm kê phải lớn hơn 0.");
        }

        if (drugBatchId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc điều chỉnh kiểm kê phải lớn hơn 0.");
        }

        if (stockAdjustmentReceiptId < 0)
        {
            throw new ValidationDomainException("Mã phiếu điều chỉnh kiểm kê không hợp lệ.");
        }

        if (systemQuantity < 0)
        {
            throw new ValidationDomainException("Số lượng tồn sổ sách không được âm.");
        }

        if (actualQuantity < 0)
        {
            throw new ValidationDomainException("Số lượng tồn thực tế không được âm.");
        }

        int delta = actualQuantity - systemQuantity;
        if (delta == 0)
        {
            throw new ValidationDomainException(
                $"Lô thuốc #{drugBatchId} không có chênh lệch giữa tồn thực tế và tồn sổ sách.");
        }

        if (unitCostPrice < 0m)
        {
            throw new ValidationDomainException("Đơn giá vốn của lô kiểm kê không được âm.");
        }

        StockAdjustmentReceiptId = stockAdjustmentReceiptId;
        DrugId = drugId;
        DrugBatchId = drugBatchId;
        SystemQuantity = systemQuantity;
        ActualQuantity = actualQuantity;
        QuantityDelta = delta;
        UnitCostPrice = unitCostPrice;
        DrugCode = string.IsNullOrWhiteSpace(drugCode) ? null : drugCode.Trim();
        DrugName = string.IsNullOrWhiteSpace(drugName) ? null : drugName.Trim();
        BatchNumber = string.IsNullOrWhiteSpace(batchNumber) ? null : batchNumber.Trim();
        ExpiryDate = expiryDate?.Date;
    }

    internal void AssignStockAdjustmentReceiptId(int stockAdjustmentReceiptId)
    {
        if (stockAdjustmentReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu điều chỉnh kiểm kê gán cho chi tiết phải lớn hơn 0.");
        }

        StockAdjustmentReceiptId = stockAdjustmentReceiptId;
    }
}
