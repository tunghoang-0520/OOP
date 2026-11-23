using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Nhóm thuốc dùng cho phân loại và lọc đa tiêu chí danh mục thuốc.
/// </summary>
public sealed class NhomThuoc : BaseEntity
{
    public string MaNhom { get; private set; }
    public string TenNhom { get; private set; }
    public string? MoTa { get; private set; }
    public bool IsActive { get; private set; }

    public NhomThuoc(
        string maNhom,
        string tenNhom,
        string? moTa = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        MaNhom = RequireText(maNhom, "Mã nhóm thuốc");
        TenNhom = RequireText(tenNhom, "Tên nhóm thuốc");
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        IsActive = isActive;
    }

    public void UpdateInfo(string tenNhom, string? moTa, DateTime? now = null)
    {
        TenNhom = RequireText(tenNhom, "Tên nhóm thuốc");
        MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        MarkUpdated(now);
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
}
