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

public sealed class WorkShiftTests
{
    [Fact]
    public void WorkShift_Close_ComputesVarianceAndTransitionsToClosed()
    {
        var openedAt = new DateTime(2026, 12, 2, 8, 0, 0);
        var closedAt = new DateTime(2026, 12, 2, 16, 0, 0);
        var shift = new WorkShift("CA-20261202-01", openedByUserId: 3, openedAt: openedAt, openingCash: 1_000_000m, id: 10);

        shift.Close(closedByUserId: 4, closedAt: closedAt, expectedCash: 1_500_000m, actualClosingCash: 1_480_000m, closeNotes: "Thiếu 20k tiền lẻ");

        Assert.Equal(WorkShiftStatus.Closed, shift.Status);
        Assert.Equal(4, shift.ClosedByUserId);
        Assert.Equal(1_500_000m, shift.ExpectedCash);
        Assert.Equal(1_480_000m, shift.ActualClosingCash);
        Assert.Equal(-20_000m, shift.CashVariance);
        Assert.Throws<BusinessRuleException>(() => shift.Close(4, closedAt.AddMinutes(5), 1_500_000m, 1_500_000m));
    }

    [Fact]
    public void OpenShift_WhenAnotherShiftIsOpen_ThrowsBusinessRuleException()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var existingOpen = new WorkShift("CA-EXISTING", openedByUserId: 2, openedAt: DateTime.Now.AddHours(-2), openingCash: 500_000m, id: 5);
        shiftRepoMock.Setup(r => r.GetCurrentOpen(uowMock.Object)).Returns(existingOpen);

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);

        var ex = Assert.Throws<BusinessRuleException>(() =>
            service.OpenShift(new OpenWorkShiftRequest(OpeningCash: 1_000_000m)));

        Assert.Contains("CA-EXISTING", ex.Message);
        uowMock.Verify(u => u.Rollback(), Times.Once);
    }

    [Fact]
    public void CloseShift_CalculatesExpectedCashFromSalesAndReturns()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-20261202-080000", openedByUserId: 2, openedAt: DateTime.Now.AddHours(-4), openingCash: 1_000_000m, id: 7);
        var metrics = new WorkShiftSummaryMetrics(
            CompletedInvoiceCount: 5,
            CancelledInvoiceCount: 1,
            CashSalesTotal: 850_000m,
            BankTransferSalesTotal: 300_000m,
            ReturnReceiptCount: 1,
            CashRefundTotal: 150_000m);

        // ExpectedCash = 1,000,000 + 850,000 - 150,000 = 1,700,000
        shiftRepoMock.Setup(r => r.GetById(7, uowMock.Object)).Returns(openShift);
        shiftRepoMock.Setup(r => r.GetShiftMetrics(7, uowMock.Object)).Returns(metrics);
        shiftRepoMock.Setup(r => r.GetCashFlows(7, null)).Returns([]);

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);
        WorkShiftDetailDto result = service.CloseShift(7, new CloseWorkShiftRequest(ActualClosingCash: 1_720_000m, CloseNotes: "Dư 20k"));

        Assert.Equal(WorkShiftStatus.Closed, result.Status);
        Assert.Equal(1_700_000m, result.ExpectedCash);
        Assert.Equal(1_720_000m, result.ActualClosingCash);
        Assert.Equal(20_000m, result.CashVariance);
        shiftRepoMock.Verify(r => r.Update(openShift, uowMock.Object), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void CompleteSale_WhenShiftRepoHasNoOpenShift_ThrowsBusinessRuleException()
    {
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(1, "TH001", "Hapacol", 1, "Paracetamol", "Hộp", 25_000m, 10, 50, IsActive: true));

        shiftRepoMock.Setup(r => r.GetCurrentOpen(uowMock.Object)).Returns((WorkShift?)null);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext,
            shiftRepo: shiftRepoMock.Object);

        var ex = Assert.Throws<BusinessRuleException>(() =>
            facade.CompleteSale(new CompleteSaleRequest("HD-SHIFT-01", [new SaleItemRequest(1, 2)])));

        Assert.Contains("mở ca", ex.Message, StringComparison.OrdinalIgnoreCase);
        uowMock.Verify(u => u.Rollback(), Times.Once);
        invoiceRepoMock.Verify(r => r.Insert(It.IsAny<Invoice>(), It.IsAny<IUnitOfWork?>()), Times.Never);
    }

    [Fact]
    public void CompleteSale_WhenShiftIsOpen_AttachesShiftIdToInvoice()
    {
        var inventoryServiceMock = new Mock<IInventoryService>();
        var inventoryQueryMock = new Mock<IInventoryQueryService>();
        var invoiceRepoMock = new Mock<IInvoiceRepository>();
        var customerRepoMock = new Mock<ICustomerRepository>();
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var eventBusMock = new Mock<IPharmacyEventBus>();

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi01", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-OPEN-01", 3, DateTime.Now.AddHours(-1), 500_000m, id: 42);
        shiftRepoMock.Setup(r => r.GetCurrentOpen(uowMock.Object)).Returns(openShift);

        inventoryQueryMock
            .Setup(q => q.GetDrugInfo(1))
            .Returns(new DrugSummaryDto(1, "TH001", "Hapacol", 1, "Paracetamol", "Hộp", 25_000m, 10, 50, IsActive: true));

        inventoryServiceMock
            .Setup(s => s.AllocateAndDeductFefo(1, 2, It.IsAny<DateTime>(), uowMock.Object))
            .Returns([new BatchAllocationResult(10, 1, "LO01", DateTime.Now.AddMonths(6), 2, 15_000m)]);

        invoiceRepoMock.Setup(r => r.Insert(It.IsAny<Invoice>(), uowMock.Object)).Returns(100);

        var facade = new PharmacyCheckoutFacade(
            inventoryServiceMock.Object,
            inventoryQueryMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uowMock.Object,
            eventBusMock.Object,
            userContext,
            shiftRepo: shiftRepoMock.Object);

        CompleteSaleResult result = facade.CompleteSale(new CompleteSaleRequest("HD-SHIFT-02", [new SaleItemRequest(1, 2)]));

        Assert.Equal(42, result.Invoice.ShiftId);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void CloseShift_WhenPendingInvoicesExist_ThrowsBusinessRuleException()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-01", 3, DateTime.Now.AddHours(-2), 500_000m, id: 10);
        shiftRepoMock.Setup(r => r.GetById(10, uowMock.Object)).Returns(openShift);
        shiftRepoMock.Setup(r => r.GetShiftMetrics(10, uowMock.Object))
            .Returns(new WorkShiftSummaryMetrics(2, 0, 300_000m, 0m, 0, 0m, 0m, 0m, PendingInvoiceCount: 1));

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);

        Assert.Throws<BusinessRuleException>(() => service.CloseShift(10, new CloseWorkShiftRequest(800_000m)));
        uowMock.Verify(u => u.Rollback(), Times.Once);
    }

    [Fact]
    public void CloseShift_WhenCashVarianceNonZeroWithoutReason_ThrowsValidationDomainException()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-02", 3, DateTime.Now.AddHours(-2), 500_000m, id: 11);
        shiftRepoMock.Setup(r => r.GetById(11, uowMock.Object)).Returns(openShift);
        shiftRepoMock.Setup(r => r.GetShiftMetrics(11, uowMock.Object))
            .Returns(new WorkShiftSummaryMetrics(1, 0, 200_000m, 0m, 0, 0m, 0m, 0m, 0));

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);

        // Expected = 700_000, Actual = 690_000, CloseNotes = null -> Phải báo lỗi bắt buộc giải trình
        Assert.Throws<ValidationDomainException>(() => service.CloseShift(11, new CloseWorkShiftRequest(690_000m, null)));
        uowMock.Verify(u => u.Rollback(), Times.Once);
    }

    [Fact]
    public void CloseShift_WithCashInAndCashOut_CalculatesExpectedCashCorrectly()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-03", 3, DateTime.Now.AddHours(-2), 500_000m, id: 12);
        shiftRepoMock.Setup(r => r.GetById(12, uowMock.Object)).Returns(openShift);
        shiftRepoMock.Setup(r => r.GetCashFlows(12, null)).Returns([]);
        // Opening 500k + CashSales 300k + CashIn 100k - CashRefund 50k - CashOut 40k = 810k
        shiftRepoMock.Setup(r => r.GetShiftMetrics(12, uowMock.Object))
            .Returns(new WorkShiftSummaryMetrics(2, 0, 300_000m, 150_000m, 1, 50_000m, CashInTotal: 100_000m, CashOutTotal: 40_000m, PendingInvoiceCount: 0));

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);

        WorkShiftDetailDto result = service.CloseShift(12, new CloseWorkShiftRequest(810_000m));

        Assert.Equal(810_000m, result.ExpectedCash);
        Assert.Equal(0m, result.CashVariance);
        Assert.Equal(WorkShiftStatus.Closed, result.Status);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void RecordCashFlow_WhenShiftOpen_InsertsAndReturnsDto()
    {
        var shiftRepoMock = new Mock<IWorkShiftRepository>();
        var userRepoMock = new Mock<IUserRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "duocsi", "Nguyễn Dược Sĩ", UserRole.Pharmacist);

        var openShift = new WorkShift("CA-04", 3, DateTime.Now.AddHours(-1), 500_000m, id: 13);
        shiftRepoMock.Setup(r => r.GetById(13, uowMock.Object)).Returns(openShift);
        shiftRepoMock.Setup(r => r.InsertCashFlow(It.IsAny<WorkShiftCashFlow>(), uowMock.Object)).Returns(99);

        var service = new WorkShiftService(shiftRepoMock.Object, userRepoMock.Object, uowMock.Object, userContext);

        WorkShiftCashFlowDto dto = service.RecordCashFlow(13, new RecordCashFlowRequest(CashFlowType.CashOut, 25_000m, "Trả phí ship nội thành"));

        Assert.Equal(99, dto.Id);
        Assert.Equal(CashFlowType.CashOut, dto.FlowType);
        Assert.Equal(25_000m, dto.Amount);
        uowMock.Verify(u => u.Commit(), Times.Once);
    }
}
