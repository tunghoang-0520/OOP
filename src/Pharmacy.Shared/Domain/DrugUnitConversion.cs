using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Quy đổi đơn vị tính đa cấp cho từng thuốc (VD: 1 Hộp = 10 Vỉ = 100 Viên).
/// </summary>
public sealed class DrugUnitConversion : BaseEntity
{
    public int DrugId { get; private set; }
    public string UnitName { get; private set; }
    public int ConversionFactor { get; private set; }
    public decimal SellingPrice { get; private set; }
    public string? Barcode { get; private set; }
    public bool IsBaseUnit { get; private set; }
    public int SortOrder { get; private set; }

    public DrugUnitConversion(
        int drugId,
        string unitName,
        int conversionFactor,
        decimal sellingPrice,
        string? barcode = null,
        bool isBaseUnit = false,
        int sortOrder = 0,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc quy đổi đơn vị phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(unitName))
        {
            throw new ValidationDomainException("Tên đơn vị tính quy đổi không được để trống.");
        }

        string trimmedUnit = unitName.Trim();
        if (trimmedUnit.Length > 30)
        {
            throw new ValidationDomainException("Tên đơn vị tính quy đổi không được vượt quá 30 ký tự.");
        }

        if (conversionFactor < 1)
        {
            throw new ValidationDomainException("Hệ số quy đổi ra đơn vị cơ bản phải lớn hơn hoặc bằng 1.");
        }

        if (isBaseUnit && conversionFactor != 1)
        {
            throw new ValidationDomainException("Đơn vị cơ bản phải có hệ số quy đổi bằng 1.");
        }

        if (sellingPrice <= 0m)
        {
            throw new ValidationDomainException("Giá bán của đơn vị quy đổi phải lớn hơn 0.");
        }

        DrugId = drugId;
        UnitName = trimmedUnit;
        ConversionFactor = conversionFactor;
        SellingPrice = sellingPrice;
        Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        IsBaseUnit = isBaseUnit;
        SortOrder = sortOrder;
    }
}
