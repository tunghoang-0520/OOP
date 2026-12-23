using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Inventory;

public sealed class DisposalAndStockCountUnitTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1, 10, 0, 0);

    private static ICurrentUserContext CreateUser(int userId, string username, UserRole role)
    {
        var ctx = new CurrentUserContext();
        ctx.SetCurrentUser(userId, username, $"User {username}", role);
        return ctx;
    }

    private static StockBatchReportRow CreateReportRow(
        int batchId,
        int drugId,
        string batchNumber,
        DateTime expiry,
        int initialQty,
        int onHand,
        decimal cost = 10_000m,
        BatchStatus status = BatchStatus.Active)
    {
        return new StockBatchReportRow(
            BatchId: batchId,
            DrugId: drugId,
            DrugCode: $"TH{drugId:000}",
            DrugName: $"Drug {drugId}",
            ActiveIngredient: "Ingredient",
            Unit: "Viên",
            BatchNumber: batchNumber,
            ManufactureDate: new DateTime(2026, 1, 1),
            ExpiryDate: expiry,
            InitialQuantity: initialQty,
            QuantityOnHand: onHand,
            HistoricalCostPrice: cost,
            ListPrice: cost * 1.4m,
            Status: status,
            MinimumStockLevel: 10);
    }

    private sealed class StubSalesDocument(string code, DocumentStatus status, decimal amount) : BaseDocument(code, FixedDate, 3, status)
    {
        public override string DocumentTypeCode => "HD";
        public override decimal CalculateTotalAmount() => amount;
        public override void ValidateBusinessInvariants()
        {
            if (amount <= 0m) throw new BusinessRuleException("Invalid stub invoice.");
        }
        public override DocumentLedgerSummary GetLedgerSummary() =>
            new(DocumentTypeCode, DocumentCode, DocumentDate, Status, amount, 1, "Stub TV2 Invoice");
    }

    [Fact]
    public void EvaluateStockCount_MixedMatchedShortageSurplusAndExpired_ShouldCalculateDiscrepanciesAccurately()
    {
        // Arrange
        var rows = new List<StockBatchReportRow>
        {
            CreateReportRow(1, 1, "LOT-MATCH", FixedDate.AddDays(90), 50, 20, 10_000m),
            CreateReportRow(2, 2, "LOT-SHORT", FixedDate.AddDays(90), 50, 20, 15_000m),
            CreateReportRow(3, 3, "LOT-SURPLUS", FixedDate.AddDays(90), 50, 20, 8_000m),
            CreateReportRow(4, 4, "LOT-EXPIRED", FixedDate.AddDays(-1), 50, 12, 20_000m),
        };
        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(x => x.GetStockReportRows(null, null, null)).Returns(rows);

        var service = new StockDisposalService(
            new Mock<IDisposalReceiptRepository>().Object,
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUser(2, "kho01", UserRole.WarehouseManager),
            new Mock<IPharmacyEventBus>().Object);

        // Act
        StockCountEvaluationResult result = service.EvaluateStockCount(
        [
            new StockCountLineInput(1, 20),
            new StockCountLineInput(2, 14, "Vỡ 6 viên"),
            new StockCountLineInput(3, 25),
            new StockCountLineInput(4, 12),
        ], FixedDate);

        // Assert
        Assert.Equal(4, result.TotalCountedBatches);
        Assert.Equal(1, result.MatchedBatchCount);
        Assert.Equal(1, result.ShortageBatchCount);
        Assert.Equal(1, result.SurplusBatchCount);
        Assert.Equal(1, result.ExpiredBatchCount);
        Assert.Equal(6, result.TotalShortageUnits);
        // Shortage loss = 6 * 15,000 + expired full stock loss = 12 * 20,000 = 330,000
        Assert.Equal(330_000m, result.TotalShortageLossValue);
        Assert.Equal(0, result.Items.Single(i => i.BatchId == 3).SuggestedDisposalQuantity);
        Assert.Equal(12, result.Items.Single(i => i.BatchId == 4).SuggestedDisposalQuantity);
    }

    [Fact]
    public void EvaluateStockCount_InvalidInputsAndUnauthorizedRole_ShouldThrow()
    {
        // Arrange
        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(x => x.GetStockReportRows(null, null, null))
            .Returns([CreateReportRow(1, 1, "LOT-1", FixedDate.AddDays(30), 20, 10)]);

        var warehouseService = new StockDisposalService(
            new Mock<IDisposalReceiptRepository>().Object,
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUser(2, "kho01", UserRole.WarehouseManager),
            new Mock<IPharmacyEventBus>().Object);

        var pharmacistService = new StockDisposalService(
            new Mock<IDisposalReceiptRepository>().Object,
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUser(3, "banhang01", UserRole.Pharmacist),
            new Mock<IPharmacyEventBus>().Object);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistService.EvaluateStockCount([new StockCountLineInput(1, 10)], FixedDate));
        Assert.Throws<ValidationDomainException>(() =>
            warehouseService.EvaluateStockCount([], FixedDate));
        Assert.Throws<ValidationDomainException>(() =>
            warehouseService.EvaluateStockCount([new StockCountLineInput(1, -2)], FixedDate));
        Assert.Throws<ValidationDomainException>(() =>
            warehouseService.EvaluateStockCount([new StockCountLineInput(1, 5), new StockCountLineInput(1, 5)], FixedDate));
        Assert.Throws<BusinessRuleException>(() =>
            warehouseService.EvaluateStockCount([new StockCountLineInput(999, 5)], FixedDate));
    }

    [Fact]
    public void StockDisposalService_RbacAndDualControlBr04_ShouldEnforceSeparationOfDuties()
    {
        // Arrange
        var draftByAdmin = new DisposalReceipt("PXH-SELF", FixedDate, createdByUserId: 1, "Expired", DocumentStatus.Draft, id: 10);
        draftByAdmin.AddLineItem(1, 5, 10_000m, FixedDate);

        var disposalRepo = new Mock<IDisposalReceiptRepository>();
        disposalRepo.Setup(x => x.GetById(10, It.IsAny<IUnitOfWork>())).Returns(draftByAdmin);
        var uow = new Mock<IUnitOfWork>();

        var warehouseService = new StockDisposalService(
            disposalRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUser(2, "kho01", UserRole.WarehouseManager),
            new Mock<IPharmacyEventBus>().Object);

        var adminService = new StockDisposalService(
            disposalRepo.Object,
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUser(1, "admin", UserRole.Admin),
            new Mock<IPharmacyEventBus>().Object);

        // Act & Assert — WarehouseManager cannot approve (RBAC)
        Assert.Throws<UnauthorizedAccessDomainException>(() => warehouseService.ApproveDisposal(10, FixedDate));

        // Act & Assert — Admin cannot self-approve own draft (BR04 dual control) & rolls back
        Assert.Throws<BusinessRuleException>(() => adminService.ApproveDisposal(10, FixedDate));
        uow.Verify(x => x.Rollback(), Times.Once);
        uow.Verify(x => x.Commit(), Times.Never);
    }

    [Fact]
    public void StockDisposalService_AdminApprovesWarehouseDraft_ShouldDisposeCommitAndPublishEvent()
    {
        // Arrange
        var draft = new DisposalReceipt("PXH-OK-01", FixedDate, createdByUserId: 2, "Hết hạn", DocumentStatus.Draft, id: 15);
        draft.AddLineItem(batchId: 5, disposedQuantity: 12, historicalCostPrice: 10_000m, FixedDate);

        var batch = new DrugBatch(1, 1, "LOT-EXP", new DateTime(2025, 1, 1), FixedDate.AddDays(-5), 20, 12, 10_000m, BatchStatus.Expired, id: 5);
        var drug = new Drug("TH001", "Drug 1", "Active", "Viên", 15_000m, 10, true, id: 1);

        var disposalRepo = new Mock<IDisposalReceiptRepository>();
        var batchRepo = new Mock<IDrugBatchRepository>();
        var drugRepo = new Mock<IDrugRepository>();
        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();

        disposalRepo.Setup(x => x.GetById(15, uow.Object)).Returns(draft);
        batchRepo.Setup(x => x.GetById(5, uow.Object)).Returns(batch);
        drugRepo.Setup(x => x.GetById(1, null)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, null)).Returns([]);

        var adminService = new StockDisposalService(
            disposalRepo.Object,
            batchRepo.Object,
            drugRepo.Object,
            uow.Object,
            CreateUser(1, "admin", UserRole.Admin),
            eventBus.Object);

        // Act
        adminService.ApproveDisposal(15, FixedDate);

        // Assert
        Assert.Equal(DocumentStatus.Completed, draft.Status);
        Assert.Equal(1, draft.ApprovedByUserId);
        Assert.Equal(0, batch.QuantityOnHand);
        Assert.Equal(BatchStatus.Disposed, batch.Status);
        batchRepo.Verify(x => x.Update(batch, uow.Object), Times.Once);
        disposalRepo.Verify(x => x.Update(draft, uow.Object), Times.Once);
        uow.Verify(x => x.Commit(), Times.Once);
        eventBus.Verify(x => x.Publish(It.Is<StockChangedEvent>(e => e.DrugId == 1 && e.CurrentStockQuantity == 0)), Times.Once);
    }

    [Fact]
    public void DocumentAuditEngine_CrossModuleLsp_ShouldExcludeDraftAndCancelledFromCompletedTotal()
    {
        // Arrange — mix TV1 BaseDocument subclasses with TV2 stub BaseDocument
        var importCompleted = new ImportReceipt("PN-01", FixedDate, 1, 2, DocumentStatus.Draft, id: 1);
        importCompleted.AddLineItem(1, "L1", FixedDate.AddMonths(-6), FixedDate.AddMonths(12), 10, 5_000m, FixedDate);
        importCompleted.Approve(FixedDate);

        var disposalDraft = new DisposalReceipt("PXH-01", FixedDate, 2, "Draft", DocumentStatus.Draft, id: 2);
        disposalDraft.AddLineItem(1, 2, 5_000m, FixedDate);

        var debtCancelled = new SupplierDebtPayment(
            "PCN-01",
            FixedDate,
            1,
            2,
            40_000m,
            PaymentMethod.Cash,
            referenceNumber: null,
            status: DocumentStatus.Cancelled,
            cancelReason: "Entered wrong amount",
            cancelledByUserId: 1,
            cancelledAt: FixedDate.AddHours(1),
            id: 3);
        var tv2CompletedInvoice = new StubSalesDocument("HD-01", DocumentStatus.Completed, 120_000m);

        var engine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport report = engine.GenerateAuditSummary(
            [importCompleted, disposalDraft, debtCancelled, tv2CompletedInvoice]);

        // Assert
        Assert.Equal(4, report.TotalDocumentCount);
        Assert.Equal(2, report.CompletedCount);
        Assert.Equal(1, report.DraftCount);
        Assert.Equal(1, report.CancelledCount);
        Assert.Equal(170_000m, report.CompletedTotalAmount);
        Assert.Equal(4, report.BreakdownByType.Count);
    }

    [Fact]
    public void InventoryReportService_Bc01AndBc02_ShouldClassifyBatchesExcludeCancelledAndGuardRbac()
    {
        // Arrange
        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(x => x.GetStockReportRows(null, null, null)).Returns(
        [
            CreateReportRow(1, 1, "LOT-SAFE", FixedDate.AddDays(60), 100, 50, 10_000m, BatchStatus.Active),
            CreateReportRow(2, 2, "LOT-NEAR", FixedDate.AddDays(15), 40, 20, 12_000m, BatchStatus.Active),
            CreateReportRow(3, 3, "LOT-EXP", FixedDate, 30, 10, 8_000m, BatchStatus.Active),
            CreateReportRow(4, 4, "LOT-DISP", FixedDate.AddDays(-10), 30, 0, 8_000m, BatchStatus.Disposed),
        ]);

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(x => x.GetProcurementReportRows(FixedDate.AddDays(-30), FixedDate, null, null)).Returns(
        [
            new SupplierProcurementReportRow(1, "PN-1", FixedDate, 1, "NCC1", "DHG", 200_000m, DocumentStatus.Completed, 300_000m, 2, 100_000m),
            new SupplierProcurementReportRow(2, "PN-2", FixedDate, 1, "NCC1", "DHG", 200_000m, DocumentStatus.Cancelled, 500_000m, 1, 0m),
        ]);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(x => x.GetAll(null, true, null)).Returns([new Supplier("NCC1", "DHG", currentDebt: 200_000m, id: 1)]);

        var debtRepo = new Mock<ISupplierDebtPaymentRepository>();
        debtRepo.Setup(x => x.GetCompletedPaidTotalsBySupplier(FixedDate.AddDays(-30), FixedDate, null, null))
            .Returns(new Dictionary<int, decimal> { [1] = 50_000m });

        var warehouseReportService = new InventoryReportService(
            batchRepo.Object, importRepo.Object, supplierRepo.Object,
            CreateUser(2, "kho01", UserRole.WarehouseManager), debtRepo.Object);

        var pharmacistReportService = new InventoryReportService(
            batchRepo.Object, importRepo.Object, supplierRepo.Object,
            CreateUser(3, "banhang01", UserRole.Pharmacist), debtRepo.Object);

        // Act
        StockExpiryReportResult bc01 = warehouseReportService.GetStockAndNearExpiryReport(FixedDate, warningDays: 30);
        ProcurementDebtReportResult bc02 = warehouseReportService.GetProcurementAndDebtReport(FixedDate.AddDays(-30), FixedDate);

        // Assert BC01
        Assert.Equal(4, bc01.TotalBatches);
        Assert.Equal(1, bc01.NearExpiryBatchCount);
        Assert.Equal(1, bc01.ExpiredBatchCount);
        Assert.Equal(80, bc01.TotalUnitsInStock);
        Assert.Equal(820_000m, bc01.TotalStockCostValue);

        // Assert BC02 (cancelled import excluded; paid = upfront 100k + PCN 50k = 150k)
        Assert.Equal(1, bc02.TotalCompletedImports);
        Assert.Equal(300_000m, bc02.TotalImportAmount);
        Assert.Equal(150_000m, bc02.TotalDebtPaidInPeriod);
        Assert.Equal(200_000m, bc02.TotalOutstandingDebt);

        // Assert RBAC blocks Pharmacist
        Assert.Throws<UnauthorizedAccessDomainException>(() => pharmacistReportService.GetStockAndNearExpiryReport(FixedDate));
        Assert.Throws<UnauthorizedAccessDomainException>(() => pharmacistReportService.GetProcurementAndDebtReport(FixedDate.AddDays(-30), FixedDate));
    }
}
