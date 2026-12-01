using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Domain;

/// <summary>
/// Hình thức giảm giá của chương trình khuyến mãi danh mục (BR14).
/// </summary>
public enum PromotionDiscountType : byte
{
    Percentage = 1,
    FixedAmount = 2
}

/// <summary>
/// Rich Domain Entity đại diện Chương trình Khuyến mãi trong Danh mục (BFD 2.4, BR14).
/// Đóng gói hoàn toàn (0 public set mutable), cưỡng chế toàn bộ bất biến hiệu lực &amp; công thức decimal.
/// </summary>
public sealed class Promotion : BaseEntity
{
    public string PromotionCode { get; private set; }
    public string ProgramName { get; private set; }
    public PromotionDiscountType DiscountType { get; private set; }
    public decimal DiscountValue { get; private set; }
    public decimal? MaxDiscountAmount { get; private set; }
    public decimal MinOrderAmount { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public bool IsActive { get; private set; }
    public string? Description { get; private set; }

    public Promotion(
        string promotionCode,
        string programName,
        PromotionDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        DateTime startDate,
        DateTime endDate,
        bool isActive = true,
        string? description = null,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(id, createdAt, updatedAt)
    {
        if (string.IsNullOrWhiteSpace(promotionCode))
        {
            throw new ValidationDomainException("Mã khuyến mãi không được để trống.");
        }

        string normalizedCode = promotionCode.Trim().ToUpperInvariant();
        if (normalizedCode.Length > 30)
        {
            throw new ValidationDomainException("Mã khuyến mãi không được vượt quá 30 ký tự.");
        }

        ValidatePromotionValues(
            programName,
            discountType,
            discountValue,
            maxDiscountAmount,
            minOrderAmount,
            startDate,
            endDate);

        PromotionCode = normalizedCode;
        ProgramName = programName.Trim();
        DiscountType = discountType;
        DiscountValue = discountValue;
        MaxDiscountAmount = maxDiscountAmount;
        MinOrderAmount = minOrderAmount;
        StartDate = startDate.Date;
        EndDate = endDate.Date;
        IsActive = isActive;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void UpdateInfo(
        string programName,
        PromotionDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        DateTime startDate,
        DateTime endDate,
        string? description = null,
        DateTime? now = null)
    {
        ValidatePromotionValues(
            programName,
            discountType,
            discountValue,
            maxDiscountAmount,
            minOrderAmount,
            startDate,
            endDate);

        ProgramName = programName.Trim();
        DiscountType = discountType;
        DiscountValue = discountValue;
        MaxDiscountAmount = maxDiscountAmount;
        MinOrderAmount = minOrderAmount;
        StartDate = startDate.Date;
        EndDate = endDate.Date;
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

    /// <summary>
    /// BR14: Kiểm tra chương trình đang kích hoạt và nằm trong [StartDate, EndDate] theo ngày bán.
    /// </summary>
    public bool IsEffectiveOn(DateTime saleDate)
    {
        DateTime day = saleDate.Date;
        return IsActive && day >= StartDate.Date && day <= EndDate.Date;
    }

    /// <summary>
    /// BR14: Kiểm tra đủ điều kiện áp dụng tại ngày bán và mức tạm tính hóa đơn.
    /// </summary>
    public bool IsEligibleAt(DateTime saleDate, decimal subtotal)
    {
        return IsEffectiveOn(saleDate) && subtotal >= MinOrderAmount;
    }

    /// <summary>
    /// BR14: Tính tiền giảm giá chính xác bằng kiểu decimal (MidpointRounding.AwayFromZero),
    /// chặn trần MaxDiscountAmount (nếu có) và không bao giờ vượt quá số tiền tính giảm.
    /// Khi cộng dồn nối tiếp, có thể truyền minOrderCheckSubtotal là Subtotal gốc của hóa đơn.
    /// </summary>
    public decimal CalculateDiscountAmount(DateTime saleDate, decimal subtotal, decimal? minOrderCheckSubtotal = null)
    {
        if (subtotal < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn không được âm.");
        }

        decimal orderAmountForEligibility = minOrderCheckSubtotal ?? subtotal;
        if (orderAmountForEligibility < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn kiểm tra điều kiện không được âm.");
        }

        if (!IsEligibleAt(saleDate, orderAmountForEligibility))
        {
            return 0m;
        }

        decimal rawDiscount = DiscountType switch
        {
            PromotionDiscountType.Percentage => Math.Round(subtotal * (DiscountValue / 100m), 0, MidpointRounding.AwayFromZero),
            PromotionDiscountType.FixedAmount => Math.Round(DiscountValue, 0, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (MaxDiscountAmount.HasValue)
        {
            rawDiscount = Math.Min(rawDiscount, MaxDiscountAmount.Value);
        }

        return Math.Min(rawDiscount, subtotal);
    }

    public string GetDiscountSummary()
    {
        string valueText = DiscountType == PromotionDiscountType.Percentage
            ? $"-{DiscountValue:0.##}%"
            : $"-{DiscountValue:#,##0}đ";

        string capText = MaxDiscountAmount.HasValue ? $", tối đa {MaxDiscountAmount.Value:#,##0}đ" : string.Empty;
        string minText = MinOrderAmount > 0m ? $", đơn ≥ {MinOrderAmount:#,##0}đ" : string.Empty;
        return $"{valueText}{capText}{minText}";
    }

    private static void ValidatePromotionValues(
        string programName,
        PromotionDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        DateTime startDate,
        DateTime endDate)
    {
        if (string.IsNullOrWhiteSpace(programName))
        {
            throw new ValidationDomainException("Tên chương trình khuyến mãi không được để trống.");
        }

        if (programName.Trim().Length > 150)
        {
            throw new ValidationDomainException("Tên chương trình khuyến mãi không được vượt quá 150 ký tự.");
        }

        if (!Enum.IsDefined(discountType))
        {
            throw new ValidationDomainException("Loại giảm giá khuyến mãi không hợp lệ.");
        }

        if (discountValue <= 0m)
        {
            throw new ValidationDomainException("Giá trị giảm của chương trình khuyến mãi phải lớn hơn 0 (BR14).");
        }

        if (discountType == PromotionDiscountType.Percentage && discountValue > 100m)
        {
            throw new BusinessRuleException("Tỷ lệ giảm theo phần trăm phải nằm trong khoảng (0, 100]% (BR14).");
        }

        if (maxDiscountAmount.HasValue && maxDiscountAmount.Value <= 0m)
        {
            throw new ValidationDomainException("Mức giảm tối đa (nếu thiết lập) phải lớn hơn 0.");
        }

        if (minOrderAmount < 0m)
        {
            throw new ValidationDomainException("Giá trị đơn tối thiểu không được âm.");
        }

        if (startDate == default || endDate == default)
        {
            throw new ValidationDomainException("Ngày bắt đầu và ngày kết thúc khuyến mãi phải hợp lệ.");
        }

        if (endDate.Date < startDate.Date)
        {
            throw new BusinessRuleException("Ngày kết thúc khuyến mãi phải lớn hơn hoặc bằng ngày bắt đầu (BR14).");
        }
    }
}
