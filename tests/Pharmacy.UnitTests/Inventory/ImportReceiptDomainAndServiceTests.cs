using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Xunit;

namespace Pharmacy.UnitTests.Inventory;

/// <summary>
/// Unit tests covering ImportReceipt/ImportReceiptItem domain rules and ProcurementService ACID workflows.
/// </summary>
public sealed class ImportReceiptDomainAndServiceTests
{
    private static readonly DateTime ImportDate = new(2026, 6, 1);
    private static readonly DateTime MfgDate = new(2026, 1, 1);
    private static readonly DateTime ExpDate = new(2027, 6, 1);

    private static ImportReceipt CreateDraftReceipt(
        int id = 1,
        string code = "PN-001",
        int supplierId = 1,
        decimal discount = 0m,
        decimal vatPercent = 0m,
        decimal paid = 0m) =>
        new(
            importReceiptCode: code,
            documentDate: ImportDate,
            supplierId: supplierId,
            createdByUserId: 10,
            status: DocumentStatus.Draft,
            notes: "Initial stock import",
            id: id,
            createdAt: ImportDate,
            discountAmount: discount,
            vatPercent: vatPercent,
            vatAmount: 0m,
            paidAmount: paid);

    private static Supplier CreateSupplier(int id = 1, decimal debt = 0m, bool isActive = true) =>
        new(
            supplierCode: $"NCC-{id:000}",
            supplierName: $"Supplier {id}",
            currentDebt: debt,
            isActive: isActive,
            id: id,
            createdAt: ImportDate);

    private static Drug CreateDrug(int id = 1, bool isActive = true) =>
        new(
            drugCode: $"TH-{id:000}",
            drugName: $"Drug {id}",
            activeIngredient: "Active",
            unit: "Viên",
            listPrice: 5000m,
            minimumStockLevel: 20,
            isActive: isActive,
            id: id,
            createdAt: ImportDate);

    private static Mock<ICurrentUserContext> CreateUserMock(UserRole role = UserRole.WarehouseManager)
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(c => c.IsAuthenticated).Returns(true);
        mock.SetupGet(c => c.UserId).Returns(10);
        mock.SetupGet(c => c.Role).Returns(role);
        return mock;
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, -1000, 0, 0)]
    [InlineData(1, 0, -1, 0)]
    [InlineData(1, 0, 101, 0)]
    [InlineData(1, 0, 0, -500)]
    public void ImportReceipt_Constructor_WithInvalidTerms_ThrowsValidationDomainException(
        int supplierId,
        decimal discount,
        decimal vatPercent,
        decimal paid)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new ImportReceipt("PN-ERR", ImportDate, supplierId, 10, discountAmount: discount, vatPercent: vatPercent, paidAmount: paid));
    }

    [Fact]
    public void ImportReceiptItem_ValidateShelfLife_Within30Days_ThrowsBusinessRuleException()
    {
        // Arrange — expiry exactly 30 days after import date violates BR01 (must be strictly > 30 days)
        var item = new ImportReceiptItem(1, "LOT-30D", MfgDate, ImportDate.AddDays(30), 10, 1000m);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => item.ValidateShelfLifeForImport(ImportDate));
    }

    [Fact]
    public void ImportReceiptItem_Constructor_WithInvalidFields_ThrowsValidationDomainException()
    {
        Assert.Throws<ValidationDomainException>(() => new ImportReceiptItem(0, "LOT-1", MfgDate, ExpDate, 10, 1000m));
        Assert.Throws<ValidationDomainException>(() => new ImportReceiptItem(1, "   ", MfgDate, ExpDate, 10, 1000m));
        Assert.Throws<ValidationDomainException>(() => new ImportReceiptItem(1, "LOT-1", ExpDate, MfgDate, 10, 1000m));
        Assert.Throws<ValidationDomainException>(() => new ImportReceiptItem(1, "LOT-1", MfgDate, ExpDate, 0, 1000m));
        Assert.Throws<ValidationDomainException>(() => new ImportReceiptItem(1, "LOT-1", MfgDate, ExpDate, 10, 0m));
    }

    [Fact]
    public void ImportReceipt_SetFinancialTerms_RoundsVatAndComputesDebtIncrease()
    {
        // Arrange
        var receipt = CreateDraftReceipt();
        receipt.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 100, 1050m, ImportDate); // 105,000

        // Act — discount 5,000 => afterDiscount 100,000; VAT 5% => 5,000; total 105,000; paid 40,000
        receipt.SetFinancialTerms(discountAmount: 5000m, vatPercent: 5m, paidAmount: 40000m, now: ImportDate);

        // Assert
        Assert.Equal(105000m, receipt.CalculateSubtotal());
        Assert.Equal(5000m, receipt.VatAmount);
        Assert.Equal(105000m, receipt.TotalImportAmount);
        Assert.Equal(65000m, receipt.DebtIncreaseAmount);
    }

    [Fact]
    public void ImportReceipt_AddDuplicateBatchLine_ThrowsBusinessRuleException()
    {
        // Arrange
        var receipt = CreateDraftReceipt();
        receipt.AddLineItem(1, "LOT-DUP", MfgDate, ExpDate, 20, 1000m, ImportDate);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() =>
            receipt.AddLineItem(1, "lot-dup", MfgDate, ExpDate, 10, 1200m, ImportDate));
    }

    [Fact]
    public void ImportReceipt_UpdateAndRemoveLineItem_InDraft_UpdatesTotals()
    {
        // Arrange
        var receipt = CreateDraftReceipt(vatPercent: 10m);
        receipt.AddLineItem(1, "LOT-1", MfgDate, ExpDate, 10, 1000m, ImportDate);
        receipt.AddLineItem(2, "LOT-2", MfgDate, ExpDate, 5, 2000m, ImportDate);

        // Act
        receipt.UpdateLineItem(1, "LOT-1", "LOT-1B", MfgDate, ExpDate, 20, 1500m, ImportDate);
        receipt.RemoveLineItem(2, "LOT-2", ImportDate);

        // Assert
        Assert.Single(receipt.Items);
        Assert.Equal("LOT-1B", receipt.Items[0].BatchNumber);
        Assert.Equal(30000m, receipt.CalculateSubtotal());
        Assert.Equal(33000m, receipt.TotalImportAmount);
    }

    [Fact]
    public void ImportReceipt_Approve_GeneratesActiveBatchesAndBlocksSubsequentEdits()
    {
        // Arrange
        var receipt = CreateDraftReceipt(id: 9);
        receipt.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 50, 2000m, ImportDate);

        // Act
        var batches = receipt.Approve(ImportDate.AddHours(1));

        // Assert
        Assert.Equal(DocumentStatus.Completed, receipt.Status);
        var batch = Assert.Single(batches);
        Assert.Equal(9, batch.ImportReceiptId);
        Assert.Equal(50, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch.Status);

        Assert.Throws<InvalidStateTransitionException>(() =>
            receipt.AddLineItem(2, "LOT-B", MfgDate, ExpDate, 10, 1000m, ImportDate));
        Assert.Throws<InvalidStateTransitionException>(() =>
            receipt.ChangeSupplier(2, ImportDate));
    }

    [Fact]
    public void ImportReceipt_Cancel_BlocksWhenCompletedWithUsedBatches_AndAllowsWhenUnused()
    {
        // Arrange
        var receiptUsed = CreateDraftReceipt(code: "PN-USED");
        receiptUsed.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 20, 1000m, ImportDate);
        receiptUsed.Approve(ImportDate);

        var receiptUnused = CreateDraftReceipt(code: "PN-UNUSED");
        receiptUnused.AddLineItem(1, "LOT-B", MfgDate, ExpDate, 20, 1000m, ImportDate);
        receiptUnused.Approve(ImportDate);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => receiptUsed.Cancel(hasUsedBatches: true, reason: "Wrong entry"));

        receiptUnused.Cancel(hasUsedBatches: false, reason: "Wrong supplier", now: ImportDate.AddHours(2));
        Assert.Equal(DocumentStatus.Cancelled, receiptUnused.Status);
        Assert.Throws<InvalidStateTransitionException>(() => receiptUnused.Cancel(false, "Second cancel"));
    }

    [Fact]
    public void ImportReceipt_ValidateBusinessInvariants_RejectsOverpaymentAndExcessDiscount()
    {
        // Arrange
        var excessDiscount = CreateDraftReceipt(discount: 20000m);
        excessDiscount.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 10, 1000m, ImportDate);

        var overpaid = CreateDraftReceipt(paid: 20000m);
        overpaid.AddLineItem(1, "LOT-B", MfgDate, ExpDate, 10, 1000m, ImportDate);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => excessDiscount.ValidateBusinessInvariants());
        Assert.Throws<BusinessRuleException>(() => overpaid.ValidateBusinessInvariants());
    }

    [Fact]
    public void ProcurementService_AsPharmacist_BlocksAllMutations()
    {
        // Arrange
        var service = new ProcurementService(
            new Mock<IImportReceiptRepository>().Object,
            new Mock<IDrugBatchRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock(UserRole.Pharmacist).Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act / Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.CreateDraft(CreateDraftReceipt()));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.ApproveImport(1));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.CancelImport(1));
    }

    [Fact]
    public void ProcurementService_CreateDraft_WithDuplicateCode_RollsBackTransaction()
    {
        // Arrange
        var receipt = CreateDraftReceipt(code: "PN-DUP");
        receipt.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 10, 1000m, ImportDate);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo
            .Setup(r => r.GetAll(null, null, null, null, It.IsAny<IUnitOfWork?>()))
            .Returns([CreateDraftReceipt(id: 99, code: "pn-dup")]);

        var uow = new Mock<IUnitOfWork>();
        var service = new ProcurementService(
            importRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => service.CreateDraft(receipt));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
    }

    [Fact]
    public void ProcurementService_CreateDraft_WithInactiveSupplierOrDrug_RollsBack()
    {
        // Arrange
        var receipt = CreateDraftReceipt(code: "PN-INACTIVE");
        receipt.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 10, 1000m, ImportDate);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetAll(null, null, null, null, It.IsAny<IUnitOfWork?>())).Returns([]);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(CreateSupplier(isActive: false));

        var uow = new Mock<IUnitOfWork>();
        var service = new ProcurementService(
            importRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            supplierRepo.Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act / Assert — inactive supplier
        Assert.Throws<BusinessRuleException>(() => service.CreateDraft(receipt));
        uow.Verify(u => u.Rollback(), Times.Once);

        // Switch supplier active, drug inactive
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(CreateSupplier(isActive: true));
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(CreateDrug(isActive: false));

        var service2 = new ProcurementService(
            importRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        Assert.Throws<BusinessRuleException>(() => service2.CreateDraft(receipt));
        uow.Verify(u => u.Rollback(), Times.Exactly(2));
    }

    [Fact]
    public void ProcurementService_UpdateDraft_WhenExistingReceiptIsCompleted_ThrowsAndRollsBack()
    {
        // Arrange
        var incoming = CreateDraftReceipt(id: 5, code: "PN-005");
        incoming.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 10, 1000m, ImportDate);

        var existingCompleted = CreateDraftReceipt(id: 5, code: "PN-005");
        existingCompleted.AddLineItem(1, "LOT-A", MfgDate, ExpDate, 10, 1000m, ImportDate);
        existingCompleted.Approve(ImportDate);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetById(5, It.IsAny<IUnitOfWork?>())).Returns(existingCompleted);

        var uow = new Mock<IUnitOfWork>();
        var service = new ProcurementService(
            importRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act / Assert
        Assert.Throws<InvalidStateTransitionException>(() => service.UpdateDraft(incoming));
        uow.Verify(u => u.Rollback(), Times.Once);
    }

    [Fact]
    public void ProcurementService_ApproveImport_AddsBatchesIncreasesDebtAndPublishesEvent()
    {
        // Arrange
        var receipt = CreateDraftReceipt(id: 12, code: "PN-012", paid: 20000m);
        receipt.AddLineItem(1, "LOT-12", MfgDate, ExpDate, 100, 1000m, ImportDate); // 100,000 -> debt +80,000
        var supplier = CreateSupplier(id: 1, debt: 50000m);
        var drug = CreateDrug(id: 1);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetById(12, It.IsAny<IUnitOfWork?>())).Returns(receipt);

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetSellableBatchesByDrugId(1, It.IsAny<DateTime>(), null)).Returns([]);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);

        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(drug);

        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();

        var service = new ProcurementService(
            importRepo.Object,
            batchRepo.Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUserMock().Object,
            eventBus.Object);

        // Act
        var createdBatches = service.ApproveImport(12, ImportDate);

        // Assert
        Assert.Single(createdBatches);
        Assert.Equal(130000m, supplier.CurrentDebt);
        batchRepo.Verify(r => r.Add(It.IsAny<DrugBatch>(), uow.Object), Times.Once);
        supplierRepo.Verify(r => r.Update(supplier, uow.Object), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
        eventBus.Verify(b => b.Publish(It.IsAny<StockChangedEvent>()), Times.Once);
    }

    [Fact]
    public void ProcurementService_ApproveImport_WhenFullyPaid_SkipsSupplierDebtUpdate()
    {
        // Arrange
        var receipt = CreateDraftReceipt(id: 13, code: "PN-013", paid: 50000m);
        receipt.AddLineItem(1, "LOT-13", MfgDate, ExpDate, 50, 1000m, ImportDate); // fully paid => debtIncrease = 0
        var supplier = CreateSupplier(id: 1, debt: 10000m);
        var drug = CreateDrug(id: 1);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetById(13, It.IsAny<IUnitOfWork?>())).Returns(receipt);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);

        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(drug);

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetSellableBatchesByDrugId(1, It.IsAny<DateTime>(), null)).Returns([]);

        var uow = new Mock<IUnitOfWork>();
        var service = new ProcurementService(
            importRepo.Object,
            batchRepo.Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act
        service.ApproveImport(13, ImportDate);

        // Assert
        Assert.Equal(10000m, supplier.CurrentDebt);
        supplierRepo.Verify(r => r.Update(It.IsAny<Supplier>(), It.IsAny<IUnitOfWork?>()), Times.Never);
    }

    [Fact]
    public void ProcurementService_CancelImport_ReversesSupplierDebtCancelsBatchesAndPublishesEvent()
    {
        // Arrange
        var receipt = CreateDraftReceipt(id: 14, code: "PN-014", paid: 0m);
        receipt.AddLineItem(1, "LOT-14", MfgDate, ExpDate, 40, 1000m, ImportDate);
        var createdBatches = receipt.Approve(ImportDate);
        var batch = createdBatches[0];

        var supplier = CreateSupplier(id: 1, debt: 40000m);
        var drug = CreateDrug(id: 1);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetById(14, It.IsAny<IUnitOfWork?>())).Returns(receipt);

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetByImportReceiptId(14, It.IsAny<IUnitOfWork?>())).Returns([batch]);
        batchRepo.Setup(r => r.GetSellableBatchesByDrugId(1, It.IsAny<DateTime>(), null)).Returns([]);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(supplier);

        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(drug);

        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();

        var service = new ProcurementService(
            importRepo.Object,
            batchRepo.Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUserMock().Object,
            eventBus.Object);

        // Act
        service.CancelImport(14, "Duplicate entry", ImportDate.AddHours(3));

        // Assert
        Assert.Equal(DocumentStatus.Cancelled, receipt.Status);
        Assert.Equal(BatchStatus.Disposed, batch.Status);
        Assert.Equal(0m, supplier.CurrentDebt);
        batchRepo.Verify(r => r.Update(batch, uow.Object), Times.Once);
        supplierRepo.Verify(r => r.Update(supplier, uow.Object), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
        eventBus.Verify(b => b.Publish(It.IsAny<StockChangedEvent>()), Times.Once);
    }

    [Fact]
    public void ProcurementService_ApproveImport_OnDbError_RollsBackAndPublishesNoEvent()
    {
        // Arrange
        var receipt = CreateDraftReceipt(id: 15, code: "PN-015");
        receipt.AddLineItem(1, "LOT-15", MfgDate, ExpDate, 20, 1000m, ImportDate);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetById(15, It.IsAny<IUnitOfWork?>())).Returns(receipt);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(CreateSupplier(id: 1));

        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, It.IsAny<IUnitOfWork?>())).Returns(CreateDrug(id: 1));

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo
            .Setup(r => r.Add(It.IsAny<DrugBatch>(), It.IsAny<IUnitOfWork?>()))
            .Throws(new InvalidOperationException("Insert batch failed"));

        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();

        var service = new ProcurementService(
            importRepo.Object,
            batchRepo.Object,
            supplierRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUserMock().Object,
            eventBus.Object);

        // Act / Assert
        Assert.Throws<InvalidOperationException>(() => service.ApproveImport(15, ImportDate));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
        eventBus.Verify(b => b.Publish(It.IsAny<StockChangedEvent>()), Times.Never);
    }
}
