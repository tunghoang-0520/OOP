using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Chứng từ Phiếu xuất trả hàng Nhà cung cấp (DocumentTypeCode = "THNCC") kế thừa BaseDocument.
/// </summary>
public sealed class SupplierReturnReceipt : BaseDocument
{
    public const int MaxReasonLength = 300;
    public const int MaxCancelWindowHours = 24;

    private readonly List<SupplierReturnReceiptItem> _items = new();

    public string ReturnCode => DocumentCode;
    public int SupplierId { get; private set; }
    public string Reason { get; private set; }
    public decimal TotalReturnAmount { get; private set; }
    public int? CancelledByUserId { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public IReadOnlyList<SupplierReturnReceiptItem> Items => _items.AsReadOnly();

    public override string DocumentTypeCode => "THNCC";

    public SupplierReturnReceipt(
        string returnCode,
        DateTime documentDate,
        int supplierId,
        int createdByUserId,
        string reason,
        DocumentStatus status = DocumentStatus.Draft,
        decimal totalReturnAmount = 0m,
        int? cancelledByUserId = null,
        DateTime? cancelledAt = null,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(returnCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Mã nhà cung cấp phải lớn hơn 0.");
        }

        if (totalReturnAmount < 0m)
        {
            throw new ValidationDomainException("Tổng tiền xuất trả nhà cung cấp không được âm.");
        }

        if (cancelledAt.HasValue && cancelledAt.Value < documentDate)
        {
            throw new ValidationDomainException("Thời điểm hủy phiếu xuất trả không được nhỏ hơn ngày lập phiếu.");
        }

        SupplierId = supplierId;
        Reason = ValidateReason(reason);
        TotalReturnAmount = totalReturnAmount;
        CancelledByUserId = cancelledByUserId;
        CancelledAt = cancelledAt;
    }

    public SupplierReturnReceiptItem AddLineItem(
        int drugId,
        int drugBatchId,
        int quantity,
        decimal unitReturnPrice,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm dòng xuất trả nhà cung cấp");

        if (_items.Any(x => x.DrugBatchId == drugBatchId))
        {
            throw new BusinessRuleException($"Lô thuốc #{drugBatchId} đã có trong phiếu xuất trả {ReturnCode}.");
        }

        var item = new SupplierReturnReceiptItem(drugId, drugBatchId, quantity, unitReturnPrice, Id);
        _items.Add(item);
        TotalReturnAmount = CalculateTotalAmount();
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(SupplierReturnReceiptItem line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.SupplierReturnReceiptId != Id)
        {
            line.AssignSupplierReturnReceiptId(Id);
        }

        _items.Add(line);
    }

    public void Complete(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "hoàn tất phiếu xuất trả nhà cung cấp");
        ValidateBusinessInvariants();

        TotalReturnAmount = CalculateTotalAmount();
        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    public void Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason)
    {
        if (actorUserId <= 0)
        {
            throw new ValidationDomainException("Mã người thực hiện hủy phiếu không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy phiếu xuất trả không được để trống.");
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu xuất trả {ReturnCode} đã bị hủy trước đó, không thể hủy lần 2.");
        }

        if (Status == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    actorRole,
                    $"Chỉ Admin mới có quyền hủy phiếu xuất trả nhà cung cấp đã hoàn tất ({ReturnCode}).");
            }

            if (cancelTime < DocumentDate)
            {
                throw new BusinessRuleException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
            }

            double elapsedHours = (cancelTime - DocumentDate).TotalHours;
            if (elapsedHours > MaxCancelWindowHours)
            {
                throw new BusinessRuleException(
                    $"Phiếu xuất trả {ReturnCode} đã quá thời hạn hủy {MaxCancelWindowHours} giờ ({elapsedHours:0.##}h).");
            }
        }

        string cancelNote = $"Hủy phiếu: {reason.Trim()}";
        UpdateNote(string.IsNullOrWhiteSpace(Notes) ? cancelNote : $"{Notes} | {cancelNote}", cancelTime);

        Status = DocumentStatus.Cancelled;
        CancelledByUserId = actorUserId;
        CancelledAt = cancelTime;
        MarkUpdated(cancelTime);
    }

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (SupplierReturnReceiptItem item in _items)
        {
            total += item.LineTotal;
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (SupplierId <= 0)
        {
            throw new BusinessRuleException("Phiếu xuất trả phải gắn với một nhà cung cấp hợp lệ.");
        }

        ValidateReason(Reason);

        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu xuất trả {ReturnCode} phải có ít nhất một dòng lô thuốc.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        decimal amount = _items.Count > 0 ? CalculateTotalAmount() : TotalReturnAmount;
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            DocumentCode,
            DocumentDate,
            Status,
            amount,
            _items.Count,
            $"Xuất trả NCC #{SupplierId}: {Reason}");
    }

    private static string ValidateReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do xuất trả nhà cung cấp không được để trống.");
        }

        string trimmed = reason.Trim();
        if (trimmed.Length > MaxReasonLength)
        {
            throw new ValidationDomainException($"Lý do xuất trả nhà cung cấp không được vượt quá {MaxReasonLength} ký tự.");
        }

        return trimmed;
    }
}
