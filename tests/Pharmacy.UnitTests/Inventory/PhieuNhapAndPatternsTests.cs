using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class PhieuNhapAndPatternsTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1);

    private sealed class StubReportExporter(string formatCode, string displayName, string fileExtension) : IReportExporter
    {
        public string FormatCode { get; } = formatCode;
        public string DisplayName { get; } = displayName;
        public string FileExtension { get; } = fileExtension;

        public void Export(ReportExportRequest request, string outputFilePath)
        {
        }
    }

    private sealed class StubSalesInvoiceDocument : BaseDocument
    {
        private readonly decimal _amount;
        private readonly int _lineCount;

        public StubSalesInvoiceDocument(
            string maHoaDon,
            DateTime ngayLap,
            int nguoiLapId,
            decimal amount,
            int lineCount,
            DocumentStatus status = DocumentStatus.Completed)
            : base(maHoaDon, ngayLap, nguoiLapId, status)
        {
            _amount = amount;
            _lineCount = lineCount;
        }

        public override string DocumentTypeCode => "HD";

        public override decimal CalculateTotalAmount() => _amount;

        public override void ValidateBusinessInvariants()
        {
            if (_amount <= 0m || _lineCount <= 0)
            {
                throw new BusinessRuleException("Chứng từ Stub hóa đơn không hợp lệ.");
            }
        }

        public override DocumentLedgerSummary GetLedgerSummary() =>
            new(DocumentTypeCode, MaChungTu, NgayLap, TrangThai, _amount, _lineCount, "Stub HoaDon TV2");
    }

    [Theory]
    [InlineData("2026-06-01", "2026-06-01")]
    [InlineData("2026-06-01", "2026-05-30")]
    public void UT06_AddLineItem_WhenExpiryOnOrBeforeMfgDate_ShouldThrowValidationDomainException(
        string nsxIso,
        string hsdIso)
    {
        // Arrange
        var doc = new PhieuNhap("PN-UT06-01", FixedDate, nhaCungCapId: 1, nguoiLapId: 2);
        DateTime nsx = DateTime.ParseExact(nsxIso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        DateTime hsd = DateTime.ParseExact(hsdIso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            doc.AddLineItem(thuocId: 1, soLo: "LOT-BAD-DATE", ngaySanXuat: nsx, hanSuDung: hsd, soLuong: 10, donGiaNhap: 45_000m, now: FixedDate));
    }

    [Fact]
    public void UT06_AddLineItem_WhenShelfLifeAtOrBelow30Days_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var doc = new PhieuNhap("PN-UT06-02", FixedDate, nhaCungCapId: 1, nguoiLapId: 2);
        DateTime nsx = FixedDate.AddMonths(-2);

        // Act & Assert (Boundary: HSD == NgayNhap + 30 => vi phạm BR01)
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            doc.AddLineItem(thuocId: 1, soLo: "LOT-30D", ngaySanXuat: nsx, hanSuDung: FixedDate.AddDays(30), soLuong: 10, donGiaNhap: 45_000m, now: FixedDate));
        Assert.Contains("BR01", ex.Message);

        // Boundary +1: HSD == NgayNhap + 31 => hợp lệ
        ChiTietPhieuNhap added = doc.AddLineItem(thuocId: 1, soLo: "LOT-31D", ngaySanXuat: nsx, hanSuDung: FixedDate.AddDays(31), soLuong: 10, donGiaNhap: 45_000m, now: FixedDate);
        Assert.Single(doc.ChiTiet);
        Assert.Equal(450_000m, doc.CalculateTotalAmount());
        Assert.Equal(450_000m, added.ThanhTien);
    }

    [Fact]
    public void UT07_Approve_WhenCalledTwice_ShouldThrowInvalidStateTransitionException()
    {
        // Arrange
        var doc = new PhieuNhap("PN-UT07-01", FixedDate, nhaCungCapId: 1, nguoiLapId: 2, id: 10);
        doc.AddLineItem(1, "LOT-10", FixedDate.AddMonths(-3), FixedDate.AddYears(1), 20, 40_000m, FixedDate);
        IReadOnlyList<LoThuoc> batches = doc.Approve(FixedDate);
        Assert.Single(batches);
        Assert.Equal(DocumentStatus.Completed, doc.TrangThai);

        // Act & Assert
        Assert.Throws<InvalidStateTransitionException>(() => doc.Approve(FixedDate.AddMinutes(5)));
    }

    [Fact]
    public void UT07_Cancel_WhenCompletedAndHasUsedBatches_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var doc = new PhieuNhap("PN-UT07-02", FixedDate, nhaCungCapId: 1, nguoiLapId: 2, id: 11);
        doc.AddLineItem(1, "LOT-11", FixedDate.AddMonths(-3), FixedDate.AddYears(1), 20, 40_000m, FixedDate);
        doc.Approve(FixedDate);

        // Act
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            doc.Cancel(hasUsedBatches: true, reason: "Thử hủy sau khi đã bán", now: FixedDate.AddHours(1)));

        // Assert
        Assert.Contains("BR02", ex.Message);
        Assert.Equal(DocumentStatus.Completed, doc.TrangThai);
    }

    [Fact]
    public void UT08_Create_WhenRegisteredAndExtendedDynamically_ShouldReturnMatchingExporter()
    {
        // Arrange (GoF Factory Method + Live OCP không sửa code Factory cũ)
        var factory = new ReportExporterFactory([
            new StubReportExporter("EXCEL", "Excel (.xlsx)", ".xlsx"),
            new StubReportExporter("PDF", "PDF (.pdf)", ".pdf")
        ]);

        // Act
        factory.Register(new StubReportExporter("CSV", "CSV UTF-8 (.csv)", ".csv"));
        IReportExporter excelExporter = factory.Create("excel");
        IReportExporter pdfExporter = factory.Create("PDF");
        IReportExporter csvExporter = factory.Create("CSV");
        IReadOnlyList<ReportFormatOption> formats = factory.GetSupportedFormats();

        // Assert
        Assert.Equal("EXCEL", excelExporter.FormatCode);
        Assert.Equal("PDF", pdfExporter.FormatCode);
        Assert.Equal("CSV", csvExporter.FormatCode);
        Assert.Equal(3, formats.Count);
        Assert.Contains(formats, f => f.FormatCode == "CSV" && f.FileExtension == ".csv");
    }

    [Fact]
    public void UT08_Create_WhenFormatUnsupported_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var factory = new ReportExporterFactory([new StubReportExporter("EXCEL", "Excel (.xlsx)", ".xlsx")]);

        // Act & Assert
        Assert.Throws<BusinessRuleException>(() => factory.Create("XML"));
    }

    [Fact]
    public void UT09_AllocateAndDeductFefo_WithMockedReposAndEventBus_ShouldDeductAndPublishStockChangedEvent()
    {
        // Arrange ([Mock chéo TV2 #1]: IThuocRepo, ILoThuocRepo, IUnitOfWork, IPharmacyEventBus)
        var drug = new Thuoc("TH001", "Paracetamol 500mg", 1, "Paracetamol", "Hộp", 65_000m, dinhMucTonToiThieu: 20, isPrescriptionOnly: false, id: 1);
        var batch = new LoThuoc(
            thuocId: 1,
            phieuNhapId: 1,
            soLo: "LOT-UT09",
            ngaySanXuat: FixedDate.AddMonths(-4),
            hanSuDung: FixedDate.AddDays(25),
            soLuongNhapBanDau: 50,
            soLuongTon: 25,
            giaNhapLichSu: 45_000m,
            id: 100);

        var thuocRepoMock = new Mock<IThuocRepo>(MockBehavior.Strict);
        var loThuocRepoMock = new Mock<ILoThuocRepo>(MockBehavior.Strict);
        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);

        uowMock.SetupGet(x => x.HasActiveTransaction).Returns(true);
        thuocRepoMock.Setup(x => x.GetById(1, uowMock.Object)).Returns(drug);
        loThuocRepoMock.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, uowMock.Object)).Returns([batch]);
        loThuocRepoMock.Setup(x => x.Update(batch, uowMock.Object));
        eventBusMock.Setup(x => x.Publish(It.IsAny<StockChangedEvent>()));

        var service = new InventoryService(thuocRepoMock.Object, loThuocRepoMock.Object, new FefoAllocator(), eventBusMock.Object);

        // Act
        IReadOnlyList<BatchAllocationResult> allocations = service.AllocateAndDeductFefo(1, 10, FixedDate, uowMock.Object);

        // Assert
        BatchAllocationResult allocated = Assert.Single(allocations);
        Assert.Equal(100, allocated.LoThuocId);
        Assert.Equal(10, allocated.SoLuongXuat);
        Assert.Equal(15, batch.SoLuongTon);

        loThuocRepoMock.Verify(x => x.Update(batch, uowMock.Object), Times.Once);
        eventBusMock.Verify(x => x.Publish(It.Is<StockChangedEvent>(e =>
            e.ThuocId == 1
            && e.SoLuongTonHienTai == 15
            && e.DinhMucTonToiThieu == 20
            && e.NearestExpiryDate == FixedDate.AddDays(25))), Times.Once);
    }

    [Fact]
    public void UT10_GenerateAuditSummary_WithInventoryImportAndStubSalesInvoice_ShouldAggregatePolymorphically()
    {
        // Arrange ([Stub chéo TV2 #2]: chứng minh Cross-Module LSP trên BaseDocument với 0 cast)
        var importDoc = new PhieuNhap("PN-UT10", FixedDate, nhaCungCapId: 1, nguoiLapId: 2, id: 1);
        importDoc.AddLineItem(1, "LOT-10", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 50_000m, FixedDate);
        importDoc.Approve(FixedDate); // 500,000 VNĐ (Completed)

        var stubInvoice = new StubSalesInvoiceDocument(
            maHoaDon: "HD-STUB-01",
            ngayLap: FixedDate,
            nguoiLapId: 3,
            amount: 325_000m,
            lineCount: 2,
            status: DocumentStatus.Completed);

        var realSalesInvoice = new HoaDon("HD-REAL-01", FixedDate, nguoiLapId: 3, id: 2);
        realSalesInvoice.AddLineItem(thuocId: 1, loThuocId: 1, soLuong: 2, donGiaBanLichSu: 65_000m, donGiaVonLichSu: 45_000m, now: FixedDate);
        realSalesInvoice.Complete(now: FixedDate); // 130,000 VNĐ (Completed)

        var draftImport = new PhieuNhap("PN-UT10-DRAFT", FixedDate, nhaCungCapId: 1, nguoiLapId: 2, id: 3);
        draftImport.AddLineItem(2, "LOT-11", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 5, 30_000m, FixedDate); // Draft

        var auditEngine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport report = auditEngine.GenerateAuditSummary([importDoc, stubInvoice, realSalesInvoice, draftImport]);

        // Assert
        Assert.Equal(4, report.TotalDocumentCount);
        Assert.Equal(3, report.CompletedCount);
        Assert.Equal(1, report.DraftCount);
        Assert.Equal(0, report.CancelledCount);
        Assert.Equal(955_000m, report.CompletedTotalAmount);

        DocumentTypeBreakdown pnBreakdown = Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PN");
        Assert.Equal(2, pnBreakdown.Count);
        Assert.Equal(650_000m, pnBreakdown.TotalAmount);

        DocumentTypeBreakdown hdBreakdown = Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "HD");
        Assert.Equal(2, hdBreakdown.Count);
        Assert.Equal(455_000m, hdBreakdown.TotalAmount);
    }
}
