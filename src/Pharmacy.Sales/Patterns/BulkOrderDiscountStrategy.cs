using Pharmacy.Sales.Domain;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Chiến lược giảm giá đơn hàng giá trị lớn:
/// Áp dụng khi Subtotal &gt;= 1.000.000 VNĐ, giảm 5%, tối đa 200.000 VNĐ (làm tròn decimal chuẩn MidpointRounding.AwayFromZero).
/// </summary>
public sealed class BulkOrderDiscountStrategy : IDiscountStrategy
{
    public const string StrategyCode = "BULK_ORDER";
    public const decimal MinimumSubtotal = 1_000_000m;
    public const decimal DiscountRate = 0.05m;
    public const decimal MaxDiscountCap = 200_000m;

    public string Code => StrategyCode;
    public string DisplayName => "Giảm 5% đơn hàng lớn (≥ 1.000.000đ, tối đa 200.000đ)";

    public decimal CalculateDiscount(HoaDon invoice, KhachHang? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        if (invoice.Subtotal < MinimumSubtotal)
        {
            return 0m;
        }

        decimal rawDiscount = Math.Round(invoice.Subtotal * DiscountRate, 0, MidpointRounding.AwayFromZero);
        decimal cappedDiscount = Math.Min(rawDiscount, MaxDiscountCap);
        return Math.Min(cappedDiscount, invoice.Subtotal);
    }
}
