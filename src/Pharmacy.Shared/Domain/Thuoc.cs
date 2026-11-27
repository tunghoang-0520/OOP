using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Thực thể Thuốc dùng chung giữa phân hệ Kho (TV1) và Bán thuốc (TV2).
/// </summary>
public sealed class Thuoc : BaseEntity
{
    public string DrugCode { get; private set; }
    public string DrugName { get; private set; }
    public int DrugGroupId { get; private set; }
    public string ActiveIngredient { get; private set; }
    public string Unit { get; private set; }
    public decimal ListPrice { get; private set; }
    public int MinimumStockLevel { get; private set; }
    public bool IsPrescriptionOnly { get; private set; }
    public bool IsActive { get; private set; }

    public Thuoc(
        string drugCode,
        string drugName,
        int drugGroupId,
        string activeIngredient,
        string unit,
        decimal listPrice,
        int minimumStockLevel,
        bool isPrescriptionOnly,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        DrugCode = RequireText(drugCode, "Mã thuốc");
        DrugName = RequireText(drugName, "Tên thuốc");
        DrugGroupId = ValidateGroupId(drugGroupId);
        ActiveIngredient = RequireText(activeIngredient, "Hoạt chất");
        Unit = RequireText(unit, "Đơn vị tính");
        ListPrice = ValidatePrice(listPrice);
        MinimumStockLevel = ValidateThreshold(minimumStockLevel);
        IsPrescriptionOnly = isPrescriptionOnly;
        IsActive = isActive;
    }

    public void UpdateDetails(
        string drugName,
        int drugGroupId,
        string activeIngredient,
        string unit,
        bool isPrescriptionOnly,
        DateTime? now = null)
    {
        DrugName = RequireText(drugName, "Tên thuốc");
        DrugGroupId = ValidateGroupId(drugGroupId);
        ActiveIngredient = RequireText(activeIngredient, "Hoạt chất");
        Unit = RequireText(unit, "Đơn vị tính");
        IsPrescriptionOnly = isPrescriptionOnly;
        MarkUpdated(now);
    }

    public void ChangeListedPrice(decimal newPrice, DateTime? now = null)
    {
        ListPrice = ValidatePrice(newPrice);
        MarkUpdated(now);
    }

    public void UpdateMinimumStockThreshold(int newThreshold, DateTime? now = null)
    {
        MinimumStockLevel = ValidateThreshold(newThreshold);
        MarkUpdated(now);
    }

    public bool IsBelowMinimumStock(int currentAvailableStock)
    {
        if (currentAvailableStock < 0)
        {
            throw new ValidationDomainException("Số lượng tồn khả dụng không được âm.");
        }

        return currentAvailableStock <= MinimumStockLevel;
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

        return ActiveIngredient.Contains(allergen.Trim(), StringComparison.OrdinalIgnoreCase);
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

    private static int ValidateGroupId(int drugGroupId)
    {
        if (drugGroupId <= 0)
        {
            throw new ValidationDomainException("Nhóm thuốc phải có mã lớn hơn 0.");
        }

        return drugGroupId;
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
