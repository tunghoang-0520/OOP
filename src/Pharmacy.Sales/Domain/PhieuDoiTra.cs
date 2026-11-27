using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Hình thức giao dịch đổi/trả thuốc (BFD 4.3, BR15).
/// </summary>
public enum ReturnExchangeType : byte
{
    TraHang = 1,
    DoiHang = 2
}

/// <summary>
/// Rich Domain Entity đại diện Phiếu Đổi Trả Thuốc (BFD 4.3, BR15).
/// Kế thừa BaseDocument để tham gia đa hình xuyên phân hệ qua DocumentAuditEngine (Cross-Module LSP, 0 cast).
/// Đóng gói chặt chẽ (0 public set mutable, danh sách chi tiết trả về IReadOnlyList&lt;ChiTietDoiTra&gt;).
/// </summary>
public sealed class PhieuDoiTra : BaseDocument
{
    public const int MaxReturnWindowDays = 7;
    public const int MaxCancelWindowHours = 24;

    private readonly List<ChiTietDoiTra> _chiTiet = [];

    public string MaPhieuDoiTra => MaChungTu;
    public int HoaDonGocId { get; private set; }
    public int? KhachHangId { get; private set; }
    public ReturnExchangeType LoaiGiaoDich { get; private set; }
    public string LyDo { get; private set; }
    public decimal TongTienHoan { get; private set; }
    public IReadOnlyList<ChiTietDoiTra> ChiTiet => _chiTiet.AsReadOnly();

    public override string DocumentTypeCode => "RETURN_EXCHANGE";

    public PhieuDoiTra(
        string maPhieuDoiTra,
        int hoaDonGocId,
        DateTime ngayLap,
        int nguoiLapId,
        ReturnExchangeType loaiGiaoDich,
        string lyDo,
        int? khachHangId = null,
        decimal tongTienHoan = 0m,
        DocumentStatus trangThai = DocumentStatus.Draft,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maPhieuDoiTra, ngayLap, nguoiLapId, trangThai, ghiChu, id, createdAt, updatedAt)
    {
        if (hoaDonGocId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gốc cần đổi trả phải lớn hơn 0.");
        }

        if (khachHangId.HasValue && khachHangId.Value <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng trên phiếu đổi trả không hợp lệ.");
        }

        if (!Enum.IsDefined(loaiGiaoDich))
        {
            throw new ValidationDomainException("Loại giao dịch đổi trả không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new ValidationDomainException("Lý do đổi trả thuốc không được để trống (BR15).");
        }

        if (tongTienHoan < 0m)
        {
            throw new ValidationDomainException("Tổng tiền hoàn đổi trả không được âm.");
        }

        HoaDonGocId = hoaDonGocId;
        KhachHangId = khachHangId;
        LoaiGiaoDich = loaiGiaoDich;
        LyDo = lyDo.Trim();
        TongTienHoan = tongTienHoan;
    }

    public ChiTietDoiTra AddLineItem(
        int thuocId,
        int loThuocId,
        int soLuongTra,
        decimal donGiaHoanLichSu,
        bool coHoanKho = true,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Thêm dòng thuốc đổi trả");

        if (_chiTiet.Any(x => x.LoThuocId == loThuocId))
        {
            throw new BusinessRuleException(
                $"Lô thuốc #{loThuocId} đã tồn tại trong phiếu đổi trả {MaPhieuDoiTra}. Vui lòng gộp số lượng trên một dòng.");
        }

        var line = new ChiTietDoiTra(
            thuocId: thuocId,
            loThuocId: loThuocId,
            soLuongTra: soLuongTra,
            donGiaHoanLichSu: donGiaHoanLichSu,
            coHoanKho: coHoanKho,
            phieuDoiTraId: Id);

        _chiTiet.Add(line);
        RecalculateTotal();
        MarkUpdated(now);
        return line;
    }

    public void LoadExistingLineItem(ChiTietDoiTra item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_chiTiet.Any(x => x.LoThuocId == item.LoThuocId))
        {
            return;
        }

        _chiTiet.Add(item);
        if (TongTienHoan == 0m)
        {
            RecalculateTotal();
        }
    }

    /// <summary>
    /// BR15: Kiểm tra thời hạn đổi trả hợp lệ trong vòng &lt;= 7 ngày kể từ ngày lập hóa đơn gốc.
    /// </summary>
    public void EnsureWithinReturnWindow(DateTime originalInvoiceDate)
    {
        if (NgayLap.Date < originalInvoiceDate.Date)
        {
            throw new BusinessRuleException(
                $"Ngày lập phiếu đổi trả ({NgayLap:dd/MM/yyyy}) không được trước ngày lập hóa đơn gốc ({originalInvoiceDate:dd/MM/yyyy}) (BR15).");
        }

        int elapsedDays = (NgayLap.Date - originalInvoiceDate.Date).Days;
        if (elapsedDays > MaxReturnWindowDays)
        {
            throw new BusinessRuleException(
                $"Hóa đơn gốc lập ngày {originalInvoiceDate:dd/MM/yyyy} đã quá hạn đổi trả {MaxReturnWindowDays} ngày (đã qua {elapsedDays} ngày) (BR15).");
        }
    }

    public void Complete(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "Hoàn tất phiếu đổi trả");
        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu đổi trả {MaPhieuDoiTra} phải có ít nhất một dòng thuốc trước khi hoàn tất (BR15).");
        }

        RecalculateTotal();
        ValidateBusinessInvariants();
        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now ?? NgayLap);
    }

    /// <summary>
    /// BR15: Chỉ Admin được hủy phiếu đổi trả đã Completed trong vòng 24 giờ kể từ lúc lập.
    /// </summary>
    public void Cancel(UserRole actorRole, DateTime cancelTime, string reason)
    {
        if (actorRole != UserRole.Admin)
        {
            throw new UnauthorizedAccessDomainException(
                [UserRole.Admin],
                actorRole,
                "Chỉ quản trị viên (Admin) mới có quyền hủy phiếu đổi trả (BR15).");
        }

        if (TrangThai == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu đổi trả {MaPhieuDoiTra} đã ở trạng thái Cancelled, không thể hủy lặp lại.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Bắt buộc nhập lý do khi hủy phiếu đổi trả.");
        }

        if (TrangThai == DocumentStatus.Completed)
        {
            double elapsedHours = (cancelTime - NgayLap).TotalHours;
            if (elapsedHours < 0d)
            {
                throw new ValidationDomainException("Thời điểm hủy không được sớm hơn thời điểm lập phiếu đổi trả.");
            }

            if (elapsedHours > MaxCancelWindowHours)
            {
                throw new BusinessRuleException(
                    $"Không thể hủy phiếu đổi trả {MaPhieuDoiTra} do đã vượt quá giới hạn {MaxCancelWindowHours} giờ (BR15).");
            }
        }

        TrangThai = DocumentStatus.Cancelled;
        string cancelNote = $"[HỦY {cancelTime:dd/MM/yyyy HH:mm}] {reason.Trim()}";
        GhiChu = string.IsNullOrWhiteSpace(GhiChu) ? cancelNote : $"{GhiChu} | {cancelNote}";
        MarkUpdated(cancelTime);
    }

    public override decimal CalculateTotalAmount()
    {
        return TongTienHoan;
    }

    public override void ValidateBusinessInvariants()
    {
        if (HoaDonGocId <= 0)
        {
            throw new ValidationDomainException($"Phiếu đổi trả {MaPhieuDoiTra} thiếu tham chiếu hóa đơn gốc.");
        }

        if (string.IsNullOrWhiteSpace(LyDo))
        {
            throw new ValidationDomainException($"Phiếu đổi trả {MaPhieuDoiTra} thiếu lý do đổi trả.");
        }

        if (TongTienHoan < 0m)
        {
            throw new ValidationDomainException($"Tổng tiền hoàn của phiếu đổi trả {MaPhieuDoiTra} không được âm.");
        }

        if (TrangThai == DocumentStatus.Completed && _chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu đổi trả {MaPhieuDoiTra} ở trạng thái Completed phải có chi tiết thuốc.");
        }

        if (_chiTiet.Count > 0)
        {
            decimal expected = _chiTiet.Sum(x => x.ThanhTienHoan);
            if (TongTienHoan != expected)
            {
                throw new BusinessRuleException(
                    $"Bất biến tài chính vi phạm trên phiếu đổi trả {MaPhieuDoiTra}: TongTienHoan ({TongTienHoan:N0}) != tổng chi tiết ({expected:N0}).");
            }
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        string typeLabel = LoaiGiaoDich == ReturnExchangeType.TraHang ? "Trả hàng" : "Đổi hàng";
        return new DocumentLedgerSummary(
            DocumentTypeCode: DocumentTypeCode,
            MaChungTu: MaChungTu,
            NgayLap: NgayLap,
            TrangThai: TrangThai,
            TotalAmount: CalculateTotalAmount(),
            LineCount: _chiTiet.Count,
            SummaryNote: $"{typeLabel} từ HĐ #{HoaDonGocId} | {LyDo}");
    }

    private void RecalculateTotal()
    {
        TongTienHoan = _chiTiet.Sum(x => x.ThanhTienHoan);
    }
}
