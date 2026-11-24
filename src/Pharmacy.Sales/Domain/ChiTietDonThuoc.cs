using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết thuốc kê đơn trong Đơn thuốc bác sĩ (bảng n-n #3: DonThuoc &lt;-&gt; Thuoc).
/// Đóng gói bất biến với private set, không phụ thuộc SQL/UI.
/// </summary>
public sealed class ChiTietDonThuoc : BaseEntity
{
    public int DonThuocId { get; private set; }
    public int ThuocId { get; private set; }
    public int SoLuongKe { get; private set; }
    public string LieuDung { get; private set; }
    public string? GhiChuCachDung { get; private set; }

    public ChiTietDonThuoc(
        int donThuocId,
        int thuocId,
        int soLuongKe,
        string lieuDung,
        string? ghiChuCachDung = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (donThuocId < 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc không được âm.");
        }

        if (thuocId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc kê đơn phải lớn hơn 0.");
        }

        DonThuocId = donThuocId;
        ThuocId = thuocId;
        SoLuongKe = ValidateQuantity(soLuongKe);
        LieuDung = ValidateDosage(lieuDung);
        GhiChuCachDung = NormalizeUsageNote(ghiChuCachDung);
    }

    public void UpdatePrescriptionLine(
        int soLuongKe,
        string lieuDung,
        string? ghiChuCachDung = null,
        DateTime? now = null)
    {
        SoLuongKe = ValidateQuantity(soLuongKe);
        LieuDung = ValidateDosage(lieuDung);
        GhiChuCachDung = NormalizeUsageNote(ghiChuCachDung);
        MarkUpdated(now);
    }

    public void AttachToPrescription(int donThuocId)
    {
        if (donThuocId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (DonThuocId > 0 && DonThuocId != donThuocId)
        {
            throw new BusinessRuleException($"Dòng chi tiết đã thuộc đơn thuốc #{DonThuocId}, không thể chuyển sang #{donThuocId}.");
        }

        DonThuocId = donThuocId;
    }

    public bool CanDispenseQuantity(int requestedQuantity)
    {
        return requestedQuantity > 0 && requestedQuantity <= SoLuongKe;
    }

    private static int ValidateQuantity(int soLuongKe)
    {
        if (soLuongKe <= 0)
        {
            throw new ValidationDomainException("Số lượng thuốc kê trên đơn phải lớn hơn 0.");
        }

        return soLuongKe;
    }

    private static string ValidateDosage(string lieuDung)
    {
        if (string.IsNullOrWhiteSpace(lieuDung))
        {
            throw new ValidationDomainException("Liều dùng thuốc kê đơn không được để trống.");
        }

        string trimmed = lieuDung.Trim();
        if (trimmed.Length > 200)
        {
            throw new ValidationDomainException("Liều dùng không được vượt quá 200 ký tự.");
        }

        return trimmed;
    }

    private static string? NormalizeUsageNote(string? ghiChuCachDung)
    {
        if (string.IsNullOrWhiteSpace(ghiChuCachDung))
        {
            return null;
        }

        string trimmed = ghiChuCachDung.Trim();
        if (trimmed.Length > 300)
        {
            throw new ValidationDomainException("Ghi chú cách dùng không được vượt quá 300 ký tự.");
        }

        return trimmed;
    }
}
