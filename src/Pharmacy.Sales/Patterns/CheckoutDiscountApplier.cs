using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Patterns;

// Strategy & nghiệp vụ giảm giá (CTKM / Hạng thẻ / Đổi điểm / Giảm giá tay)
internal static class CheckoutDiscountApplier
{
    public static (IDiscountStrategy Strategy, Promotion? AppliedPromotion) ResolveAndValidatePromotion(
        DiscountStrategyResolver resolver,
        string? discountStrategyCode,
        DateTime saleDate)
    {
        IDiscountStrategy discountStrategy = resolver.Resolve(discountStrategyCode);
        Promotion? appliedPromotion = discountStrategy switch
        {
            CatalogPromotionDiscountStrategy catalogPromotion => catalogPromotion.Promotion,
            MemberTierAndPromotionDiscountStrategy stackedPromotion => stackedPromotion.Promotion,
            _ => null
        };

        if (appliedPromotion is not null)
        {
            if (!appliedPromotion.HasRemainingUsage())
            {
                throw new BusinessRuleException(
                    $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' đã hết lượt sử dụng (BR14).");
            }

            if (!appliedPromotion.IsEffectiveOn(saleDate))
            {
                throw new BusinessRuleException(
                    $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' đang bị khóa hoặc đã hết hiệu lực tại ngày {saleDate:dd/MM/yyyy} (BR14).");
            }
        }

        return (discountStrategy, appliedPromotion);
    }

    public static void ValidatePromotionEligibilityInTransaction(
        Promotion? appliedPromotion,
        Customer? customer,
        Dictionary<int, DrugSummaryDto> drugMap)
    {
        if (appliedPromotion is null) return;

        if (!appliedPromotion.IsEligibleForCustomer(customer))
        {
            throw new BusinessRuleException(
                $"Khách hàng không đạt hạng thành viên tối thiểu ({appliedPromotion.MinMemberTier}) để áp dụng khuyến mãi '{appliedPromotion.PromotionCode}' (BR14).");
        }

        if (appliedPromotion.ApplicableScope == PromotionApplicableScope.All) return;

        bool hasAnyMatchingDrug = drugMap.Values.Any(drug => MatchesScope(appliedPromotion, drug));
        bool hasEligibleNonRxDrug = drugMap.Values.Any(drug => !drug.IsPrescriptionDrug && MatchesScope(appliedPromotion, drug));

        if (!hasEligibleNonRxDrug)
        {
            string scopeError = hasAnyMatchingDrug
                ? $"Chương trình khuyến mãi '{appliedPromotion.PromotionCode}' không áp dụng cho thuốc kê đơn (Rx)."
                : $"Giỏ hàng không có thuốc không kê đơn phù hợp phạm vi áp dụng của khuyến mãi '{appliedPromotion.PromotionCode}'.";
            throw new BusinessRuleException(scopeError);
        }
    }

    public static void ApplyInvoiceDiscount(
        CompleteSaleRequest request,
        Invoice invoice,
        Customer? customer,
        IDiscountStrategy discountStrategy,
        Dictionary<int, DrugSummaryDto> drugMap,
        ICurrentUserContext userContext,
        ISystemConfigProvider? systemConfigProvider,
        DateTime saleDate)
    {
        bool hasStrategyDiscount = !string.IsNullOrWhiteSpace(request.DiscountStrategyCode)
            && !string.Equals(request.DiscountStrategyCode.Trim(), Invoice.DefaultDiscountStrategyCode, StringComparison.OrdinalIgnoreCase);

        if (request.RedeemedPoints < 0) throw new ValidationDomainException("Số điểm tích lũy quy đổi không được âm.");
        if (request.ManualDiscountAmount < 0m) throw new ValidationDomainException("Số tiền giảm giá tay không được âm.");

        int activeDiscountModes = (hasStrategyDiscount ? 1 : 0)
            + (request.RedeemedPoints > 0 ? 1 : 0)
            + (request.ManualDiscountAmount > 0m ? 1 : 0);

        if (activeDiscountModes > 1)
        {
            throw new BusinessRuleException(
                "Chỉ được áp dụng 1 hình thức giảm giá trên mỗi hóa đơn (CTKM/Hạng thẻ, Đổi điểm tích lũy, hoặc Giảm giá tay).");
        }

        if (request.RedeemedPoints > 0)
        {
            ApplyPointsRedemptionDiscount(request.RedeemedPoints, invoice, customer, systemConfigProvider, saleDate);
        }
        else if (request.ManualDiscountAmount > 0m)
        {
            ApplyManualDiscount(request.ManualDiscountAmount, invoice, userContext, systemConfigProvider, saleDate);
        }
        else if (discountStrategy is CatalogPromotionDiscountStrategy catalogPromoStrategy)
        {
            decimal promoDiscount = catalogPromoStrategy.CalculateDiscountForDrugs(invoice, customer, drugMap);
            invoice.ApplyDiscountAmount(promoDiscount, catalogPromoStrategy.Code, saleDate);
        }
        else if (discountStrategy is MemberTierAndPromotionDiscountStrategy stackedPromoStrategy)
        {
            decimal stackedDiscount = stackedPromoStrategy.CalculateDiscountForDrugs(invoice, customer, drugMap);
            invoice.ApplyDiscountAmount(stackedDiscount, stackedPromoStrategy.Code, saleDate);
        }
        else
        {
            invoice.ApplyDiscount(discountStrategy, customer, saleDate);
        }
    }

    public static bool TryExtractPromotionCode(string? strategyCode, out string promoCode)
    {
        promoCode = string.Empty;
        if (string.IsNullOrWhiteSpace(strategyCode)) return false;

        string trimmed = strategyCode.Trim();
        if (MemberTierAndPromotionDiscountStrategy.HasPrefix(trimmed))
        {
            promoCode = MemberTierAndPromotionDiscountStrategy.ExtractPromotionCode(trimmed);
            return !string.IsNullOrWhiteSpace(promoCode);
        }

        if (trimmed.StartsWith(CatalogPromotionDiscountStrategy.CodePrefix, StringComparison.OrdinalIgnoreCase))
        {
            promoCode = CatalogPromotionDiscountStrategy.ExtractPromotionCode(trimmed);
            return !string.IsNullOrWhiteSpace(promoCode);
        }

        return false;
    }

    private static bool MatchesScope(Promotion promotion, DrugSummaryDto drug)
    {
        return promotion.ApplicableScope switch
        {
            PromotionApplicableScope.Category => drug.DrugGroupId == promotion.TargetCategoryId,
            PromotionApplicableScope.Drug => drug.DrugId == promotion.TargetDrugId,
            _ => false
        };
    }

    private static void ApplyPointsRedemptionDiscount(
        int redeemedPoints,
        Invoice invoice,
        Customer? customer,
        ISystemConfigProvider? systemConfigProvider,
        DateTime saleDate)
    {
        if (customer is null)
        {
            throw new BusinessRuleException("Vui lòng chọn khách hàng thành viên để sử dụng điểm tích lũy.");
        }

        if (redeemedPoints > customer.LoyaltyPoints)
        {
            throw new BusinessRuleException(
                $"Khách hàng chỉ có {customer.LoyaltyPoints:#,##0} điểm, không đủ để đổi {redeemedPoints:#,##0} điểm.");
        }

        decimal pointValue = systemConfigProvider?.Current.LoyaltyPointRedemptionValue ?? SystemBusinessConfig.DefaultLoyaltyPointRedemptionValue;
        int maxRedeemPercent = systemConfigProvider?.Current.MaxLoyaltyRedeemPercent ?? SystemBusinessConfig.DefaultMaxLoyaltyRedeemPercent;

        decimal redeemAmount = redeemedPoints * pointValue;
        decimal maxAllowedAmount = decimal.Floor(invoice.Subtotal * maxRedeemPercent / 100m);

        if (redeemAmount > maxAllowedAmount)
        {
            throw new BusinessRuleException(
                $"Số tiền quy đổi điểm ({redeemAmount:#,##0} đ) vượt quá hạn mức tối đa {maxRedeemPercent}% giá trị đơn hàng ({maxAllowedAmount:#,##0} đ).");
        }

        if (redeemAmount > invoice.Subtotal)
        {
            throw new BusinessRuleException("Số tiền quy đổi điểm không được vượt quá tạm tính hóa đơn.");
        }

        customer.DeductPoints(redeemedPoints, saleDate);
        invoice.ApplyDiscountAmount(redeemAmount, $"POINTS:{redeemedPoints}", saleDate);
    }

    private static void ApplyManualDiscount(
        decimal manualDiscountAmount,
        Invoice invoice,
        ICurrentUserContext userContext,
        ISystemConfigProvider? systemConfigProvider,
        DateTime saleDate)
    {
        bool allowStaffManualDiscount = systemConfigProvider?.Current.AllowStaffManualDiscount
            ?? SystemBusinessConfig.DefaultAllowStaffManualDiscount;

        if (userContext.Role != UserRole.Admin && !allowStaffManualDiscount)
        {
            throw new UnauthorizedAccessDomainException(
                [UserRole.Admin],
                userContext.Role,
                "Cấu hình hệ thống hiện không cho phép nhân viên tự giảm giá tay tại quầy POS.");
        }

        if (manualDiscountAmount > invoice.Subtotal)
        {
            throw new BusinessRuleException(
                $"Số tiền giảm giá tay ({manualDiscountAmount:#,##0} đ) không được vượt quá tạm tính ({invoice.Subtotal:#,##0} đ).");
        }

        invoice.ApplyDiscountAmount(manualDiscountAmount, "MANUAL", saleDate);
    }
}
