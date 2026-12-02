using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Chứng từ Phiếu kiểm kê cân bằng kho theo thực tế (DocumentTypeCode = "KKDC") kế thừa BaseDocument.
/// </summary>
public sealed class StockAdjustmentReceipt : BaseDocument
{
    public const int MaxReasonLength = 300;

    private readonly List<StockAdjustmentItem> _items = new();

    public string AdjustmentCode => DocumentCode;
    public string Reason { get; private set; }
    public IReadOnlyList<StockAdjustmentItem> Items => _items.AsReadOnly();
    public decimal TotalDeltaValue => _items.Sum(x => x.DeltaValue);

    public override string DocumentTypeCode => "KKDC";

    public StockAdjustmentReceipt(
        string adjustmentCode,
        DateTime documentDate,
        int createdByUserId,
        string reason,
        DocumentStatus status = DocumentStatus.Draft,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(adjustmentCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        Reason = ValidateReason(reason);
    }

    public StockAdjustmentItem AddLineItem(
        int drugId,
        int drugBatchId,
        int systemQuantity,
        int actualQuantity,
        decimal unitCostPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm dòng điều chỉnh kiểm kê");

        if (_items.Any(x => x.DrugBatchId == drugBatchId))
        {
            throw new BusinessRuleException($"Lô thuốc #{drugBatchId} đã có trong phiếu điều chỉnh {AdjustmentCode}.");
        }

        var item = new StockAdjustmentItem(
            drugId,
            drugBatchId,
            systemQuantity,
            actualQuantity,
            unitCostPrice,
            Id);

        _items.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(StockAdjustmentItem line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.StockAdjustmentReceiptId != Id)
        {
            line.AssignStockAdjustmentReceiptId(Id);
        }

        _items.Add(line);
    }

    public void Complete(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "hoàn tất phiếu điều chỉnh kiểm kê");
        ValidateBusinessInvariants();
        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (StockAdjustmentItem item in _items)
        {
            total += Math.Abs(item.DeltaValue);
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (string.IsNullOrWhiteSpace(Reason))
        {
            throw new ValidationDomainException("Lý do điều chỉnh kiểm kê không được để trống.");
        }

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu điều chỉnh kiểm kê {AdjustmentCode} phải có ít nhất một lô thuốc.");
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
            $"Kiểm kê điều chỉnh: {Reason}");
    }

    private static string ValidateReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do điều chỉnh kiểm kê không được để trống.");
        }

        string trimmed = reason.Trim();
        if (trimmed.Length > MaxReasonLength)
        {
            throw new ValidationDomainException($"Lý do điều chỉnh kiểm kê không được vượt quá {MaxReasonLength} ký tự.");
        }

        return trimmed;
    }
}
