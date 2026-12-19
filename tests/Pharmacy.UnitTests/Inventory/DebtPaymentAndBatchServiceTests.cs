using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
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
        var drug = new Drug("TH003", "Aspirin 81mg", 1, "Aspirin", "Hộp", 35_000m, minimumStockLevel: 25, id: 3);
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
        // Arrange (Cross-Module LSP: SupplierDebtPayment TV1 + ImportReceipt TV1 + Invoice TV2 qua BaseDocument)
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

        var salesInvoice = new Invoice("HD-LSP-01", FixedDate, createdByUserId: 3, id: 3);
        salesInvoice.AddLineItem(1, 1, 2, 65_000m, 45_000m, FixedDate);
        salesInvoice.Complete(now: FixedDate); // 130,000 VNĐ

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
            new(11, 1, "TH001", "Panadol Extra", "Giảm đau", "Paracetamol", "Hộp", "LOT-MATCH", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 20, 45_000m, 65_000m, BatchStatus.Active, 20),
            new(12, 1, "TH001", "Panadol Extra", "Giảm đau", "Paracetamol", "Hộp", "LOT-SHORT", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 15, 50_000m, 65_000m, BatchStatus.Active, 20),
            new(13, 2, "TH002", "Efferalgan", "Giảm đau", "Paracetamol", "Hộp", "LOT-EXP", new DateTime(2025, 1, 1), new DateTime(2026, 12, 1), 30, 10, 40_000m, 70_000m, BatchStatus.Active, 15),
            new(14, 2, "TH002", "Efferalgan", "Giảm đau", "Paracetamol", "Hộp", "LOT-SURP", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 30, 5, 42_000m, 70_000m, BatchStatus.Active, 15)
        };

        var disposalRepo = new Mock<IDisposalReceiptRepository>(MockBehavior.Strict);
        var batchRepo = new Mock<IDrugBatchRepository>(MockBehavior.Strict);
        batchRepo.Setup(r => r.GetStockReportRows(null, null, null, null)).Returns(stockRows);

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

        // Arrange & Act 4 — CatalogService.UpdateGroup & SetGroupActiveState (BFD 2.1) + RBAC
        var category = new DrugCategory("Giảm đau - Hạ sốt", "Nhóm OTC", isActive: true, id: 1);
        var catalogDrugRepo = new Mock<IDrugRepository>(MockBehavior.Strict);
        catalogDrugRepo.Setup(r => r.GetGroupById(1, null)).Returns(category);
        catalogDrugRepo.Setup(r => r.UpdateGroup(category, null));
        var supplierRepo = new Mock<ISupplierRepository>(MockBehavior.Strict);

        var catalogService = new CatalogService(catalogDrugRepo.Object, supplierRepo.Object, userContext);
        catalogService.UpdateGroup(1, "Hạ sốt & Giảm đau", "Mô tả mới");
        Assert.Equal("Hạ sốt & Giảm đau", category.GroupName);

        catalogService.SetGroupActiveState(1, isActive: false);
        Assert.False(category.IsActive);

        catalogService.SetGroupActiveState(1, isActive: true);
        Assert.True(category.IsActive);
        catalogDrugRepo.Verify(r => r.UpdateGroup(category, null), Times.Exactly(3));

        userContext.SetCurrentUser(3, "banhang01", "Dược sĩ", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() => catalogService.SetGroupActiveState(1, false));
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
}
