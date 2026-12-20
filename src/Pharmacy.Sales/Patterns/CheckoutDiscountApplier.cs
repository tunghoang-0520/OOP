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
    public static void ApplyInvoiceDiscount(
        CompleteSaleRequest request,
        Invoice invoice,
        Customer? customer,
        IDiscountStrategy discountStrategy,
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
                "Chỉ được áp dụng 1 hình thức giảm giá trên mỗi hóa đơn (Chiến lược chiết khấu, Đổi điểm tích lũy, hoặc Giảm giá tay).");
        }

        if (request.RedeemedPoints > 0)
        {
            ApplyPointsRedemptionDiscount(request.RedeemedPoints, invoice, customer, systemConfigProvider, saleDate);
        }
        else if (request.ManualDiscountAmount > 0m)
        {
            ApplyManualDiscount(request.ManualDiscountAmount, invoice, userContext, systemConfigProvider, saleDate);
        }
        else
        {
            invoice.ApplyDiscount(discountStrategy, customer, saleDate);
        }
    }

    public static bool TryExtractRedeemedPoints(string? strategyCode, out int redeemedPoints)
    {
        redeemedPoints = 0;
        if (string.IsNullOrWhiteSpace(strategyCode)) return false;

        const string prefix = "POINTS:";
        string trimmed = strategyCode.Trim();
        if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;

        string rawPoints = trimmed[prefix.Length..].Trim();
        return int.TryParse(rawPoints, out redeemedPoints) && redeemedPoints > 0;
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
