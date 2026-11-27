using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Thực thể Nhóm thuốc dùng cho phân loại và lọc đa tiêu chí danh mục thuốc.
/// </summary>
public sealed class DrugCategory : BaseEntity
{
    public string GroupCode { get; private set; }
    public string GroupName { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    public DrugCategory(
        string groupCode,
        string groupName,
        string? description = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        GroupCode = RequireText(groupCode, "Mã nhóm thuốc");
        GroupName = RequireText(groupName, "Tên nhóm thuốc");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    public void UpdateInfo(string groupName, string? description, DateTime? now = null)
    {
        GroupName = RequireText(groupName, "Tên nhóm thuốc");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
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
