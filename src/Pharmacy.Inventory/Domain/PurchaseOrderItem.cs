using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết thuốc trong Đơn đặt hàng nhà cung cấp (PurchaseOrder).
/// </summary>
public sealed class PurchaseOrderItem : BaseEntity
{
    public int PurchaseOrderId { get; private set; }
    public int DrugId { get; private set; }
    public int OrderedQuantity { get; private set; }
    public int ReceivedQuantity { get; private set; }
    public decimal EstimatedUnitPrice { get; private set; }
    public int RemainingQuantity => OrderedQuantity - ReceivedQuantity;
    public decimal LineTotal => OrderedQuantity * EstimatedUnitPrice;

    public string? DrugCode { get; private set; }
    public string? DrugName { get; private set; }
    public string? Unit { get; private set; }

    public PurchaseOrderItem(
        int drugId,
        int orderedQuantity,
        decimal estimatedUnitPrice,
        int receivedQuantity = 0,
        int purchaseOrderId = 0,
        int id = 0,
        string? drugCode = null,
        string? drugName = null,
        string? unit = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc đặt hàng phải lớn hơn 0.");
        }

        if (purchaseOrderId < 0)
        {
            throw new ValidationDomainException("Mã đơn đặt hàng không hợp lệ.");
        }

        if (orderedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng đặt hàng phải lớn hơn 0.");
        }

        if (receivedQuantity < 0 || receivedQuantity > orderedQuantity)
        {
            throw new ValidationDomainException("Số lượng đã nhận phải nằm trong khoảng từ 0 đến số lượng đặt.");
        }

        if (estimatedUnitPrice < 0m)
        {
            throw new ValidationDomainException("Đơn giá dự kiến không được âm.");
        }

        PurchaseOrderId = purchaseOrderId;
        DrugId = drugId;
        OrderedQuantity = orderedQuantity;
        ReceivedQuantity = receivedQuantity;
        EstimatedUnitPrice = estimatedUnitPrice;
        DrugCode = string.IsNullOrWhiteSpace(drugCode) ? null : drugCode.Trim();
        DrugName = string.IsNullOrWhiteSpace(drugName) ? null : drugName.Trim();
        Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
    }

    internal void AssignPurchaseOrderId(int purchaseOrderId)
    {
        if (purchaseOrderId <= 0)
        {
            throw new ValidationDomainException("Mã đơn đặt hàng gán cho chi tiết phải lớn hơn 0.");
        }

        PurchaseOrderId = purchaseOrderId;
    }

    internal void RecordReceipt(int receivedQuantity)
    {
        if (receivedQuantity <= 0)
        {
            throw new ValidationDomainException("Số lượng thực nhận phải lớn hơn 0.");
        }

        if (ReceivedQuantity + receivedQuantity > OrderedQuantity)
        {
            throw new BusinessRuleException(
                $"Số lượng nhận ({ReceivedQuantity + receivedQuantity}) vượt quá số lượng đặt ({OrderedQuantity}) của thuốc #{DrugId}.");
        }

        ReceivedQuantity += receivedQuantity;
    }
}
