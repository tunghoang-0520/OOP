using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA Mock chéo hợp đồng TV1 (IInventoryService &amp; IInventoryQueryService) cho PharmacyCheckoutFacade (UT19–UT20).
/// Chứng minh TV2 kiểm thử độc lập 100% không cần SQL Server và không cần mã nguồn thực thi của TV1.
/// </summary>
public sealed class PharmacyCheckoutFacadeTests
{
    private static readonly DateTime SaleTime = new(2026, 11, 22, 14, 30, 0);

    [Fact]
    public void UT19_CompleteSale_WithMockedTwoFefoBatches_SavesTwoLinesComputesExactGrossProfitAndPublishesEvent()
    {
        // Arrange — Mock IInventoryService (hợp đồng TV1) trả về 2 lô FEFO có giá vốn khác nhau:
        //   Lô #1:  10 hộp * giá vốn 15,000 = 150,000
        //   Lô #17: 10 hộp * giá vốn 16,500 = 165,000  => Tổng COGS = 315,000
        // Giá bán niêm yết = 25,000 => Tạm tính = 20 * 25,000 = 500,000
        // KH Silver (150đ) áp MemberTier 3% => Giảm giá = 15,000 => Tổng thanh toán = 485,000
        // Lợi nhuận gộp = 485,000 - 315,000 = 170,000; Điểm cộng = 48 => Điểm mới = 198 (Silver)
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ Hoa", UserRole.Pharmacist);

        var customer = new Customer("KH002", "Trần Quốc Bảo", loyaltyPoints: 150, id: 2);
        customerRepoMock.Setup(r => r.GetById(2, null)).Returns(customer);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(
                DrugId: 1,
                DrugCode: "TH001",
                DrugName: "Hapacol 500mg",
                ActiveIngredient: "Paracetamol 500mg",
                Unit: "Hộp",
                ListPrice: 25_000m,
                MinimumStockLevel: 20,
                TotalAvailableStock: 80,
                IsActive: true));

        IReadOnlyList<BatchAllocationResult> mockedFefoResult =
        [
            new BatchAllocationResult(BatchId: 1, DrugId: 1, BatchNumber: "LO2609-TH01A", ExpiryDate: new DateTime(2026, 12, 5), AllocatedQuantity: 10, HistoricalCostPrice: 15_000m),
            new BatchAllocationResult(BatchId: 17, DrugId: 1, BatchNumber: "LO2610-TH01B", ExpiryDate: new DateTime(2028, 6, 1), AllocatedQuantity: 10, HistoricalCostPrice: 16_500m)
        ];

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 20, SaleTime, uowMock.Object))
            .Returns(mockedFefoResult);

        Invoice? capturedInvoice = null;
        invoiceRepoMock
            .Setup(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object))
            .Callback<Invoice, IUnitOfWork?>((invoice, _) =>
            {
                invoice.SetId(101);
                capturedInvoice = invoice;
            })
            .Returns(101);

        var resolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy()
        ]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            resolver,
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act
        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-UT19-FEFO2",
            Items: [new SaleItemRequest(DrugId: 1, Quantity: 20)],
            CustomerId: 2,
            DiscountStrategyCode: MemberTierDiscountStrategy.StrategyCode,
            PaymentMethod: PaymentMethod.Cash,
            SaleDate: SaleTime));

        // Assert — đối chiếu chính xác từng dòng FEFO & từng đồng tính tay
        Assert.Same(capturedInvoice, result.Invoice);
        Assert.Equal(101, result.Invoice.Id);
        Assert.Equal(2, result.Invoice.Items.Count);
        Assert.Equal(1, result.Invoice.Items[0].BatchId);
        Assert.Equal(15_000m, result.Invoice.Items[0].HistoricalCostPrice);
        Assert.Equal(17, result.Invoice.Items[1].BatchId);
        Assert.Equal(16_500m, result.Invoice.Items[1].HistoricalCostPrice);

        Assert.Equal(500_000m, result.Invoice.Subtotal);
        Assert.Equal(15_000m, result.Invoice.DiscountAmount);
        Assert.Equal(485_000m, result.Invoice.TotalAmount);
        Assert.Equal(315_000m, result.Invoice.CalculateTotalCostOfGoods());
        Assert.Equal(170_000m, result.Invoice.CalculateGrossProfit());
        Assert.Equal(DocumentStatus.Completed, result.Invoice.Status);

        Assert.Equal(48, result.PointsEarned);
        Assert.Equal(198, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, result.CurrentTier);

        // Verify ACID & Observer interaction
        uowMock.Verify(u => u.BeginTransaction(), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);
        uowMock.Verify(u => u.Rollback(), Times.Never);
        invoiceRepoMock.Verify(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object), Times.Once);
        customerRepoMock.Verify(r => r.UpdateLoyalty(2, 198, CustomerTier.Silver, SaleTime, uowMock.Object), Times.Once);
        eventBusMock.Verify(
            b => b.Publish(It.Is<InvoiceCompletedEvent>(e =>
                e.InvoiceId == 101 && e.InvoiceCode == "HD-UT19-FEFO2" && e.TotalAmount == 485_000m)),
            Times.Once);
    }

    [Fact]
    public void UT20_CompleteSale_WhenMockedInventoryThrowsInsufficientStock_NeverSavesInvoiceAndRollsBack()
    {
        // Arrange — Mock IInventoryService (TV1) ném InsufficientStockException khi thiếu hàng
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ Hoa", UserRole.Pharmacist);

        var customer = new Customer("KH001", "Nguyễn Minh Anh", loyaltyPoints: 45, id: 1);
        customerRepoMock.Setup(r => r.GetById(1, null)).Returns(customer);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(
                DrugId: 1,
                DrugCode: "TH001",
                DrugName: "Hapacol 500mg",
                ActiveIngredient: "Paracetamol 500mg",
                Unit: "Hộp",
                ListPrice: 25_000m,
                MinimumStockLevel: 20,
                TotalAvailableStock: 12,
                IsActive: true));

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 50, SaleTime, uowMock.Object))
            .Throws(new InsufficientStockException(drugId: 1, requestedQuantity: 50, availableQuantity: 12));

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act & Assert
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            facade.CompleteSale(new CompleteSaleRequest(
                InvoiceCode: "HD-UT20-OUTOFSTOCK",
                Items: [new SaleItemRequest(DrugId: 1, Quantity: 50)],
                CustomerId: 1,
                SaleDate: SaleTime)));

        Assert.Equal(1, ex.DrugId);
        Assert.Equal(50, ex.RequestedQuantity);
        Assert.Equal(12, ex.AvailableQuantity);
        Assert.Equal(45, customer.LoyaltyPoints); // Điểm khách hàng không bị thay đổi

        // Verify: KHÔNG BAO GIỜ lưu Invoice, KHÔNG cập nhật điểm KH, KHÔNG Commit, KHÔNG Publish Event, VÀ BẮT BUỘC Rollback!
        uowMock.Verify(u => u.BeginTransaction(), Times.Once);
        uowMock.Verify(u => u.Rollback(), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Never);
        invoiceRepoMock.Verify(r => r.Insert(It.IsAny<Invoice>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        customerRepoMock.Verify(r => r.UpdateLoyalty(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CustomerTier>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        eventBusMock.Verify(b => b.Publish(It.IsAny<InvoiceCompletedEvent>()), Times.Never);
    }

    [Fact]
    public void CompleteSale_WithRedeemedPoints_DeductsPointsAndAppliesDiscount()
    {
        // Arrange
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(1, "banhang01", "Nhân Viên Bán Hàng", UserRole.Pharmacist);

        var customer = new Customer(
            customerCode: "KH01",
            fullName: "Nguyễn Văn A",
            phoneNumber: "0901234567",
            loyaltyPoints: 50,
            id: 1);

        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        customerRepoMock.Setup(r => r.GetById(1, uowMock.Object)).Returns(customer);
        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(
                DrugId: 1,
                DrugCode: "TH001",
                DrugName: "Hapacol 500mg",
                ActiveIngredient: "Paracetamol 500mg",
                Unit: "Hộp",
                ListPrice: 50_000m,
                MinimumStockLevel: 10,
                TotalAvailableStock: 100,
                IsActive: true));

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 2, SaleTime, uowMock.Object))
            .Returns([new BatchAllocationResult(1, 10, "LOT01", SaleTime.AddMonths(12), 2, 30_000m)]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act: Subtotal = 100,000; Redeem 20 points = 20,000 (<= 50% cap) -> Total = 80,000 -> Earn 8 points
        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-POS-POINTS",
            Items: [new SaleItemRequest(DrugId: 1, Quantity: 2)],
            CustomerId: 1,
            SaleDate: SaleTime,
            RedeemedPoints: 20));

        // Assert
        Assert.Equal(100_000m, result.Invoice.Subtotal);
        Assert.Equal(20_000m, result.Invoice.DiscountAmount);
        Assert.Equal(80_000m, result.Invoice.TotalAmount);
        Assert.Equal("POINTS:20", result.Invoice.DiscountStrategyCode);
        Assert.Equal(38, customer.LoyaltyPoints); // 50 - 20 + 8
        uowMock.Verify(u => u.Commit(), Times.Once);
        customerRepoMock.Verify(r => r.UpdateLoyalty(1, 38, It.IsAny<CustomerTier>(), SaleTime, uowMock.Object), Times.Once);
    }

    [Fact]
    public void CompleteSale_WithMultipleDiscountModes_ThrowsBusinessRuleException()
    {
        // Arrange
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(1, "admin", "Quản Trị Viên", UserRole.Admin);
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var uowMock = new Mock<IUnitOfWork>();
        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(1, "TH001", "Hapacol", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 1, SaleTime, uowMock.Object))
            .Returns([new BatchAllocationResult(1, 10, "LOT01", SaleTime.AddMonths(12), 1, 30_000m)]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            new Mock<IInvoiceRepository>().Object,
            new Mock<ICustomerRepository>().Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            new Mock<IPharmacyEventBus>().Object,
            userContext);

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() =>
            facade.CompleteSale(new CompleteSaleRequest(
                InvoiceCode: "HD-POS-MULTI",
                Items: [new SaleItemRequest(DrugId: 1, Quantity: 1)],
                SaleDate: SaleTime,
                RedeemedPoints: 10,
                ManualDiscountAmount: 5_000m)));
    }

    [Fact]
    public void CompleteSale_WithManualDiscountAsPharmacist_WhenDisallowed_ThrowsUnauthorized()
    {
        // Arrange
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(2, "banhang01", "Nhân Viên Bán Hàng", UserRole.Pharmacist);

        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var uowMock = new Mock<IUnitOfWork>();

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(1, "TH001", "Hapacol", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 1, SaleTime, uowMock.Object))
            .Returns([new BatchAllocationResult(1, 10, "LOT01", SaleTime.AddMonths(12), 1, 30_000m)]);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            new Mock<IInvoiceRepository>().Object,
            new Mock<ICustomerRepository>().Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            new Mock<IPharmacyEventBus>().Object,
            userContext);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            facade.CompleteSale(new CompleteSaleRequest(
                InvoiceCode: "HD-POS-MANUAL-DENY",
                Items: [new SaleItemRequest(DrugId: 1, Quantity: 1)],
                SaleDate: SaleTime,
                ManualDiscountAmount: 5_000m)));

        uowMock.Verify(u => u.Rollback(), Times.Once);
    }

    [Fact]
    public void CancelInvoice_Within24hAfterRedeemedPointsSale_RestoresRedeemedPointsAndDeductsEarnedPointsInTransaction()
    {
        // Arrange — Khách hàng ban đầu có 50 điểm
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Nhân Viên Bán Hàng", UserRole.Pharmacist);

        var customer = new Customer(
            customerCode: "KH-BUG1",
            fullName: "Nguyễn Văn A",
            phoneNumber: "0901234567",
            loyaltyPoints: 50,
            id: 1);

        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        customerRepoMock.Setup(r => r.GetById(1, uowMock.Object)).Returns(customer);
        customerRepoMock.Setup(r => r.GetById(1, null)).Returns(customer);
        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(1, "TH001", "Hapacol 500mg", "Paracetamol", "Hộp", 50_000m, 10, 100, true));
        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 2, SaleTime, uowMock.Object))
            .Returns([new BatchAllocationResult(10, 1, "LOT01", SaleTime.AddMonths(12), 2, 30_000m)]);

        Invoice? savedInvoice = null;
        invoiceRepoMock
            .Setup(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object))
            .Callback<Invoice, IUnitOfWork?>((inv, _) =>
            {
                inv.SetId(201);
                savedInvoice = inv;
            })
            .Returns(201);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext);

        // Act 1 — Bán hàng dùng 20 điểm: Subtotal = 100,000; Discount = 20,000; Total = 80,000; Earned = 8; Điểm còn 38
        CompleteSaleResult saleResult = facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-BUG1-POINTS",
            Items: [new SaleItemRequest(DrugId: 1, Quantity: 2)],
            CustomerId: 1,
            SaleDate: SaleTime,
            RedeemedPoints: 20));

        Assert.Equal("POINTS:20", saleResult.Invoice.DiscountStrategyCode);
        Assert.Equal(8, saleResult.PointsEarned);
        Assert.Equal(38, customer.LoyaltyPoints);

        // Arrange 2 — Admin hủy hóa đơn trong vòng 24h
        userContext.SetCurrentUser(1, "admin", "Chủ Nhà Thuốc", UserRole.Admin);
        invoiceRepoMock.Setup(r => r.GetById(201, null)).Returns(savedInvoice);
        invoiceRepoMock.Setup(r => r.GetById(201, uowMock.Object)).Returns(savedInvoice);
        DateTime cancelTime = SaleTime.AddHours(2);

        // Act 2
        Invoice cancelled = facade.CancelInvoice(201, "Khách đổi ý trả lại hóa đơn", cancelTime);

        // Assert — Hoàn lại 20 điểm đã tiêu, trừ lại 8 điểm đã cộng: 38 - 8 + 20 = 50
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(50, customer.LoyaltyPoints);
        customerRepoMock.Verify(
            r => r.UpdateLoyalty(1, 50, It.IsAny<CustomerTier>(), cancelTime, uowMock.Object),
            Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Exactly(2));
    }
}
