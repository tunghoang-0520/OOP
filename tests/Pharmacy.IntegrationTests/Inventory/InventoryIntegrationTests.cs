using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.IntegrationTests.Inventory;

[CollectionDefinition("SqlIntegration", DisableParallelization = true)]
public sealed class SqlIntegrationCollection
{
}

[Collection("SqlIntegration")]
public sealed class InventoryIntegrationTests
{
    private static readonly DateTime FixedRefDate = new(2026, 12, 1);

    [Fact]
    public void IT01_ApproveImportThenFefoAllocate_ShouldCreateBatchAndDeductExactBatchInSql()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var drugRepo = new SqlDrugRepository(factory);
        var batchRepo = new SqlDrugBatchRepository(factory);
        var importReceiptRepo = new SqlImportReceiptRepository(factory);
        var supplierRepo = new SqlSupplierRepository(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(importReceiptRepo, batchRepo, supplierRepo, drugRepo, uow, userContext, eventBus);
        var inventoryService = new InventoryService(drugRepo, batchRepo, new FefoAllocator(), eventBus);

        decimal initialDebt = supplierRepo.GetById(1)!.CurrentDebt;
        var draftImport = new ImportReceipt("PN-IT01-FEFO", FixedRefDate, supplierId: 1, createdByUserId: 2);
        draftImport.AddLineItem(
            drugId: 12,
            batchNumber: "LOT-IT01-FEFO",
            manufactureDate: new DateTime(2026, 6, 1),
            expiryDate: new DateTime(2027, 1, 10), // Sớm hơn lô #12 (2028-06-12) và > +30 ngày (BR01)
            quantity: 20,
            unitImportPrice: 58_000m,
            now: FixedRefDate);

        int newImportId = procurementService.CreateDraft(draftImport);

        // Act 1: Duyệt phiếu nhập kho sinh lô mới + tăng công nợ NCC
        IReadOnlyList<DrugBatch> createdBatches = procurementService.ApproveImport(newImportId, FixedRefDate);
        DrugBatch createdBatch = Assert.Single(createdBatches);

        // Act 2: Phân bổ FEFO sang phân hệ Bán hàng (InventoryService) trong SqlUnitOfWork
        IReadOnlyList<BatchAllocationResult> allocations;
        uow.BeginTransaction();
        try
        {
            allocations = inventoryService.AllocateAndDeductFefo(12, 5, FixedRefDate, uow);
            uow.Commit();
        }
        catch
        {
            uow.Rollback();
            throw;
        }

        // Assert
        BatchAllocationResult allocated = Assert.Single(allocations);
        Assert.Equal("LOT-IT01-FEFO", allocated.BatchNumber);
        Assert.Equal(5, allocated.AllocatedQuantity);

        DrugBatch? reloadedBatch = batchRepo.GetById(createdBatch.Id);
        Assert.NotNull(reloadedBatch);
        Assert.Equal(15, reloadedBatch.QuantityOnHand);

        Supplier? reloadedSupplier = supplierRepo.GetById(1);
        Assert.NotNull(reloadedSupplier);
        Assert.Equal(initialDebt + 1_160_000m, reloadedSupplier.CurrentDebt);

        Assert.True(eventBus.StockChangedEvents.Count >= 2);
    }

    [Fact]
    public void IT03_ApproveDisposalExpiredBatch_ShouldMarkDisposedAndBlockFefoAllocation()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var drugRepo = new SqlDrugRepository(factory);
        var batchRepo = new SqlDrugBatchRepository(factory);
        var disposalRepo = new SqlDisposalReceiptRepository(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(1, "admin", "Nguyễn Quản Trị", UserRole.Admin);

        using var uow = new SqlUnitOfWork(factory);
        var disposalService = new StockDisposalService(disposalRepo, batchRepo, drugRepo, uow, userContext, eventBus);
        var inventoryService = new InventoryService(drugRepo, batchRepo, new FefoAllocator(), eventBus);

        // Act 1: Admin duyệt phiếu xuất hủy #2 (lô hết hạn #103 LC26-EXP-01)
        disposalService.ApproveDisposal(disposalReceiptId: 2, now: FixedRefDate);

        // Assert DB sau duyệt xuất hủy
        DisposalReceipt? approvedDoc = disposalRepo.GetById(2);
        Assert.NotNull(approvedDoc);
        Assert.Equal(DocumentStatus.Completed, approvedDoc.Status);

        DrugBatch? disposedBatch103 = batchRepo.GetById(103);
        Assert.NotNull(disposedBatch103);
        Assert.Equal(BatchStatus.Disposed, disposedBatch103.Status);
        Assert.Equal(0, disposedBatch103.QuantityOnHand);

        // Act 2 & Assert: Drug #101 chỉ còn 57 ĐVT ở lô #101; gọi trừ 58 bị chặn (lô #103 Disposed không được tính)
        uow.BeginTransaction();
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            inventoryService.AllocateAndDeductFefo(drugId: 101, quantity: 58, saleDate: FixedRefDate, uow: uow));
        uow.Rollback();

        Assert.Equal(57, ex.AvailableQuantity);
    }

    [Fact]
    public void IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var drugRepo = new SqlDrugRepository(factory);
        var batchRepo = new SqlDrugBatchRepository(factory);
        var importReceiptRepo = new SqlImportReceiptRepository(factory);
        var realSupplierRepo = new SqlSupplierRepository(factory);
        var faultySupplierRepo = new FaultInjectingSupplierRepo(realSupplierRepo);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(importReceiptRepo, batchRepo, faultySupplierRepo, drugRepo, uow, userContext, eventBus);

        // Act: Duyệt phiếu nháp #5 (PN-202612-005) -> lỗi xảy ra sau bước INSERT DrugBatch khi Update công nợ NCC
        decimal initialDebt = realSupplierRepo.GetById(1)!.CurrentDebt;
        Assert.Throws<DataAccessException>(() =>
            procurementService.ApproveImport(importReceiptId: 5, now: FixedRefDate));

        // Assert Rollback sạch (kiểm tra ngay HasActiveTransaction trước khi Dispose UoW)
        Assert.False(uow.HasActiveTransaction);

        ImportReceipt? receipt5 = importReceiptRepo.GetById(5);
        Assert.NotNull(receipt5);
        Assert.Equal(DocumentStatus.Draft, receipt5.Status);

        IReadOnlyList<DrugBatch> orphanBatches = batchRepo.GetByImportReceiptId(5);
        Assert.Empty(orphanBatches);

        Supplier? supplier1 = realSupplierRepo.GetById(1);
        Assert.NotNull(supplier1);
        Assert.Equal(initialDebt, supplier1.CurrentDebt);
        Assert.Empty(eventBus.StockChangedEvents);
    }

    [Fact]
    public void IT08_InventoryReportsBc01AndBc02_ShouldMatchHandCalculatedSeedExpectationsAndExportUnicode()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var batchRepo = new SqlDrugBatchRepository(factory);
        var importReceiptRepo = new SqlImportReceiptRepository(factory);
        var supplierRepo = new SqlSupplierRepository(factory);
        var debtPaymentRepo = new SqlSupplierDebtPaymentRepository(factory);
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        var reportService = new InventoryReportService(batchRepo, importReceiptRepo, supplierRepo, userContext, debtPaymentRepo);

        // Act
        StockExpiryReportResult bc01_30 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 30);
        StockExpiryReportResult bc01_60 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 60);
        StockExpiryReportResult bc01_90 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 90);
        ProcurementDebtReportResult bc02 = reportService.GetProcurementAndDebtReport(
            fromDate: new DateTime(2026, 9, 1),
            toDate: new DateTime(2026, 12, 1, 23, 59, 59));

        // Assert BC01 khớp Seed Data 102 thuốc / 104 lô
        Assert.Equal(104, bc01_30.TotalBatches);
        Assert.Equal(0, bc01_30.NearExpiryBatchCount);
        Assert.Equal(0, bc01_60.NearExpiryBatchCount);
        Assert.Equal(0, bc01_90.NearExpiryBatchCount);
        Assert.Equal(1, bc01_30.ExpiredBatchCount);
        Assert.Equal(5591, bc01_30.TotalUnitsInStock);
        Assert.Equal(392_805_375m, bc01_30.TotalStockCostValue);

        // Assert BC02 khớp Seed Data (394,273,125 nhập - 35,000,000 đã trả = 359,273,125 công nợ hiện tại)
        Assert.Equal(5, bc02.TotalCompletedImports);
        Assert.Equal(394_273_125m, bc02.TotalImportAmount);
        Assert.Equal(35_000_000m, bc02.TotalDebtPaidInPeriod);
        Assert.Equal(359_273_125m, bc02.TotalOutstandingDebt);

        // Assert xuất file Excel & PDF sạch dấu tiếng Việt không lỗi
        string tempDir = Path.Combine(Path.GetTempPath(), $"PharmacyIT08_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string xlsxPath = Path.Combine(tempDir, "BC01_Test.xlsx");
        string pdfPath = Path.Combine(tempDir, "BC01_Test.pdf");

        try
        {
            var exportRequest = new ReportExportRequest(
                ReportTitle: "Báo cáo Tồn kho",
                Subtitle: "Ngày mốc: 01/12/2026",
                GeneratedAt: FixedRefDate,
                GeneratedBy: "Trần Thủ Kho (kho01)",
                Headers: ["Mã thuốc", "Tên thuốc", "Số lô", "HSD", "Tồn", "Giá vốn"],
                Rows: bc01_30.Items.Select(i => (IReadOnlyList<string>)
                [
                    i.Row.DrugCode,
                    i.Row.DrugName,
                    i.Row.BatchNumber,
                    i.Row.ExpiryDate.ToString("dd/MM/yyyy"),
                    i.Row.QuantityOnHand.ToString(),
                    i.Row.HistoricalCostPrice.ToString("#,##0")
                ]).ToList(),
                SummaryTotals: new Dictionary<string, string>
                {
                    ["Tổng tồn"] = "5,591 ĐVT",
                    ["Tổng giá trị vốn"] = "392,805,375 VNĐ"
                });

            new ExcelReportExporter().Export(exportRequest, xlsxPath);
            new PdfReportExporter().Export(exportRequest, pdfPath);

            Assert.True(File.Exists(xlsxPath) && new FileInfo(xlsxPath).Length > 0);
            Assert.True(File.Exists(pdfPath) && new FileInfo(pdfPath).Length > 0);
            byte[] xlsxBytes = File.ReadAllBytes(xlsxPath);
            byte[] pdfBytes = File.ReadAllBytes(pdfPath);
            Assert.True(xlsxBytes.Length > 100 && xlsxBytes[0] == (byte)'P' && xlsxBytes[1] == (byte)'K');
            Assert.True(pdfBytes.Length > 100 && pdfBytes[0] == (byte)'%' && pdfBytes[1] == (byte)'P' && pdfBytes[2] == (byte)'D' && pdfBytes[3] == (byte)'F' && pdfBytes[4] == (byte)'-');
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void IT09_DirectServiceCallsWithoutRequiredRole_ShouldThrowUnauthorizedAndLeaveDbUnchanged()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var drugRepo = new SqlDrugRepository(factory);
        var batchRepo = new SqlDrugBatchRepository(factory);
        var importReceiptRepo = new SqlImportReceiptRepository(factory);
        var supplierRepo = new SqlSupplierRepository(factory);
        var disposalRepo = new SqlDisposalReceiptRepository(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(importReceiptRepo, batchRepo, supplierRepo, drugRepo, uow, userContext, eventBus);
        var disposalService = new StockDisposalService(disposalRepo, batchRepo, drugRepo, uow, userContext, eventBus);

        // Act 1: Pharmacist (banhang01) gọi thẳng Service nhập kho & xuất hủy
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() => procurementService.ApproveImport(5, FixedRefDate));
        Assert.Throws<UnauthorizedAccessDomainException>(() => disposalService.ApproveDisposal(2, FixedRefDate));

        // Act 2: WarehouseManager (kho01) cố duyệt xuất hủy (BR04 chỉ Admin được duyệt)
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() => disposalService.ApproveDisposal(2, FixedRefDate));

        // Assert: Cả hai chứng từ nháp trong SQL hoàn toàn không bị thay đổi
        ImportReceipt? receipt5 = importReceiptRepo.GetById(5);
        DisposalReceipt? disposal2 = disposalRepo.GetById(2);
        Assert.NotNull(receipt5);
        Assert.NotNull(disposal2);
        Assert.Equal(DocumentStatus.Draft, receipt5.Status);
        Assert.Equal(DocumentStatus.Draft, disposal2.Status);
    }

    [Fact]
    public void IT11_SupplierDebtPayment_AcidCommitCancelAndFaultRollback_ShouldPreserveSupplierDebtIntegrity()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var supplierRepo = new SqlSupplierRepository(factory);
        var paymentRepo = new SqlSupplierDebtPaymentRepository(factory);
        var userContext = new TestUserContext();

        using var uow = new SqlUnitOfWork(factory);
        var service = new SupplierDebtPaymentService(paymentRepo, supplierRepo, uow, userContext);

        // Act 1: Pharmacist gọi thẳng Service -> bị chặn RBAC
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.PaySupplierDebt("PCN-IT11-DENY", 1, 500_000m, paymentDate: FixedRefDate));

        // Act 2: WarehouseManager thanh toán 3,375,500đ cho NCC01 (nợ 77,375,500 -> còn 74,000,000)
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);
        SupplierDebtPayment created = service.PaySupplierDebt(
            paymentCode: "PCN-IT11-01",
            supplierId: 1,
            paymentAmount: 3_375_500m,
            paymentMethod: PaymentMethod.BankTransfer,
            referenceNumber: "UNC-IT11-01",
            notes: "Thanh toán kiểm thử IT11",
            paymentDate: FixedRefDate);

        Assert.Equal(DocumentStatus.Completed, created.Status);
        Assert.Equal(74_000_000m, supplierRepo.GetById(1)!.CurrentDebt);

        // Act 3: Admin hủy phiếu chi trong vòng 24h -> hoàn lại đúng 77,375,500đ
        userContext.SetCurrentUser(1, "admin", "Nguyễn Quản Trị", UserRole.Admin);
        SupplierDebtPayment cancelled = service.CancelPayment(created.Id, "Hủy kiểm thử IT11", FixedRefDate.AddHours(2));
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(77_375_500m, supplierRepo.GetById(1)!.CurrentDebt);

        // Act 4: Tiêm lỗi sau khi INSERT SupplierDebtPayment -> Rollback sạch 100% (0 phiếu rác, giữ nguyên nợ)
        var faultyService = new SupplierDebtPaymentService(paymentRepo, new FaultInjectingSupplierRepo(supplierRepo), uow, userContext);
        Assert.Throws<DataAccessException>(() =>
            faultyService.PaySupplierDebt("PCN-IT11-FAULT", 1, 1_000_000m, paymentDate: FixedRefDate));

        Assert.False(uow.HasActiveTransaction);
        Assert.Null(paymentRepo.GetByCode("PCN-IT11-FAULT"));
        Assert.Equal(77_375_500m, supplierRepo.GetById(1)!.CurrentDebt);
    }

    [Fact]
    public void IT12_Bc02WithDebtPaymentsAndMarkExpiredBatches_ShouldMatchExpectedSeedAndPersistExpiredStatus()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var drugRepo = new SqlDrugRepository(factory);
        var batchRepo = new SqlDrugBatchRepository(factory);
        var importReceiptRepo = new SqlImportReceiptRepository(factory);
        var supplierRepo = new SqlSupplierRepository(factory);
        var debtPaymentRepo = new SqlSupplierDebtPaymentRepository(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        using var uow = new SqlUnitOfWork(factory);
        var reportService = new InventoryReportService(batchRepo, importReceiptRepo, supplierRepo, userContext, debtPaymentRepo);
        var batchService = new InventoryBatchService(batchRepo, drugRepo, uow, userContext, eventBus);

        // Act 1: Kiểm chứng BC02 từng NCC khớp Seed Data (35M đã trả, 359.273125M nợ hiện tại)
        ProcurementDebtReportResult bc02 = reportService.GetProcurementAndDebtReport(
            fromDate: new DateTime(2026, 9, 1),
            toDate: new DateTime(2026, 12, 1, 23, 59, 59));

        SupplierDebtSummary supplier1 = Assert.Single(bc02.SupplierSummaries, s => s.SupplierCode == "NCC01");
        Assert.Equal(97_375_500m, supplier1.TotalImportAmountInPeriod);
        Assert.Equal(20_000_000m, supplier1.TotalPaidInPeriod); // PCNCC-202611-002 (5M) đã Cancelled không được tính
        Assert.Equal(77_375_500m, supplier1.CurrentDebt);

        SupplierDebtSummary supplier4 = Assert.Single(bc02.SupplierSummaries, s => s.SupplierCode == "NCC04");
        Assert.Equal(106_926_000m, supplier4.TotalImportAmountInPeriod);
        Assert.Equal(0m, supplier4.TotalPaidInPeriod);
        Assert.Equal(106_926_000m, supplier4.CurrentDebt);

        // Act 2: Kiểm chứng quản lý lô & quét lô hết hạn tại ngày 2026-12-20 (lô #103 LC26-EXP-01 HSD 2026-11-15 phải chuyển Expired)
        DateTime scanDate = new(2026, 12, 20);
        BatchManagementResult beforeScan = batchService.SearchBatches(scanDate, warningDays: 30, keyword: "LC26-EXP-01");
        BatchManagementItem batch103Before = Assert.Single(beforeScan.Items);
        Assert.Equal(BatchStatus.Active, batch103Before.Row.Status);
        Assert.Equal("PN-202609-001", batch103Before.Row.ImportReceiptCode);

        int markedExpired = batchService.MarkExpiredBatches(scanDate, scanDate);
        Assert.Equal(1, markedExpired);
        Assert.Equal(BatchStatus.Expired, batchRepo.GetById(103)!.Status);
        Assert.Single(eventBus.StockChangedEvents);
    }
}
