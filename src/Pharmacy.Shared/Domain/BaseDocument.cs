using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Bản ghi tóm tắt phục vụ kiểm toán đa hình chứng từ xuyên phân hệ (Cross-Module LSP).
/// </summary>
public sealed record DocumentLedgerSummary(
    string DocumentTypeCode,
    string MaChungTu,
    DateTime NgayLap,
    DocumentStatus TrangThai,
    decimal TotalAmount,
    int LineCount,
    string SummaryNote);

/// <summary>
/// Lớp cha trừu tượng dùng chung cho mọi chứng từ (Phiếu nhập, Xuất hủy, Đơn thuốc, Hóa đơn).
/// Bảo đảm Liskov Substitution Principle xuyên phân hệ TV1 ↔ TV2.
/// </summary>
public abstract class BaseDocument : BaseEntity
{
    public string MaChungTu { get; protected set; }
    public DateTime NgayLap { get; protected set; }
    public int NguoiLapId { get; protected set; }
    public DocumentStatus TrangThai { get; protected set; }
    public string? GhiChu { get; protected set; }

    protected BaseDocument(
        string maChungTu,
        DateTime ngayLap,
        int nguoiLapId,
        DocumentStatus trangThai = DocumentStatus.Draft,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(maChungTu))
        {
            throw new ValidationDomainException("Mã chứng từ không được để trống.");
        }

        if (ngayLap == default)
        {
            throw new ValidationDomainException("Ngày lập chứng từ không hợp lệ.");
        }

        if (nguoiLapId <= 0)
        {
            throw new ValidationDomainException("Người lập chứng từ phải lớn hơn 0.");
        }

        MaChungTu = maChungTu.Trim();
        NgayLap = ngayLap;
        NguoiLapId = nguoiLapId;
        TrangThai = trangThai;
        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
    }

    /// <summary>
    /// Kiểm tra tiền điều kiện chuyển trạng thái chứng từ (State Guard).
    /// </summary>
    protected void EnsureStatus(DocumentStatus expected, string actionName)
    {
        if (TrangThai != expected)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                actionName,
                $"Không thể thực hiện '{actionName}' khi chứng từ {MaChungTu} đang ở trạng thái {TrangThai} (yêu cầu {expected}).");
        }
    }

    public void UpdateNote(string? ghiChu, DateTime? now = null)
    {
        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        MarkUpdated(now);
    }

    public abstract string DocumentTypeCode { get; }
    public abstract decimal CalculateTotalAmount();
    public abstract void ValidateBusinessInvariants();
    public abstract DocumentLedgerSummary GetLedgerSummary();
}
