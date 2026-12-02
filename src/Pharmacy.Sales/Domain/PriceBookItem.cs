using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Chi tiết giá thuốc theo Bảng giá (dbo.PriceBookItem).
/// </summary>
public sealed class PriceBookItem
{
    public int Id { get; private set; }
    public int PriceBookId { get; private set; }
    public int DrugId { get; private set; }
    public decimal CustomPrice { get; private set; }

    // Các trường hiển thị tùy chọn khi JOIN với dbo.Drug
    public string? DrugCode { get; private set; }
    public string? DrugName { get; private set; }
    public string? Unit { get; private set; }
    public decimal? ListPrice { get; private set; }

    public PriceBookItem(
        int drugId,
        decimal customPrice,
        int priceBookId = 0,
        int id = 0,
        string? drugCode = null,
        string? drugName = null,
        string? unit = null,
        decimal? listPrice = null)
    {
        if (id < 0)
        {
            throw new ValidationDomainException("Mã định danh dòng bảng giá không được âm.");
        }

        if (priceBookId < 0)
        {
            throw new ValidationDomainException("Mã bảng giá không được âm.");
        }

        if (drugId <= 0)
        {
            throw new ValidationDomainException("Mã thuốc trong bảng giá phải lớn hơn 0.");
        }

        if (customPrice <= 0)
        {
            throw new ValidationDomainException("Giá áp dụng trong bảng giá phải lớn hơn 0.");
        }

        Id = id;
        PriceBookId = priceBookId;
        DrugId = drugId;
        CustomPrice = decimal.Round(customPrice, 2, MidpointRounding.AwayFromZero);
        DrugCode = string.IsNullOrWhiteSpace(drugCode) ? null : drugCode.Trim();
        DrugName = string.IsNullOrWhiteSpace(drugName) ? null : drugName.Trim();
        Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
        ListPrice = listPrice;
    }

    public void SetId(int id)
    {
        if (id <= 0)
        {
            throw new ValidationDomainException("Id gán cho dòng bảng giá phải lớn hơn 0.");
        }

        if (Id > 0 && Id != id)
        {
            throw new BusinessRuleException($"Không thể ghi đè Id hiện tại ({Id}) bằng Id mới ({id}).");
        }

        Id = id;
    }

    public void AttachToPriceBook(int priceBookId)
    {
        if (priceBookId <= 0)
        {
            throw new ValidationDomainException("Mã bảng giá gắn cho dòng chi tiết phải lớn hơn 0.");
        }

        if (PriceBookId > 0 && PriceBookId != priceBookId)
        {
            throw new BusinessRuleException(
                $"Dòng chi tiết đã thuộc bảng giá #{PriceBookId}, không thể chuyển sang #{priceBookId}.");
        }

        PriceBookId = priceBookId;
    }
}
