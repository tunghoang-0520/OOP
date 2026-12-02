using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts.Dtos;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Chiến lược cộng dồn nối tiếp: áp dụng giảm giá hạng thành viên trên Subtotal trước,
/// sau đó áp dụng mã khuyến mãi danh mục (BR14) trên phần tiền còn lại
/// (vẫn kiểm tra điều kiện đơn tối thiểu theo Subtotal gốc).
/// </summary>
public sealed class MemberTierAndPromotionDiscountStrategy : IDiscountStrategy
{
    public const string CodePrefix = "MT+KM:";

    private readonly IDiscountStrategy _memberTierStrategy;

    public Promotion Promotion { get; }

    public MemberTierAndPromotionDiscountStrategy(
        IDiscountStrategy memberTierStrategy,
        Promotion promotion)
    {
        ArgumentNullException.ThrowIfNull(memberTierStrategy);
        ArgumentNullException.ThrowIfNull(promotion);

        _memberTierStrategy = memberTierStrategy;
        Promotion = promotion;
    }

    public string Code => $"{CodePrefix}{Promotion.PromotionCode}";

    public string DisplayName =>
        $"Hạng TV + [CTKM] {Promotion.PromotionCode} — {Promotion.ProgramName} ({Promotion.GetDiscountSummary()})";

    public decimal CalculateDiscount(Invoice invoice, Customer? customer)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        if (invoice.Subtotal <= 0m)
        {
            return 0m;
        }

        decimal memberDiscount = _memberTierStrategy.CalculateDiscount(invoice, customer);
        memberDiscount = Math.Clamp(memberDiscount, 0m, invoice.Subtotal);

        decimal remainingAmount = invoice.Subtotal - memberDiscount;
        if (remainingAmount <= 0m)
        {
            return memberDiscount;
        }

        if (!Promotion.HasRemainingUsage() || !Promotion.IsEligibleForCustomer(customer))
        {
            return memberDiscount;
        }

        decimal promoDiscount = Promotion.CalculateDiscountAmount(
            invoice.DocumentDate,
            remainingAmount,
            minOrderCheckSubtotal: invoice.Subtotal);

        return Math.Min(invoice.Subtotal, memberDiscount + promoDiscount);
    }

    public decimal CalculateDiscountForDrugs(
        Invoice invoice,
        Customer? customer,
        IReadOnlyDictionary<int, DrugSummaryDto> drugMap)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(drugMap);

        if (invoice.Subtotal <= 0m)
        {
            return 0m;
        }

        decimal memberDiscount = _memberTierStrategy.CalculateDiscount(invoice, customer);
        memberDiscount = Math.Clamp(memberDiscount, 0m, invoice.Subtotal);

        decimal remainingAmount = invoice.Subtotal - memberDiscount;
        if (remainingAmount <= 0m)
        {
            return memberDiscount;
        }

        if (!Promotion.HasRemainingUsage() || !Promotion.IsEligibleForCustomer(customer))
        {
            return memberDiscount;
        }

        if (Promotion.ApplicableScope == PromotionApplicableScope.All || invoice.Items.Count == 0)
        {
            decimal allScopeDiscount = Promotion.CalculateDiscountAmount(
                invoice.DocumentDate,
                remainingAmount,
                minOrderCheckSubtotal: invoice.Subtotal);
            return Math.Min(invoice.Subtotal, memberDiscount + allScopeDiscount);
        }

        var itemLines = new List<(DrugSummaryDto Drug, decimal LineAmount)>(invoice.Items.Count);
        foreach (InvoiceItem item in invoice.Items)
        {
            if (drugMap.TryGetValue(item.DrugId, out DrugSummaryDto? drug))
            {
                itemLines.Add((drug, item.LineTotal));
            }
        }

        decimal promoDiscount = Promotion.CalculateDiscountForItems(
            invoice.DocumentDate,
            itemLines,
            customer,
            minOrderCheckSubtotal: invoice.Subtotal);

        promoDiscount = Math.Min(promoDiscount, remainingAmount);
        return Math.Min(invoice.Subtotal, memberDiscount + promoDiscount);
    }

    public static bool HasPrefix(string strategyCode)
    {
        return strategyCode.Trim().StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase);
    }

    public static string ExtractPromotionCode(string strategyCode)
    {
        string trimmed = strategyCode.Trim();
        return trimmed.StartsWith(CodePrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[CodePrefix.Length..].Trim()
            : trimmed;
    }
}
