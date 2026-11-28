using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Dòng chi tiết thuốc trong Phiếu Đổi Trả (Bảng n–n #5: ReturnReceipt ↔ Drug/DrugBatch, BR15).
/// Lưu snapshot HistoricalRefundUnitPrice và cờ RestockToInventory (quyết định có gọi hoàn lô FEFO sang TV1 hay không).
/// </summary>
public sealed class ReturnReceiptItem : BaseEntity
{
    public int ReturnDocumentId { get; private set; }
    public int DrugId { get; private set; }
    public int BatchId { get; private set; }
    public int ReturnedQuantity { get; private set; }
    public decimal HistoricalRefundUnitPrice { get; private set; }
    public bool RestockToInventory { get; private set; }

    public decimal RefundLineTotal => ReturnedQuantity * HistoricalRefundUnitPrice;

    public ReturnReceiptItem(
        int drugId,
        int batchId,
        int returnedQuantity,
        decimal historicalRefundUnitPrice,
        bool restockToInventory = true,
        int returnDocumentId = 0,
        int id = 0)
        : base(id)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc đổi trả phải lớn hơn 0.");
        }

        if (batchId <= 0)
        {
            throw new ValidationDomainException("Mã lô thuốc đổi trả phải lớn hơn 0.");
        }

        if (returnedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng đổi trả phải lớn hơn 0 (BR15).");
        }

        if (historicalRefundUnitPrice <= 0m)
        {
            throw new ValidationDomainException("Đơn giá hoàn lịch sử phải lớn hơn 0.");
        }

        if (returnDocumentId < 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả không hợp lệ.");
        }

        ReturnDocumentId = returnDocumentId;
        DrugId = drugId;
        BatchId = batchId;
        ReturnedQuantity = returnedQuantity;
        HistoricalRefundUnitPrice = historicalRefundUnitPrice;
        RestockToInventory = restockToInventory;
    }

    public void AttachToReturn(int returnDocumentId)
    {
        if (returnDocumentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả gắn kết phải lớn hơn 0.");
        }

        ReturnDocumentId = returnDocumentId;
    }
}
