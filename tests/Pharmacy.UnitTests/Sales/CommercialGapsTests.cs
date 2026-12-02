using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Unit Tests cho các tính năng thương mại bổ sung:
/// PriceBook &amp; PriceBookService, CustomerDebtPayment &amp; CustomerDebtPaymentService,
/// và SaleItemRequest (ConversionRate &amp; OverrideUnitPrice) trong PharmacyCheckoutFacade.
/// </summary>
public sealed class CommercialGapsTests
{
    private static readonly DateTime NowTime = new(2026, 12, 2, 10, 0, 0);

    #region 1. PriceBook & PriceBookService

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void PriceBook_EmptyOrWhitespaceCode_ThrowsValidationDomainException(string invalidCode)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new PriceBook(invalidCode, "Bảng giá VIP"));
    }

    [Fact]
    public void PriceBook_LowercaseCodeWithWhitespace_NormalizesToTrimmedUppercase()
    {
        var priceBook = new PriceBook("  pb_vip_2026 ", "Bảng giá VIP");

        Assert.Equal("PB_VIP_2026", priceBook.PriceBookCode);
    }

    [Fact]
    public void PriceBook_EndDateBeforeStartDate_ThrowsValidationDomainException()
    {
        DateTime startDate = new(2026, 12, 10);
        DateTime endDate = new(2026, 12, 9);

        Assert.Throws<ValidationDomainException>(() =>
            new PriceBook(
                "PB_DATE",
                "Bảng giá sai ngày",
                startDate: startDate,
                endDate: endDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5000)]
    public void PriceBookItem_NonPositiveCustomPrice_ThrowsValidationDomainException(decimal invalidPrice)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new PriceBookItem(drugId: 1, customPrice: invalidPrice));
    }

    [Fact]
    public void PriceBook_DuplicateDrugIdInItems_ThrowsValidationDomainException()
    {
        PriceBookItem[] duplicateItems =
        [
            new PriceBookItem(drugId: 5, customPrice: 18_000m),
            new PriceBookItem(drugId: 5, customPrice: 17_500m)
        ];

        Assert.Throws<ValidationDomainException>(() =>
            new PriceBook("PB_DUP", "Bảng giá trùng thuốc", items: duplicateItems));
    }

    [Fact]
    public void PriceBookService_PharmacistBlockedFromCreateUpdateSetActive()
    {
        (PriceBookService service, Mock<IPriceBookRepository> repoMock, _) =
            CreatePriceBookService(UserRole.Pharmacist);

        repoMock.Setup(r => r.GetById(1, null)).Returns(new PriceBook("PB01", "Bảng giá 1", id: 1));
        PriceBookService.PriceBookItemInput[] inputs = [new PriceBookService.PriceBookItemInput(1, 20_000m)];

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.Create("PB02", "Bảng giá 2", null, null, null, null, false, null, inputs));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.Update(1, "Bảng giá 1 sửa", null, null, null, null, false, null, inputs));

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.SetActive(1, false));
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.WarehouseManager)]
    public void PriceBookService_AdminAndWarehouseManagerAllowed_CreateUpdateSetActive(UserRole allowedRole)
    {
        (PriceBookService service, Mock<IPriceBookRepository> repoMock, Mock<IInventoryQueryService> inventoryQueryMock) =
            CreatePriceBookService(allowedRole);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(CreateDrugSummary(drugId: 1, listPrice: 25_000m));

        PriceBook? stored = null;
        repoMock.Setup(r => r.GetByCode("PB_VIP", null)).Returns((PriceBook?)null);
        repoMock
            .Setup(r => r.Insert(It.IsAny<PriceBook>(), null))
            .Callback<PriceBook, IUnitOfWork?>((pb, _) =>
            {
                pb.SetId(10);
                stored = pb;
            })
            .Returns(10);
        repoMock.Setup(r => r.GetById(10, null)).Returns(() => stored);

        PriceBook created = service.Create(
            "pb_vip",
            "Bảng giá VIP",
            customerGroupId: null,
            minMemberTier: CustomerTier.Gold,
            startDate: null,
            endDate: null,
            isDefault: false,
            description: "Áp dụng thành viên Gold",
            items: [new PriceBookService.PriceBookItemInput(1, 22_000m)]);

        Assert.Equal("PB_VIP", created.PriceBookCode);
        Assert.Single(created.Items);
        Assert.Equal(22_000m, created.Items[0].CustomPrice);

        PriceBook updated = service.Update(
            10,
            "Bảng giá VIP Updated",
            customerGroupId: null,
            minMemberTier: CustomerTier.VIP,
            startDate: null,
            endDate: null,
            isDefault: true,
            description: null,
            items: [new PriceBookService.PriceBookItemInput(1, 21_000m)]);

        Assert.Equal("Bảng giá VIP Updated", updated.PriceBookName);
        Assert.Equal(21_000m, updated.Items[0].CustomPrice);

        PriceBook deactivated = service.SetActive(10, false);
        Assert.False(deactivated.IsActive);

        repoMock.Verify(r => r.Insert(It.IsAny<PriceBook>(), null), Times.Once);
        repoMock.Verify(r => r.Update(It.IsAny<PriceBook>(), null), Times.Exactly(2));
    }

    [Fact]
    public void PriceBookService_ResolveDrugPrices_ReturnsDrugIdToCustomPriceDictionary()
    {
        (PriceBookService service, Mock<IPriceBookRepository> repoMock, _) =
            CreatePriceBookService(UserRole.Pharmacist);

        var priceBook = new PriceBook(
            "PB_RESOLVE",
            "Bảng giá quầy",
            items:
            [
                new PriceBookItem(drugId: 101, customPrice: 12_500m),
                new PriceBookItem(drugId: 202, customPrice: 48_000m)
            ],
            id: 7);

        repoMock.Setup(r => r.GetById(7, null)).Returns(priceBook);

        Dictionary<int, decimal> resolved = service.ResolveDrugPrices(7);

        Assert.Equal(2, resolved.Count);
        Assert.Equal(12_500m, resolved[101]);
        Assert.Equal(48_000m, resolved[202]);
    }

    #endregion

    #region 3. SaleItemRequest (ConversionRate & OverrideUnitPrice)

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void CompleteSale_InvalidConversionRate_ThrowsValidationDomainException(int invalidRate)
    {
        (PharmacyCheckoutFacade facade, _, _, _, _) = CreateCheckoutFacade();

        var request = new CompleteSaleRequest(
            InvoiceCode: "HD-RATE-ERR",
            Items:
            [
                new SaleItemRequest(
                    DrugId: 1,
                    Quantity: 2,
                    UnitConversionId: 11,
                    ConversionRate: invalidRate,
                    OverrideUnitPrice: 20_000m)
            ],
            SaleDate: NowTime);

        Assert.Throws<ValidationDomainException>(() => facade.CompleteSale(request));
    }

    [Fact]
    public void CompleteSale_NegativeOverrideUnitPrice_ThrowsValidationDomainException()
    {
        (PharmacyCheckoutFacade facade, _, _, _, _) = CreateCheckoutFacade();

        var request = new CompleteSaleRequest(
            InvoiceCode: "HD-PRICE-ERR",
            Items:
            [
                new SaleItemRequest(
                    DrugId: 1,
                    Quantity: 1,
                    UnitConversionId: 11,
                    ConversionRate: 10,
                    OverrideUnitPrice: -1m)
            ],
            SaleDate: NowTime);

        Assert.Throws<ValidationDomainException>(() => facade.CompleteSale(request));
    }

    [Fact]
    public void CompleteSale_WithConversionRateAndOverrideUnitPrice_DeductsConvertedBaseQuantityAndUsesOverrideRevenue()
    {
        (PharmacyCheckoutFacade facade,
            Mock<IInventoryService> inventoryServiceMock,
            Mock<IInventoryQueryService> inventoryQueryMock,
            Mock<IInvoiceRepository> invoiceRepoMock,
            Mock<IUnitOfWork> uowMock) = CreateCheckoutFacade();

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(CreateDrugSummary(drugId: 1, listPrice: 5_000m));

        // Mua 2 hộp, ConversionRate = 10 viên/hộp => trừ 20 viên ở TV1.
        // OverrideUnitPrice = 45,000đ/hộp => tổng doanh thu = 2 * 45,000 = 90,000đ => đơn giá base = 4,500đ/viên.
        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 20, NowTime, uowMock.Object))
            .Returns(
            [
                new BatchAllocationResult(
                    BatchId: 9,
                    DrugId: 1,
                    BatchNumber: "LO-BOX-01",
                    ExpiryDate: NowTime.AddMonths(12),
                    AllocatedQuantity: 20,
                    HistoricalCostPrice: 3_000m)
            ]);

        invoiceRepoMock
            .Setup(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object))
            .Callback<Invoice, IUnitOfWork?>((inv, _) => inv.SetId(501))
            .Returns(501);

        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-CONV-01",
            Items:
            [
                new SaleItemRequest(
                    DrugId: 1,
                    Quantity: 2,
                    UnitConversionId: 11,
                    ConversionRate: 10,
                    OverrideUnitPrice: 45_000m)
            ],
            SaleDate: NowTime));

        Assert.Equal(90_000m, result.Invoice.TotalAmount);
        Assert.Single(result.Invoice.Items);
        Assert.Equal(20, result.Invoice.Items[0].Quantity);
        Assert.Equal(4_500m, result.Invoice.Items[0].HistoricalUnitPrice);

        inventoryServiceMock.Verify(s => s.AllocateAndDeductFefo(1, 20, NowTime, uowMock.Object), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void CompleteSale_WithZeroOverrideUnitPriceBonusLine_AllowsZeroPriceAndAveragesEffectiveUnitPrice()
    {
        (PharmacyCheckoutFacade facade,
            Mock<IInventoryService> inventoryServiceMock,
            Mock<IInventoryQueryService> inventoryQueryMock,
            Mock<IInvoiceRepository> invoiceRepoMock,
            Mock<IUnitOfWork> uowMock) = CreateCheckoutFacade();

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(2))
            .Returns(CreateDrugSummary(drugId: 2, listPrice: 12_000m));

        // 1 dòng mua giá 10,000đ + 1 dòng tặng kèm OverrideUnitPrice = 0đ => tổng 2 đơn vị, doanh thu 10,000đ => 5,000đ/đơn vị
        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(2, 2, NowTime, uowMock.Object))
            .Returns(
            [
                new BatchAllocationResult(
                    BatchId: 12,
                    DrugId: 2,
                    BatchNumber: "LO-FREE",
                    ExpiryDate: NowTime.AddMonths(6),
                    AllocatedQuantity: 2,
                    HistoricalCostPrice: 4_000m)
            ]);

        invoiceRepoMock
            .Setup(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object))
            .Callback<Invoice, IUnitOfWork?>((inv, _) => inv.SetId(502))
            .Returns(502);

        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-FREE-01",
            Items:
            [
                new SaleItemRequest(
                    DrugId: 2,
                    Quantity: 1,
                    ConversionRate: 1,
                    OverrideUnitPrice: 10_000m),
                new SaleItemRequest(
                    DrugId: 2,
                    Quantity: 1,
                    ConversionRate: 1,
                    OverrideUnitPrice: 0m)
            ],
            SaleDate: NowTime));

        Assert.Equal(10_000m, result.Invoice.TotalAmount);
        Assert.Equal(5_000m, result.Invoice.Items[0].HistoricalUnitPrice);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }

    #endregion

    #region Helpers

    private static CurrentUserContext CreateUserContext(UserRole role, int userId = 1)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, $"user_{userId}", $"User {role}", role);
        return context;
    }

    private static (
        PriceBookService Service,
        Mock<IPriceBookRepository> RepoMock,
        Mock<IInventoryQueryService> InventoryQueryMock)
        CreatePriceBookService(UserRole role)
    {
        var repoMock = new Mock<IPriceBookRepository>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        CurrentUserContext userContext = CreateUserContext(role);
        var service = new PriceBookService(repoMock.Object, inventoryQueryMock.Object, userContext);
        return (service, repoMock, inventoryQueryMock);
    }

    private static (
        PharmacyCheckoutFacade Facade,
        Mock<IInventoryService> InventoryServiceMock,
        Mock<IInventoryQueryService> InventoryQueryMock,
        Mock<IInvoiceRepository> InvoiceRepoMock,
        Mock<IUnitOfWork> UowMock)
        CreateCheckoutFacade()
    {
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();
        CurrentUserContext userContext = CreateUserContext(UserRole.Pharmacist, userId: 3);

        var resolver = new DiscountStrategyResolver([new NoDiscountStrategy()]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            resolver,
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        return (facade, inventoryServiceMock, inventoryQueryMock, invoiceRepoMock, uowMock);
    }

    private static DrugSummaryDto CreateDrugSummary(int drugId, decimal listPrice)
    {
        return new DrugSummaryDto(
            DrugId: drugId,
            DrugCode: $"TH{drugId:D3}",
            DrugName: $"Thuốc #{drugId}",
            DrugGroupId: 1,
            ActiveIngredient: "Hoạt chất mẫu",
            Unit: "Viên",
            ListPrice: listPrice,
            MinimumStockLevel: 10,
            TotalAvailableStock: 100,
            IsActive: true);
    }

    #endregion
}
