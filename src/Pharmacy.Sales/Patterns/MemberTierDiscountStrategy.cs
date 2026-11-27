using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Chiến lược giảm giá theo hạng thành viên khách hàng:
/// Standard 0%, Silver 3%, Gold 5%, VIP 8% (làm tròn decimal chuẩn MidpointRounding.AwayFromZero).
/// </summary>
public sealed class MemberTierDiscountStrategy : IDiscountStrategy
{
    public const string StrategyCode = "MEMBER_TIER";
    public const decimal StandardRate = 0.00m;
    public const decimal SilverRate = 0.03m;
    public const decimal GoldRate = 0.05m;
    public const decimal VipRate = 0.08m;

    public string Code => StrategyCode;
    public string DisplayName => "Giảm giá theo hạng thành viên (Silver 3% / Gold 5% / VIP 8%)";

    public decimal CalculateDiscount(HoaDon invoice, KhachHang? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        if (customer is null || invoice.Subtotal <= 0m)
        {
            return 0m;
        }

        decimal rate = GetRateForTier(customer.MemberTier);
        if (rate <= 0m)
        {
            return 0m;
        }

        decimal discount = Math.Round(invoice.Subtotal * rate, 0, MidpointRounding.AwayFromZero);
        return Math.Min(discount, invoice.Subtotal);
    }

    private static decimal GetRateForTier(CustomerTier tier)
    {
        return tier switch
        {
            CustomerTier.Silver => SilverRate,
            CustomerTier.Gold => GoldRate,
            CustomerTier.VIP => VipRate,
            _ => StandardRate
        };
    }
}
