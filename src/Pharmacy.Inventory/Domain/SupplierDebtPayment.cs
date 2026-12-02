using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Phiếu thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Kế thừa BaseDocument tham gia Cross-Module LSP (DocumentAuditEngine).
/// </summary>
public sealed class SupplierDebtPayment : BaseDocument
{
    public const int MaxCancelWindowHours = 24;

    public string PaymentCode => DocumentCode;
    public DateTime PaymentDate => DocumentDate;
    public int SupplierId { get; private set; }
    public decimal PaymentAmount { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? CancelReason { get; private set; }
    public int? CancelledByUserId { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    public SupplierDebtPayment(
        string paymentCode,
        DateTime paymentDate,
        int supplierId,
        int createdByUserId,
        decimal paymentAmount,
        PaymentMethod paymentMethod = PaymentMethod.BankTransfer,
        string? referenceNumber = null,
        DocumentStatus status = DocumentStatus.Draft,
        string? cancelReason = null,
        int? cancelledByUserId = null,
        DateTime? cancelledAt = null,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(paymentCode, paymentDate, createdByUserId, status, notes, id, createdAt, updatedAt)
    {
        if (supplierId <= 0)
        {
            throw new ValidationDomainException("Mã nhà cung cấp thanh toán công nợ phải lớn hơn 0.");
        }

        if (paymentAmount <= 0m)
        {
            throw new ValidationDomainException("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{paymentMethod}' không hợp lệ.");
        }

        if (cancelledAt.HasValue && cancelledAt.Value < paymentDate)
        {
            throw new ValidationDomainException("Thời điểm hủy phiếu chi không được nhỏ hơn ngày thanh toán.");
        }

        if (status == DocumentStatus.Cancelled && string.IsNullOrWhiteSpace(cancelReason))
        {
            throw new ValidationDomainException("Phiếu thanh toán công nợ đã hủy phải có lý do hủy.");
        }

        SupplierId = supplierId;
        PaymentAmount = paymentAmount;
        PaymentMethod = paymentMethod;
        ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim();
        CancelReason = string.IsNullOrWhiteSpace(cancelReason) ? null : cancelReason.Trim();
        CancelledByUserId = cancelledByUserId;
        CancelledAt = cancelledAt;
    }

    public override string DocumentTypeCode => "PCN";

    public override decimal CalculateTotalAmount() => PaymentAmount;

    public override void ValidateBusinessInvariants()
    {
        if (SupplierId <= 0)
        {
            throw new BusinessRuleException("Phiếu thanh toán công nợ phải gắn với một nhà cung cấp hợp lệ.");
        }

        if (PaymentAmount <= 0m)
        {
            throw new BusinessRuleException("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (Status == DocumentStatus.Cancelled && string.IsNullOrWhiteSpace(CancelReason))
        {
            throw new BusinessRuleException("Phiếu thanh toán công nợ đã hủy phải có lý do hủy.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode: DocumentTypeCode,
            DocumentCode: PaymentCode,
            DocumentDate: PaymentDate,
            Status: Status,
            TotalAmount: PaymentAmount,
            LineCount: 1,
            SummaryNote: $"Chi nợ NCC #{SupplierId} ({PaymentMethod})");
    }

    /// <summary>
    /// Hoàn tất phiếu thanh toán công nợ: số tiền chi không được vượt công nợ hiện tại của NCC (BR13).
    /// </summary>
    public void Complete(decimal currentSupplierDebt, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Hoàn tất thanh toán công nợ");

        if (currentSupplierDebt <= 0m)
        {
            throw new BusinessRuleException("Nhà cung cấp hiện không còn dư nợ để thanh toán (BR13).");
        }

        if (PaymentAmount > currentSupplierDebt)
        {
            throw new BusinessRuleException(
                $"Số tiền thanh toán ({PaymentAmount:#,##0} VNĐ) vượt quá công nợ hiện tại ({currentSupplierDebt:#,##0} VNĐ) (BR13).");
        }

        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ (BR13): cấm hủy 2 lần; phiếu đã Completed chỉ Admin hủy trong vòng 24 giờ.
    /// </summary>
    public void Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason, int? maxCancelWindowHours = null)
    {
        if (actorUserId <= 0)
        {
            throw new ValidationDomainException("Mã người thực hiện hủy phiếu không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy phiếu thanh toán công nợ không được để trống.");
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu chi công nợ {PaymentCode} đã bị hủy trước đó, không thể hủy lần 2.");
        }

        if (Status == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    actorRole,
                    $"Chỉ Admin mới có quyền hủy phiếu thanh toán công nợ đã hoàn tất ({PaymentCode}) (BR13).");
            }

            if (cancelTime < PaymentDate)
            {
                throw new BusinessRuleException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
            }

            int effectiveWindowHours = maxCancelWindowHours is > 0 ? maxCancelWindowHours.Value : MaxCancelWindowHours;
            double elapsedHours = (cancelTime - PaymentDate).TotalHours;
            if (elapsedHours > effectiveWindowHours)
            {
                throw new BusinessRuleException(
                    $"Phiếu chi {PaymentCode} đã quá thời hạn hủy {effectiveWindowHours} giờ ({elapsedHours:0.##}h) (BR13).");
            }
        }

        Status = DocumentStatus.Cancelled;
        CancelReason = reason.Trim();
        CancelledByUserId = actorUserId;
        CancelledAt = cancelTime;
        MarkUpdated(cancelTime);
    }
}
