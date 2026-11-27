using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Danh mục Khuyến mãi (BFD 2.4 &amp; 4.2, BR14):
/// - UT29: BVA biên ngày bắt đầu/kết thúc, tỷ lệ % (0 / 100 / 101), trần MaxDiscountAmount, MinOrderAmount,
///         làm tròn decimal AwayFromZero và CatalogPromotionDiscountStrategy + DiscountStrategyResolver.
/// - UT30: RBAC tầng Service (chặn Pharmacist &amp; WarehouseManager tạo/sửa/khóa CTKM; cho phép tra cứu)
///         và PharmacyCheckoutFacade chặn CTKM hết hạn / bị khóa (BR14) trước khi mở Transaction.
/// </summary>
public sealed class PromotionServiceTests
{
    [Fact]
    public void UT29_KhuyenMai_EnforcesBR14BoundariesDatesPercentCapAndCatalogStrategy()
    {
        // Arrange — Kiểm tra các biên không hợp lệ của BR14 khi khởi tạo
        var startDate = new DateTime(2026, 11, 1);
        var endDate = new DateTime(2026, 11, 30);

        Assert.Throws<BusinessRuleException>(() => new Promotion(
            "KM-BAD-DATE", "Sai ngày", PromotionDiscountType.Percentage, 10m, null, 0m,
            startDate: new DateTime(2026, 11, 10), endDate: new DateTime(2026, 11, 9)));

        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-PCT-0", "Tỷ lệ 0%", PromotionDiscountType.Percentage, 0m, null, 0m, startDate, endDate));

        Assert.Throws<BusinessRuleException>(() => new Promotion(
            "KM-PCT-101", "Tỷ lệ 101%", PromotionDiscountType.Percentage, 101m, null, 0m, startDate, endDate));

        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-BAD-CAP", "Trần 0", PromotionDiscountType.Percentage, 10m, maxDiscountAmount: 0m, 0m, startDate, endDate));

        Assert.Throws<ValidationDomainException>(() => new Promotion(
            "KM-BAD-MIN", "Đơn tối thiểu âm", PromotionDiscountType.FixedAmount, 20_000m, null, minOrderAmount: -1m, startDate, endDate));

        // Biên hợp lệ 100%
        var fullPercent = new Promotion(
            "KM-PCT-100", "Biên 100%", PromotionDiscountType.Percentage, 100m, maxDiscountAmount: 50_000m, minOrderAmount: 0m, startDate, endDate);
        Assert.Equal(50_000m, fullPercent.CalculateDiscountAmount(startDate, 80_000m));

        // Arrange — CTKM giảm % (15%, tối đa 120,000đ, đơn >= 200,000đ) và CTKM giảm cố định (50,000đ, đơn >= 30,000đ)
        var percentPromo = new Promotion(
            promotionCode: "KM-THANG11-15",
            programName: "Ưu đãi tháng 11 (-15%)",
            discountType: PromotionDiscountType.Percentage,
            discountValue: 15m,
            maxDiscountAmount: 120_000m,
            minOrderAmount: 200_000m,
            startDate: startDate,
            endDate: endDate,
            isActive: true,
            id: 1);

        var fixedPromo = new Promotion(
            promotionCode: "KM-GIAM50K",
            programName: "Giảm thẳng 50.000đ",
            discountType: PromotionDiscountType.FixedAmount,
            discountValue: 50_000m,
            maxDiscountAmount: null,
            minOrderAmount: 30_000m,
            startDate: startDate,
            endDate: endDate,
            isActive: true,
            id: 2);

        // Act & Assert 1 — BVA biên ngày bắt đầu / kết thúc
        Assert.False(percentPromo.IsEffectiveOn(new DateTime(2026, 10, 31)));
        Assert.Equal(0m, percentPromo.CalculateDiscountAmount(new DateTime(2026, 10, 31), 500_000m));

        Assert.True(percentPromo.IsEffectiveOn(new DateTime(2026, 11, 1)));
        Assert.True(percentPromo.IsEffectiveOn(new DateTime(2026, 11, 30)));

        Assert.False(percentPromo.IsEffectiveOn(new DateTime(2026, 12, 1)));
        Assert.Equal(0m, percentPromo.CalculateDiscountAmount(new DateTime(2026, 12, 1), 500_000m));

        // Act & Assert 2 — BVA MinOrderAmount, làm tròn decimal AwayFromZero & trần MaxDiscountAmount
        Assert.Equal(0m, percentPromo.CalculateDiscountAmount(startDate, 199_999m));      // dưới ngưỡng 200k
        Assert.Equal(30_000m, percentPromo.CalculateDiscountAmount(startDate, 200_000m)); // 200,000 * 15% = 30,000
        Assert.Equal(30_002m, percentPromo.CalculateDiscountAmount(startDate, 200_010m)); // 200,010 * 15% = 30,001.5 -> 30,002
        Assert.Equal(120_000m, percentPromo.CalculateDiscountAmount(endDate, 1_000_000m)); // 150,000 -> trần 120,000

        // Act & Assert 3 — FixedAmount không vượt quá Subtotal
        Assert.Equal(0m, fixedPromo.CalculateDiscountAmount(startDate, 29_999m));
        Assert.Equal(40_000m, fixedPromo.CalculateDiscountAmount(startDate, 40_000m)); // không vượt 40,000đ
        Assert.Equal(50_000m, fixedPromo.CalculateDiscountAmount(startDate, 500_000m));

        // Act & Assert 4 — CatalogPromotionDiscountStrategy & DiscountStrategyResolver (song song 4 Strategy OCP)
        var promoRepoMock = new Mock<IPromotionRepository>(MockBehavior.Strict);
        promoRepoMock.Setup(r => r.Search(null, null, true, new DateTime(2026, 11, 15), null))
            .Returns([percentPromo, fixedPromo]);
        promoRepoMock.Setup(r => r.GetByCode("KM-THANG11-15", null)).Returns(percentPromo);

        var resolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], promoRepoMock.Object);

        Assert.Equal(4, resolver.GetAllStrategies().Count);
        Assert.Equal(6, resolver.GetAllStrategiesWithCatalogPromotions(new DateTime(2026, 11, 15)).Count);

        IDiscountStrategy resolvedByPrefixed = resolver.Resolve("KM:KM-THANG11-15");
        IDiscountStrategy resolvedByRaw = resolver.Resolve("KM-THANG11-15");
        Assert.IsType<CatalogPromotionDiscountStrategy>(resolvedByPrefixed);
        Assert.Equal("KM:KM-THANG11-15", resolvedByPrefixed.Code);
        Assert.Equal("KM:KM-THANG11-15", resolvedByRaw.Code);

        var draftInvoice = new Invoice("HD-UT29", new DateTime(2026, 11, 15, 10, 0, 0), createdByUserId: 3);
        draftInvoice.AddLineItem(drugId: 1, batchId: 1, quantity: 1, historicalUnitPrice: 500_000m, historicalCostPrice: 300_000m);
        Assert.Equal(75_000m, resolvedByPrefixed.CalculateDiscount(draftInvoice, customer: null));
    }

    [Fact]
    public void UT30_PromotionService_AndCheckoutFacade_EnforceRbacAndBR14Validity()
    {
        // Arrange 1 — RBAC trên PromotionService: Pharmacist & WarehouseManager bị chặn Create/Update/Deactivate
        var promoRepoMock = new Mock<IPromotionRepository>(MockBehavior.Strict);
        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var warehouseContext = new CurrentUserContext();
        warehouseContext.SetCurrentUser(2, "kho01", "Dược sĩ Kho", UserRole.WarehouseManager);

        var adminContext = new CurrentUserContext();
        adminContext.SetCurrentUser(1, "admin", "Chủ nhà thuốc", UserRole.Admin);

        var pharmacistService = new PromotionService(promoRepoMock.Object, pharmacistContext);
        var warehouseService = new PromotionService(promoRepoMock.Object, warehouseContext);
        var adminService = new PromotionService(promoRepoMock.Object, adminContext);

        var startDate = new DateTime(2026, 11, 1);
        var endDate = new DateTime(2026, 12, 31);

        // Act & Assert 1 — Chặn Pharmacist & WarehouseManager ghi dữ liệu
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistService.CreatePromotion("KM-NEW", "Test", PromotionDiscountType.Percentage, 10m, 100_000m, 0m, startDate, endDate));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistService.UpdatePromotion(1, "Test", PromotionDiscountType.Percentage, 10m, 100_000m, 0m, startDate, endDate));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistService.SetPromotionActive(1, false));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.CreatePromotion("KM-NEW", "Test", PromotionDiscountType.Percentage, 10m, 100_000m, 0m, startDate, endDate));

        promoRepoMock.Verify(r => r.Insert(It.IsAny<Promotion>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        promoRepoMock.Verify(r => r.Update(It.IsAny<Promotion>(), It.IsAny<IUnitOfWork?>()), Times.Never);

        // Act & Assert 2 — Pharmacist được phép tra cứu CTKM hiệu lực
        var activePromo = new Promotion("KM-ACT", "Đang chạy", PromotionDiscountType.FixedAmount, 30_000m, null, 200_000m, startDate, endDate, isActive: true, id: 1);
        promoRepoMock.Setup(r => r.Search(null, null, true, new DateTime(2026, 11, 20), null)).Returns([activePromo]);
        IReadOnlyList<Promotion> visibleToPharmacist = pharmacistService.GetEffectivePromotions(new DateTime(2026, 11, 20));
        Assert.Single(visibleToPharmacist);
        Assert.Equal("KM-ACT", visibleToPharmacist[0].PromotionCode);

        // Act & Assert 3 — Admin tạo thành công & chặn trùng mã
        promoRepoMock.Setup(r => r.GetByCode("KM-WINTER", null)).Returns((Promotion?)null);
        promoRepoMock.Setup(r => r.Insert(It.IsAny<Promotion>(), null)).Callback<Promotion, IUnitOfWork?>((promotion, _) => promotion.SetId(10)).Returns(10);

        Promotion created = adminService.CreatePromotion("km-winter", "Khuyến mãi đông", PromotionDiscountType.Percentage, 12m, 100_000m, 150_000m, startDate, endDate);
        Assert.Equal(10, created.Id);
        Assert.Equal("KM-WINTER", created.PromotionCode);

        promoRepoMock.Setup(r => r.GetByCode("KM-ACT", null)).Returns(activePromo);
        Assert.Throws<BusinessRuleException>(() =>
            adminService.CreatePromotion("KM-ACT", "Trùng mã", PromotionDiscountType.Percentage, 10m, null, 0m, startDate, endDate));

        // Arrange & Act 4 — PharmacyCheckoutFacade chặn CTKM đã hết hạn / bị khóa (BR14) trước khi mở Transaction
        var expiredPromo = new Promotion(
            "KM-EXPIRED", "Hết hạn tháng 9", PromotionDiscountType.Percentage, 15m, 150_000m, 100_000m,
            new DateTime(2026, 9, 1), new DateTime(2026, 9, 30), isActive: true, id: 3);

        var facadePromoRepo = new Mock<IPromotionRepository>(MockBehavior.Strict);
        facadePromoRepo.Setup(r => r.GetByCode("KM-EXPIRED", null)).Returns(expiredPromo);

        var resolver = new DiscountStrategyResolver([new NoDiscountStrategy()], facadePromoRepo.Object);
        var inventoryServiceMock = new Mock<IInventoryService>(MockBehavior.Strict);
        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        var invoiceRepoMock = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        var prescriptionRepoMock = new Mock<IPrescriptionRepository>(MockBehavior.Strict);
        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            prescriptionRepoMock.Object,
            customerRepoMock.Object,
            resolver,
            uowMock.Object,
            eventBusMock.Object,
            pharmacistContext);

        var saleRequest = new CompleteSaleRequest(
            InvoiceCode: "HD-UT30-EXP",
            Items: [new SaleItemRequest(1, 2)],
            DiscountStrategyCode: "KM:KM-EXPIRED",
            SaleDate: new DateTime(2026, 11, 25, 9, 30, 0));

        BusinessRuleException ruleEx = Assert.Throws<BusinessRuleException>(() => facade.CompleteSale(saleRequest));
        Assert.Contains("BR14", ruleEx.Message, StringComparison.OrdinalIgnoreCase);
        uowMock.Verify(u => u.BeginTransaction(), Times.Never);
        inventoryServiceMock.Verify(
            s => s.AllocateAndDeductFefo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork>()),
            Times.Never);
    }
}
