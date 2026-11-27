using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Phiếu thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Kế thừa BaseDocument tham gia Cross-Module LSP (DocumentAuditEngine).
/// </summary>
public sealed class PhieuThanhToanCongNo : BaseDocument
{
    public const int MaxCancelWindowHours = 24;

    public string MaPhieuChi => MaChungTu;
    public DateTime NgayThanhToan => NgayLap;
    public int NhaCungCapId { get; private set; }
    public decimal SoTienThanhToan { get; private set; }
    public PaymentMethod PhuongThucThanhToan { get; private set; }
    public string? SoThamChieu { get; private set; }
    public string? LyDoHuy { get; private set; }
    public int? NguoiHuyId { get; private set; }
    public DateTime? NgayHuy { get; private set; }

    public PhieuThanhToanCongNo(
        string maPhieuChi,
        DateTime ngayThanhToan,
        int nhaCungCapId,
        int nguoiLapId,
        decimal soTienThanhToan,
        PaymentMethod phuongThucThanhToan = PaymentMethod.BankTransfer,
        string? soThamChieu = null,
        DocumentStatus trangThai = DocumentStatus.Draft,
        string? lyDoHuy = null,
        int? nguoiHuyId = null,
        DateTime? ngayHuy = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maPhieuChi, ngayThanhToan, nguoiLapId, trangThai, ghiChu, id, createdAt, updatedAt)
    {
        if (nhaCungCapId <= 0)
        {
            throw new ValidationDomainException("Mã nhà cung cấp thanh toán công nợ phải lớn hơn 0.");
        }

        if (soTienThanhToan <= 0m)
        {
            throw new ValidationDomainException("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), phuongThucThanhToan))
        {
            throw new ValidationDomainException($"Phương thức thanh toán '{phuongThucThanhToan}' không hợp lệ.");
        }

        if (ngayHuy.HasValue && ngayHuy.Value < ngayThanhToan)
        {
            throw new ValidationDomainException("Thời điểm hủy phiếu chi không được nhỏ hơn ngày thanh toán.");
        }

        NhaCungCapId = nhaCungCapId;
        SoTienThanhToan = soTienThanhToan;
        PhuongThucThanhToan = phuongThucThanhToan;
        SoThamChieu = string.IsNullOrWhiteSpace(soThamChieu) ? null : soThamChieu.Trim();
        LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? null : lyDoHuy.Trim();
        NguoiHuyId = nguoiHuyId;
        NgayHuy = ngayHuy;
    }

    public override string DocumentTypeCode => "PCN";

    public override decimal CalculateTotalAmount() => SoTienThanhToan;

    public override void ValidateBusinessInvariants()
    {
        if (NhaCungCapId <= 0)
        {
            throw new BusinessRuleException("Phiếu thanh toán công nợ phải gắn với một nhà cung cấp hợp lệ.");
        }

        if (SoTienThanhToan <= 0m)
        {
            throw new BusinessRuleException("Số tiền thanh toán công nợ phải lớn hơn 0 (BR13).");
        }

        if (TrangThai == DocumentStatus.Cancelled && string.IsNullOrWhiteSpace(LyDoHuy))
        {
            throw new BusinessRuleException("Phiếu thanh toán công nợ đã hủy phải có lý do hủy.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode: DocumentTypeCode,
            MaChungTu: MaPhieuChi,
            NgayLap: NgayThanhToan,
            TrangThai: TrangThai,
            TotalAmount: SoTienThanhToan,
            LineCount: 1,
            SummaryNote: $"Chi nợ NCC #{NhaCungCapId} ({PhuongThucThanhToan})");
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

        if (SoTienThanhToan > currentSupplierDebt)
        {
            throw new BusinessRuleException(
                $"Số tiền thanh toán ({SoTienThanhToan:#,##0} VNĐ) vượt quá công nợ hiện tại ({currentSupplierDebt:#,##0} VNĐ) (BR13).");
        }

        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ (BR13): cấm hủy 2 lần; phiếu đã Completed chỉ Admin hủy trong vòng 24 giờ.
    /// </summary>
    public void Cancel(UserRole actorRole, int actorUserId, DateTime cancelTime, string reason)
    {
        if (actorUserId <= 0)
        {
            throw new ValidationDomainException("Mã người thực hiện hủy phiếu không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy phiếu thanh toán công nợ không được để trống.");
        }

        if (TrangThai == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu chi công nợ {MaPhieuChi} đã bị hủy trước đó, không thể hủy lần 2.");
        }

        if (TrangThai == DocumentStatus.Completed)
        {
            if (actorRole != UserRole.Admin)
            {
                throw new UnauthorizedAccessDomainException(
                    [UserRole.Admin],
                    actorRole,
                    $"Chỉ Admin mới có quyền hủy phiếu thanh toán công nợ đã hoàn tất ({MaPhieuChi}) (BR13).");
            }

            if (cancelTime < NgayThanhToan)
            {
                throw new BusinessRuleException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu.");
            }

            double elapsedHours = (cancelTime - NgayThanhToan).TotalHours;
            if (elapsedHours > MaxCancelWindowHours)
            {
                throw new BusinessRuleException(
                    $"Phiếu chi {MaPhieuChi} đã quá thời hạn hủy {MaxCancelWindowHours} giờ ({elapsedHours:0.##}h) (BR13).");
            }
        }

        TrangThai = DocumentStatus.Cancelled;
        LyDoHuy = reason.Trim();
        NguoiHuyId = actorUserId;
        NgayHuy = cancelTime;
        MarkUpdated(cancelTime);
    }
}
