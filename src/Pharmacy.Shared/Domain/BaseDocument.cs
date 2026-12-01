using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Bản ghi tóm tắt phục vụ kiểm toán đa hình chứng từ xuyên phân hệ (Cross-Module LSP).
/// </summary>
public sealed record DocumentLedgerSummary(
    string DocumentTypeCode,
    string DocumentCode,
    DateTime DocumentDate,
    DocumentStatus Status,
    decimal TotalAmount,
    int LineCount,
    string SummaryNote);

/// <summary>
/// Lớp cha trừu tượng dùng chung cho mọi chứng từ (Phiếu nhập, Xuất hủy, Phiếu trả nợ NCC [SupplierDebtPayment / PCN], Đơn thuốc, Hóa đơn, Đổi trả).
/// Bảo đảm Liskov Substitution Principle xuyên phân hệ TV1 ↔ TV2.
/// </summary>
public abstract class BaseDocument : BaseEntity
{
    public string DocumentCode { get; protected set; }
    public DateTime DocumentDate { get; protected set; }
    public int CreatedByUserId { get; protected set; }
    public DocumentStatus Status { get; protected set; }
    public string? Notes { get; protected set; }

    protected BaseDocument(
        string documentCode,
        DateTime documentDate,
        int createdByUserId,
        DocumentStatus status = DocumentStatus.Draft,
        string? notes = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(documentCode))
        {
            throw new ValidationDomainException("Mã chứng từ không được để trống.");
        }

        if (documentDate == default)
        {
            throw new ValidationDomainException("Ngày lập chứng từ không hợp lệ.");
        }

        if (createdByUserId <= 0)
        {
            throw new ValidationDomainException("Người lập chứng từ phải lớn hơn 0.");
        }

        DocumentCode = documentCode.Trim();
        DocumentDate = documentDate;
        CreatedByUserId = createdByUserId;
        Status = status;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    /// <summary>
    /// Kiểm tra tiền điều kiện chuyển trạng thái chứng từ (State Guard).
    /// </summary>
    protected void EnsureStatus(DocumentStatus expected, string actionName)
    {
        if (Status != expected)
        {
            throw new InvalidStateTransitionException(
                Status.ToString(),
                actionName,
                $"Không thể thực hiện '{actionName}' khi chứng từ {DocumentCode} đang ở trạng thái {Status} (yêu cầu {expected}).");
        }
    }

    public void UpdateNote(string? notes, DateTime? now = null)
    {
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        MarkUpdated(now);
    }

    public abstract string DocumentTypeCode { get; }
    public abstract decimal CalculateTotalAmount();
    public abstract void ValidateBusinessInvariants();
    public abstract DocumentLedgerSummary GetLedgerSummary();
}
