using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Chứng từ Phiếu nhập kho kế thừa BaseDocument (cây LSP #1), cài đặt BR01 &amp; BR02.
/// </summary>
public sealed class PhieuNhap : BaseDocument
{
    private readonly List<ChiTietPhieuNhap> _chiTiet = new();

    public int NhaCungCapId { get; private set; }
    public string MaPhieuNhap => MaChungTu;
    public IReadOnlyList<ChiTietPhieuNhap> ChiTiet => _chiTiet.AsReadOnly();
    public override string DocumentTypeCode => "PN";

    public PhieuNhap(
        string maPhieuNhap,
        DateTime ngayLap,
        int nhaCungCapId,
        int nguoiLapId,
        DocumentStatus trangThai = DocumentStatus.Draft,
        string? ghiChu = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maPhieuNhap, ngayLap, nguoiLapId, trangThai, ghiChu, id, createdAt, updatedAt)
    {
        if (nhaCungCapId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        NhaCungCapId = nhaCungCapId;
    }

    public void ChangeSupplier(int nhaCungCapId, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "đổi nhà cung cấp");

        if (nhaCungCapId <= 0)
        {
            throw new ValidationDomainException("Nhà cung cấp của phiếu nhập phải lớn hơn 0.");
        }

        NhaCungCapId = nhaCungCapId;
        MarkUpdated(now);
    }

    public ChiTietPhieuNhap AddLineItem(
        int thuocId,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "thêm chi tiết phiếu nhập");

        var item = new ChiTietPhieuNhap(thuocId, soLo, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, Id);
        item.ValidateShelfLifeForImport(NgayLap);

        if (_chiTiet.Any(x => x.ThuocId == item.ThuocId && string.Equals(x.SoLo, item.SoLo, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Thuốc #{item.ThuocId} với số lô '{item.SoLo}' đã tồn tại trong phiếu nhập {MaPhieuNhap}.");
        }

        _chiTiet.Add(item);
        MarkUpdated(now);
        return item;
    }

    public void AddRehydratedLineItem(ChiTietPhieuNhap line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Id > 0 && line.PhieuNhapId != Id)
        {
            line.AssignPhieuNhapId(Id);
        }

        _chiTiet.Add(line);
    }

    public void UpdateLineItem(
        int thuocId,
        string currentSoLo,
        string newSoLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuong,
        decimal donGiaNhap,
        DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "cập nhật chi tiết phiếu nhập");

        var target = _chiTiet.FirstOrDefault(x =>
            x.ThuocId == thuocId && string.Equals(x.SoLo, currentSoLo?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationDomainException($"Không tìm thấy dòng thuốc #{thuocId} lô '{currentSoLo}' trong phiếu {MaPhieuNhap}.");

        var normalizedNewSoLo = string.IsNullOrWhiteSpace(newSoLo) ? string.Empty : newSoLo.Trim();
        bool duplicate = _chiTiet.Any(x =>
            !ReferenceEquals(x, target)
            && x.ThuocId == thuocId
            && string.Equals(x.SoLo, normalizedNewSoLo, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            throw new BusinessRuleException($"Số lô '{normalizedNewSoLo}' của thuốc #{thuocId} bị trùng trong phiếu nhập.");
        }

        target.UpdateLine(newSoLo, ngaySanXuat, hanSuDung, soLuong, donGiaNhap, now);
        target.ValidateShelfLifeForImport(NgayLap);
        MarkUpdated(now);
    }

    public void RemoveLineItem(int thuocId, string soLo, DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "xóa chi tiết phiếu nhập");

        var target = _chiTiet.FirstOrDefault(x =>
            x.ThuocId == thuocId && string.Equals(x.SoLo, soLo?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationDomainException($"Không tìm thấy dòng thuốc #{thuocId} lô '{soLo}' để xóa.");

        _chiTiet.Remove(target);
        MarkUpdated(now);
    }

    /// <summary>
    /// Duyệt phiếu nhập kho (BR02): chuyển Draft -> Completed và sinh danh sách Lô thuốc mới.
    /// </summary>
    public IReadOnlyList<LoThuoc> Approve(DateTime? now = null)
    {
        EnsureStatus(DocumentStatus.Draft, "duyệt nhập kho");
        ValidateBusinessInvariants();

        TrangThai = DocumentStatus.Completed;
        MarkUpdated(now);

        var batches = new List<LoThuoc>(_chiTiet.Count);
        foreach (var line in _chiTiet)
        {
            batches.Add(new LoThuoc(
                thuocId: line.ThuocId,
                phieuNhapId: Id,
                soLo: line.SoLo,
                ngaySanXuat: line.NgaySanXuat,
                hanSuDung: line.HanSuDung,
                soLuongNhapBanDau: line.SoLuong,
                soLuongTon: line.SoLuong,
                giaNhapLichSu: line.DonGiaNhap,
                trangThai: BatchStatus.Active,
                createdAt: now));
        }

        return batches.AsReadOnly();
    }

    /// <summary>
    /// Hủy phiếu nhập (BR02): cho phép hủy Draft hoặc Completed khi lô chưa từng xuất bán/hủy.
    /// </summary>
    public void Cancel(bool hasUsedBatches, string? reason = null, DateTime? now = null)
    {
        if (TrangThai == DocumentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException(
                TrangThai.ToString(),
                DocumentStatus.Cancelled.ToString(),
                $"Phiếu nhập {MaPhieuNhap} đã bị hủy trước đó.");
        }

        if (TrangThai == DocumentStatus.Completed && hasUsedBatches)
        {
            throw new BusinessRuleException(
                $"Không thể hủy phiếu nhập {MaPhieuNhap} vì đã có lô thuốc phát sinh xuất bán hoặc xuất hủy (BR02).");
        }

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
            total += item.ThanhTien;
        }

        return total;
    }

    public override void ValidateBusinessInvariants()
    {
        if (NhaCungCapId <= 0)
        {
            throw new ValidationDomainException("Phiếu nhập chưa chọn nhà cung cấp hợp lệ.");
        }

        if (_chiTiet.Count == 0)
        {
            throw new BusinessRuleException($"Phiếu nhập {MaPhieuNhap} phải có ít nhất một dòng thuốc chi tiết.");
        }

        foreach (var line in _chiTiet)
        {
            line.ValidateShelfLifeForImport(NgayLap);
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
            $"Phiếu nhập NCC #{NhaCungCapId}");
    }
}
