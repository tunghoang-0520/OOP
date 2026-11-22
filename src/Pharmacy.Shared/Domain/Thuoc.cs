using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Thực thể Thuốc dùng chung giữa phân hệ Kho (TV1) và Bán thuốc (TV2).
/// </summary>
public sealed class Thuoc : BaseEntity
{
    public string MaThuoc { get; private set; }
    public string TenThuoc { get; private set; }
    public int NhomThuocId { get; private set; }
    public string HoatChat { get; private set; }
    public string DonViTinh { get; private set; }
    public decimal GiaBanNiemYet { get; private set; }
    public int DinhMucTonToiThieu { get; private set; }
    public bool IsPrescriptionOnly { get; private set; }
    public bool IsActive { get; private set; }

    public Thuoc(
        string maThuoc,
        string tenThuoc,
        int nhomThuocId,
        string hoatChat,
        string donViTinh,
        decimal giaBanNiemYet,
        int dinhMucTonToiThieu,
        bool isPrescriptionOnly,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        MaThuoc = RequireText(maThuoc, "Mã thuốc");
        TenThuoc = RequireText(tenThuoc, "Tên thuốc");
        NhomThuocId = ValidateGroupId(nhomThuocId);
        HoatChat = RequireText(hoatChat, "Hoạt chất");
        DonViTinh = RequireText(donViTinh, "Đơn vị tính");
        GiaBanNiemYet = ValidatePrice(giaBanNiemYet);
        DinhMucTonToiThieu = ValidateThreshold(dinhMucTonToiThieu);
        IsPrescriptionOnly = isPrescriptionOnly;
        IsActive = isActive;
    }

    public void UpdateDetails(
        string tenThuoc,
        int nhomThuocId,
        string hoatChat,
        string donViTinh,
        bool isPrescriptionOnly,
        DateTime? now = null)
    {
        TenThuoc = RequireText(tenThuoc, "Tên thuốc");
        NhomThuocId = ValidateGroupId(nhomThuocId);
        HoatChat = RequireText(hoatChat, "Hoạt chất");
        DonViTinh = RequireText(donViTinh, "Đơn vị tính");
        IsPrescriptionOnly = isPrescriptionOnly;
        MarkUpdated(now);
    }

    public void ChangeListedPrice(decimal newPrice, DateTime? now = null)
    {
        GiaBanNiemYet = ValidatePrice(newPrice);
        MarkUpdated(now);
    }

    public void UpdateMinimumStockThreshold(int newThreshold, DateTime? now = null)
    {
        DinhMucTonToiThieu = ValidateThreshold(newThreshold);
        MarkUpdated(now);
    }

    public bool IsBelowMinimumStock(int currentAvailableStock)
    {
        if (currentAvailableStock < 0)
        {
            throw new ValidationDomainException("Số lượng tồn khả dụng không được âm.");
        }

        return currentAvailableStock <= DinhMucTonToiThieu;
    }

    /// <summary>
    /// Kiểm tra thuốc có chứa hoạt chất dị ứng hay không (hỗ trợ BR07).
    /// </summary>
    public bool ContainsActiveIngredient(string allergen)
    {
        if (string.IsNullOrWhiteSpace(allergen))
        {
            return false;
        }

        return HoatChat.Contains(allergen.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
        MarkUpdated(now);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    private static string RequireText(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationDomainException($"{fieldName} không được để trống.");
        }

        return value.Trim();
    }

    private static int ValidateGroupId(int nhomThuocId)
    {
        if (nhomThuocId <= 0)
        {
            throw new ValidationDomainException("Nhóm thuốc phải có mã lớn hơn 0.");
        }

        return nhomThuocId;
    }

    private static decimal ValidatePrice(decimal price)
    {
        if (price <= 0)
        {
            throw new ValidationDomainException("Giá bán niêm yết phải lớn hơn 0.");
        }

        return price;
    }

    private static int ValidateThreshold(int threshold)
    {
        if (threshold < 0)
        {
            throw new ValidationDomainException("Định mức tồn tối thiểu không được âm.");
        }

        return threshold;
    }
}
