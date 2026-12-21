using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Cầu nối GoF Strategy cho các Chương trình Khuyến mãi động từ Danh mục dbo.Promotion (BFD 2.4 &amp; 4.2, BR14).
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

    public bool RequiresDrugDetails => true;

    public Promotion? AssociatedPromotion => Promotion;

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        if (!Promotion.HasRemainingUsage() || !Promotion.IsEligibleForCustomer(customer))
        {
            return 0m;
        }

        return Promotion.CalculateDiscountAmount(invoice.DocumentDate, invoice.Subtotal);
    }

    public decimal CalculateDiscountForDrugs(
        Invoice invoice,
        Customer? customer,
        IReadOnlyDictionary<int, DrugSummaryDto> drugMap)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(drugMap);

        if (!Promotion.HasRemainingUsage() || !Promotion.IsEligibleForCustomer(customer))
        {
            return 0m;
        }

        if (Promotion.ApplicableScope == PromotionApplicableScope.All || invoice.Items.Count == 0)
        {
            return Promotion.CalculateDiscountAmount(invoice.DocumentDate, invoice.Subtotal);
        }

        var itemLines = new List<(DrugSummaryDto Drug, decimal LineAmount)>(invoice.Items.Count);
        foreach (InvoiceItem item in invoice.Items)
        {
            if (drugMap.TryGetValue(item.DrugId, out DrugSummaryDto? drug))
            {
                itemLines.Add((drug, item.LineTotal));
            }
        }

        return Promotion.CalculateDiscountForItems(
            invoice.DocumentDate,
            itemLines,
            customer,
            minOrderCheckSubtotal: invoice.Subtotal);
    }

    public static string ExtractPromotionCode(string strategyCode)
    {
        string trimmed = strategyCode.Trim();
        return trimmed.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[CodePrefix.Length..].Trim()
            : trimmed;
    }
}
