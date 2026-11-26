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
        var thuocRepo = new SqlThuocRepo(factory);
        var loThuocRepo = new SqlLoThuocRepo(factory);
        var phieuNhapRepo = new SqlPhieuNhapRepo(factory);
        var nccRepo = new SqlNhaCungCapRepo(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(phieuNhapRepo, loThuocRepo, nccRepo, thuocRepo, uow, userContext, eventBus);
        var inventoryService = new InventoryService(thuocRepo, loThuocRepo, new FefoAllocator(), eventBus);

        decimal initialDebt = nccRepo.GetById(1)!.CongNoHienTai;
        var draftImport = new PhieuNhap("PN-IT01-FEFO", FixedRefDate, nhaCungCapId: 1, nguoiLapId: 2);
        draftImport.AddLineItem(
            thuocId: 12,
            soLo: "LOT-IT01-FEFO",
            ngaySanXuat: new DateTime(2026, 6, 1),
            hanSuDung: new DateTime(2027, 1, 10), // Sớm hơn lô #13 (2027-02-10) và > +30 ngày (BR01)
            soLuong: 20,
            donGiaNhap: 58_000m,
            now: FixedRefDate);

        int newImportId = procurementService.CreateDraft(draftImport);

        // Act 1: Duyệt phiếu nhập kho sinh lô mới + tăng công nợ NCC
        IReadOnlyList<LoThuoc> createdBatches = procurementService.ApproveImport(newImportId, FixedRefDate);
        LoThuoc createdBatch = Assert.Single(createdBatches);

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
        Assert.Equal("LOT-IT01-FEFO", allocated.SoLo);
        Assert.Equal(5, allocated.SoLuongXuat);

        LoThuoc? reloadedBatch = loThuocRepo.GetById(createdBatch.Id);
        Assert.NotNull(reloadedBatch);
        Assert.Equal(15, reloadedBatch.SoLuongTon);

        NhaCungCap? reloadedSupplier = nccRepo.GetById(1);
        Assert.NotNull(reloadedSupplier);
        Assert.Equal(initialDebt + 1_160_000m, reloadedSupplier.CongNoHienTai);

        Assert.True(eventBus.StockChangedEvents.Count >= 2);
    }

    [Fact]
    public void IT03_ApproveDisposalExpiredBatch_ShouldMarkDisposedAndBlockFefoAllocation()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var thuocRepo = new SqlThuocRepo(factory);
        var loThuocRepo = new SqlLoThuocRepo(factory);
        var disposalRepo = new SqlPhieuXuatHuyRepo(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(1, "admin", "Nguyễn Quản Trị", UserRole.Admin);

        using var uow = new SqlUnitOfWork(factory);
        var disposalService = new StockDisposalService(disposalRepo, loThuocRepo, thuocRepo, uow, userContext, eventBus);
        var inventoryService = new InventoryService(thuocRepo, loThuocRepo, new FefoAllocator(), eventBus);

        // Act 1: Admin duyệt phiếu xuất hủy #2 (lô hết hạn #3 và #7)
        disposalService.ApproveDisposal(phieuXuatHuyId: 2, now: FixedRefDate);

        // Assert DB sau duyệt xuất hủy
        PhieuXuatHuy? approvedDoc = disposalRepo.GetById(2);
        Assert.NotNull(approvedDoc);
        Assert.Equal(DocumentStatus.Completed, approvedDoc.TrangThai);

        LoThuoc? disposedBatch3 = loThuocRepo.GetById(3);
        LoThuoc? disposedBatch7 = loThuocRepo.GetById(7);
        Assert.NotNull(disposedBatch3);
        Assert.NotNull(disposedBatch7);
        Assert.Equal(BatchStatus.Disposed, disposedBatch3.TrangThai);
        Assert.Equal(0, disposedBatch3.SoLuongTon);
        Assert.Equal(BatchStatus.Disposed, disposedBatch7.TrangThai);
        Assert.Equal(0, disposedBatch7.SoLuongTon);

        // Act 2 & Assert: Thuoc #3 chỉ còn 15 ĐVT ở lô #20; gọi trừ 16 bị chặn (lô #3 Disposed không được tính)
        uow.BeginTransaction();
        InsufficientStockException ex = Assert.Throws<InsufficientStockException>(() =>
            inventoryService.AllocateAndDeductFefo(thuocId: 3, quantity: 16, saleDate: FixedRefDate, uow: uow));
        uow.Rollback();

        Assert.Equal(15, ex.AvailableQuantity);
    }

    [Fact]
    public void IT05_ApproveImportWithFaultInSupplierDebtUpdate_ShouldRollbackTransactionCleanly()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var thuocRepo = new SqlThuocRepo(factory);
        var loThuocRepo = new SqlLoThuocRepo(factory);
        var phieuNhapRepo = new SqlPhieuNhapRepo(factory);
        var realNccRepo = new SqlNhaCungCapRepo(factory);
        var faultyNccRepo = new FaultInjectingNhaCungCapRepo(realNccRepo);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(phieuNhapRepo, loThuocRepo, faultyNccRepo, thuocRepo, uow, userContext, eventBus);

        // Act: Duyệt phiếu nháp #8 (PN-202611-003) -> lỗi xảy ra sau bước INSERT LoThuoc khi Update công nợ NCC
        Assert.Throws<DataAccessException>(() =>
            procurementService.ApproveImport(phieuNhapId: 8, now: FixedRefDate));

        // Assert Rollback sạch (kiểm tra ngay HasActiveTransaction trước khi Dispose UoW)
        Assert.False(uow.HasActiveTransaction);

        PhieuNhap? doc8 = phieuNhapRepo.GetById(8);
        Assert.NotNull(doc8);
        Assert.Equal(DocumentStatus.Draft, doc8.TrangThai);

        IReadOnlyList<LoThuoc> orphanBatches = loThuocRepo.GetByPhieuNhapId(8);
        Assert.Empty(orphanBatches);

        NhaCungCap? supplier1 = realNccRepo.GetById(1);
        Assert.NotNull(supplier1);
        Assert.Equal(25_160_000m, supplier1.CongNoHienTai);
        Assert.Empty(eventBus.StockChangedEvents);
    }

    [Fact]
    public void IT08_InventoryReportsBc01AndBc02_ShouldMatchHandCalculatedSeedExpectationsAndExportUnicode()
    {
        // Arrange
        SqlIntegrationHelper.ResetSeedDatabase();
        SqlConnectionFactory factory = SqlIntegrationHelper.CreateConnectionFactory();
        var loThuocRepo = new SqlLoThuocRepo(factory);
        var phieuNhapRepo = new SqlPhieuNhapRepo(factory);
        var nccRepo = new SqlNhaCungCapRepo(factory);
        var userContext = new TestUserContext();
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

        var reportService = new InventoryReportService(loThuocRepo, phieuNhapRepo, nccRepo, userContext);

        // Act
        StockExpiryReportResult bc01_30 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 30);
        StockExpiryReportResult bc01_60 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 60);
        StockExpiryReportResult bc01_90 = reportService.GetStockAndNearExpiryReport(FixedRefDate, warningDays: 90);
        ProcurementDebtReportResult bc02 = reportService.GetProcurementAndDebtReport(
            fromDate: new DateTime(2026, 9, 1),
            toDate: new DateTime(2026, 12, 1, 23, 59, 59));

        // Assert BC01 khớp bảng tính tay trong docs/SeedData_ExpectedReports.md
        Assert.Equal(22, bc01_30.TotalBatches);
        Assert.Equal(3, bc01_30.NearExpiryBatchCount);
        Assert.Equal(4, bc01_60.NearExpiryBatchCount);
        Assert.Equal(5, bc01_90.NearExpiryBatchCount);
        Assert.Equal(2, bc01_30.ExpiredBatchCount);
        Assert.Equal(685, bc01_30.TotalUnitsInStock);
        Assert.Equal(32_406_000m, bc01_30.TotalStockCostValue);

        // Assert BC02 khớp bảng tính tay trong docs/SeedData_ExpectedReports.md
        Assert.Equal(6, bc02.TotalCompletedImports);
        Assert.Equal(51_593_000m, bc02.TotalImportAmount);
        Assert.Equal(51_593_000m, bc02.TotalOutstandingDebt);

        // Assert xuất file Excel & PDF sạch dấu tiếng Việt không lỗi
        string tempDir = Path.Combine(Path.GetTempPath(), $"PharmacyIT08_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string xlsxPath = Path.Combine(tempDir, "BC01_Test.xlsx");
        string pdfPath = Path.Combine(tempDir, "BC01_Test.pdf");

        try
        {
            var exportRequest = new ReportExportRequest(
                ReportTitle: "Báo cáo Tồn kho theo Lô & Cận date (BC01)",
                Subtitle: "Ngày mốc: 01/12/2026",
                GeneratedAt: FixedRefDate,
                GeneratedBy: "Trần Thủ Kho (kho01)",
                Headers: ["Mã thuốc", "Tên thuốc", "Số lô", "HSD", "Tồn", "Giá vốn"],
                Rows: bc01_30.Items.Select(i => (IReadOnlyList<string>)
                [
                    i.Row.MaThuoc,
                    i.Row.TenThuoc,
                    i.Row.SoLo,
                    i.Row.HanSuDung.ToString("dd/MM/yyyy"),
                    i.Row.SoLuongTon.ToString(),
                    i.Row.GiaNhapLichSu.ToString("#,##0")
                ]).ToList(),
                SummaryTotals: new Dictionary<string, string>
                {
                    ["Tổng tồn"] = "685 ĐVT",
                    ["Tổng giá trị vốn"] = "32,406,000 VNĐ"
                });

            new ExcelReportExporter().Export(exportRequest, xlsxPath);
            new PdfReportExporter().Export(exportRequest, pdfPath);

            Assert.True(File.Exists(xlsxPath) && new FileInfo(xlsxPath).Length > 0);
            Assert.True(File.Exists(pdfPath) && new FileInfo(pdfPath).Length > 0);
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
        var thuocRepo = new SqlThuocRepo(factory);
        var loThuocRepo = new SqlLoThuocRepo(factory);
        var phieuNhapRepo = new SqlPhieuNhapRepo(factory);
        var nccRepo = new SqlNhaCungCapRepo(factory);
        var disposalRepo = new SqlPhieuXuatHuyRepo(factory);
        var eventBus = new CapturingEventBus();
        var userContext = new TestUserContext();

        using var uow = new SqlUnitOfWork(factory);
        var procurementService = new ProcurementService(phieuNhapRepo, loThuocRepo, nccRepo, thuocRepo, uow, userContext, eventBus);
        var disposalService = new StockDisposalService(disposalRepo, loThuocRepo, thuocRepo, uow, userContext, eventBus);

        // Act 1: Pharmacist (banhang01) gọi thẳng Service nhập kho & xuất hủy
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() => procurementService.ApproveImport(8, FixedRefDate));
        Assert.Throws<UnauthorizedAccessDomainException>(() => disposalService.ApproveDisposal(2, FixedRefDate));

        // Act 2: WarehouseManager (kho01) cố duyệt xuất hủy (BR04 chỉ Admin được duyệt)
        userContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() => disposalService.ApproveDisposal(2, FixedRefDate));

        // Assert: Cả hai chứng từ nháp trong SQL hoàn toàn không bị thay đổi
        PhieuNhap? doc8 = phieuNhapRepo.GetById(8);
        PhieuXuatHuy? disposal2 = disposalRepo.GetById(2);
        Assert.NotNull(doc8);
        Assert.NotNull(disposal2);
        Assert.Equal(DocumentStatus.Draft, doc8.TrangThai);
        Assert.Equal(DocumentStatus.Draft, disposal2.TrangThai);
    }
}
