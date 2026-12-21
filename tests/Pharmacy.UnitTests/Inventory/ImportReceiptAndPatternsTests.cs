using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Inventory;

public sealed class ImportReceiptAndPatternsTests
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
            string invoiceCode,
            DateTime documentDate,
            int createdByUserId,
            decimal amount,
            int lineCount,
            DocumentStatus status = DocumentStatus.Completed)
            : base(invoiceCode, documentDate, createdByUserId, status)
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
            new(DocumentTypeCode, DocumentCode, DocumentDate, Status, _amount, _lineCount, "Stub Invoice TV2");
    }

    private sealed class StubReturnDocument : BaseDocument
    {
        private readonly decimal _refundAmount;
        private readonly int _lineCount;

        public StubReturnDocument(
            string returnCode,
            DateTime documentDate,
            int createdByUserId,
            decimal refundAmount,
            int lineCount,
            DocumentStatus status = DocumentStatus.Completed)
            : base(returnCode, documentDate, createdByUserId, status)
        {
            _refundAmount = refundAmount;
            _lineCount = lineCount;
        }

        public override string DocumentTypeCode => "RETURN";

        public override decimal CalculateTotalAmount() => _refundAmount;

        public override void ValidateBusinessInvariants()
        {
            if (_refundAmount <= 0m || _lineCount <= 0)
            {
                throw new BusinessRuleException("Chứng từ Stub đổi trả không hợp lệ.");
            }
        }

        public override DocumentLedgerSummary GetLedgerSummary() =>
            new(DocumentTypeCode, DocumentCode, DocumentDate, Status, _refundAmount, _lineCount, "Stub Return TV2");
    }

    [Theory]
    [InlineData("2026-06-01", "2026-06-01")]
    [InlineData("2026-06-01", "2026-05-30")]
    public void UT06_AddLineItem_WhenExpiryOnOrBeforeMfgDate_ShouldThrowValidationDomainException(
        string manufactureDateIso,
        string expiryDateIso)
    {
        // Arrange
        var importReceipt = new ImportReceipt("PN-UT06-01", FixedDate, supplierId: 1, createdByUserId: 2);
        DateTime manufactureDate = DateTime.ParseExact(manufactureDateIso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        DateTime expiryDate = DateTime.ParseExact(expiryDateIso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            importReceipt.AddLineItem(
                drugId: 1,
                batchNumber: "LOT-BAD-DATE",
                manufactureDate: manufactureDate,
                expiryDate: expiryDate,
                quantity: 10,
                unitImportPrice: 45_000m,
                now: FixedDate));
    }

    [Fact]
    public void UT06_AddLineItem_WhenShelfLifeAtOrBelow30Days_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var importReceipt = new ImportReceipt("PN-UT06-02", FixedDate, supplierId: 1, createdByUserId: 2);
        DateTime manufactureDate = FixedDate.AddMonths(-2);

        // Act & Assert (Boundary: HSD == NgayNhap + 30 => vi phạm BR01)
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            importReceipt.AddLineItem(
                drugId: 1,
                batchNumber: "LOT-30D",
                manufactureDate: manufactureDate,
                expiryDate: FixedDate.AddDays(30),
                quantity: 10,
                unitImportPrice: 45_000m,
                now: FixedDate));
        Assert.Contains("BR01", ex.Message);

        // Boundary +1: HSD == NgayNhap + 31 => hợp lệ
        ImportReceiptItem added = importReceipt.AddLineItem(
            drugId: 1,
            batchNumber: "LOT-31D",
            manufactureDate: manufactureDate,
            expiryDate: FixedDate.AddDays(31),
            quantity: 10,
            unitImportPrice: 45_000m,
            now: FixedDate);
        Assert.Single(importReceipt.Items);
        Assert.Equal(450_000m, importReceipt.CalculateTotalAmount());
        Assert.Equal(450_000m, added.LineTotal);
    }

    [Fact]
    public void UT07_Approve_WhenCalledTwice_ShouldThrowInvalidStateTransitionException()
    {
        // Arrange
        var importReceipt = new ImportReceipt("PN-UT07-01", FixedDate, supplierId: 1, createdByUserId: 2, id: 10);
        importReceipt.AddLineItem(1, "LOT-10", FixedDate.AddMonths(-3), FixedDate.AddYears(1), 20, 40_000m, FixedDate);
        IReadOnlyList<DrugBatch> batches = importReceipt.Approve(FixedDate);
        Assert.Single(batches);
        Assert.Equal(DocumentStatus.Completed, importReceipt.Status);

        // Act & Assert
        Assert.Throws<InvalidStateTransitionException>(() => importReceipt.Approve(FixedDate.AddMinutes(5)));
    }

    [Fact]
    public void UT07_Cancel_WhenCompletedAndHasUsedBatches_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var importReceipt = new ImportReceipt("PN-UT07-02", FixedDate, supplierId: 1, createdByUserId: 2, id: 11);
        importReceipt.AddLineItem(1, "LOT-11", FixedDate.AddMonths(-3), FixedDate.AddYears(1), 20, 40_000m, FixedDate);
        importReceipt.Approve(FixedDate);

        // Act
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            importReceipt.Cancel(hasUsedBatches: true, reason: "Thử hủy sau khi đã bán", now: FixedDate.AddHours(1)));

        // Assert
        Assert.Contains("BR02", ex.Message);
        Assert.Equal(DocumentStatus.Completed, importReceipt.Status);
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
        var drug = new Drug("TH001", "Paracetamol 500mg", "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 20, id: 1);
        var batch = new DrugBatch(
            drugId: 1,
            importReceiptId: 1,
            batchNumber: "LOT-UT09",
            manufactureDate: FixedDate.AddMonths(-4),
            expiryDate: FixedDate.AddDays(25),
            initialQuantity: 50,
            quantityOnHand: 25,
            historicalCostPrice: 45_000m,
            id: 100);

        var drugRepoMock = new Mock<IDrugRepository>(MockBehavior.Strict);
        var batchRepoMock = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);

        uowMock.SetupGet(x => x.HasActiveTransaction).Returns(true);
        drugRepoMock.Setup(x => x.GetById(1, uowMock.Object)).Returns(drug);
        batchRepoMock.Setup(x => x.GetSellableBatchesByDrugId(1, FixedDate, uowMock.Object)).Returns([batch]);
        batchRepoMock.Setup(x => x.Update(batch, uowMock.Object));
        eventBusMock.Setup(x => x.Publish(It.IsAny<StockChangedEvent>()));

        var service = new InventoryService(drugRepoMock.Object, batchRepoMock.Object, new FefoAllocator(), eventBusMock.Object);

        // Act
        IReadOnlyList<BatchAllocationResult> allocations = service.AllocateAndDeductFefo(1, 10, FixedDate, uowMock.Object);

        // Assert
        BatchAllocationResult allocated = Assert.Single(allocations);
        Assert.Equal(100, allocated.BatchId);
        Assert.Equal(10, allocated.AllocatedQuantity);
        Assert.Equal(15, batch.QuantityOnHand);

        batchRepoMock.Verify(x => x.Update(batch, uowMock.Object), Times.Once);
        eventBusMock.Verify(x => x.Publish(It.Is<StockChangedEvent>(e =>
            e.DrugId == 1
            && e.CurrentStockQuantity == 15
            && e.MinimumStockLevel == 20
            && e.NearestExpiryDate == FixedDate.AddDays(25))), Times.Once);
    }

    [Fact]
    public void UT10_GenerateAuditSummary_WithInventoryImportAndStubSalesInvoice_ShouldAggregatePolymorphically()
    {
        // Arrange ([Stub chéo TV2 #2]: chứng minh Cross-Module LSP trên BaseDocument với 0 cast)
        var importDoc = new ImportReceipt("PN-UT10", FixedDate, supplierId: 1, createdByUserId: 2, id: 1);
        importDoc.AddLineItem(1, "LOT-10", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 50_000m, FixedDate);
        importDoc.Approve(FixedDate); // 500,000 VNĐ (Completed)

        var stubInvoice = new StubSalesInvoiceDocument(
            invoiceCode: "HD-STUB-01",
            documentDate: FixedDate,
            createdByUserId: 3,
            amount: 325_000m,
            lineCount: 2,
            status: DocumentStatus.Completed);

        var secondStubInvoice = new StubSalesInvoiceDocument(
            invoiceCode: "HD-STUB-02",
            documentDate: FixedDate,
            createdByUserId: 3,
            amount: 130_000m,
            lineCount: 1,
            status: DocumentStatus.Completed);

        var draftImport = new ImportReceipt("PN-UT10-DRAFT", FixedDate, supplierId: 1, createdByUserId: 2, id: 3);
        draftImport.AddLineItem(2, "LOT-11", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 5, 30_000m, FixedDate); // Draft

        var auditEngine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport report = auditEngine.GenerateAuditSummary([importDoc, stubInvoice, secondStubInvoice, draftImport]);

        // Assert
        Assert.Equal(4, report.TotalDocumentCount);
        Assert.Equal(3, report.CompletedCount);
        Assert.Equal(1, report.DraftCount);
        Assert.Equal(0, report.CancelledCount);
        Assert.Equal(955_000m, report.CompletedTotalAmount);

        DocumentTypeBreakdown importBreakdown = Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PN");
        Assert.Equal(2, importBreakdown.Count);
        Assert.Equal(650_000m, importBreakdown.TotalAmount);

        DocumentTypeBreakdown invoiceBreakdown = Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "HD");
        Assert.Equal(2, invoiceBreakdown.Count);
        Assert.Equal(455_000m, invoiceBreakdown.TotalAmount);
    }

    [Fact]
    public void DocumentAuditEngine_WithImportReceiptAndStubReturnDocument_AggregatesPolymorphically()
    {
        // Arrange (Cross-Module LSP: ImportReceipt + StubReturnDocument qua BaseDocument, 0 cast)
        var importDate = new DateTime(2026, 11, 1, 8, 0, 0);
        var importReceipt = new ImportReceipt("PN-LSP", importDate, supplierId: 1, createdByUserId: 2, createdAt: importDate);
        importReceipt.AddLineItem(
            drugId: 1,
            batchNumber: "LOT-LSP",
            manufactureDate: new DateTime(2026, 1, 1),
            expiryDate: new DateTime(2028, 1, 1),
            quantity: 10,
            unitImportPrice: 40_000m,
            now: importDate);
        importReceipt.Approve(importDate);

        var returnDoc = new StubReturnDocument(
            returnCode: "PDT-DAY7-OK",
            documentDate: new DateTime(2026, 11, 27, 16, 0, 0),
            createdByUserId: 3,
            refundAmount: 130_000m,
            lineCount: 1,
            status: DocumentStatus.Completed);

        var auditEngine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport audit = auditEngine.GenerateAuditSummary([importReceipt, returnDoc]);

        // Assert
        Assert.Equal(2, audit.TotalDocumentCount);
        Assert.Equal(2, audit.CompletedCount);
        Assert.Equal(530_000m, audit.CompletedTotalAmount); // 400,000 + 130,000
        Assert.Contains(audit.BreakdownByType, b => b.DocumentTypeCode == "RETURN" && b.TotalAmount == 130_000m);
    }

    [Fact]
    public void AllocateAndDeductFefo_WithPostCommitRegistrar_DefersEventUntilCommitAndDropsOnRollback()
    {
        // Arrange
        var saleDate = new DateTime(2026, 6, 1);
        var drug = new Drug(
            drugCode: "DRG-010",
            drugName: "Paracetamol 500mg",
            activeIngredient: "Paracetamol",
            unit: "Tablet",
            listPrice: 1500m,
            minimumStockLevel: 10,
            isActive: true,
            id: 10);

        var batch = new DrugBatch(
            drugId: 10,
            importReceiptId: 1,
            batchNumber: "LOT-001",
            manufactureDate: new DateTime(2025, 1, 1),
            expiryDate: new DateTime(2027, 1, 1),
            initialQuantity: 50,
            quantityOnHand: 50,
            historicalCostPrice: 1000m,
            id: 100);

        var publishedEvents = new List<StockChangedEvent>();
        var drugRepoMock = new Mock<IDrugRepository>();
        drugRepoMock
            .Setup(r => r.GetById(10, It.IsAny<IUnitOfWork?>()))
            .Returns(drug);

        var batchRepoMock = new Mock<IDrugBatchRepository>();
        batchRepoMock
            .Setup(r => r.GetSellableBatchesByDrugId(10, saleDate, It.IsAny<IUnitOfWork?>()))
            .Returns(new[] { batch });

        var eventBusMock = new Mock<IPharmacyEventBus>();
        eventBusMock
            .Setup(b => b.Publish(It.IsAny<StockChangedEvent>()))
            .Callback<StockChangedEvent>(publishedEvents.Add);

        var service = new InventoryService(
            drugRepoMock.Object,
            batchRepoMock.Object,
            new FefoAllocator(),
            eventBusMock.Object);

        var uow = new PostCommitFakeUnitOfWork();

        // Act & Assert 1: Defer publication until Commit()
        uow.BeginTransaction();
        service.AllocateAndDeductFefo(10, 10, saleDate, uow);
        Assert.Empty(publishedEvents);

        uow.Commit();
        var committedEvent = Assert.Single(publishedEvents);
        Assert.Equal(10, committedEvent.DrugId);
        Assert.Equal(40, committedEvent.CurrentStockQuantity);

        // Act & Assert 2: Drop queued event on Rollback()
        publishedEvents.Clear();
        uow.BeginTransaction();
        service.AllocateAndDeductFefo(10, 5, saleDate, uow);
        Assert.Empty(publishedEvents);

        uow.Rollback();
        Assert.Empty(publishedEvents);
    }

    private sealed class PostCommitFakeUnitOfWork : IUnitOfWork, IPostCommitHookRegistrar
    {
        private readonly List<Action> _afterCommitCallbacks = [];

        public bool HasActiveTransaction { get; private set; }

        public void BeginTransaction()
        {
            HasActiveTransaction = true;
            _afterCommitCallbacks.Clear();
        }

        public void RegisterAfterCommit(Action callback)
        {
            ArgumentNullException.ThrowIfNull(callback);

            if (HasActiveTransaction)
            {
                _afterCommitCallbacks.Add(callback);
            }
            else
            {
                callback();
            }
        }

        public void Commit()
        {
            HasActiveTransaction = false;
            var callbacks = _afterCommitCallbacks.ToArray();
            _afterCommitCallbacks.Clear();

            foreach (Action callback in callbacks)
            {
                callback();
            }
        }

        public void Rollback()
        {
            HasActiveTransaction = false;
            _afterCommitCallbacks.Clear();
        }

        public void Dispose()
        {
            HasActiveTransaction = false;
            _afterCommitCallbacks.Clear();
        }
    }
}
