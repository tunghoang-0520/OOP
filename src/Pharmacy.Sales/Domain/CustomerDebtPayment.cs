using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Thực thể Phiếu thu thanh toán công nợ Khách hàng (kế thừa BaseDocument tham gia Cross-Module LSP).
/// </summary>
public sealed class CustomerDebtPayment : BaseDocument
{
    public const int MaxCancelWindowHours = 24;

    public string PaymentCode => DocumentCode;
    public DateTime PaymentDate => DocumentDate;
    public int CustomerId { get; private set; }
    public decimal PaymentAmount { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? CancelReason { get; private set; }
    public int? CancelledByUserId { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    public CustomerDebtPayment(
        string paymentCode,
        DateTime paymentDate,
        int customerId,
        int createdByUserId,
        decimal paymentAmount,
        PaymentMethod paymentMethod = PaymentMethod.Cash,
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
        if (customerId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng thanh toán công nợ phải lớn hơn 0.");
        }

        if (paymentAmount <= 0m)
        {
            throw new ValidationDomainException("Số tiền thu công nợ phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{paymentMethod}' không hợp lệ.");
        }

        if (cancelledAt.HasValue && cancelledAt.Value < paymentDate)
        {
            throw new ValidationDomainException("Thời điểm hủy phiếu thu không được nhỏ hơn ngày thanh toán.");
        }

        if (status == DocumentStatus.Cancelled && string.IsNullOrWhiteSpace(cancelReason))
        {
            throw new ValidationDomainException("Phiếu thu công nợ đã hủy phải có lý do hủy.");
        }

        CustomerId = customerId;
        PaymentAmount = paymentAmount;
        PaymentMethod = paymentMethod;
        ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim();
        CancelReason = string.IsNullOrWhiteSpace(cancelReason) ? null : cancelReason.Trim();
        CancelledByUserId = cancelledByUserId;
        CancelledAt = cancelledAt;
    }

    public override string DocumentTypeCode => "PTN";

    public override decimal CalculateTotalAmount() => PaymentAmount;

    public override void ValidateBusinessInvariants()
    {
        if (CustomerId <= 0)
        {
            throw new BusinessRuleException("Phiếu thu công nợ phải gắn với một khách hàng hợp lệ.");
        }

        if (PaymentAmount <= 0m)
        {
            throw new BusinessRuleException("Số tiền thu công nợ phải lớn hơn 0.");
        }

        if (Status == DocumentStatus.Cancelled && string.IsNullOrWhiteSpace(CancelReason))
        {
            throw new BusinessRuleException("Phiếu thu công nợ đã hủy phải có lý do hủy.");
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
            SummaryNote: $"Thu nợ KH #{CustomerId} ({PaymentMethod})");
    }

    /// <summary>
    /// Hoàn tất phiếu thu công nợ: số tiền thu không được vượt công nợ hiện tại của khách hàng.
    /// </summary>
    public void Complete(decimal currentCustomerDebt, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Hoàn tất thu công nợ");

        if (currentCustomerDebt <= 0m)
        {
            throw new BusinessRuleException("Khách hàng hiện không còn dư nợ để thanh toán.");
        }

        if (PaymentAmount > currentCustomerDebt)
        {
            throw new BusinessRuleException(
                $"Số tiền thu ({PaymentAmount:#,##0} VNĐ) vượt quá công nợ hiện tại ({currentCustomerDebt:#,##0} VNĐ).");
        }

        Status = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy phiếu thu công nợ: cấm hủy 2 lần; phiếu đã Completed chỉ Admin hủy trong vòng 24 giờ.
    /// </summary>
    public void Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason)
    {
        if (actorUserId <= 0)
        {
            throw new ValidationDomainException("Mã người thực hiện hủy phiếu không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy phiếu thu công nợ không được để trống.");
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu thu công nợ {PaymentCode} đã bị hủy trước đó, không thể hủy lần 2.");
        }

        if (Status == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    actorRole,
                    $"Chỉ Admin mới có quyền hủy phiếu thu công nợ đã hoàn tất ({PaymentCode}).");
            }

            if (cancelTime < PaymentDate)
            {
                throw new BusinessRuleException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
            }

            double elapsedHours = (cancelTime - PaymentDate).TotalHours;
            if (elapsedHours > MaxCancelWindowHours)
            {
                throw new BusinessRuleException(
                    $"Phiếu thu {PaymentCode} đã quá thời hạn hủy {MaxCancelWindowHours} giờ ({elapsedHours:0.##}h).");
            }
        }

        Status = DocumentStatus.Cancelled;
        CancelReason = reason.Trim();
        CancelledByUserId = actorUserId;
        CancelledAt = cancelTime;
        MarkUpdated(cancelTime);
    }
}
