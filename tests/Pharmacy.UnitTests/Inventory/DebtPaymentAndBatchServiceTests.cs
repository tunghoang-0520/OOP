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

public sealed class DebtPaymentAndBatchServiceTests
{
    private static readonly DateTime FixedDate = new(2026, 12, 1, 10, 0, 0);

    private static ICurrentUserContext CreateUserContext(int userId, string username, UserRole role)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, username, $"User {username}", role);
        return context;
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

    [Theory]
    [InlineData(0)]
    [InlineData(-50000)]
    public void UT25_PaySupplierDebt_WhenAmountNonPositive_ShouldThrowValidationDomainException(decimal invalidAmount)
    {
        // Arrange (BR13: số tiền thanh toán phải > 0)
        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>(MockBehavior.Strict);
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        paymentRepo.Setup(x => x.GetByCode("PCN-BAD-01", null)).Returns((SupplierDebtPayment?)null);

        var service = new SupplierDebtPaymentService(paymentRepo.Object, supplierRepo.Object, uow.Object, userContext);

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() =>
            service.PaySupplierDebt("PCN-BAD-01", supplierId: 1, paymentAmount: invalidAmount, paymentDate: FixedDate));
        uow.Verify(x => x.BeginTransaction(), Times.Never);
    }

    [Fact]
    public void UT25_PaySupplierDebt_BoundaryAtExactDebtAndExceedingDebt_ShouldEnforceBr13()
    {
        // Arrange (BVA: CurrentDebt + 1 bị chặn + Rollback; == CurrentDebt thành công)
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 1_500_000m, id: 1);
        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>(MockBehavior.Strict);
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        uow.Setup(x => x.Rollback());
        paymentRepo.Setup(x => x.GetByCode(It.IsAny<string>(), null)).Returns((SupplierDebtPayment?)null);
        supplierRepo.Setup(x => x.GetById(1, uow.Object)).Returns(supplier);
        paymentRepo.Setup(x => x.Add(It.IsAny<SupplierDebtPayment>(), uow.Object))
            .Callback<SupplierDebtPayment, IUnitOfWork?>((payment, _) => payment.SetId(10))
            .Returns(10);
        supplierRepo.Setup(x => x.Update(supplier, uow.Object));

        var service = new SupplierDebtPaymentService(paymentRepo.Object, supplierRepo.Object, uow.Object, userContext);

        // Act 1 & Assert: vượt công nợ 1 đồng -> BusinessRuleException (BR13) + Rollback
        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            service.PaySupplierDebt("PCN-OVER", supplierId: 1, paymentAmount: 1_500_001m, paymentDate: FixedDate));
        Assert.Contains("BR13", ex.Message);
        Assert.Equal(1_500_000m, supplier.CurrentDebt);
        uow.Verify(x => x.Rollback(), Times.Once);

        // Act 2 & Assert: trả đúng bằng công nợ (1_500_000m) -> Completed & công nợ về 0
        SupplierDebtPayment result = service.PaySupplierDebt(
            "PCN-EXACT",
            supplierId: 1,
            paymentAmount: 1_500_000m,
            paymentMethod: PaymentMethod.BankTransfer,
            referenceNumber: "UNC-001",
            paymentDate: FixedDate);

        Assert.Equal(DocumentStatus.Completed, result.Status);
        Assert.Equal(1_500_000m, result.CalculateTotalAmount());
        Assert.Equal(0m, supplier.CurrentDebt);
        uow.Verify(x => x.Commit(), Times.Once);
    }

    [Fact]
    public void UT26_CancelPayment_ShouldEnforceAdminRbac24HourWindowAndRestoreDebt()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 5_000_000m, id: 1);
        var payment = new SupplierDebtPayment(
            paymentCode: "PCN-UT26",
            paymentDate: FixedDate,
            supplierId: 1,
            createdByUserId: 2,
            paymentAmount: 2_000_000m,
            paymentMethod: PaymentMethod.BankTransfer,
            status: DocumentStatus.Completed,
            id: 50);

        var paymentRepo = new Mock<ISupplierDebtPaymentRepository>(MockBehavior.Strict);
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        uow.Setup(x => x.Rollback());
        paymentRepo.Setup(x => x.GetById(50, uow.Object)).Returns(payment);
        paymentRepo.Setup(x => x.Update(payment, uow.Object));
        supplierRepo.Setup(x => x.GetById(1, uow.Object)).Returns(supplier);
        supplierRepo.Setup(x => x.Update(supplier, uow.Object));

        var service = new SupplierDebtPaymentService(paymentRepo.Object, supplierRepo.Object, uow.Object, userContext);

        // Act 1: WarehouseManager không được hủy phiếu chi hoàn tất
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CancelPayment(50, "Thử hủy trái quyền", FixedDate.AddHours(1)));

        // Act 2: Admin hủy quá 24h01m -> BusinessRuleException (BR13) + Rollback
        userContext.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);
        BusinessRuleException timeoutEx = Assert.Throws<BusinessRuleException>(() =>
            service.CancelPayment(50, "Quá hạn", FixedDate.AddHours(24).AddMinutes(1)));
        Assert.Contains("BR13", timeoutEx.Message);
        Assert.Equal(DocumentStatus.Completed, payment.Status);

        // Act 3: Admin hủy đúng biên 24h00m -> Cancelled & công nợ hoàn lại 7_000_000m
        SupplierDebtPayment cancelled = service.CancelPayment(50, "Sai số tài khoản", FixedDate.AddHours(24));
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.Equal(7_000_000m, supplier.CurrentDebt);

        // Act 4: Hủy lần 2 -> InvalidStateTransitionException
        Assert.Throws<InvalidStateTransitionException>(() =>
            service.CancelPayment(50, "Hủy lặp", FixedDate.AddHours(24)));
    }

    [Fact]
    public void UT27_MarkExpiredBatches_ShouldTransitionOverdueActiveBatchesPublishEventAndEnforceRbac()
    {
        // Arrange
        DateTime refDate = new(2026, 12, 1);
        var drug = new Drug("TH003", "Aspirin 81mg", "Aspirin", "Hộp", 35_000m, minimumStockLevel: 25, id: 3);
        var overdueBatch = new DrugBatch(
            drugId: 3,
            importReceiptId: 1,
            batchNumber: "LOT-AS-EXP",
            manufactureDate: new DateTime(2025, 11, 1),
            expiryDate: new DateTime(2026, 12, 1), // == refDate => đã hết hạn
            initialQuantity: 40,
            quantityOnHand: 15,
            historicalCostPrice: 22_000m,
            status: BatchStatus.Active,
            id: 3);
        var validBatch = new DrugBatch(
            drugId: 3,
            importReceiptId: 7,
            batchNumber: "LOT-AS-OK",
            manufactureDate: new DateTime(2026, 8, 1),
            expiryDate: new DateTime(2028, 2, 28),
            initialQuantity: 15,
            quantityOnHand: 15,
            historicalCostPrice: 23_000m,
            status: BatchStatus.Active,
            id: 20);

        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        batchRepo.Setup(x => x.GetActiveExpiredBatches(refDate, uow.Object)).Returns([overdueBatch]);
        batchRepo.Setup(x => x.Update(overdueBatch, uow.Object));
        drugRepo.Setup(x => x.GetById(3, null)).Returns(drug);
        batchRepo.Setup(x => x.GetSellableBatchesByDrugId(3, refDate, null)).Returns([validBatch]);
        eventBus.Setup(x => x.Publish(It.IsAny<StockChangedEvent>()));

        var service = new InventoryBatchService(batchRepo.Object, drugRepo.Object, uow.Object, userContext, eventBus.Object);

        // Act 1: Pharmacist bị chặn RBAC khi quét cập nhật trạng thái lô
        userContext.SetCurrentUser(3, "banhang01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.MarkExpiredBatches(refDate));

        // Act 2: WarehouseManager chạy quét -> lô #3 chuyển Expired, phát StockChangedEvent tồn còn 15
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        int updated = service.MarkExpiredBatches(refDate, refDate);

        Assert.Equal(1, updated);
        Assert.Equal(BatchStatus.Expired, overdueBatch.Status);
        eventBus.Verify(x => x.Publish(It.Is<StockChangedEvent>(e =>
            e.DrugId == 3
            && e.CurrentStockQuantity == 15
            && e.NearestExpiryDate == new DateTime(2028, 2, 28))), Times.Once);
    }

    [Fact]
    public void UT28_DocumentAuditEngine_WithDebtPaymentImportAndSalesInvoice_ShouldSupportCrossModuleLsp()
    {
        // Arrange (Cross-Module LSP: SupplierDebtPayment TV1 + ImportReceipt TV1 + StubSalesInvoiceDocument qua BaseDocument)
        var paymentDoc = new SupplierDebtPayment(
            paymentCode: "PCN-LSP-01",
            paymentDate: FixedDate,
            supplierId: 1,
            createdByUserId: 2,
            paymentAmount: 2_500_000m,
            status: DocumentStatus.Draft,
            id: 1);
        paymentDoc.Complete(currentSupplierDebt: 5_000_000m, now: FixedDate);

        var importDoc = new ImportReceipt("PN-LSP-01", FixedDate, supplierId: 1, createdByUserId: 2, id: 2);
        importDoc.AddLineItem(1, "LOT-LSP", FixedDate.AddMonths(-2), FixedDate.AddYears(1), 10, 50_000m, FixedDate);
        importDoc.Approve(FixedDate); // 500,000 VNĐ

        var salesInvoice = new StubSalesInvoiceDocument(
            invoiceCode: "HD-LSP-01",
            documentDate: FixedDate,
            createdByUserId: 3,
            amount: 130_000m,
            lineCount: 1,
            status: DocumentStatus.Completed); // 130,000 VNĐ

        var auditEngine = new DocumentAuditEngine();

        // Act
        DocumentAuditReport report = auditEngine.GenerateAuditSummary([paymentDoc, importDoc, salesInvoice]);

        // Assert
        Assert.Equal(3, report.TotalDocumentCount);
        Assert.Equal(3, report.CompletedCount);
        Assert.Equal(3_130_000m, report.CompletedTotalAmount);
        Assert.Equal(2_500_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PCN").TotalAmount);
        Assert.Equal(500_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "PN").TotalAmount);
        Assert.Equal(130_000m, Assert.Single(report.BreakdownByType, b => b.DocumentTypeCode == "HD").TotalAmount);
    }

    [Fact]
    public void UT36_StockDisposalService_EvaluateStockCount_AndCatalogGroupLifecycle_EnforcesVarianceAndRbac()
    {
        // Arrange 1 — Kiểm kê tồn kho 4 lô (BFD 3.3): khớp, thiếu 4 hộp, hết hạn, thừa 2 hộp
        DateTime refDate = new(2026, 12, 1);

        var stockRows = new List<StockBatchReportRow>
        {
            new(11, 1, "TH001", "Panadol Extra", "Paracetamol", "Hộp", "LOT-MATCH", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 20, 45_000m, 65_000m, BatchStatus.Active, 20),
            new(12, 1, "TH001", "Panadol Extra", "Paracetamol", "Hộp", "LOT-SHORT", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 15, 50_000m, 65_000m, BatchStatus.Active, 20),
            new(13, 2, "TH002", "Efferalgan", "Paracetamol", "Hộp", "LOT-EXP", new DateTime(2025, 1, 1), new DateTime(2026, 12, 1), 30, 10, 40_000m, 70_000m, BatchStatus.Active, 15),
            new(14, 2, "TH002", "Efferalgan", "Paracetamol", "Hộp", "LOT-SURP", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 30, 5, 42_000m, 70_000m, BatchStatus.Active, 15)
        };

        var disposalRepo = new Mock<IDisposalReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        batchRepo.Setup(r => r.GetStockReportRows(null, null, null)).Returns(stockRows);

        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();

        var disposalService = new StockDisposalService(disposalRepo.Object, batchRepo.Object, drugRepo.Object, uow.Object, userContext, eventBus.Object);

        // Act & Assert 1 — RBAC: Pharmacist bị chặn kiểm kê kho
        userContext.SetCurrentUser(3, "banhang01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            disposalService.EvaluateStockCount([new StockCountLineInput(11, 20)], refDate));

        // Act & Assert 2 — Validation biên: SL thực tế âm & trùng BatchId bị chặn
        userContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        Assert.Throws<ValidationDomainException>(() =>
            disposalService.EvaluateStockCount([new StockCountLineInput(11, -1)], refDate));
        Assert.Throws<ValidationDomainException>(() =>
            disposalService.EvaluateStockCount([new StockCountLineInput(11, 20), new StockCountLineInput(11, 19)], refDate));

        // Act & Assert 3 — Kết quả kiểm kê chính xác theo từng lô & tổng giá trị thiệt hại (thiếu 200k + hết hạn 400k = 600k)
        StockCountEvaluationResult eval = disposalService.EvaluateStockCount(
        [
            new StockCountLineInput(11, 20, "Khớp sổ sách"),
            new StockCountLineInput(12, 11, "Vỡ 4 hộp khi vận chuyển"),
            new StockCountLineInput(13, 10, "Hết hạn 01/12/2026"),
            new StockCountLineInput(14, 7, "Kiểm dư 2 hộp")
        ], refDate);

        Assert.Equal(4, eval.TotalCountedBatches);
        Assert.Equal(1, eval.MatchedBatchCount);
        Assert.Equal(1, eval.ShortageBatchCount);
        Assert.Equal(1, eval.SurplusBatchCount);
        Assert.Equal(1, eval.ExpiredBatchCount);
        Assert.Equal(4, eval.TotalShortageUnits);
        Assert.Equal(600_000m, eval.TotalShortageLossValue); // 4 * 50,000 + 10 * 40,000

        StockCountDiscrepancyItem shortItem = Assert.Single(eval.Items, i => i.BatchId == 12);
        Assert.Equal(-4, shortItem.VarianceQuantity);
        Assert.Equal(4, shortItem.SuggestedDisposalQuantity);
        Assert.Equal(200_000m, shortItem.ShortageLossValue);

        StockCountDiscrepancyItem expItem = Assert.Single(eval.Items, i => i.BatchId == 13);
        Assert.True(expItem.IsExpired);
        Assert.Equal(10, expItem.SuggestedDisposalQuantity);
        Assert.Equal(400_000m, expItem.ShortageLossValue);

        // Arrange & Act 4 — Drug entity invariants (UpdateDetails, ChangeListedPrice, UpdateMinimumStockThreshold, Activate/Deactivate)
        var drug = new Drug("TH099", "Paracetamol 500mg", "Paracetamol", "Hộp", 65_000m, minimumStockLevel: 20, isActive: true, id: 99);
        drug.UpdateDetails("Paracetamol Extra 500mg", "Paracetamol + Caffeine", "Hộp", refDate);
        drug.ChangeListedPrice(75_000m, refDate);
        drug.UpdateMinimumStockThreshold(30, refDate);
        Assert.Equal("Paracetamol Extra 500mg", drug.DrugName);
        Assert.Equal(75_000m, drug.ListPrice);
        Assert.Equal(30, drug.MinimumStockLevel);

        Assert.Throws<ValidationDomainException>(() =>
            drug.UpdateDetails("   ", "Paracetamol", "Hộp", refDate));
        Assert.Throws<ValidationDomainException>(() =>
            drug.ChangeListedPrice(-1m, refDate));
        Assert.Throws<ValidationDomainException>(() =>
            drug.UpdateMinimumStockThreshold(-5, refDate));

        drug.Deactivate(refDate);
        Assert.False(drug.IsActive);
        drug.Activate(refDate);
        Assert.True(drug.IsActive);
    }

    [Fact]
    public void DisposalReceipt_Approve_ShouldBlockSelfApprovalByCreator()
    {
        // Arrange
        var doc = new DisposalReceipt("PXH-BR04", FixedDate, createdByUserId: 2, disposalReason: "Expired batch");
        doc.AddLineItem(batchId: 1, disposedQuantity: 5, historicalCostPrice: 20_000m, now: FixedDate);

        // Act & Assert: creator cannot self-approve (BR04)
        Assert.Throws<BusinessRuleException>(() =>
            doc.Approve(approvedByUserId: 2, now: FixedDate.AddMinutes(5)));
        Assert.Equal(DocumentStatus.Draft, doc.Status);

        // Act & Assert: a different approver can approve the receipt
        doc.Approve(approvedByUserId: 1, now: FixedDate.AddMinutes(10));
        Assert.Equal(DocumentStatus.Completed, doc.Status);
        Assert.Equal(1, doc.ApprovedByUserId);
    }

    [Fact]
    public void ApproveDisposal_FromDefectiveReturn_ShouldApproveWithoutDeductingBatchStock()
    {
        // Arrange: batch already depleted (QuantityOnHand == 0) because defective return was NOT restocked
        var depletedBatch = new DrugBatch(
            drugId: 1,
            importReceiptId: 10,
            batchNumber: "LOT-RT-01",
            manufactureDate: FixedDate.AddMonths(-6),
            expiryDate: FixedDate.AddMonths(6),
            initialQuantity: 10,
            quantityOnHand: 0,
            historicalCostPrice: 25_000m,
            status: BatchStatus.Depleted,
            id: 77);

        var disposal = new DisposalReceipt(
            disposalReceiptCode: "PXH-RT-DT-20261201-01",
            documentDate: FixedDate,
            createdByUserId: 2,
            disposalReason: "Hàng lỗi từ phiếu đổi trả",
            status: DocumentStatus.Draft,
            id: 99);
        disposal.AddLineItem(batchId: 77, disposedQuantity: 2, historicalCostPrice: 25_000m, now: FixedDate);

        var disposalRepo = new Mock<IDisposalReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var drugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var eventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        ICurrentUserContext adminContext = CreateUserContext(1, "admin", UserRole.Admin);

        uow.Setup(x => x.BeginTransaction());
        uow.Setup(x => x.Commit());
        disposalRepo.Setup(x => x.GetById(99, uow.Object)).Returns(disposal);
        batchRepo.Setup(x => x.GetById(77, uow.Object)).Returns(depletedBatch);
        disposalRepo.Setup(x => x.Update(disposal, uow.Object));

        var service = new StockDisposalService(
            disposalRepo.Object,
            batchRepo.Object,
            drugRepo.Object,
            uow.Object,
            adminContext,
            eventBus.Object);

        // Act
        service.ApproveDisposal(99, FixedDate.AddMinutes(15));

        // Assert: approved without touching batch stock or throwing InsufficientStockException
        Assert.True(disposal.IsFromDefectiveReturn);
        Assert.Equal(DocumentStatus.Completed, disposal.Status);
        Assert.Equal(1, disposal.ApprovedByUserId);
        Assert.Equal(0, depletedBatch.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, depletedBatch.Status);
        batchRepo.Verify(x => x.Update(It.IsAny<DrugBatch>(), It.IsAny<IUnitOfWork?>()), Times.Never);
        uow.Verify(x => x.Commit(), Times.Once);
    }

    [Fact]
    public void ImportReceipt_TotalImportAmount_ShouldRecalculateVatAndReflectDiscountOnLineEdits()
    {
        // Arrange
        var receipt = new ImportReceipt("PN-VAT-01", FixedDate, supplierId: 1, createdByUserId: 2);
        ImportReceiptItem item1 = receipt.AddLineItem(
            drugId: 1,
            batchNumber: "LOT-V1",
            manufactureDate: FixedDate.AddMonths(-2),
            expiryDate: FixedDate.AddMonths(12),
            quantity: 10,
            unitImportPrice: 10_000m,
            now: FixedDate);

        // Apply discount = 20,000 and VAT = 10% on net 80,000 => VAT = 8,000, Total = 88,000
        receipt.SetFinancialTerms(discountAmount: 20_000m, vatPercent: 10m, paidAmount: 30_000m, now: FixedDate);
        Assert.Equal(8_000m, receipt.VatAmount);
        Assert.Equal(88_000m, receipt.TotalImportAmount);

        // Act: add a second line (100,000) -> subtotal 200,000, net 180,000, VAT 18,000, Total 198,000
        receipt.AddLineItem(
            drugId: 2,
            batchNumber: "LOT-V2",
            manufactureDate: FixedDate.AddMonths(-2),
            expiryDate: FixedDate.AddMonths(12),
            quantity: 5,
            unitImportPrice: 20_000m,
            now: FixedDate);

        Assert.Equal(18_000m, receipt.VatAmount);
        Assert.Equal(198_000m, receipt.TotalImportAmount);

        // Act: remove first line (100,000) -> subtotal 100,000, net 80,000, VAT 8,000, Total 88,000
        receipt.RemoveLineItem(item1.DrugId, item1.BatchNumber, FixedDate);
        Assert.Equal(8_000m, receipt.VatAmount);
        Assert.Equal(88_000m, receipt.TotalImportAmount);
    }

    [Fact]
    public void GetProcurementAndDebtReport_ShouldIncludeUpfrontImportPaidAmount()
    {
        // Arrange
        var supplier = new Supplier("NCC01", "DHG Pharma", currentDebt: 300_000m, id: 1);
        var importRows = new List<SupplierProcurementReportRow>
        {
            new(
                ImportReceiptId: 1,
                ImportReceiptCode: "PN-01",
                DocumentDate: FixedDate,
                SupplierId: 1,
                SupplierCode: "NCC01",
                SupplierName: "DHG Pharma",
                CurrentDebt: 300_000m,
                Status: DocumentStatus.Completed,
                TotalImportAmount: 1_000_000m,
                LineCount: 2,
                PaidAmount: 400_000m)
        };

        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        var importRepo = new Mock<IImportReceiptRepository>(MockBehavior.Strict);
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);
        var debtPaymentRepo = new Mock<ISupplierDebtPaymentRepository>(MockBehavior.Strict);
        ICurrentUserContext userContext = CreateUserContext(2, "kho01", UserRole.WarehouseManager);

        importRepo.Setup(x => x.GetProcurementReportRows(FixedDate, FixedDate, null, null)).Returns(importRows);
        supplierRepo.Setup(x => x.GetAll(null, true, null)).Returns([supplier]);
        debtPaymentRepo.Setup(x => x.GetCompletedPaidTotalsBySupplier(FixedDate, FixedDate, null, null))
            .Returns(new Dictionary<int, decimal> { [1] = 300_000m });

        var reportService = new InventoryReportService(
            batchRepo.Object,
            importRepo.Object,
            supplierRepo.Object,
            userContext,
            debtPaymentRepo.Object);

        // Act
        ProcurementDebtReportResult result = reportService.GetProcurementAndDebtReport(FixedDate, FixedDate);

        // Assert: 300,000 debt payment + 400,000 upfront import paid = 700,000 (reconciles with 1,000,000 - 300,000 debt)
        Assert.Equal(700_000m, result.TotalDebtPaidInPeriod);
        SupplierDebtSummary summary = Assert.Single(result.SupplierSummaries);
        Assert.Equal(700_000m, summary.TotalPaidInPeriod);
        Assert.Equal(1_000_000m, summary.TotalImportAmountInPeriod);
        Assert.Equal(300_000m, summary.CurrentDebt);
    }
}
