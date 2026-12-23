using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Xunit;

namespace Pharmacy.UnitTests.Inventory;

/// <summary>
/// Unit tests covering SupplierDebtPayment domain rules and SupplierDebtPaymentService ACID workflows (BR13).
/// </summary>
public sealed class SupplierDebtPaymentDomainAndServiceTests
{
    private static readonly DateTime PaymentDate = new(2026, 6, 15, 10, 0, 0);

    private static SupplierDebtPayment CreateDraftPayment(
        int id = 1,
        string code = "PCN-001",
        int supplierId = 1,
        decimal amount = 100_000m,
        PaymentMethod method = PaymentMethod.BankTransfer,
        string? refNo = "UNC-20260615-01") =>
        new(
            paymentCode: code,
            paymentDate: PaymentDate,
            supplierId: supplierId,
            createdByUserId: 10,
            paymentAmount: amount,
            paymentMethod: method,
            referenceNumber: refNo,
            status: DocumentStatus.Draft,
            notes: "Monthly settlement",
            id: id,
            createdAt: PaymentDate);

    private static Supplier CreateSupplier(int id = 1, decimal debt = 250_000m, bool isActive = true) =>
        new(
            supplierCode: $"NCC-{id:000}",
            supplierName: $"Supplier {id}",
            currentDebt: debt,
            isActive: isActive,
            id: id,
            createdAt: PaymentDate);

    private static Mock<ICurrentUserContext> CreateUserMock(UserRole role = UserRole.WarehouseManager, int userId = 10)
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(c => c.IsAuthenticated).Returns(true);
        mock.SetupGet(c => c.UserId).Returns(userId);
        mock.SetupGet(c => c.Role).Returns(role);
        return mock;
    }

    [Theory]
    [InlineData(0, 100000)]
    [InlineData(-1, 100000)]
    [InlineData(1, 0)]
    [InlineData(1, -50000)]
    public void SupplierDebtPayment_Constructor_WithInvalidSupplierOrAmount_ThrowsValidationDomainException(
        int supplierId,
        decimal amount)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new SupplierDebtPayment("PCN-ERR", PaymentDate, supplierId, 10, amount));
    }

    [Fact]
    public void SupplierDebtPayment_Constructor_WithInvalidMethodOrCancelMetadata_ThrowsValidationDomainException()
    {
        Assert.Throws<ValidationDomainException>(() =>
            new SupplierDebtPayment("PCN-1", PaymentDate, 1, 10, 50_000m, paymentMethod: (PaymentMethod)99));

        Assert.Throws<ValidationDomainException>(() =>
            new SupplierDebtPayment(
                "PCN-2",
                PaymentDate,
                1,
                10,
                50_000m,
                status: DocumentStatus.Cancelled,
                cancelReason: null,
                cancelledByUserId: 1,
                cancelledAt: PaymentDate.AddHours(1)));

        Assert.Throws<ValidationDomainException>(() =>
            new SupplierDebtPayment(
                "PCN-3",
                PaymentDate,
                1,
                10,
                50_000m,
                status: DocumentStatus.Completed,
                cancelledAt: PaymentDate.AddMinutes(-10)));
    }

    [Fact]
    public void SupplierDebtPayment_Complete_RejectsZeroDebtAndOverpayment_AllowsExactDebtBoundary()
    {
        // Arrange
        var pZero = CreateDraftPayment(code: "PCN-ZERO", amount: 50_000m);
        var pOver = CreateDraftPayment(code: "PCN-OVER", amount: 150_000m);
        var pExact = CreateDraftPayment(code: "PCN-EXACT", amount: 100_000m);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => pZero.Complete(currentSupplierDebt: 0m, now: PaymentDate));
        Assert.Throws<BusinessRuleException>(() => pOver.Complete(currentSupplierDebt: 100_000m, now: PaymentDate));

        pExact.Complete(currentSupplierDebt: 100_000m, now: PaymentDate);
        Assert.Equal(DocumentStatus.Completed, pExact.Status);
    }

    [Fact]
    public void SupplierDebtPayment_Cancel_EnforcesAdminRoleAnd24HourWindow()
    {
        // Arrange
        var payment = CreateDraftPayment(amount: 100_000m);
        payment.Complete(200_000m, PaymentDate);

        // Act / Assert — non-Admin blocked
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            payment.Cancel(UserRole.WarehouseManager, 10, PaymentDate.AddHours(1), "Mistake"));

        // Over 24h blocked
        Assert.Throws<BusinessRuleException>(() =>
            payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(24).AddMinutes(1), "Too late"));

        // Cancellation earlier than payment date blocked
        Assert.Throws<BusinessRuleException>(() =>
            payment.Cancel(UserRole.Admin, 1, PaymentDate.AddMinutes(-1), "Clock skew"));

        // Blank reason blocked
        Assert.Throws<ValidationDomainException>(() =>
            payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(2), "   "));

        // Exactly 24h succeeds
        payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(24), "Duplicate voucher");
        Assert.Equal(DocumentStatus.Cancelled, payment.Status);
        Assert.Equal("Duplicate voucher", payment.CancelReason);
        Assert.Equal(1, payment.CancelledByUserId);

        // Second cancel blocked
        Assert.Throws<InvalidStateTransitionException>(() =>
            payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(24), "Second cancel"));
    }

    [Fact]
    public void SupplierDebtPayment_Cancel_HonorsCustomConfigWindowHours()
    {
        // Arrange
        var payment = CreateDraftPayment(amount: 50_000m);
        payment.Complete(100_000m, PaymentDate);

        // Act / Assert — custom 4-hour window rejects cancel at 5h
        Assert.Throws<BusinessRuleException>(() =>
            payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(5), "Too late", maxCancelWindowHours: 4));

        payment.Cancel(UserRole.Admin, 1, PaymentDate.AddHours(4), "Within custom window", maxCancelWindowHours: 4);
        Assert.Equal(DocumentStatus.Cancelled, payment.Status);
    }

    [Fact]
    public void SupplierDebtPayment_GetLedgerSummary_ReturnsPcnMetadata()
    {
        // Arrange
        var payment = CreateDraftPayment(code: "PCN-LEDGER", supplierId: 3, amount: 75_000m);

        // Act
        var summary = payment.GetLedgerSummary();

        // Assert
        Assert.Equal("PCN", summary.DocumentTypeCode);
        Assert.Equal("PCN-LEDGER", summary.DocumentCode);
        Assert.Equal(75_000m, summary.TotalAmount);
        Assert.Equal(1, summary.LineCount);
        Assert.Contains("NCC #3", summary.SummaryNote);
    }

    [Fact]
    public void SupplierDebtPaymentService_GetPayments_ValidatesDateRangeAndRbac()
    {
        // Arrange
        var service = new SupplierDebtPaymentService(
            new Mock<ISupplierDebtPaymentRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock().Object);

        var pharmacistService = new SupplierDebtPaymentService(
            new Mock<ISupplierDebtPaymentRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock(UserRole.Pharmacist).Object);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.GetPayments(fromDate: PaymentDate, toDate: PaymentDate.AddDays(-1)));
        Assert.Throws<UnauthorizedAccessDomainException>(() => pharmacistService.GetPayments());
        Assert.Throws<ValidationDomainException>(() => service.GetById(0));
    }

    [Fact]
    public void SupplierDebtPaymentService_PaySupplierDebt_RejectsDuplicateCodeAndInactiveSupplier()
    {
        // Arrange
        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>();
        paymentRepo.Setup(r => r.GetByCode("PCN-DUP", null)).Returns(CreateDraftPayment(code: "PCN-DUP"));

        var uow = new Mock<IUnitOfWork>();
        var service = new SupplierDebtPaymentService(
            paymentRepo.Object,
            new Mock<ISupplierRepository>().Object,
            uow.Object,
            CreateUserMock().Object);

        // Act / Assert — duplicate code
        Assert.Throws<BusinessRuleException>(() =>
            service.PaySupplierDebt("PCN-DUP", 1, 50_000m, paymentDate: PaymentDate));

        // Inactive supplier rolls back
        paymentRepo.Setup(r => r.GetByCode("PCN-INACTIVE", null)).Returns((SupplierDebtPayment?)null);
        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(2, It.IsAny<IUnitOfWork?>())).Returns(CreateSupplier(id: 2, debt: 50_000m, isActive: false));

        var service2 = new SupplierDebtPaymentService(
            paymentRepo.Object,
            supplierRepo.Object,
            uow.Object,
            CreateUserMock().Object);

        Assert.Throws<BusinessRuleException>(() =>
            service2.PaySupplierDebt("PCN-INACTIVE", 2, 20_000m, paymentDate: PaymentDate));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
    }

    [Fact]
    public void SupplierDebtPaymentService_PaySupplierDebt_CommitsAndReducesSupplierDebt()
    {
        // Arrange
        var supplier = CreateSupplier(id: 1, debt: 200_000m);
        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>();
        paymentRepo.Setup(r => r.GetByCode("PCN-OK", null)).Returns((SupplierDebtPayment?)null);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);

        var uow = new Mock<IUnitOfWork>();
        var service = new SupplierDebtPaymentService(
            paymentRepo.Object,
            supplierRepo.Object,
            uow.Object,
            CreateUserMock(UserRole.WarehouseManager).Object);

        // Act
        var created = service.PaySupplierDebt(
            paymentCode: "PCN-OK",
            supplierId: 1,
            paymentAmount: 120_000m,
            paymentMethod: PaymentMethod.Cash,
            notes: "Partial payment",
            paymentDate: PaymentDate);

        // Assert
        Assert.Equal(DocumentStatus.Completed, created.Status);
        Assert.Equal(80_000m, supplier.CurrentDebt);
        paymentRepo.Verify(r => r.Add(It.IsAny<SupplierDebtPayment>(), uow.Object), Times.Once);
        supplierRepo.Verify(r => r.Update(supplier, uow.Object), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void SupplierDebtPaymentService_PaySupplierDebt_OnUpdateFailure_RollsBack()
    {
        // Arrange
        var supplier = CreateSupplier(id: 1, debt: 200_000m);
        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>();
        paymentRepo.Setup(r => r.GetByCode("PCN-FAIL", null)).Returns((SupplierDebtPayment?)null);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);
        supplierRepo
            .Setup(r => r.Update(It.IsAny<Supplier>(), It.IsAny<IUnitOfWork?>()))
            .Throws(new InvalidOperationException("DB update failed"));

        var uow = new Mock<IUnitOfWork>();
        var service = new SupplierDebtPaymentService(
            paymentRepo.Object,
            supplierRepo.Object,
            uow.Object,
            CreateUserMock().Object);

        // Act / Assert
        Assert.Throws<InvalidOperationException>(() =>
            service.PaySupplierDebt("PCN-FAIL", 1, 50_000m, paymentDate: PaymentDate));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
    }

    [Fact]
    public void SupplierDebtPaymentService_CancelPayment_BlocksWarehouseManager()
    {
        // Arrange
        var service = new SupplierDebtPaymentService(
            new Mock<ISupplierDebtPaymentRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock(UserRole.WarehouseManager).Object);

        // Act / Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CancelPayment(1, "Not authorized", PaymentDate.AddHours(1)));
    }

    [Fact]
    public void SupplierDebtPaymentService_CancelPayment_AsAdmin_RestoresSupplierDebtAtomically()
    {
        // Arrange
        var payment = CreateDraftPayment(id: 7, code: "PCN-007", supplierId: 1, amount: 90_000m);
        payment.Complete(200_000m, PaymentDate);
        var supplier = CreateSupplier(id: 1, debt: 110_000m);

        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>();
        paymentRepo.Setup(r => r.GetById(7, It.IsAny<IUnitOfWork?>())).Returns(payment);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);

        var configProvider = new Mock<ISystemConfigProvider>();
        configProvider.SetupGet(p => p.Current).Returns(SystemBusinessConfig.Default);

        var uow = new Mock<IUnitOfWork>();
        var service = new SupplierDebtPaymentService(
            paymentRepo.Object,
            supplierRepo.Object,
            uow.Object,
            CreateUserMock(UserRole.Admin, userId: 1).Object,
            configProvider.Object);

        // Act
        var cancelled = service.CancelPayment(7, "Entered wrong supplier", PaymentDate.AddHours(3));

        // Assert
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(200_000m, supplier.CurrentDebt);
        paymentRepo.Verify(r => r.Update(payment, uow.Object), Times.Once);
        supplierRepo.Verify(r => r.Update(supplier, uow.Object), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void SupplierDebtPaymentService_CancelPayment_WhenSupplierMissing_RollsBack()
    {
        // Arrange
        var payment = CreateDraftPayment(id: 8, supplierId: 999, amount: 50_000m);
        payment.Complete(100_000m, PaymentDate);

        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>();
        paymentRepo.Setup(r => r.GetById(8, It.IsAny<IUnitOfWork?>())).Returns(payment);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(999, It.IsAny<IUnitOfWork?>())).Returns((Supplier?)null);

        var uow = new Mock<IUnitOfWork>();
        var service = new SupplierDebtPaymentService(
            paymentRepo.Object,
            supplierRepo.Object,
            uow.Object,
            CreateUserMock(UserRole.Admin, userId: 1).Object);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.CancelPayment(8, "Missing supplier test", PaymentDate.AddHours(2)));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
    }
}
