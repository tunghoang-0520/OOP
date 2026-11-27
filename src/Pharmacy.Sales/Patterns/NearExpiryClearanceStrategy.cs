using Pharmacy.Sales.Domain;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// GoF Strategy #4 (BR12 — Mở rộng OCP không sửa code cũ):
/// Ưu đãi giải phóng lô thuốc cận date (<= 30 ngày) giúp thu hồi vốn thay vì chịu thiệt hại tiêu hủy 100%.
/// Giảm 10% cho đơn từ 100.000 VNĐ, tối đa 150.000 VNĐ (làm tròn decimal MidpointRounding.AwayFromZero).
/// </summary>
public sealed class NearExpiryClearanceStrategy : IDiscountStrategy
{
    public const string StrategyCode = "NEAR_EXPIRY_10";
    public const decimal MinimumSubtotal = 100_000m;
    public const decimal DiscountRate = 0.10m;
    public const decimal MaxDiscountCap = 150_000m;

    public string Code => StrategyCode;
    public string DisplayName => "Ưu đãi xả hàng lô cận date (-10%, đơn ≥ 100.000đ, tối đa 150.000đ)";

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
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
