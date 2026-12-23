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
/// Unit tests covering InventoryBatchService (FEFO batch tracking &amp; expiry scan) and InventoryReportService (BC01/BC02).
/// </summary>
public sealed class InventoryBatchAndReportServiceTests
{
    private static readonly DateTime RefDate = new(2026, 6, 15);

    private static Mock<ICurrentUserContext> CreateUserMock(UserRole role = UserRole.WarehouseManager)
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(c => c.IsAuthenticated).Returns(true);
        mock.SetupGet(c => c.UserId).Returns(10);
        mock.SetupGet(c => c.Role).Returns(role);
        return mock;
    }

    private static BatchManagementRow CreateBatchRow(
        int batchId,
        DateTime expiryDate,
        int initialQty,
        int qtyOnHand,
        decimal cost = 10_000m,
        BatchStatus status = BatchStatus.Active) =>
        new(
            BatchId: batchId,
            DrugId: 1,
            DrugCode: "TH-001",
            DrugName: "Paracetamol 500mg",
            ActiveIngredient: "Paracetamol",
            Unit: "Viên",
            ImportReceiptId: 1,
            ImportReceiptCode: "PN-001",
            ImportDate: RefDate.AddMonths(-2),
            SupplierCode: "NCC-001",
            SupplierName: "DHG Pharma",
            BatchNumber: $"LOT-{batchId}",
            ManufactureDate: RefDate.AddMonths(-6),
            ExpiryDate: expiryDate,
            InitialQuantity: initialQty,
            QuantityOnHand: qtyOnHand,
            HistoricalCostPrice: cost,
            ListPrice: cost * 1.3m,
            Status: status,
            MinimumStockLevel: 20);

    private static StockBatchReportRow CreateStockRow(
        int batchId,
        DateTime expiryDate,
        int qtyOnHand,
        decimal cost = 5_000m,
        BatchStatus status = BatchStatus.Active) =>
        new(
            BatchId: batchId,
            DrugId: 1,
            DrugCode: "TH-001",
            DrugName: "Drug A",
            ActiveIngredient: "Active A",
            Unit: "Viên",
            BatchNumber: $"LOT-{batchId}",
            ManufactureDate: RefDate.AddMonths(-6),
            ExpiryDate: expiryDate,
            InitialQuantity: Math.Max(qtyOnHand, 100),
            QuantityOnHand: qtyOnHand,
            HistoricalCostPrice: cost,
            ListPrice: cost * 1.4m,
            Status: status,
            MinimumStockLevel: 10);

    private static Supplier CreateSupplier(int id, decimal debt) =>
        new($"NCC-{id:000}", $"Supplier {id}", currentDebt: debt, id: id, createdAt: RefDate);

    private static Drug CreateDrug(int id) =>
        new($"TH-{id:000}", $"Drug {id}", "Active", "Viên", 15_000m, 20, id: id, createdAt: RefDate);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5, 0)]
    [InlineData(30, -1)]
    public void InventoryBatchService_SearchBatches_WithInvalidThresholds_ThrowsValidationDomainException(
        int warningDays,
        int lockDays)
    {
        // Arrange
        var service = new InventoryBatchService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.SearchBatches(RefDate, warningDays: warningDays, lockDays: lockDays));
    }

    [Fact]
    public void InventoryBatchService_SearchBatches_ComputesExpiryLockAndValuationMetrics()
    {
        // Arrange
        var rows = new List<BatchManagementRow>
        {
            CreateBatchRow(1, RefDate, 100, 40, 10_000m, BatchStatus.Active),               // expired on refDate
            CreateBatchRow(2, RefDate.AddDays(10), 100, 30, 5_000m, BatchStatus.Active),    // near expiry + locked (lockDays=15)
            CreateBatchRow(3, RefDate.AddDays(25), 50, 20, 8_000m, BatchStatus.Active),     // near expiry, not locked
            CreateBatchRow(4, RefDate.AddDays(120), 60, 50, 2_000m, BatchStatus.Active),    // safe
            CreateBatchRow(5, RefDate.AddDays(-5), 40, 40, 9_000m, BatchStatus.Disposed),   // excluded from value & units
            CreateBatchRow(6, RefDate.AddDays(5), 50, 0, 4_000m, BatchStatus.Depleted),     // depleted
        };

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetBatchManagementRows(null, null, null, false, null)).Returns(rows);

        var service = new InventoryBatchService(
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act
        var result = service.SearchBatches(RefDate, warningDays: 30, lockDays: 15);

        // Assert
        Assert.Equal(6, result.TotalBatches);
        Assert.Equal(4, result.ActiveBatches);
        Assert.Equal(2, result.NearExpiryBatchCount);
        Assert.Equal(1, result.ExpiredBatchCount);
        Assert.Equal(2, result.DisposedOrDepletedCount);
        Assert.Equal(140, result.TotalUnitsInStock); // 40 + 30 + 20 + 50 (Disposed excluded)
        Assert.Equal(40 * 10_000m + 30 * 5_000m + 20 * 8_000m + 50 * 2_000m, result.TotalStockCostValue);

        Assert.True(result.Items.Single(i => i.Row.BatchId == 1).IsExpired);
        Assert.Equal(60, result.Items.Single(i => i.Row.BatchId == 1).SoldOrUsedQuantity);
        Assert.True(result.Items.Single(i => i.Row.BatchId == 2).IsLockedForSale);
        Assert.False(result.Items.Single(i => i.Row.BatchId == 3).IsLockedForSale);
        Assert.False(result.Items.Single(i => i.Row.BatchId == 5).IsExpired);
    }

    [Fact]
    public void InventoryBatchService_SearchBatches_OnlyNearExpiryOrExpired_ExcludesSafeAndDepleted()
    {
        // Arrange
        var rows = new List<BatchManagementRow>
        {
            CreateBatchRow(1, RefDate.AddDays(-2), 50, 10, 5_000m, BatchStatus.Active),
            CreateBatchRow(2, RefDate.AddDays(20), 50, 10, 5_000m, BatchStatus.Active),
            CreateBatchRow(3, RefDate.AddDays(90), 50, 10, 5_000m, BatchStatus.Active),
            CreateBatchRow(4, RefDate.AddDays(5), 50, 0, 5_000m, BatchStatus.Depleted),
        };

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetBatchManagementRows(null, null, null, false, null)).Returns(rows);

        var service = new InventoryBatchService(
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock().Object,
            new Mock<IPharmacyEventBus>().Object);

        // Act
        var result = service.SearchBatches(RefDate, warningDays: 30, onlyNearExpiryOrExpired: true);

        // Assert
        Assert.Equal(2, result.TotalBatches);
        Assert.Equal([1, 2], result.Items.Select(i => i.Row.BatchId).ToArray());
    }

    [Fact]
    public void InventoryBatchService_MarkExpiredBatches_AsPharmacist_ThrowsUnauthorized()
    {
        var service = new InventoryBatchService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IDrugRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            CreateUserMock(UserRole.Pharmacist).Object,
            new Mock<IPharmacyEventBus>().Object);

        Assert.Throws<UnauthorizedAccessDomainException>(() => service.MarkExpiredBatches(RefDate));
    }

    [Fact]
    public void InventoryBatchService_MarkExpiredBatches_UpdatesOverdueBatchesAndPublishesDistinctDrugEvents()
    {
        // Arrange
        var b1 = new DrugBatch(1, 1, "LOT-1", RefDate.AddYears(-1), RefDate.AddDays(-1), 50, 50, 1000m);
        var b2 = new DrugBatch(1, 1, "LOT-2", RefDate.AddYears(-1), RefDate, 30, 30, 1000m);
        var b3 = new DrugBatch(2, 1, "LOT-3", RefDate.AddYears(-1), RefDate.AddDays(-5), 20, 20, 2000m);

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetActiveExpiredBatches(RefDate, It.IsAny<IUnitOfWork?>())).Returns([b1, b2, b3]);
        batchRepo.Setup(r => r.GetSellableBatchesByDrugId(It.IsAny<int>(), RefDate, null)).Returns([]);

        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, null)).Returns(CreateDrug(1));
        drugRepo.Setup(r => r.GetById(2, null)).Returns(CreateDrug(2));

        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();

        var service = new InventoryBatchService(batchRepo.Object, drugRepo.Object, uow.Object, CreateUserMock().Object, eventBus.Object);

        // Act
        int count = service.MarkExpiredBatches(RefDate, RefDate);

        // Assert
        Assert.Equal(3, count);
        Assert.All([b1, b2, b3], b => Assert.Equal(BatchStatus.Expired, b.Status));
        batchRepo.Verify(r => r.Update(It.IsAny<DrugBatch>(), uow.Object), Times.Exactly(3));
        uow.Verify(u => u.Commit(), Times.Once);
        eventBus.Verify(e => e.Publish(It.IsAny<StockChangedEvent>()), Times.Exactly(2)); // distinct drugs: 1 & 2
    }

    [Fact]
    public void InventoryBatchService_MarkExpiredBatches_OnError_RollsBackAndPublishesNoEvent()
    {
        // Arrange
        var b1 = new DrugBatch(1, 1, "LOT-1", RefDate.AddYears(-1), RefDate.AddDays(-1), 50, 50, 1000m);
        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetActiveExpiredBatches(RefDate, It.IsAny<IUnitOfWork?>())).Returns([b1]);
        batchRepo
            .Setup(r => r.Update(It.IsAny<DrugBatch>(), It.IsAny<IUnitOfWork?>()))
            .Throws(new InvalidOperationException("Update failed"));

        var uow = new Mock<IUnitOfWork>();
        var eventBus = new Mock<IPharmacyEventBus>();
        var service = new InventoryBatchService(
            batchRepo.Object,
            new Mock<IDrugRepository>().Object,
            uow.Object,
            CreateUserMock().Object,
            eventBus.Object);

        // Act / Assert
        Assert.Throws<InvalidOperationException>(() => service.MarkExpiredBatches(RefDate, RefDate));
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
        eventBus.Verify(e => e.Publish(It.IsAny<StockChangedEvent>()), Times.Never);
    }

    [Fact]
    public void InventoryReportService_Bc01_ValidatesWarningDaysAndRbac()
    {
        var service = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IImportReceiptRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            CreateUserMock().Object);

        var pharmacistService = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IImportReceiptRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            CreateUserMock(UserRole.Pharmacist).Object);

        Assert.Throws<ValidationDomainException>(() => service.GetStockAndNearExpiryReport(RefDate, warningDays: 0));
        Assert.Throws<UnauthorizedAccessDomainException>(() => pharmacistService.GetStockAndNearExpiryReport(RefDate));
    }

    [Fact]
    public void InventoryReportService_Bc01_CalculatesExpiryBucketsAndExcludesDisposedValuation()
    {
        // Arrange
        var rows = new List<StockBatchReportRow>
        {
            CreateStockRow(1, RefDate.AddDays(-3), 10, 5_000m, BatchStatus.Expired),
            CreateStockRow(2, RefDate.AddDays(15), 20, 4_000m, BatchStatus.Active),
            CreateStockRow(3, RefDate.AddDays(180), 30, 3_000m, BatchStatus.Active),
            CreateStockRow(4, RefDate.AddDays(-10), 25, 9_000m, BatchStatus.Disposed),
        };

        var batchRepo = new Mock<IDrugBatchRepository>();
        batchRepo.Setup(r => r.GetStockReportRows(null, null, null)).Returns(rows);

        var service = new InventoryReportService(
            batchRepo.Object,
            new Mock<IImportReceiptRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            CreateUserMock(UserRole.Admin).Object);

        // Act
        var all = service.GetStockAndNearExpiryReport(RefDate, warningDays: 30);
        var filtered = service.GetStockAndNearExpiryReport(RefDate, warningDays: 30, onlyNearExpiryOrExpired: true);

        // Assert
        Assert.Equal(4, all.TotalBatches);
        Assert.Equal(1, all.NearExpiryBatchCount);
        Assert.Equal(1, all.ExpiredBatchCount);
        Assert.Equal(60, all.TotalUnitsInStock); // 10 + 20 + 30
        Assert.Equal(10 * 5_000m + 20 * 4_000m + 30 * 3_000m, all.TotalStockCostValue);

        Assert.Equal(2, filtered.TotalBatches);
        Assert.Equal([1, 2], filtered.Items.Select(i => i.Row.BatchId).ToArray());
    }

    [Fact]
    public void InventoryReportService_Bc02_ValidatesDateRangeAndRbac()
    {
        var service = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IImportReceiptRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            CreateUserMock().Object);

        var pharmacistService = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            new Mock<IImportReceiptRepository>().Object,
            new Mock<ISupplierRepository>().Object,
            CreateUserMock(UserRole.Pharmacist).Object);

        Assert.Throws<ValidationDomainException>(() =>
            service.GetProcurementAndDebtReport(RefDate, RefDate.AddDays(-1)));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            pharmacistService.GetProcurementAndDebtReport(RefDate.AddDays(-30), RefDate));
    }

    [Fact]
    public void InventoryReportService_Bc02_ExcludesDraftAndCancelled_SumsUpfrontAndDebtPayments()
    {
        // Arrange
        var from = RefDate.AddDays(-30);
        var to = RefDate;

        var importRows = new List<SupplierProcurementReportRow>
        {
            new(1, "PN-1", from.AddDays(1), 1, "NCC-001", "Supplier 1", 80_000m, DocumentStatus.Completed, 200_000m, 2, PaidAmount: 50_000m),
            new(2, "PN-2", from.AddDays(5), 1, "NCC-001", "Supplier 1", 80_000m, DocumentStatus.Draft, 999_000m, 1, PaidAmount: 0m),
            new(3, "PN-3", from.AddDays(8), 2, "NCC-002", "Supplier 2", 40_000m, DocumentStatus.Completed, 100_000m, 1, PaidAmount: 20_000m),
            new(4, "PN-4", from.AddDays(9), 2, "NCC-002", "Supplier 2", 40_000m, DocumentStatus.Cancelled, 500_000m, 1, PaidAmount: 0m),
        };

        var suppliers = new List<Supplier>
        {
            CreateSupplier(1, 80_000m),
            CreateSupplier(2, 40_000m),
        };

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetProcurementReportRows(from, to, null, null)).Returns(importRows);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetAll(null, true, null)).Returns(suppliers);

        var debtRepo = new Mock<ISupplierDebtPaymentRepository>();
        debtRepo
            .Setup(r => r.GetCompletedPaidTotalsBySupplier(from, to, null, null))
            .Returns(new Dictionary<int, decimal> { [1] = 70_000m, [2] = 40_000m });

        var service = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            importRepo.Object,
            supplierRepo.Object,
            CreateUserMock().Object,
            debtRepo.Object);

        // Act
        var report = service.GetProcurementAndDebtReport(from, to);

        // Assert
        Assert.Equal(2, report.TotalCompletedImports);
        Assert.Equal(300_000m, report.TotalImportAmount);
        Assert.Equal(120_000m, report.TotalOutstandingDebt);
        Assert.Equal(180_000m, report.TotalDebtPaidInPeriod); // (50k + 70k) + (20k + 40k)

        var s1 = report.SupplierSummaries.Single(s => s.SupplierId == 1);
        Assert.Equal(1, s1.CompletedImportsInPeriod);
        Assert.Equal(120_000m, s1.TotalPaidInPeriod);
    }

    [Fact]
    public void InventoryReportService_Bc02_FiltersBySupplierAndHandlesNullDebtPaymentRepo()
    {
        // Arrange
        var from = RefDate.AddDays(-15);
        var to = RefDate;

        var importRows = new List<SupplierProcurementReportRow>
        {
            new(1, "PN-1", from.AddDays(2), 2, "NCC-002", "Supplier 2", 40_000m, DocumentStatus.Completed, 100_000m, 1, PaidAmount: 30_000m),
        };

        var suppliers = new List<Supplier>
        {
            CreateSupplier(1, 80_000m),
            CreateSupplier(2, 40_000m),
        };

        var importRepo = new Mock<IImportReceiptRepository>();
        importRepo.Setup(r => r.GetProcurementReportRows(from, to, 2, null)).Returns(importRows);

        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetAll(null, true, null)).Returns(suppliers);

        var service = new InventoryReportService(
            new Mock<IDrugBatchRepository>().Object,
            importRepo.Object,
            supplierRepo.Object,
            CreateUserMock().Object,
            debtPaymentRepo: null);

        // Act
        var report = service.GetProcurementAndDebtReport(from, to, supplierId: 2);

        // Assert
        Assert.Single(report.SupplierSummaries);
        Assert.Equal(2, report.SupplierSummaries[0].SupplierId);
        Assert.Equal(40_000m, report.TotalOutstandingDebt);
        Assert.Equal(30_000m, report.TotalDebtPaidInPeriod);
    }
}
