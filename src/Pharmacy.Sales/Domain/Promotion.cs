using Pharmacy.Shared.Contracts.Dtos;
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
/// Phạm vi áp dụng của chương trình khuyến mãi (toàn hóa đơn, nhóm thuốc hoặc thuốc cụ thể).
/// </summary>
public enum PromotionApplicableScope : byte
{
    All = 1,
    Category = 2,
    Drug = 3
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
    public PromotionApplicableScope ApplicableScope { get; private set; }
    public int? TargetCategoryId { get; private set; }
    public int? TargetDrugId { get; private set; }
    public CustomerTier? MinMemberTier { get; private set; }
    public int? UsageLimit { get; private set; }
    public int UsedCount { get; private set; }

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
        DateTime? updatedAt = null,
        PromotionApplicableScope applicableScope = PromotionApplicableScope.All,
        int? targetCategoryId = null,
        int? targetDrugId = null,
        CustomerTier? minMemberTier = null,
        int? usageLimit = null,
        int usedCount = 0)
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
            endDate,
            applicableScope,
            targetCategoryId,
            targetDrugId,
            minMemberTier,
            usageLimit,
            usedCount);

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
        ApplicableScope = applicableScope;
        TargetCategoryId = targetCategoryId;
        TargetDrugId = targetDrugId;
        MinMemberTier = minMemberTier;
        UsageLimit = usageLimit;
        UsedCount = usedCount;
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
        DateTime? now = null,
        PromotionApplicableScope applicableScope = PromotionApplicableScope.All,
        int? targetCategoryId = null,
        int? targetDrugId = null,
        CustomerTier? minMemberTier = null,
        int? usageLimit = null,
        int? usedCount = null)
    {
        int effectiveUsedCount = usedCount ?? UsedCount;

        ValidatePromotionValues(
            programName,
            discountType,
            discountValue,
            maxDiscountAmount,
            minOrderAmount,
            startDate,
            endDate,
            applicableScope,
            targetCategoryId,
            targetDrugId,
            minMemberTier,
            usageLimit,
            effectiveUsedCount);

        ProgramName = programName.Trim();
        DiscountType = discountType;
        DiscountValue = discountValue;
        MaxDiscountAmount = maxDiscountAmount;
        MinOrderAmount = minOrderAmount;
        StartDate = startDate.Date;
        EndDate = endDate.Date;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        ApplicableScope = applicableScope;
        TargetCategoryId = targetCategoryId;
        TargetDrugId = targetDrugId;
        MinMemberTier = minMemberTier;
        UsageLimit = usageLimit;
        UsedCount = effectiveUsedCount;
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

    public bool HasRemainingUsage()
    {
        return !UsageLimit.HasValue || UsedCount < UsageLimit.Value;
    }

    public bool IsEligibleForCustomer(Customer? customer)
    {
        if (!MinMemberTier.HasValue)
        {
            return true;
        }

        return customer is not null && customer.MemberTier >= MinMemberTier.Value;
    }

    public void IncrementUsage(DateTime? now = null)
    {
        if (UsageLimit.HasValue && UsedCount >= UsageLimit.Value)
        {
            throw new BusinessRuleException("Chương trình khuyến mãi đã hết lượt sử dụng.");
        }

        UsedCount++;
        MarkUpdated(now);
    }

    public void DecrementUsage(DateTime? now = null)
    {
        if (UsedCount > 0)
        {
            UsedCount--;
        }

        MarkUpdated(now);
    }

    /// <summary>
    /// BR14: Kiểm tra chương trình đang kích hoạt, còn lượt sử dụng và nằm trong [StartDate, EndDate] theo ngày bán.
    /// </summary>
    public bool IsEffectiveOn(DateTime saleDate)
    {
        DateTime day = saleDate.Date;
        return IsActive && day >= StartDate.Date && day <= EndDate.Date && HasRemainingUsage();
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

        return ComputeDiscount(subtotal);
    }

    /// <summary>
    /// Tính tiền giảm giá theo danh sách dòng hàng và hạng khách hàng.
    /// Khi phạm vi áp dụng là Category hoặc Drug, chỉ tính trên thuốc không kê đơn (!IsPrescriptionDrug) khớp mục tiêu.
    /// </summary>
    public decimal CalculateDiscountForItems(
        DateTime saleDate,
        IReadOnlyList<(DrugSummaryDto Drug, decimal LineAmount)> items,
        Customer? customer,
        decimal? minOrderCheckSubtotal = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        decimal totalItemsSubtotal = 0m;
        decimal scopedEligibleSubtotal = 0m;

        for (int i = 0; i < items.Count; i++)
        {
            (DrugSummaryDto drug, decimal lineAmount) = items[i];
            if (lineAmount < 0m)
            {
                throw new ValidationDomainException("Thành tiền dòng hàng không được âm.");
            }

            totalItemsSubtotal += lineAmount;

            if (ApplicableScope == PromotionApplicableScope.All)
            {
                continue;
            }

            if (drug.IsPrescriptionDrug)
            {
                continue;
            }

            bool matches = ApplicableScope switch
            {
                PromotionApplicableScope.Category => drug.DrugGroupId == TargetCategoryId,
                PromotionApplicableScope.Drug => drug.DrugId == TargetDrugId,
                _ => false
            };

            if (matches)
            {
                scopedEligibleSubtotal += lineAmount;
            }
        }

        decimal orderAmountForEligibility = minOrderCheckSubtotal ?? totalItemsSubtotal;
        if (orderAmountForEligibility < 0m)
        {
            throw new ValidationDomainException("Tạm tính hóa đơn kiểm tra điều kiện không được âm.");
        }

        if (!IsEligibleAt(saleDate, orderAmountForEligibility) || !IsEligibleForCustomer(customer))
        {
            return 0m;
        }

        decimal targetSubtotal = ApplicableScope == PromotionApplicableScope.All
            ? totalItemsSubtotal
            : scopedEligibleSubtotal;

        if (targetSubtotal <= 0m)
        {
            return 0m;
        }

        return ComputeDiscount(targetSubtotal);
    }

    private decimal ComputeDiscount(decimal targetSubtotal)
    {
        decimal rawDiscount = DiscountType switch
        {
            PromotionDiscountType.Percentage => Math.Round(targetSubtotal * (DiscountValue / 100m), 0, MidpointRounding.AwayFromZero),
            PromotionDiscountType.FixedAmount => Math.Round(DiscountValue, 0, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (MaxDiscountAmount.HasValue)
        {
            rawDiscount = Math.Min(rawDiscount, MaxDiscountAmount.Value);
        }

        return Math.Min(rawDiscount, targetSubtotal);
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
        DateTime endDate,
        PromotionApplicableScope applicableScope,
        int? targetCategoryId,
        int? targetDrugId,
        CustomerTier? minMemberTier,
        int? usageLimit,
        int usedCount)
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

        if (!Enum.IsDefined(applicableScope))
        {
            throw new ValidationDomainException("Phạm vi áp dụng khuyến mãi không hợp lệ.");
        }

        switch (applicableScope)
        {
            case PromotionApplicableScope.All:
                if (targetCategoryId.HasValue || targetDrugId.HasValue)
                {
                    throw new ValidationDomainException("Khuyến mãi áp dụng toàn hóa đơn không được chỉ định nhóm thuốc hoặc thuốc cụ thể.");
                }
                break;

            case PromotionApplicableScope.Category:
                if (!targetCategoryId.HasValue || targetCategoryId.Value <= 0 || targetDrugId.HasValue)
                {
                    throw new ValidationDomainException("Khuyến mãi theo nhóm thuốc phải chỉ định TargetCategoryId hợp lệ và không có TargetDrugId.");
                }
                break;

            case PromotionApplicableScope.Drug:
                if (!targetDrugId.HasValue || targetDrugId.Value <= 0 || targetCategoryId.HasValue)
                {
                    throw new ValidationDomainException("Khuyến mãi theo thuốc phải chỉ định TargetDrugId hợp lệ và không có TargetCategoryId.");
                }
                break;
        }

        if (minMemberTier.HasValue && !Enum.IsDefined(minMemberTier.Value))
        {
            throw new ValidationDomainException("Hạng thành viên tối thiểu không hợp lệ.");
        }

        if (usageLimit.HasValue && usageLimit.Value <= 0)
        {
            throw new ValidationDomainException("Giới hạn lượt sử dụng (nếu thiết lập) phải lớn hơn 0.");
        }

        if (usedCount < 0)
        {
            throw new ValidationDomainException("Số lượt đã sử dụng không được âm.");
        }

        if (usageLimit.HasValue && usedCount > usageLimit.Value)
        {
            throw new BusinessRuleException("Số lượt đã sử dụng không được vượt quá giới hạn lượt sử dụng.");
        }
    }
}
