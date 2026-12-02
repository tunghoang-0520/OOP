using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Thực thể Nhóm khách hàng (3NF lookup table) dùng cho phân loại và lọc danh mục khách hàng.
/// </summary>
public sealed class CustomerGroup : BaseEntity
{
    public string GroupCode { get; private set; }
    public string GroupName { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    public CustomerGroup(
        string groupCode,
        string groupName,
        string? description = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        GroupCode = RequireText(groupCode, "Mã nhóm khách hàng");
        GroupName = RequireText(groupName, "Tên nhóm khách hàng");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    public void UpdateInfo(string groupName, string? description, DateTime? now = null)
    {
        GroupName = RequireText(groupName, "Tên nhóm khách hàng");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        MarkUpdated(now);
    }

    public void Activate(DateTime? now = null)
    {
        IsActive = true;
        MarkUpdated(now);
    }

    public void Deactivate(DateTime? now = null)
    {
        IsActive = false;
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
