using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Hình thức giao dịch đổi/trả thuốc (BFD 4.3, BR15).
/// </summary>
public enum ReturnExchangeType : byte
{
    Return = 1,
    Exchange = 2
}

/// <summary>
/// Rich Domain Entity đại diện Phiếu Đổi Trả Thuốc (BFD 4.3, BR15).
/// Kế thừa BaseDocument để tham gia đa hình xuyên phân hệ qua DocumentAuditEngine (Cross-Module LSP, 0 cast).
/// Đóng gói chặt chẽ (0 public set mutable, danh sách chi tiết trả về IReadOnlyList&lt;ReturnReceiptItem&gt;).
/// </summary>
public sealed class ReturnReceipt : BaseDocument
{
    public const int MaxReturnWindowDays = 7;
    public const int MaxCancelWindowHours = 24;

    private readonly List<ReturnReceiptItem> _items = [];

    public string ReturnDocumentCode => DocumentCode;
    public int OriginalInvoiceId { get; private set; }
    public int? CustomerId { get; private set; }
    public int? ShiftId { get; private set; }
    public ReturnExchangeType TransactionType { get; private set; }
    public string Reason { get; private set; }
    public decimal TotalRefundAmount { get; private set; }
    public IReadOnlyList<ReturnReceiptItem> Items => _items.AsReadOnly();

    public override string DocumentTypeCode => "RETURN_EXCHANGE";

    public ReturnReceipt(
        string returnDocumentCode,
        int originalInvoiceId,
        DateTime documentDate,
        int createdByUserId,
        ReturnExchangeType transactionType,
        string reason,
        int? customerId = null,
        decimal totalRefundAmount = 0m,
        DocumentStatus status = DocumentStatus.Draft,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        int? shiftId = null)
        : base(returnDocumentCode, documentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (originalInvoiceId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gốc cần đổi trả phải lớn hơn 0.");
        }

        if (customerId.HasValue && customerId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng trên phiếu đổi trả không hợp lệ.");
        }

        if (shiftId.HasValue && shiftId.Value <= 0)
        {
            throw new ValidationDomainException("Mã ca làm việc trên phiếu đổi trả phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(transactionType))
        {
            throw new ValidationDomainException("Loại giao dịch đổi trả không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do đổi trả thuốc không được để trống (BR15).");
        }

        if (totalRefundAmount < 0m)
        {
            throw new ValidationDomainException("Tổng tiền hoàn đổi trả không được âm.");
        }

        OriginalInvoiceId = originalInvoiceId;
        CustomerId = customerId;
        ShiftId = shiftId;
        TransactionType = transactionType;
        Reason = reason.Trim();
        TotalRefundAmount = totalRefundAmount;
    }

    public ReturnReceiptItem AddLineItem(
        int drugId,
        int batchId,
        int returnedQuantity,
        decimal historicalRefundUnitPrice,
        bool restockToInventory = true,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Thêm dòng thuốc đổi trả");

        if (_items.Any(x => x.BatchId == batchId))
        {
            throw new BusinessRuleException(
                $"Lô thuốc #{batchId} đã tồn tại trong phiếu đổi trả {ReturnDocumentCode}. Vui lòng gộp số lượng trên một dòng.");
        }

        var line = new ReturnReceiptItem(
            drugId: drugId,
            batchId: batchId,
            returnedQuantity: returnedQuantity,
            historicalRefundUnitPrice: historicalRefundUnitPrice,
            restockToInventory: restockToInventory,
            returnDocumentId: Id);

        _items.Add(line);
        RecalculateTotal();
        MarkUpdated(now);
        return line;
    }

    public void LoadExistingLineItem(ReturnReceiptItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_items.Any(x => x.BatchId == item.BatchId))
        {
            throw new BusinessRuleException(
                $"Lô thuốc #{item.BatchId} bị trùng lặp khi nạp phiếu đổi trả {ReturnDocumentCode}.");
        }

        _items.Add(item);
        if (TotalRefundAmount == 0m)
        {
            RecalculateTotal();
        }
    }

    /// <summary>
    /// BR15: Kiểm tra thời hạn đổi trả hợp lệ trong vòng &lt;= 7 ngày kể từ ngày lập hóa đơn gốc.
    /// </summary>
    public void EnsureWithinReturnWindow(DateTime originalInvoiceDate, int? maxReturnWindowDays = null)
    {
        if (DocumentDate.Date < originalInvoiceDate.Date)
        {
            throw new BusinessRuleException(
                $"Ngày lập phiếu đổi trả ({DocumentDate:dd/MM/yyyy}) không được trước ngày lập hóa đơn gốc ({originalInvoiceDate:dd/MM/yyyy}) (BR15).");
        }

        int effectiveWindowDays = maxReturnWindowDays is > 0 ? maxReturnWindowDays.Value : MaxReturnWindowDays;
        int elapsedDays = (DocumentDate.Date - originalInvoiceDate.Date).Days;
        if (elapsedDays > effectiveWindowDays)
        {
            throw new BusinessRuleException(
                $"Hóa đơn gốc lập ngày {originalInvoiceDate:dd/MM/yyyy} đã quá hạn đổi trả {effectiveWindowDays} ngày (đã qua {elapsedDays} ngày) (BR15).");
        }
    }

    public void Complete(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Hoàn tất phiếu đổi trả");
        if (_items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu đổi trả {ReturnDocumentCode} phải có ít nhất một dòng thuốc trước khi hoàn tất (BR15).");
        }

        RecalculateTotal();
        ValidateBusinessInvariants();
        Status = DocumentStatus.Completed;
        MarkUpdated(now ?? DocumentDate);
    }

    /// <summary>
    /// BR15: Chỉ Admin được hủy phiếu đổi trả đã Completed trong vòng 24 giờ kể từ lúc lập.
    /// </summary>
    public void Cancel(UserRole actorRole, DateTime cancelTime, string reason, int? maxCancelWindowHours = null)
    {
        if (actorRole != UserRole.Admin)
        {
            throw new UnauthorizedAccessDomainException(
                [UserRole.Admin],
                actorRole,
                "Chỉ quản trị viên (Admin) mới có quyền hủy phiếu đổi trả (BR15).");
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu đổi trả {ReturnDocumentCode} đã ở trạng thái Cancelled, không thể hủy lặp lại.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Bắt buộc nhập lý do khi hủy phiếu đổi trả.");
        }

        if (Status == DocumentStatus.Completed)
        {
            double elapsedHours = (cancelTime - DocumentDate).TotalHours;
            if (elapsedHours < 0d)
            {
                throw new ValidationDomainException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu đổi trả.");
            }

            int effectiveWindowHours = maxCancelWindowHours is > 0 ? maxCancelWindowHours.Value : MaxCancelWindowHours;
            if (elapsedHours > effectiveWindowHours)
            {
                throw new BusinessRuleException(
                    $"Không thể hủy phiếu đổi trả {ReturnDocumentCode} do đã vượt quá giới hạn {effectiveWindowHours} giờ (BR15).");
            }
        }

        Status = DocumentStatus.Cancelled;
        string cancelNote = $"[HỦY {cancelTime:dd/MM/yyyy HH:mm}] {reason.Trim()}";
        Notes = string.IsNullOrWhiteSpace(Notes) ? cancelNote : $"{Notes} | {cancelNote}";
        MarkUpdated(cancelTime);
    }

    public override decimal CalculateTotalAmount()
    {
        return TotalRefundAmount;
    }

    public override void ValidateBusinessInvariants()
    {
        if (OriginalInvoiceId <= 0)
        {
            throw new ValidationDomainException($"Phiếu đổi trả {ReturnDocumentCode} thiếu tham chiếu hóa đơn gốc.");
        }

        if (string.IsNullOrWhiteSpace(Reason))
        {
            throw new ValidationDomainException($"Phiếu đổi trả {ReturnDocumentCode} thiếu lý do đổi trả.");
        }

        if (TotalRefundAmount < 0m)
        {
            throw new ValidationDomainException($"Tổng tiền hoàn của phiếu đổi trả {ReturnDocumentCode} không được âm.");
        }

        if (Status == DocumentStatus.Completed && _items.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu đổi trả {ReturnDocumentCode} ở trạng thái Completed phải có chi tiết thuốc.");
        }

        if (_items.Count > 0)
        {
            decimal expected = _items.Sum(x => x.RefundLineTotal);
            if (TotalRefundAmount != expected)
            {
                throw new BusinessRuleException(
                    $"Bất biến tài chính vi phạm trên phiếu đổi trả {ReturnDocumentCode}: TotalRefundAmount ({TotalRefundAmount:N0}) != tổng chi tiết ({expected:N0}).");
            }
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        string typeLabel = TransactionType == ReturnExchangeType.Return ? "Trả hàng" : "Đổi hàng";
        return new DocumentLedgerSummary(
            DocumentTypeCode: DocumentTypeCode,
            DocumentCode: DocumentCode,
            DocumentDate: DocumentDate,
            Status: Status,
            TotalAmount: CalculateTotalAmount(),
            LineCount: _items.Count,
            SummaryNote: $"{typeLabel} từ HĐ #{OriginalInvoiceId} | {Reason}");
    }

    private void RecalculateTotal()
    {
        TotalRefundAmount = _items.Sum(x => x.RefundLineTotal);
    }
}
