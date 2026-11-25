using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Chứng từ Phiếu xuất hủy lô thuốc kế thừa BaseDocument (cây LSP #1), cài đặt BR04.
/// </summary>
public sealed class PhieuXuatHuy : BaseDocument
{
    private readonly List<ChiTietXuatHuy> _chiTiet = new();

    public string MaPhieuXuatHuy => MaChungTu;
    public string LyDoHuy { get; private set; }
    public int? NguoiDuyetId { get; private set; }
    public DateTime? NgayDuyet { get; private set; }
    public IReadOnlyList<ChiTietXuatHuy> ChiTiet => _chiTiet.AsReadOnly();
    public override string DocumentTypeCode => "PXH";

    public PhieuXuatHuy(
        string maPhieuXuatHuy,
        DateTime ngayLap,
        int nguoiLapId,
        string lyDoHuy,
        DocumentStatus trangThai = DocumentStatus.Draft,
        int? nguoiDuyetId = null,
        DateTime? ngayDuyet = null,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maPhieuXuatHuy, ngayLap, nguoiLapId, trangThai, ghiChu, id, createdAt, updatedAt)
    {
        LyDoHuy = ValidateReason(lyDoHuy);
        NguoiDuyetId = nguoiDuyetId;
        NgayDuyet = ngayDuyet;
    }

    public void UpdateReason(string lyDoHuy, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật lý do xuất hủy");
        LyDoHuy = ValidateReason(lyDoHuy);
        MarkUpdated(now);
    }

    public ChiTietXuatHuy AddLineItem(
        int loThuocId,
        int soLuongHuy,
        decimal donGiaVonLichSu,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm lô xuất hủy");

        if (_chiTiet.Any(x => x.LoThuocId == loThuocId))
        {
            throw new BusinessRuleException($"Lô thuốc #{loThuocId} đã có trong phiếu xuất hủy {MaPhieuXuatHuy}.");
        }

        var item = new ChiTietXuatHuy(loThuocId, soLuongHuy, donGiaVonLichSu, Id);
        _chiTiet.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(ChiTietXuatHuy line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.PhieuXuatHuyId != Id)
        {
            line.AssignPhieuXuatHuyId(Id);
        }

        _chiTiet.Add(line);
    }

    public void UpdateLineItem(int loThuocId, int soLuongHuy, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật số lượng xuất hủy");

        var target = _chiTiet.FirstOrDefault(x => x.LoThuocId == loThuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy lô #{loThuocId} trong phiếu xuất hủy {MaPhieuXuatHuy}.");

        target.UpdateQuantity(soLuongHuy, now);
        MarkUpdated(now);
    }

    public void RemoveLineItem(int loThuocId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa dòng xuất hủy");

        var target = _chiTiet.FirstOrDefault(x => x.LoThuocId == loThuocId)
            ?? throw new ValidationDomainException($"Không tìm thấy lô #{loThuocId} để xóa khỏi phiếu {MaPhieuXuatHuy}.");

        _chiTiet.Remove(target);
        MarkUpdated(now);
    }

    /// <summary>
    /// Duyệt phiếu xuất hủy (BR04): chỉ duyệt từ Draft và ghi nhận người duyệt (Admin).
    /// </summary>
    public void Approve(int nguoiDuyetId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "duyệt xuất hủy");

        if (nguoiDuyetId <= 0)
        {
            throw new ValidationDomainException("Mã người duyệt xuất hủy phải lớn hơn 0.");
        }

        ValidateBusinessInvariants();

        NguoiDuyetId = nguoiDuyetId;
        NgayDuyet = now ?? DateTime.Now;
        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now);
    }

    public void Cancel(string? reason = null, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "hủy phiếu xuất hủy");

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var note = $"Hủy phiếu: {reason.Trim()}";
            UpdateNote(string.IsNullOrWhiteSpace(GhiChu) ? note : $"{GhiChu} | {note}", now);
        }

        TrangThai = DocumentStatus.Cancelled;
        MarkUpdated(now);
    }

    public override decimal CalculateTotalAmount()
    {
        decimal total = 0m;
        foreach (var item in _chiTiet)
        {
            total += item.GiaTriThietHai;
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (string.IsNullOrWhiteSpace(LyDoHuy))
        {
            throw new ValidationDomainException("Lý do xuất hủy không được để trống.");
        }

        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu xuất hủy {MaPhieuXuatHuy} phải có ít nhất một lô thuốc.");
        }
    }

    public override DocumentLedgerSummary GetLedgerSummary()
    {
        return new DocumentLedgerSummary(
            DocumentTypeCode,
            MaChungTu,
            NgayLap,
            TrangThai,
            CalculateTotalAmount(),
            _chiTiet.Count,
            $"Xuất hủy: {LyDoHuy}");
    }

    private static string ValidateReason(string lyDoHuy)
    {
        if (string.IsNullOrWhiteSpace(lyDoHuy))
        {
            throw new ValidationDomainException("Lý do xuất hủy không được để trống.");
        }

        return lyDoHuy.Trim();
    }
}
