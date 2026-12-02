using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Chiến lược giảm giá đơn hàng giá trị lớn:
/// Mặc định áp dụng khi Subtotal >= 1.000.000 VNĐ, giảm 5%, tối đa 200.000 VNĐ (có thể cấu hình động bởi Admin).
/// </summary>
public sealed class BulkOrderDiscountStrategy : IDiscountStrategy
{
    public const string StrategyCode = "BULK_ORDER";
    public const decimal MinimumSubtotal = 1_000_000m;
    public const decimal DiscountRate = 0.05m;
    public const decimal MaxDiscountCap = 200_000m;

    private readonly ISystemConfigProvider? _configProvider;

    public BulkOrderDiscountStrategy(ISystemConfigProvider? configProvider = null)
    {
        _configProvider = configProvider;
    }

    public string Code => StrategyCode;

    public string DisplayName
    {
        get
        {
            var cfg = _configProvider?.Current;
            int minSub = cfg?.BulkOrderMinimumSubtotal ?? (int)MinimumSubtotal;
            int pct = cfg?.BulkOrderDiscountPercent ?? 5;
            int cap = cfg?.BulkOrderMaxDiscountCap ?? (int)MaxDiscountCap;
            return $"Giảm {pct}% đơn hàng lớn (≥ {minSub:#,##0}đ, tối đa {cap:#,##0}đ)";
        }
    }

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        var cfg = _configProvider?.Current;
        decimal minSubtotal = cfg is not null ? cfg.BulkOrderMinimumSubtotal : MinimumSubtotal;
        decimal discountRate = cfg is not null ? cfg.BulkOrderDiscountPercent / 100m : DiscountRate;
        decimal maxCap = cfg is not null ? cfg.BulkOrderMaxDiscountCap : MaxDiscountCap;

        if (invoice.Subtotal < minSubtotal)
        {
            return 0m;
        }

        decimal rawDiscount = Math.Round(invoice.Subtotal * discountRate, 0, MidpointRounding.AwayFromZero);
        decimal cappedDiscount = Math.Min(rawDiscount, maxCap);
        return Math.Min(cappedDiscount, invoice.Subtotal);
    }
}
