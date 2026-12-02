using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Thực thể Ca làm việc thu ngân tại quầy POS (Quản lý Mở ca, Đối soát két tiền và Giao ca).
/// Toàn nhà thuốc chỉ có tối đa 1 ca trạng thái Open tại một thời điểm.
/// </summary>
public sealed class WorkShift : BaseEntity
{
    public string ShiftCode { get; private set; }
    public int OpenedByUserId { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public decimal OpeningCash { get; private set; }
    public int? ClosedByUserId { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public decimal? ExpectedCash { get; private set; }
    public decimal? ActualClosingCash { get; private set; }
    public decimal? CashVariance { get; private set; }
    public WorkShiftStatus Status { get; private set; }
    public string? OpenNotes { get; private set; }
    public string? CloseNotes { get; private set; }

    public WorkShift(
        string shiftCode,
        int openedByUserId,
        DateTime openedAt,
        decimal openingCash = 0m,
        WorkShiftStatus status = WorkShiftStatus.Open,
        int? closedByUserId = null,
        DateTime? closedAt = null,
        decimal? expectedCash = null,
        decimal? actualClosingCash = null,
        decimal? cashVariance = null,
        string? openNotes = null,
        string? closeNotes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(shiftCode))
        {
            throw new ValidationDomainException("Mã ca làm việc không được để trống.");
        }

        if (openedByUserId <= 0)
        {
            throw new ValidationDomainException("Mã nhân viên mở ca phải lớn hơn 0.");
        }

        if (openingCash < 0m)
        {
            throw new ValidationDomainException("Tiền mặt đầu ca không được âm.");
        }

        if (!Enum.IsDefined(typeof(WorkShiftStatus), status))
        {
            throw new ValidationDomainException($"Trạng thái ca làm việc '{status}' không hợp lệ.");
        }

        if (closedByUserId.HasValue && closedByUserId.Value <= 0)
        {
            throw new ValidationDomainException("Mã nhân viên đóng ca phải lớn hơn 0.");
        }

        if (closedAt.HasValue && closedAt.Value < openedAt)
        {
            throw new ValidationDomainException("Thời điểm đóng ca không được trước thời điểm mở ca.");
        }

        if (actualClosingCash.HasValue && actualClosingCash.Value < 0m)
        {
            throw new ValidationDomainException("Tiền mặt thực kiểm cuối ca không được âm.");
        }

        ShiftCode = shiftCode.Trim();
        OpenedByUserId = openedByUserId;
        OpenedAt = openedAt;
        OpeningCash = openingCash;
        Status = status;
        ClosedByUserId = closedByUserId;
        ClosedAt = closedAt;
        ExpectedCash = expectedCash;
        ActualClosingCash = actualClosingCash;
        CashVariance = cashVariance;
        OpenNotes = string.IsNullOrWhiteSpace(openNotes) ? null : openNotes.Trim();
        CloseNotes = string.IsNullOrWhiteSpace(closeNotes) ? null : closeNotes.Trim();
    }

    public void Close(
        int closedByUserId,
        DateTime closedAt,
        decimal expectedCash,
        decimal actualClosingCash,
        string? closeNotes = null)
    {
        if (Status != WorkShiftStatus.Open)
        {
            throw new BusinessRuleException("Chỉ có thể đóng ca làm việc đang ở trạng thái Mở.");
        }

        if (closedByUserId <= 0)
        {
            throw new ValidationDomainException("Mã nhân viên đóng ca phải lớn hơn 0.");
        }

        if (closedAt < OpenedAt)
        {
            throw new ValidationDomainException("Thời điểm đóng ca không được trước thời điểm mở ca.");
        }

        if (actualClosingCash < 0m)
        {
            throw new ValidationDomainException("Tiền mặt thực kiểm cuối ca không được âm.");
        }

        ClosedByUserId = closedByUserId;
        ClosedAt = closedAt;
        ExpectedCash = expectedCash;
        ActualClosingCash = actualClosingCash;
        CashVariance = actualClosingCash - expectedCash;
        CloseNotes = string.IsNullOrWhiteSpace(closeNotes) ? null : closeNotes.Trim();

        if (CashVariance != 0m && string.IsNullOrWhiteSpace(CloseNotes))
        {
            throw new ValidationDomainException(
                "Vui lòng nhập lý do giải trình khi tiền mặt thực tế chênh lệch so với tiền lý thuyết.");
        }

        Status = WorkShiftStatus.Closed;
        MarkUpdated(closedAt);
    }
}
