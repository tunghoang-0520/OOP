using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Phân loại xuất hủy lô thuốc (BFD 3.3).
/// </summary>
public enum DisposalType : byte
{
    ExpiredOrDamaged = 1,
    MinistryRecall = 2,
    InternalUse = 3
}

/// <summary>
/// Chứng từ Phiếu xuất hủy lô thuốc kế thừa BaseDocument (cây LSP #1), cài đặt BR04.
/// </summary>
public sealed class DisposalReceipt : BaseDocument
{
    private readonly List<DisposalReceiptItem> _items = new();

    public string DisposalReceiptCode => DocumentCode;
    public bool IsFromDefectiveReturn =>
        DisposalReceiptCode.StartsWith("PXH-RT-", StringComparison.OrdinalIgnoreCase);
    public string DisposalReason { get; private set; }
    public DisposalType DisposalType { get; private set; }
    public int? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public IReadOnlyList<DisposalReceiptItem> Items => _items.AsReadOnly();
    public override string DocumentTypeCode => "PXH";

    public DisposalReceipt(
        string disposalReceiptCode,
        DateTime documentDate,
        int createdByUserId,
        string disposalReason,
        DocumentStatus status = DocumentStatus.Draft,
        int? approvedByUserId = null,
        DateTime? approvedAt = null,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        DisposalType disposalType = DisposalType.ExpiredOrDamaged)
        : base(disposalReceiptCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        DisposalReason = ValidateReason(disposalReason);
        DisposalType = ValidateDisposalType(disposalType);
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = approvedAt;
    }

    public void UpdateReason(string disposalReason, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật lý do xuất hủy");
        DisposalReason = ValidateReason(disposalReason);
        MarkUpdated(now);
    }

    public void UpdateDisposalType(DisposalType disposalType, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật loại xuất hủy");
        DisposalType = ValidateDisposalType(disposalType);
        MarkUpdated(now);
    }

    public DisposalReceiptItem AddLineItem(
        int batchId,
        int disposedQuantity,
        decimal historicalCostPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm lô xuất hủy");

        if (_items.Any(x => x.BatchId == batchId))
        {
            throw new BusinessRuleException($"Lô thuốc #{batchId} đã có trong phiếu xuất hủy {DisposalReceiptCode}.");
        }

        var item = new DisposalReceiptItem(batchId, disposedQuantity, historicalCostPrice, Id);
        _items.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(DisposalReceiptItem line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.DisposalReceiptId != Id)
        {
            line.AssignDisposalReceiptId(Id);
        }

        _items.Add(line);
    }

    public void UpdateLineItem(int batchId, int disposedQuantity, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật số lượng xuất hủy");

        var target = _items.FirstOrDefault(x => x.BatchId == batchId)
            ?? throw new ValidationDomainException($"Không tìm thấy lô #{batchId} trong phiếu xuất hủy {DisposalReceiptCode}.");

        target.UpdateQuantity(disposedQuantity, now);
        MarkUpdated(now);
    }

    public void RemoveLineItem(int batchId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa dòng xuất hủy");

        var target = _items.FirstOrDefault(x => x.BatchId == batchId)
            ?? throw new ValidationDomainException($"Không tìm thấy lô #{batchId} để xóa khỏi phiếu {DisposalReceiptCode}.");

        _items.Remove(target);
        MarkUpdated(now);
    }

    /// <summary>
    /// Duyệt phiếu xuất hủy (BR04): chỉ duyệt từ Draft và ghi nhận người duyệt (Admin).
    /// </summary>
    public void Approve(int approvedByUserId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "duyệt xuất hủy");

        if (approvedByUserId <= 0)
        {
            throw new ValidationDomainException("Mã người duyệt xuất hủy phải lớn hơn 0.");
        }

        // Enforce BR04 separation of duties: creator cannot self-approve their own disposal receipt.
        if (approvedByUserId == CreatedByUserId)
        {
            throw new BusinessRuleException("Người lập phiếu xuất hủy không được tự duyệt phiếu của chính mình (BR04).");
        }

        ValidateBusinessInvariants();

        ApprovedByUserId = approvedByUserId;
        ApprovedAt = now ?? DateTime.Now;
        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    public void Cancel(string? reason = null, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "hủy phiếu xuất hủy");

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var note = $"Hủy phiếu: {reason.Trim()}";
            UpdateNote(string.IsNullOrWhiteSpace(Notes) ? note : $"{Notes} | {note}", now);
        }

        Status = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (var item in _items)
        {
            total += item.LossAmount;
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (string.IsNullOrWhiteSpace(DisposalReason))
        {
            throw new ValidationDomainException("Lý do xuất hủy không được để trống.");
        }

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu xuất hủy {DisposalReceiptCode} phải có ít nhất một lô thuốc.");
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
            $"Xuất hủy: {DisposalReason}");
    }

    private static string ValidateReason(string disposalReason)
    {
        if (string.IsNullOrWhiteSpace(disposalReason))
        {
            throw new ValidationDomainException("Lý do xuất hủy không được để trống.");
        }

        return disposalReason.Trim();
    }

    private static DisposalType ValidateDisposalType(DisposalType disposalType)
    {
        if (!Enum.IsDefined(typeof(DisposalType), disposalType))
        {
            throw new ValidationDomainException($"Loại xuất hủy '{disposalType}' không hợp lệ.");
        }

        return disposalType;
    }
}
