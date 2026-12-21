using Moq;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests kiểm chứng Báo cáo Đơn thuốc (BC04) trên ConsolidatedReportService:
/// kiểm tra biên ngày, bộ lọc rxFilter (RX / OTC / ALL), RBAC và xuất ReportExportRequest.
/// </summary>
public sealed class PrescriptionReportServiceTests
{
    private static CurrentUserContext CreateUserContext(int userId, string username, string fullName, UserRole role)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, username, fullName, role);
        return context;
    }

    private static PrescriptionSalesReportResult CreateEmptyResult(DateTime fromDate, DateTime toDate, string filterMode)
        => new(
            FromDate: fromDate,
            ToDate: toDate,
            FilterMode: filterMode,
            TotalInvoiceCount: 0,
            PrescriptionInvoiceCount: 0,
            OtcOnlyInvoiceCount: 0,
            TotalPrescriptionUnits: 0,
            PrescriptionRevenue: 0m,
            OtcRevenue: 0m,
            PrescriptionRevenueSharePercent: 0m,
            Items: []);

    [Fact]
    public void GetPrescriptionSalesReport_InvalidDateRange_ThrowsValidationDomainException()
    {
        // Arrange
        var repoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        var service = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(1, "admin", "Chủ nhà thuốc", UserRole.Admin));

        var fromDate = new DateTime(2026, 12, 2);
        var toDate = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.GetPrescriptionSalesReport(fromDate, toDate, "RX"));

        repoMock.Verify(
            r => r.GetPrescriptionSalesReport(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IUnitOfWork?>()),
            Times.Never);
    }

    [Fact]
    public void GetPrescriptionSalesReport_InvalidRxFilter_ThrowsValidationDomainException()
    {
        // Arrange
        var repoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        var service = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(1, "admin", "Chủ nhà thuốc", UserRole.Admin));

        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.GetPrescriptionSalesReport(fromDate, toDate, "INVALID"));

        repoMock.Verify(
            r => r.GetPrescriptionSalesReport(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IUnitOfWork?>()),
            Times.Never);
    }

    [Fact]
    public void GetPrescriptionSalesReport_NormalizesFilterAndAllowsAdminAndPharmacist()
    {
        // Arrange
        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);

        var repoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        repoMock.Setup(r => r.GetPrescriptionSalesReport(fromDate, toDate, "RX", null, null))
            .Returns(CreateEmptyResult(fromDate, toDate, "RX"));
        repoMock.Setup(r => r.GetPrescriptionSalesReport(fromDate, toDate, "ALL", "amox", null))
            .Returns(CreateEmptyResult(fromDate, toDate, "ALL"));
        repoMock.Setup(r => r.GetPrescriptionSalesReport(fromDate, toDate, "OTC", null, null))
            .Returns(CreateEmptyResult(fromDate, toDate, "OTC"));

        var adminService = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(1, "admin", "Chủ nhà thuốc", UserRole.Admin));
        var pharmacistService = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist));

        // Act
        PrescriptionSalesReportResult adminLowerRx = adminService.GetPrescriptionSalesReport(fromDate, toDate, "rx");
        PrescriptionSalesReportResult adminNullFilter = adminService.GetPrescriptionSalesReport(fromDate, toDate, null);
        PrescriptionSalesReportResult pharmacistAll = pharmacistService.GetPrescriptionSalesReport(fromDate, toDate, "all", "amox");
        PrescriptionSalesReportResult pharmacistOtc = pharmacistService.GetPrescriptionSalesReport(fromDate, toDate, "otc");

        // Assert
        Assert.Equal("RX", adminLowerRx.FilterMode);
        Assert.Equal("RX", adminNullFilter.FilterMode);
        Assert.Equal("ALL", pharmacistAll.FilterMode);
        Assert.Equal("OTC", pharmacistOtc.FilterMode);

        repoMock.Verify(r => r.GetPrescriptionSalesReport(fromDate, toDate, "RX", null, null), Times.Exactly(2));
        repoMock.Verify(r => r.GetPrescriptionSalesReport(fromDate, toDate, "ALL", "amox", null), Times.Once);
        repoMock.Verify(r => r.GetPrescriptionSalesReport(fromDate, toDate, "OTC", null, null), Times.Once);
    }

    [Fact]
    public void GetPrescriptionSalesReport_WarehouseManager_ThrowsUnauthorizedAccessDomainException()
    {
        // Arrange
        var repoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        var warehouseService = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(2, "kho01", "Dược sĩ Kho", UserRole.WarehouseManager));

        var fromDate = new DateTime(2026, 9, 1);
        var toDate = new DateTime(2026, 12, 1);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.GetPrescriptionSalesReport(fromDate, toDate, "RX"));

        repoMock.Verify(
            r => r.GetPrescriptionSalesReport(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<IUnitOfWork?>()),
            Times.Never);
    }

    [Fact]
    public void BuildBc04ExportRequest_ReturnsExpectedTitleHeadersRowsAndTotals()
    {
        // Arrange
        var repoMock = new Mock<IConsolidatedReportRepository>(MockBehavior.Strict);
        var service = new ConsolidatedReportService(
            repoMock.Object,
            CreateUserContext(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist));

        var report = new PrescriptionSalesReportResult(
            FromDate: new DateTime(2026, 9, 1),
            ToDate: new DateTime(2026, 12, 1),
            FilterMode: "ALL",
            TotalInvoiceCount: 7,
            PrescriptionInvoiceCount: 1,
            OtcOnlyInvoiceCount: 6,
            TotalPrescriptionUnits: 3,
            PrescriptionRevenue: 195_000m,
            OtcRevenue: 1_225_000m,
            PrescriptionRevenueSharePercent: 13.73m,
            Items:
            [
                new PrescriptionSalesReportRow(
                    InvoiceId: 1,
                    InvoiceCode: "HD-202610-001",
                    DocumentDate: new DateTime(2026, 10, 15, 9, 30, 0),
                    CustomerCode: "KH001",
                    CustomerName: "Nguyễn Văn A",
                    StaffCode: "NV003",
                    StaffName: "Dược sĩ An",
                    DrugId: 101,
                    DrugCode: "TH101",
                    DrugName: "AMOXICILLIN 500MG DHG 10X10",
                    ActiveIngredient: "Amoxicillin",
                    Unit: "Hộp",
                    BatchNumber: "LO-2026-101",
                    IsPrescriptionDrug: true,
                    Quantity: 3,
                    HistoricalUnitPrice: 65_000m,
                    LineTotal: 195_000m),
                new PrescriptionSalesReportRow(
                    InvoiceId: 2,
                    InvoiceCode: "HD-202610-002",
                    DocumentDate: new DateTime(2026, 10, 16, 14, 15, 0),
                    CustomerCode: null,
                    CustomerName: "Khách lẻ",
                    StaffCode: "NV003",
                    StaffName: "Dược sĩ An",
                    DrugId: 1,
                    DrugCode: "TH001",
                    DrugName: "Paracetamol 500mg",
                    ActiveIngredient: "Paracetamol",
                    Unit: "Hộp",
                    BatchNumber: "LO-2026-001",
                    IsPrescriptionDrug: false,
                    Quantity: 2,
                    HistoricalUnitPrice: 20_000m,
                    LineTotal: 40_000m)
            ]);

        // Act
        ReportExportRequest exportRequest = service.BuildBc04ExportRequest(report);

        // Assert
        Assert.Equal("BÁO CÁO ĐƠN THUỐC", exportRequest.ReportTitle);
        Assert.Equal(13, exportRequest.Headers.Count);
        Assert.Equal(2, exportRequest.Rows.Count);
        Assert.Contains("Kê đơn (Rx)", exportRequest.Rows[0]);
        Assert.Contains("Không kê đơn (OTC)", exportRequest.Rows[1]);

        Assert.NotNull(exportRequest.SummaryTotals);
        IReadOnlyDictionary<string, string> summaryTotals = exportRequest.SummaryTotals!;
        Assert.Equal(5, summaryTotals.Count);
        Assert.True(summaryTotals.ContainsKey("Số HĐ có thuốc kê đơn (Rx) / Tổng HĐ"));
        Assert.True(summaryTotals.ContainsKey("Tổng SL thuốc kê đơn (Rx) đã bán"));
        Assert.True(summaryTotals.ContainsKey("Doanh thu thuốc kê đơn (Rx)"));
        Assert.True(summaryTotals.ContainsKey("Doanh thu thuốc không kê đơn (OTC)"));
        Assert.True(summaryTotals.ContainsKey("Tỷ trọng doanh thu Rx"));
    }
}
