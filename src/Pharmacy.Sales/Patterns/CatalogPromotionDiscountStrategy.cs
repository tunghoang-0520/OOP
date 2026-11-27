using Pharmacy.Sales.Domain;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Cầu nối GoF Strategy cho các Chương trình Khuyến mãi động từ Danh mục dbo.KhuyenMai (BFD 2.4 &amp; 4.2, BR14).
/// Song song với 4 Concrete Strategy OCP hiện có (NoDiscount, MemberTier, BulkOrder, NearExpiryClearance)
/// mà không làm ảnh hưởng điểm diễn tập Live OCP (HolidayDiscountStrategy).
/// </summary>
public sealed class CatalogPromotionDiscountStrategy : IDiscountStrategy
{
    public const string CodePrefix = "KM:";

    public Promotion Promotion { get; }

    public CatalogPromotionDiscountStrategy(Promotion promotion)
    {
        ArgumentNullException.ThrowIfNull(promotion);
        Promotion = promotion;
    }

    public string Code => $"{CodePrefix}{Promotion.PromotionCode}";

    public string DisplayName =>
        $"[CTKM] {Promotion.PromotionCode} — {Promotion.ProgramName} ({Promotion.GetDiscountSummary()})";

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        return Promotion.CalculateDiscountAmount(invoice.DocumentDate, invoice.Subtotal);
    }

    public static string ExtractPromotionCode(string strategyCode)
    {
        string trimmed = strategyCode.Trim();
        return trimmed.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[CodePrefix.Length..].Trim()
            : trimmed;
    }
}
