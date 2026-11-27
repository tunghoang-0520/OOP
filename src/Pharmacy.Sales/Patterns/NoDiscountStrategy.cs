using Pharmacy.Sales.Domain;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Chiến lược mặc định: không áp dụng giảm giá.
/// </summary>
public sealed class NoDiscountStrategy : IDiscountStrategy
{
    public const string StrategyCode = "NONE";

    public string Code => StrategyCode;
    public string DisplayName => "Không giảm giá";

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        return 0m;
    }
}
