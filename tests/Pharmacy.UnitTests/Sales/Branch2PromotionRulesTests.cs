using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests kiểm chứng các quy tắc khuyến mãi mở rộng (Branch 2):
/// - Phạm vi áp dụng (All / Category / Drug) và ràng buộc TargetCategoryId / TargetDrugId
/// - Giới hạn lượt sử dụng (UsageLimit / UsedCount), IncrementUsage &amp; DecrementUsage
/// - Hạng thành viên tối thiểu (MinMemberTier)
/// - Tính giảm giá theo danh sách dòng hàng (CalculateDiscountForItems) loại trừ thuốc kê đơn
/// - CatalogPromotionDiscountStrategy chặn khi hết lượt hoặc chưa đạt hạng thành viên
/// </summary>
public sealed class Branch2PromotionRulesTests
{
    private static readonly DateTime DefaultStartDate = new(2026, 11, 1);
    private static readonly DateTime DefaultEndDate = new(2026, 11, 30);
    private static readonly DateTime DefaultSaleDate = new(2026, 11, 15);

    private static DrugSummaryDto CreateDrug(
        int drugId,
        int drugGroupId,
        bool isPrescriptionDrug = false,
        decimal listPrice = 100_000m)
    {
        return new DrugSummaryDto(
            DrugId: drugId,
            DrugCode: $"THUOC-{drugId:D3}",
            DrugName: $"Thuốc test {drugId}",
            DrugGroupId: drugGroupId,
            ActiveIngredient: "Paracetamol",
            Unit: "Hộp",
            ListPrice: listPrice,
            MinimumStockLevel: 10,
            TotalAvailableStock: 100,
            IsActive: true,
            IsPrescriptionDrug: isPrescriptionDrug);
    }

    private static Customer CreateCustomer(int loyaltyPoints)
    {
        return new Customer(
            customerCode: $"KH-{loyaltyPoints}",
            fullName: "Nguyễn Văn A",
            phoneNumber: "0901234567",
            loyaltyPoints: loyaltyPoints);
    }

    [Fact]
    public void Promotion_ScopeAndUsageValidation_ThrowsExpectedExceptions()
    {
        // Category without TargetCategoryId
        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-CAT-NOID",
            "Khuyến mãi nhóm thiếu ID",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Category,
            targetCategoryId: null));

        // Category with invalid TargetCategoryId (<= 0)
        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-CAT-ZERO",
            "Khuyến mãi nhóm ID <= 0",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Category,
            targetCategoryId: 0));

        // Category with TargetDrugId
        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-CAT-DRUG",
            "Khuyến mãi nhóm có TargetDrugId",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Category,
            targetCategoryId: 5,
            targetDrugId: 10));

        // Drug without TargetDrugId
        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-DRUG-NOID",
            "Khuyến mãi thuốc thiếu ID",
            PromotionDiscountType.FixedAmount,
            20_000m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Drug,
            targetDrugId: null));

        // UsageLimit <= 0
        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-LIMIT-0",
            "Giới hạn 0 lượt",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            usageLimit: 0));

        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-LIMIT-NEG",
            "Giới hạn âm",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            usageLimit: -5));

        // UsedCount > UsageLimit
        Assert.Throws<BusinessRuleException>(() => new Promotion(
            "KM-USED-OVER",
            "Vượt giới hạn lượt",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            usageLimit: 3,
            usedCount: 4));

        // Valid Category & Drug promotions construct cleanly
        var categoryPromo = new Promotion(
            "KM-CAT-OK",
            "Nhóm hợp lệ",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Category,
            targetCategoryId: 2);
        Assert.Equal(PromotionApplicableScope.Category, categoryPromo.ApplicableScope);
        Assert.Equal(2, categoryPromo.TargetCategoryId);

        var drugPromo = new Promotion(
            "KM-DRUG-OK",
            "Thuốc hợp lệ",
            PromotionDiscountType.FixedAmount,
            15_000m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Drug,
            targetDrugId: 7);
        Assert.Equal(PromotionApplicableScope.Drug, drugPromo.ApplicableScope);
        Assert.Equal(7, drugPromo.TargetDrugId);
    }

    [Fact]
    public void Promotion_UsageLimitAndUsedCount_EnforcesRemainingEffectiveIncrementAndDecrement()
    {
        // Arrange
        var promo = new Promotion(
            "KM-USAGE",
            "Giới hạn 2 lượt",
            PromotionDiscountType.FixedAmount,
            25_000m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            usageLimit: 2,
            usedCount: 1);

        // Assert initial state (1 / 2)
        Assert.True(promo.HasRemainingUsage());
        Assert.True(promo.IsEffectiveOn(DefaultSaleDate));

        // Act: Increment to limit (2 / 2)
        promo.IncrementUsage(DefaultSaleDate);
        Assert.Equal(2, promo.UsedCount);
        Assert.False(promo.HasRemainingUsage());
        Assert.False(promo.IsEffectiveOn(DefaultSaleDate));

        // Assert: Increment past limit throws BusinessRuleException
        Assert.Throws<BusinessRuleException>(() => promo.IncrementUsage(DefaultSaleDate));

        // Act & Assert: DecrementUsage restores availability and never goes below 0
        promo.DecrementUsage(DefaultSaleDate);
        Assert.Equal(1, promo.UsedCount);
        Assert.True(promo.HasRemainingUsage());
        Assert.True(promo.IsEffectiveOn(DefaultSaleDate));

        promo.DecrementUsage(DefaultSaleDate);
        Assert.Equal(0, promo.UsedCount);

        promo.DecrementUsage(DefaultSaleDate);
        Assert.Equal(0, promo.UsedCount);
    }

    [Fact]
    public void Promotion_MinMemberTier_ChecksNullAndCustomerTierThresholds()
    {
        // Arrange: yêu cầu tối thiểu hạng Gold (LoyaltyPoints >= 500)
        var goldPromo = new Promotion(
            "KM-GOLD",
            "Ưu đãi hạng Vàng",
            PromotionDiscountType.Percentage,
            15m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            minMemberTier: CustomerTier.Gold);

        Customer standardCustomer = CreateCustomer(loyaltyPoints: 0);    // Standard
        Customer silverCustomer = CreateCustomer(loyaltyPoints: 100);    // Silver
        Customer goldCustomer = CreateCustomer(loyaltyPoints: 500);      // Gold
        Customer vipCustomer = CreateCustomer(loyaltyPoints: 1000);      // VIP

        // Act & Assert
        Assert.False(goldPromo.IsEligibleForCustomer(null));
        Assert.False(goldPromo.IsEligibleForCustomer(standardCustomer));
        Assert.False(goldPromo.IsEligibleForCustomer(silverCustomer));
        Assert.True(goldPromo.IsEligibleForCustomer(goldCustomer));
        Assert.True(goldPromo.IsEligibleForCustomer(vipCustomer));

        // Khi không đặt MinMemberTier, khách vãng lai (null) vẫn đủ điều kiện
        var openPromo = new Promotion(
            "KM-OPEN",
            "Ưu đãi chung",
            PromotionDiscountType.Percentage,
            10m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            minMemberTier: null);
        Assert.True(openPromo.IsEligibleForCustomer(null));
    }

    [Fact]
    public void CalculateDiscountForItems_CategoryScope_DiscountsOnlyMatchingNonPrescriptionItems()
    {
        // Arrange: Giảm 20% cho nhóm thuốc 10 (không kê đơn)
        var categoryPromo = new Promotion(
            "KM-CAT-10",
            "Giảm 20% nhóm 10",
            PromotionDiscountType.Percentage,
            20m,
            maxDiscountAmount: null,
            minOrderAmount: 0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Category,
            targetCategoryId: 10);

        DrugSummaryDto otcMatching = CreateDrug(drugId: 1, drugGroupId: 10, isPrescriptionDrug: false);
        DrugSummaryDto rxMatching = CreateDrug(drugId: 2, drugGroupId: 10, isPrescriptionDrug: true);
        DrugSummaryDto otcOtherGroup = CreateDrug(drugId: 3, drugGroupId: 20, isPrescriptionDrug: false);

        // Mix: chỉ dòng 1 (100,000đ) thuộc nhóm 10 và !IsPrescriptionDrug -> 20% * 100,000 = 20,000đ
        decimal mixedDiscount = categoryPromo.CalculateDiscountForItems(
            DefaultSaleDate,
            [
                (otcMatching, 100_000m),
                (rxMatching, 300_000m),
                (otcOtherGroup, 200_000m)
            ],
            customer: null);
        Assert.Equal(20_000m, mixedDiscount);

        // Nếu các thuốc khớp nhóm đều là thuốc kê đơn -> trả về 0m
        decimal rxOnlyDiscount = categoryPromo.CalculateDiscountForItems(
            DefaultSaleDate,
            [
                (rxMatching, 300_000m),
                (otcOtherGroup, 200_000m)
            ],
            customer: null);
        Assert.Equal(0m, rxOnlyDiscount);
    }

    [Fact]
    public void CalculateDiscountForItems_DrugScope_DiscountsOnlyMatchingNonPrescriptionTargetDrug()
    {
        // Arrange: Giảm 10% cho thuốc ID = 55
        var drugPromo = new Promotion(
            "KM-DRUG-55",
            "Giảm 10% thuốc 55",
            PromotionDiscountType.Percentage,
            10m,
            maxDiscountAmount: null,
            minOrderAmount: 0m,
            DefaultStartDate,
            DefaultEndDate,
            applicableScope: PromotionApplicableScope.Drug,
            targetDrugId: 55);

        DrugSummaryDto targetOtc = CreateDrug(drugId: 55, drugGroupId: 1, isPrescriptionDrug: false);
        DrugSummaryDto otherOtc = CreateDrug(drugId: 56, drugGroupId: 1, isPrescriptionDrug: false);

        // Chỉ giảm 10% trên thuốc 55 (150,000đ -> 15,000đ), bỏ qua thuốc 56 (250,000đ)
        decimal discount = drugPromo.CalculateDiscountForItems(
            DefaultSaleDate,
            [
                (targetOtc, 150_000m),
                (otherOtc, 250_000m)
            ],
            customer: null);
        Assert.Equal(15_000m, discount);

        // Nếu thuốc mục tiêu là thuốc kê đơn -> không được giảm (0m)
        DrugSummaryDto targetRx = CreateDrug(drugId: 55, drugGroupId: 1, isPrescriptionDrug: true);
        decimal rxDiscount = drugPromo.CalculateDiscountForItems(
            DefaultSaleDate,
            [
                (targetRx, 150_000m),
                (otherOtc, 250_000m)
            ],
            customer: null);
        Assert.Equal(0m, rxDiscount);
    }

    [Fact]
    public void CatalogPromotionDiscountStrategy_ReturnsZero_WhenExhaustedOrCustomerTierBelowMinimum()
    {
        // Arrange 1: Hết lượt sử dụng (UsedCount == UsageLimit)
        var exhaustedPromo = new Promotion(
            "KM-FULL",
            "Đã hết lượt",
            PromotionDiscountType.Percentage,
            15m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            usageLimit: 5,
            usedCount: 5);
        var exhaustedStrategy = new CatalogPromotionDiscountStrategy(exhaustedPromo);

        var invoice = new Invoice("HD-STRAT-01", DefaultSaleDate, createdByUserId: 1);
        invoice.AddLineItem(drugId: 10, batchId: 1, quantity: 2, historicalUnitPrice: 100_000m, historicalCostPrice: 60_000m);

        var drugMap = new Dictionary<int, DrugSummaryDto>
        {
            [10] = CreateDrug(drugId: 10, drugGroupId: 1, isPrescriptionDrug: false)
        };

        Customer vipCustomer = CreateCustomer(loyaltyPoints: 1000);

        Assert.Equal(0m, exhaustedStrategy.CalculateDiscount(invoice, vipCustomer));
        Assert.Equal(0m, exhaustedStrategy.CalculateDiscountForDrugs(invoice, vipCustomer, drugMap));

        // Arrange 2: Còn lượt nhưng hạng khách hàng dưới MinMemberTier (Gold)
        var tierPromo = new Promotion(
            "KM-GOLD-ONLY",
            "Chỉ dành cho Gold+",
            PromotionDiscountType.Percentage,
            15m,
            null,
            0m,
            DefaultStartDate,
            DefaultEndDate,
            minMemberTier: CustomerTier.Gold,
            usageLimit: 10,
            usedCount: 0);
        var tierStrategy = new CatalogPromotionDiscountStrategy(tierPromo);

        Customer silverCustomer = CreateCustomer(loyaltyPoints: 150);

        Assert.Equal(0m, tierStrategy.CalculateDiscount(invoice, customer: null));
        Assert.Equal(0m, tierStrategy.CalculateDiscount(invoice, silverCustomer));
        Assert.Equal(0m, tierStrategy.CalculateDiscountForDrugs(invoice, silverCustomer, drugMap));

        // Khi đạt hạng Gold -> tính giảm giá bình thường (15% * 200,000 = 30,000đ)
        Customer goldCustomer = CreateCustomer(loyaltyPoints: 500);
        Assert.Equal(30_000m, tierStrategy.CalculateDiscount(invoice, goldCustomer));
        Assert.Equal(30_000m, tierStrategy.CalculateDiscountForDrugs(invoice, goldCustomer, drugMap));
    }
}
