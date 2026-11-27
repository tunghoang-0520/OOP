using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Domain;

/// <summary>
/// Dòng chi tiết trong Phiếu nhập kho thuốc (BR01).
/// </summary>
public sealed class ImportReceiptItem : BaseEntity
{
    public const int MinimumImportShelfLifeDays = 30;

    public int ImportReceiptId { get; private set; }
    public int DrugId { get; private set; }
    public string BatchNumber { get; private set; }
    public DateTime ManufactureDate { get; private set; }
    public DateTime ExpiryDate { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitImportPrice { get; private set; }
    public decimal LineTotal => Quantity * UnitImportPrice;

    public ImportReceiptItem(
        int drugId,
        string batchNumber,
        DateTime manufactureDate,
        DateTime expiryDate,
        int quantity,
        decimal unitImportPrice,
        int importReceiptId = 0,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trong chi tiết phiếu nhập phải lớn hơn 0.");
        }

        if (importReceiptId < 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập không hợp lệ.");
        }

        DrugId = drugId;
        ImportReceiptId = importReceiptId;
        BatchNumber = ValidateBatchNumber(batchNumber);
        ValidateProductionAndExpiryDates(manufactureDate, expiryDate);
        ManufactureDate = manufactureDate.Date;
        ExpiryDate = expiryDate.Date;
        Quantity = ValidateQuantity(quantity);
        UnitImportPrice = ValidateUnitPrice(unitImportPrice);
    }

    public void ValidateShelfLifeForImport(DateTime importDate)
    {
        if (ExpiryDate.Date <= importDate.Date.AddDays(MinimumImportShelfLifeDays))
        {
            throw new BusinessRuleException(
                $"Lô thuốc '{BatchNumber}' có hạn sử dụng ({ExpiryDate:dd/MM/yyyy}) phải lớn hơn ngày nhập tối thiểu {MinimumImportShelfLifeDays} ngày (BR01).");
        }
    }

    public void UpdateLine(
        string batchNumber,
        DateTime manufactureDate,
        DateTime expiryDate,
        int quantity,
        decimal unitImportPrice,
        DateTime? now = null)
    {
        BatchNumber = ValidateBatchNumber(batchNumber);
        ValidateProductionAndExpiryDates(manufactureDate, expiryDate);
        ManufactureDate = manufactureDate.Date;
        ExpiryDate = expiryDate.Date;
        Quantity = ValidateQuantity(quantity);
        UnitImportPrice = ValidateUnitPrice(unitImportPrice);
        MarkUpdated(now);
    }

    internal void AssignImportReceiptId(int importReceiptId)
    {
        if (importReceiptId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập gán cho chi tiết phải lớn hơn 0.");
        }

        ImportReceiptId = importReceiptId;
    }

    private static string ValidateBatchNumber(string batchNumber)
    {
        if (string.IsNullOrWhiteSpace(batchNumber))
        {
            throw new ValidationDomainException("Số lô trong chi tiết nhập không được để trống.");
        }

        return batchNumber.Trim();
    }

    private static void ValidateProductionAndExpiryDates(DateTime manufactureDate, DateTime expiryDate)
    {
        if (manufactureDate == default || expiryDate == default || expiryDate.Date <= manufactureDate.Date)
        {
            throw new ValidationDomainException("Hạn sử dụng phải lớn hơn ngày sản xuất (BR01).");
        }
    }

    private static int ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Số lượng nhập phải lớn hơn 0 (BR01).");
        }

        return quantity;
    }

    private static decimal ValidateUnitPrice(decimal unitImportPrice)
    {
        if (unitImportPrice <= 0m)
        {
            throw new ValidationDomainException("Đơn giá nhập phải lớn hơn 0 (BR01).");
        }

        return unitImportPrice;
    }
}
