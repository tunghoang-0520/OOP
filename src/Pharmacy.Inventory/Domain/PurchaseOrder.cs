using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Trạng thái vòng đời của Đơn đặt hàng nhà cung cấp (PurchaseOrder).
/// </summary>
public enum PurchaseOrderStatus : byte
{
    Draft = 1,
    Approved = 2,
    PartiallyReceived = 3,
    Completed = 4,
    Cancelled = 5
}

/// <summary>
/// Chứng từ Đơn đặt hàng nhà cung cấp (DocumentTypeCode = "DDH") kế thừa BaseDocument.
/// </summary>
public sealed class PurchaseOrder : BaseDocument
{
    private readonly List<PurchaseOrderItem> _items = new();

    public string OrderCode => DocumentCode;
    public DateTime? ExpectedDeliveryDate { get; private set; }
    public int SupplierId { get; private set; }
    public string? SupplierName { get; private set; }
    public int? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public PurchaseOrderStatus OrderStatus { get; private set; }
    public decimal TotalEstimatedAmount { get; private set; }
    public IReadOnlyList<PurchaseOrderItem> Items => _items.AsReadOnly();

    public override string DocumentTypeCode => "DDH";

    public PurchaseOrder(
        string orderCode,
        DateTime documentDate,
        int supplierId,
        int createdByUserId,
        DateTime? expectedDeliveryDate = null,
        PurchaseOrderStatus orderStatus = PurchaseOrderStatus.Draft,
        int? approvedByUserId = null,
        DateTime? approvedAt = null,
        decimal totalEstimatedAmount = 0m,
        string? supplierName = null,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(orderCode, documentDate, createdByUserId, MapToDocumentStatus(orderStatus), notes, id, createdAt, updatedAt)
    {
        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của đơn đặt hàng phải lớn hơn 0.");
        }

        if (totalEstimatedAmount < 0m)
        {
            throw new ValidationDomainException("Tổng tiền dự kiến của đơn đặt hàng không được âm.");
        }

        SupplierId = supplierId;
        ExpectedDeliveryDate = expectedDeliveryDate?.Date;
        OrderStatus = orderStatus;
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = approvedAt;
        TotalEstimatedAmount = totalEstimatedAmount;
        SupplierName = string.IsNullOrWhiteSpace(supplierName) ? null : supplierName.Trim();
    }

    public PurchaseOrderItem AddLineItem(
        int drugId,
        int orderedQuantity,
        decimal estimatedUnitPrice,
        DateTime? now = null)
    {
        EnsureOrderStatus(PurchaseOrderStatus.Draft, "thêm chi tiết đơn đặt hàng");

        if (_items.Any(x => x.DrugId == drugId))
        {
            throw new BusinessRuleException($"Thuốc #{drugId} đã tồn tại trong đơn đặt hàng {OrderCode}.");
        }

        var item = new PurchaseOrderItem(drugId, orderedQuantity, estimatedUnitPrice, purchaseOrderId: Id);
        _items.Add(item);
        TotalEstimatedAmount = CalculateTotalAmount();
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(PurchaseOrderItem line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.PurchaseOrderId != Id)
        {
            line.AssignPurchaseOrderId(Id);
        }

        _items.Add(line);
    }

    public void Approve(int approvedByUserId, DateTime? now = null)
    {
        EnsureOrderStatus(PurchaseOrderStatus.Draft, "duyệt đơn đặt hàng");

        if (approvedByUserId <= 0)
        {
            throw new ValidationDomainException("Người duyệt đơn đặt hàng phải lớn hơn 0.");
        }

        ValidateBusinessInvariants();

        DateTime effectiveNow = now ?? DateTime.Now;
        OrderStatus = PurchaseOrderStatus.Approved;
        Status = MapToDocumentStatus(OrderStatus);
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = effectiveNow;
        TotalEstimatedAmount = CalculateTotalAmount();
        MarkUpdated(effectiveNow);
    }

    public void RecordReceipt(int drugId, int receivedQuantity, DateTime? now = null)
    {
        if (OrderStatus != PurchaseOrderStatus.Approved && OrderStatus != PurchaseOrderStatus.PartiallyReceived)
        {
            throw new InvalidStateTransitionException(
                OrderStatus.ToString(),
                "ghi nhận nhập hàng",
                $"Chỉ được ghi nhận nhập hàng khi đơn đặt hàng {OrderCode} ở trạng thái Approved hoặc PartiallyReceived.");
        }

        PurchaseOrderItem item = _items.FirstOrDefault(i => i.DrugId == drugId)
            ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{drugId} trong đơn đặt hàng {OrderCode}.");

        item.RecordReceipt(receivedQuantity);
        OrderStatus = _items.All(i => i.ReceivedQuantity >= i.OrderedQuantity)
            ? PurchaseOrderStatus.Completed
            : PurchaseOrderStatus.PartiallyReceived;
        Status = MapToDocumentStatus(OrderStatus);
        MarkUpdated(now);
    }

    public void Cancel(DateTime? now = null)
    {
        if (OrderStatus == PurchaseOrderStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                OrderStatus.ToString(),
                PurchaseOrderStatus.Cancelled.ToString(),
                $"Đơn đặt hàng {OrderCode} đã bị hủy trước đó.");
        }

        if (OrderStatus == PurchaseOrderStatus.Completed || OrderStatus == PurchaseOrderStatus.PartiallyReceived)
        {
            throw new BusinessRuleException(
                $"Không thể hủy đơn đặt hàng {OrderCode} vì đơn đã phát sinh nhập kho ({OrderStatus}).");
        }

        if (OrderStatus == PurchaseOrderStatus.Approved && _items.Any(i => i.ReceivedQuantity > 0))
        {
            throw new BusinessRuleException(
                $"Không thể hủy đơn đặt hàng {OrderCode} vì đã có mặt hàng được nhập kho.");
        }

        OrderStatus = PurchaseOrderStatus.Cancelled;
        Status = MapToDocumentStatus(OrderStatus);
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (PurchaseOrderItem item in _items)
        {
            total += item.LineTotal;
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (SupplierId <= 0)
        {
            throw new ValidationDomainException("Đơn đặt hàng chưa chọn nhà cung cấp hợp lệ.");
        }

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Đơn đặt hàng {OrderCode} phải có ít nhất một dòng thuốc chi tiết.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            DocumentCode,
            DocumentDate,
            Status,
            CalculateTotalAmount(),
            _items.Count,
            $"Đơn đặt hàng NCC #{SupplierId}");
    }

    private void EnsureOrderStatus(PurchaseOrderStatus expected, string actionName)
    {
        if (OrderStatus != expected)
        {
            throw new InvalidStateTransitionException(
                OrderStatus.ToString(),
                actionName,
                $"Không thể thực hiện '{actionName}' khi đơn đặt hàng {OrderCode} đang ở trạng thái {OrderStatus} (yêu cầu {expected}).");
        }
    }

    private static DocumentStatus MapToDocumentStatus(PurchaseOrderStatus orderStatus) => orderStatus switch
    {
        PurchaseOrderStatus.Draft => DocumentStatus.Draft,
        PurchaseOrderStatus.Cancelled => DocumentStatus.Cancelled,
        _ => DocumentStatus.Completed
    };
}
