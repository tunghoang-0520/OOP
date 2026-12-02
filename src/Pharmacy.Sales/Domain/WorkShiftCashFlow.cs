using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

public enum CashFlowType
{
    CashIn = 1,
    CashOut = 2
}

/// <summary>
/// Phiếu thu/chi tiền mặt nội bộ phát sinh trong ca trực (nộp thêm tiền lẻ hoặc chi lặt vặt tại quầy).
/// </summary>
public sealed class WorkShiftCashFlow : BaseEntity
{
    public int WorkShiftId { get; private set; }
    public CashFlowType FlowType { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; }
    public int CreatedByUserId { get; private set; }

    public WorkShiftCashFlow(
        int workShiftId,
        CashFlowType flowType,
        decimal amount,
        string reason,
        int createdByUserId,
        int id = 0,
        DateTime? createdAt = null)
        : base(id, createdAt, null)
    {
        if (workShiftId <= 0)
        {
            throw new ValidationDomainException("Mã ca làm việc phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(CashFlowType), flowType))
        {
            throw new ValidationDomainException("Loại phiếu thu/chi không hợp lệ.");
        }

        if (amount <= 0m)
        {
            throw new ValidationDomainException("Số tiền thu/chi phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Vui lòng nhập lý do thu/chi nội bộ.");
        }

        if (createdByUserId <= 0)
        {
            throw new ValidationDomainException("Mã nhân viên lập phiếu phải lớn hơn 0.");
        }

        WorkShiftId = workShiftId;
        FlowType = flowType;
        Amount = amount;
        Reason = reason.Trim();
        CreatedByUserId = createdByUserId;
    }
}
