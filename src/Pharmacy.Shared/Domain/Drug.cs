using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Thực thể Thuốc dùng chung giữa phân hệ Kho (TV1) và Bán thuốc (TV2).
/// </summary>
public sealed class Drug : BaseEntity
{
    public string DrugCode { get; private set; }
    public string? Barcode { get; private set; }
    public string DrugName { get; private set; }
    public int DrugGroupId { get; private set; }
    public string ActiveIngredient { get; private set; }
    public string Unit { get; private set; }
    public decimal ListPrice { get; private set; }
    public int MinimumStockLevel { get; private set; }
    public int? MaximumStockLevel { get; private set; }
    public string StorageCondition { get; private set; }
    public bool IsReturnable { get; private set; }
    public bool IsActive { get; private set; }

    public Drug(
        string drugCode,
        string drugName,
        int drugGroupId,
        string activeIngredient,
        string unit,
        decimal listPrice,
        int minimumStockLevel,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        string? storageCondition = null,
        bool isReturnable = true,
        string? barcode = null,
        int? maximumStockLevel = null)
        : base(id, createdAt, updatedAt)
    {
        DrugCode = RequireText(drugCode, "Mã thuốc");
        Barcode = NormalizeBarcode(barcode);
        DrugName = RequireText(drugName, "Tên thuốc");
        DrugGroupId = ValidateGroupId(drugGroupId);
        ActiveIngredient = RequireText(activeIngredient, "Hoạt chất");
        Unit = RequireText(unit, "Đơn vị tính");
        ListPrice = ValidatePrice(listPrice);
        MinimumStockLevel = ValidateThreshold(minimumStockLevel);
        MaximumStockLevel = ValidateMaxThreshold(maximumStockLevel, MinimumStockLevel);
        StorageCondition = string.IsNullOrWhiteSpace(storageCondition) ? "Thường" : storageCondition.Trim();
        IsReturnable = isReturnable;
        IsActive = isActive;
    }

    public void UpdateDetails(
        string drugName,
        int drugGroupId,
        string activeIngredient,
        string unit,
        DateTime? now = null,
        string? storageCondition = null,
        bool? isReturnable = null,
        string? barcode = null)
    {
        DrugName = RequireText(drugName, "Tên thuốc");
        DrugGroupId = ValidateGroupId(drugGroupId);
        ActiveIngredient = RequireText(activeIngredient, "Hoạt chất");
        Unit = RequireText(unit, "Đơn vị tính");
        if (barcode is not null)
        {
            Barcode = NormalizeBarcode(barcode);
        }
        if (storageCondition is not null)
        {
            StorageCondition = string.IsNullOrWhiteSpace(storageCondition) ? "Thường" : storageCondition.Trim();
        }
        if (isReturnable.HasValue)
        {
            IsReturnable = isReturnable.Value;
        }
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
        if (MaximumStockLevel.HasValue && MaximumStockLevel.Value <= MinimumStockLevel)
        {
            throw new ValidationDomainException("Định mức tồn kho tối đa phải lớn hơn định mức tối thiểu.");
        }
        MarkUpdated(now);
    }

    public void UpdateMaximumStockThreshold(int? newMaxThreshold, DateTime? now = null)
    {
        MaximumStockLevel = ValidateMaxThreshold(newMaxThreshold, MinimumStockLevel);
        MarkUpdated(now);
    }

    private static int? ValidateMaxThreshold(int? maxThreshold, int minThreshold)
    {
        if (!maxThreshold.HasValue)
        {
            return null;
        }

        if (maxThreshold.Value <= 0 || maxThreshold.Value <= minThreshold)
        {
            throw new ValidationDomainException("Định mức tồn kho tối đa phải lớn hơn 0 và lớn hơn định mức tối thiểu.");
        }

        return maxThreshold.Value;
    }

    public bool IsBelowMinimumStock(int currentAvailableStock)
    {
        if (currentAvailableStock < 0)
        {
            throw new ValidationDomainException("Số lượng tồn khả dụng không được âm.");
        }

        return currentAvailableStock <= MinimumStockLevel;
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

    private static string? NormalizeBarcode(string? barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return null;
        }

        string trimmed = barcode.Trim();
        if (trimmed.Length > 50)
        {
            throw new ValidationDomainException("Mã vạch (Barcode) không được vượt quá 50 ký tự.");
        }

        return trimmed;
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
