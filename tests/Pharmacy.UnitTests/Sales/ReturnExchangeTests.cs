using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Quản lý Đổi Trả Thuốc (BFD 4.3, BR15):
/// - UT31: BVA biên hạn 7 ngày vs ngày thứ 8, vượt SL đã mua, cộng dồn 2 lần trả,
///         RestockToInventory = false (không gọi RestoreBatchStock) và Cross-Module LSP qua DocumentAuditEngine.
/// - UT32: RestockToInventory = true (gọi IInventoryService.RestoreBatchStock đúng 1 lần + trừ điểm KH),
///         ACID Fault-Injection Rollback và kiểm soát RBAC tầng Service (WarehouseManager/Pharmacist).
/// </summary>
public sealed class ReturnExchangeTests
{
    [Fact]
    public void UT31_ReturnExchange_EnforcesBR15Window7DaysCumulativeQtyAndCrossModuleLsp()
    {
        // Arrange — Hóa đơn gốc lập ngày 20/11/2026 mua 5 hộp lô #10 giá 65,000đ (đã trả trước đó 3 hộp -> còn 2 hộp)
        var invoiceDate = new DateTime(2026, 11, 20, 10, 0, 0);
        Invoice originalInvoice = CreateCompletedInvoice(id: 100, invoiceCode: "HD-UT31", saleDate: invoiceDate, customerId: null, lines: [(1, 10, 5, 65_000m, 45_000m)]);

        var returnRepoMock = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepoMock.Setup(r => r.GetByCode(It.IsAny<string>(), null)).Returns((ReturnReceipt?)null);
        returnRepoMock.Setup(r => r.GetReturnedQuantitiesByInvoiceId(100, null))
            .Returns(new Dictionary<int, int> { [10] = 3 });
        returnRepoMock.Setup(r => r.Insert(It.IsAny<ReturnReceipt>(), It.IsAny<IUnitOfWork?>()))
            .Callback<ReturnReceipt, IUnitOfWork?>((returnDoc, _) => returnDoc.SetId(501))
            .Returns(501);

        var invoiceRepoMock = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        invoiceRepoMock.Setup(r => r.GetById(100, null)).Returns(originalInvoice);

        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var inventoryServiceMock = new Mock<IInventoryService>(MockBehavior.Strict);
        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        uowMock.Setup(u => u.BeginTransaction());
        uowMock.Setup(u => u.Commit());
        inventoryServiceMock.Setup(s => s.RecordDefectiveReturnForDisposal(
            "PDT-DAY7-OK",
            It.IsAny<IReadOnlyList<BatchRestoreRequest>>(),
            3,
            new DateTime(2026, 11, 27, 16, 0, 0),
            uowMock.Object));

        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        eventBusMock.Setup(b => b.Publish(It.IsAny<ReturnExchangeCompletedEvent>()));

        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var service = new ReturnExchangeService(
            returnRepoMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            inventoryServiceMock.Object,
            uowMock.Object,
            eventBusMock.Object,
            pharmacistContext);

        // Act & Assert 1 — BVA ngày thứ 8 (28/11/2026 > 20/11 + 7 ngày) -> ném BusinessRuleException (BR15)
        var day8Request = new CreateReturnExchangeRequest(
            ReturnDocumentCode: "PDT-DAY8",
            OriginalInvoiceId: 100,
            TransactionType: ReturnExchangeType.Return,
            Reason: "Trả quá hạn 7 ngày",
            Items: [new ReturnExchangeItemRequest(1, 10, 1, RestockToInventory: false)],
            ReturnDate: new DateTime(2026, 11, 28, 9, 0, 0));

        BusinessRuleException expiredEx = Assert.Throws<BusinessRuleException>(() => service.CreateAndCompleteReturn(day8Request));
        Assert.Contains("BR15", expiredEx.Message, StringComparison.OrdinalIgnoreCase);

        // Act & Assert 2 — BVA cộng dồn vượt SL mua (đã trả 3 + xin trả 3 = 6 > 5) -> ném BusinessRuleException (BR15)
        var overQtyRequest = new CreateReturnExchangeRequest(
            ReturnDocumentCode: "PDT-OVER",
            OriginalInvoiceId: 100,
            TransactionType: ReturnExchangeType.Return,
            Reason: "Trả vượt SL còn lại",
            Items: [new ReturnExchangeItemRequest(1, 10, 3, RestockToInventory: false)],
            ReturnDate: new DateTime(2026, 11, 27, 15, 0, 0));

        BusinessRuleException overQtyEx = Assert.Throws<BusinessRuleException>(() => service.CreateAndCompleteReturn(overQtyRequest));
        Assert.Contains("BR15", overQtyEx.Message, StringComparison.OrdinalIgnoreCase);
        uowMock.Verify(u => u.BeginTransaction(), Times.Never);

        // Act & Assert 3 — BVA đúng biên ngày thứ 7 (27/11/2026) & đúng biên SL còn lại (2 hộp), RestockToInventory = false
        var boundaryOkRequest = new CreateReturnExchangeRequest(
            ReturnDocumentCode: "PDT-DAY7-OK",
            OriginalInvoiceId: 100,
            TransactionType: ReturnExchangeType.Return,
            Reason: "Trả 2 hộp cuối cùng không nhập kho lại",
            Items: [new ReturnExchangeItemRequest(1, 10, 2, RestockToInventory: false)],
            ReturnDate: new DateTime(2026, 11, 27, 16, 0, 0));

        ReturnExchangeResult result = service.CreateAndCompleteReturn(boundaryOkRequest);
        Assert.Equal(DocumentStatus.Completed, result.ReturnDocument.Status);
        Assert.Equal(130_000m, result.ReturnDocument.TotalRefundAmount); // 2 * 65,000 = 130,000
        Assert.Equal(0, result.RestoredBatchCount);
        inventoryServiceMock.Verify(
            s => s.RestoreBatchStock(It.IsAny<IReadOnlyList<BatchRestoreRequest>>(), It.IsAny<IUnitOfWork>()),
            Times.Never);
        uowMock.Verify(u => u.Commit(), Times.Once);

        // Act & Assert 4 — Cross-Module LSP: truyền ReturnReceipt (TV2) & ImportReceipt (TV1) vào DocumentAuditEngine (0 cast)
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

        var auditEngine = new DocumentAuditEngine();
        DocumentAuditReport audit = auditEngine.GenerateAuditSummary([importReceipt, result.ReturnDocument]);
        Assert.Equal(2, audit.TotalDocumentCount);
        Assert.Equal(2, audit.CompletedCount);
        Assert.Equal(530_000m, audit.CompletedTotalAmount); // 400,000 + 130,000
        Assert.Contains(audit.BreakdownByType, b => b.DocumentTypeCode == "RETURN_EXCHANGE" && b.TotalAmount == 130_000m);
    }

    [Fact]
    public void UT32_ReturnExchangeService_RestoresFefoBatchRollsBackOnFaultAndEnforcesRbac()
    {
        // Arrange 1 — Happy path RestockToInventory = true cho khách hàng thành viên KH002 (150 điểm Silver)
        var invoiceDate = new DateTime(2026, 11, 22, 10, 0, 0);
        var returnDate = new DateTime(2026, 11, 25, 11, 0, 0);
        Invoice originalInvoice = CreateCompletedInvoice(
            id: 101,
            invoiceCode: "HD-UT32",
            saleDate: invoiceDate,
            customerId: 2,
            lines: [(1, 10, 4, 65_000m, 45_000m), (2, 11, 2, 100_000m, 70_000m)]);

        var customer = new Customer("KH002", "Trần Thị Bình", loyaltyPoints: 150, id: 2);

        IReadOnlyList<BatchRestoreRequest>? capturedRestores = null;
        var inventoryServiceMock = new Mock<IInventoryService>(MockBehavior.Strict);
        inventoryServiceMock
            .Setup(s => s.RestoreBatchStock(It.IsAny<IReadOnlyList<BatchRestoreRequest>>(), It.IsAny<IUnitOfWork>()))
            .Callback<IReadOnlyList<BatchRestoreRequest>, IUnitOfWork>((items, _) => capturedRestores = items);

        var returnRepoMock = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepoMock.Setup(r => r.GetByCode("PDT-UT32-OK", null)).Returns((ReturnReceipt?)null);
        returnRepoMock.Setup(r => r.GetReturnedQuantitiesByInvoiceId(101, null)).Returns(new Dictionary<int, int>());
        returnRepoMock.Setup(r => r.Insert(It.IsAny<ReturnReceipt>(), It.IsAny<IUnitOfWork?>()))
            .Callback<ReturnReceipt, IUnitOfWork?>((returnDoc, _) => returnDoc.SetId(601))
            .Returns(601);

        var invoiceRepoMock = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        invoiceRepoMock.Setup(r => r.GetById(101, null)).Returns(originalInvoice);

        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        customerRepoMock.Setup(r => r.GetById(2, It.IsAny<IUnitOfWork?>())).Returns(customer);
        customerRepoMock.Setup(r => r.UpdateLoyalty(2, 127, CustomerTier.Silver, returnDate, It.IsAny<IUnitOfWork?>()));

        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        uowMock.Setup(u => u.BeginTransaction());
        uowMock.Setup(u => u.Commit());

        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        eventBusMock.Setup(b => b.Publish(It.IsAny<ReturnExchangeCompletedEvent>()));

        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var service = new ReturnExchangeService(
            returnRepoMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            inventoryServiceMock.Object,
            uowMock.Object,
            eventBusMock.Object,
            pharmacistContext);

        var request = new CreateReturnExchangeRequest(
            ReturnDocumentCode: "PDT-UT32-OK",
            OriginalInvoiceId: 101,
            TransactionType: ReturnExchangeType.Exchange,
            Reason: "Khách đổi 2 hộp lô #10 và 1 hộp lô #11 nguyên tem",
            Items:
            [
                new ReturnExchangeItemRequest(1, 10, 2, RestockToInventory: true),
                new ReturnExchangeItemRequest(2, 11, 1, RestockToInventory: true)
            ],
            ReturnDate: returnDate);

        // Act 1
        ReturnExchangeResult result = service.CreateAndCompleteReturn(request);

        // Assert 1 — 2*65k + 1*100k = 230,000đ -> trừ 23 điểm (150 -> 127), RestoreBatchStock gọi đúng 1 lần với 2 lô
        Assert.Equal(230_000m, result.ReturnDocument.TotalRefundAmount);
        Assert.Equal(23, result.PointsDeducted);
        Assert.Equal(2, result.RestoredBatchCount);
        Assert.NotNull(capturedRestores);
        Assert.Equal(2, capturedRestores!.Count);
        Assert.Contains(capturedRestores, r => r.BatchId == 10 && r.Quantity == 2);
        Assert.Contains(capturedRestores, r => r.BatchId == 11 && r.Quantity == 1);
        inventoryServiceMock.Verify(s => s.RestoreBatchStock(It.IsAny<IReadOnlyList<BatchRestoreRequest>>(), uowMock.Object), Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);
        eventBusMock.Verify(b => b.Publish(It.IsAny<ReturnExchangeCompletedEvent>()), Times.Once);

        // Arrange & Act 2 — Fault-Injection Rollback: UpdateLoyalty ném DataAccessException sau khi TV1 RestoreBatchStock
        var rollbackUow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        rollbackUow.Setup(u => u.BeginTransaction());
        rollbackUow.Setup(u => u.Rollback());

        var faultCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
        faultCustomerRepo.Setup(r => r.GetById(2, rollbackUow.Object)).Returns(new Customer("KH002", "Trần Thị Bình", loyaltyPoints: 150, id: 2));
        faultCustomerRepo.Setup(r => r.UpdateLoyalty(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CustomerTier>(), It.IsAny<DateTime>(), rollbackUow.Object))
            .Throws(new DataAccessException("Tiêm lỗi SQL lúc trừ điểm đổi trả"));

        var faultReturnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        faultReturnRepo.Setup(r => r.GetByCode("PDT-FAULT", null)).Returns((ReturnReceipt?)null);
        faultReturnRepo.Setup(r => r.GetReturnedQuantitiesByInvoiceId(101, null)).Returns(new Dictionary<int, int>());
        faultReturnRepo.Setup(r => r.Insert(It.IsAny<ReturnReceipt>(), rollbackUow.Object)).Returns(602);

        var faultEventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        var faultService = new ReturnExchangeService(
            faultReturnRepo.Object, invoiceRepoMock.Object, faultCustomerRepo.Object, inventoryServiceMock.Object,
            rollbackUow.Object, faultEventBus.Object, pharmacistContext);

        Assert.Throws<DataAccessException>(() => faultService.CreateAndCompleteReturn(request with { ReturnDocumentCode = "PDT-FAULT" }));
        rollbackUow.Verify(u => u.Rollback(), Times.Once);
        rollbackUow.Verify(u => u.Commit(), Times.Never);
        faultEventBus.Verify(b => b.Publish(It.IsAny<ReturnExchangeCompletedEvent>()), Times.Never);

        // Act & Assert 3 — RBAC: WarehouseManager bị chặn lập đổi trả; Pharmacist bị chặn hủy phiếu đổi trả
        var warehouseContext = new CurrentUserContext();
        warehouseContext.SetCurrentUser(2, "kho01", "Dược sĩ Kho", UserRole.WarehouseManager);
        var warehouseService = new ReturnExchangeService(
            returnRepoMock.Object, invoiceRepoMock.Object, customerRepoMock.Object, inventoryServiceMock.Object,
            uowMock.Object, eventBusMock.Object, warehouseContext);

        Assert.Throws<UnauthorizedAccessDomainException>(() => warehouseService.CreateAndCompleteReturn(request));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.CancelReturn(601, "Dược sĩ tự hủy"));

        // Admin hủy phiếu quá 24h -> chặn BR15
        Assert.Throws<BusinessRuleException>(() =>
            result.ReturnDocument.Cancel(UserRole.Admin, returnDate.AddHours(24).AddMinutes(1), "Quá 24 giờ"));
    }

    [Fact]
    public void UT33_ReturnExchangeService_CancelReturn_ReversesRestockedStockRollsBackOnFaultAndGuardsBatchBounds()
    {
        // Arrange 1 — Phiếu đổi trả Completed có RestockToInventory = true (Lô #10, SL 2, giá 65,000đ -> 130,000đ = 13 điểm)
        var returnDate = new DateTime(2026, 11, 25, 10, 0, 0);
        var cancelTime = returnDate.AddHours(2);

        ReturnReceipt CreateCompletedReturn(int id, string code, bool restock)
        {
            var doc = new ReturnReceipt(
                returnDocumentCode: code,
                originalInvoiceId: 101,
                createdByUserId: 3,
                transactionType: ReturnExchangeType.Return,
                reason: "Khách trả hàng nguyên tem",
                documentDate: returnDate,
                customerId: 2,
                id: id,
                createdAt: returnDate);
            doc.AddLineItem(drugId: 1, batchId: 10, returnedQuantity: 2, historicalRefundUnitPrice: 65_000m, restockToInventory: restock, now: returnDate);
            doc.Complete(returnDate);
            return doc;
        }

        ReturnReceipt restockedDoc = CreateCompletedReturn(701, "PDT-UT33-RESTOCK", restock: true);
        var customer = new Customer("KH002", "Trần Thị Bình", loyaltyPoints: 127, id: 2);

        IReadOnlyList<BatchDeductRequest>? capturedDeducts = null;
        var inventoryServiceMock = new Mock<IInventoryService>(MockBehavior.Strict);
        inventoryServiceMock
            .Setup(s => s.DeductSpecificBatchStock(It.IsAny<IReadOnlyList<BatchDeductRequest>>(), cancelTime, It.IsAny<IUnitOfWork>()))
            .Callback<IReadOnlyList<BatchDeductRequest>, DateTime, IUnitOfWork>((items, _, _) => capturedDeducts = items);

        var returnRepoMock = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepoMock.Setup(r => r.GetById(701, null)).Returns(restockedDoc);
        returnRepoMock.Setup(r => r.UpdateStatus(restockedDoc, It.IsAny<IUnitOfWork?>()));

        var invoiceRepoMock = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        customerRepoMock.Setup(r => r.GetById(2, It.IsAny<IUnitOfWork?>())).Returns(customer);
        customerRepoMock.Setup(r => r.UpdateLoyalty(2, 140, CustomerTier.Silver, cancelTime, It.IsAny<IUnitOfWork?>()));

        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        uowMock.Setup(u => u.BeginTransaction());
        uowMock.Setup(u => u.Commit());

        var eventBusMock = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        eventBusMock.Setup(b => b.Publish(It.IsAny<ReturnExchangeCancelledEvent>()));
        var adminContext = new CurrentUserContext();
        adminContext.SetCurrentUser(1, "admin", "Quản trị viên", UserRole.Admin);

        var service = new ReturnExchangeService(
            returnRepoMock.Object,
            invoiceRepoMock.Object,
            customerRepoMock.Object,
            inventoryServiceMock.Object,
            uowMock.Object,
            eventBusMock.Object,
            adminContext);

        // Act 1 — Admin hủy phiếu đổi trả có hoàn kho -> trừ ngược đúng Lô #10 SL 2 + cộng hoàn 13 điểm (127 -> 140)
        ReturnReceipt cancelled = service.CancelReturn(701, "Hủy phiếu hoàn nhầm", cancelTime);

        // Assert 1
        Assert.Equal(DocumentStatus.Cancelled, cancelled.Status);
        Assert.NotNull(capturedDeducts);
        BatchDeductRequest singleDeduct = Assert.Single(capturedDeducts!);
        Assert.Equal(10, singleDeduct.BatchId);
        Assert.Equal(2, singleDeduct.Quantity);
        inventoryServiceMock.Verify(
            s => s.DeductSpecificBatchStock(It.IsAny<IReadOnlyList<BatchDeductRequest>>(), cancelTime, uowMock.Object),
            Times.Once);
        uowMock.Verify(u => u.Commit(), Times.Once);

        // Act & Assert 2 — Phiếu có RestockToInventory = false -> KHÔNG gọi DeductSpecificBatchStock
        ReturnReceipt nonRestockDoc = CreateCompletedReturn(702, "PDT-UT33-NOREST", restock: false);
        var nonRestockInventory = new Mock<IInventoryService>(MockBehavior.Strict);
        var nonRestockReturnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        nonRestockReturnRepo.Setup(r => r.GetById(702, null)).Returns(nonRestockDoc);
        nonRestockReturnRepo.Setup(r => r.UpdateStatus(nonRestockDoc, It.IsAny<IUnitOfWork?>()));
        var nonRestockCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
        nonRestockCustomerRepo.Setup(r => r.GetById(2, It.IsAny<IUnitOfWork?>())).Returns(new Customer("KH002", "Trần Thị Bình", loyaltyPoints: 127, id: 2));
        nonRestockCustomerRepo.Setup(r => r.UpdateLoyalty(2, 140, CustomerTier.Silver, cancelTime, It.IsAny<IUnitOfWork?>()));
        var nonRestockUow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        nonRestockUow.Setup(u => u.BeginTransaction());
        nonRestockUow.Setup(u => u.Commit());

        var nonRestockService = new ReturnExchangeService(
            nonRestockReturnRepo.Object, invoiceRepoMock.Object, nonRestockCustomerRepo.Object,
            nonRestockInventory.Object, nonRestockUow.Object, eventBusMock.Object, adminContext);

        ReturnReceipt cancelledNonRestock = nonRestockService.CancelReturn(702, "Hủy phiếu không hoàn kho", cancelTime);
        Assert.Equal(DocumentStatus.Cancelled, cancelledNonRestock.Status);
        nonRestockInventory.Verify(
            s => s.DeductSpecificBatchStock(It.IsAny<IReadOnlyList<BatchDeductRequest>>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork>()),
            Times.Never);

        // Act & Assert 3 — Fault-Injection Rollback khi UpdateLoyalty ném lỗi sau DeductSpecificBatchStock
        ReturnReceipt faultDoc = CreateCompletedReturn(703, "PDT-UT33-FAULT", restock: true);
        var faultReturnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        faultReturnRepo.Setup(r => r.GetById(703, null)).Returns(faultDoc);
        faultReturnRepo.Setup(r => r.UpdateStatus(faultDoc, It.IsAny<IUnitOfWork?>()));
        var faultCustomerRepo = new Mock<ICustomerRepository>(MockBehavior.Strict);
        faultCustomerRepo.Setup(r => r.GetById(2, It.IsAny<IUnitOfWork?>())).Returns(new Customer("KH002", "Trần Thị Bình", loyaltyPoints: 127, id: 2));
        faultCustomerRepo.Setup(r => r.UpdateLoyalty(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CustomerTier>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork?>()))
            .Throws(new DataAccessException("Tiêm lỗi SQL lúc cộng lại điểm khi hủy đổi trả"));
        var faultUow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        faultUow.Setup(u => u.BeginTransaction());
        faultUow.Setup(u => u.Rollback());
        var faultEventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);

        var faultService = new ReturnExchangeService(
            faultReturnRepo.Object, invoiceRepoMock.Object, faultCustomerRepo.Object,
            inventoryServiceMock.Object, faultUow.Object, faultEventBus.Object, adminContext);

        Assert.Throws<DataAccessException>(() => faultService.CancelReturn(703, "Tiêm lỗi rollback", cancelTime));
        faultUow.Verify(u => u.Rollback(), Times.Once);
        faultUow.Verify(u => u.Commit(), Times.Never);
        faultEventBus.Verify(b => b.Publish(It.IsAny<ReturnExchangeCancelledEvent>()), Times.Never);

        // Act & Assert 4 — Domain Guards trên DrugBatch.ReverseRestoredStock (Disposed / InsufficientStock / Depleted boundary)
        var disposedBatch = new DrugBatch(1, 1, "LOT-DISP", new DateTime(2025, 1, 1), new DateTime(2027, 1, 1), 20, 0, 40_000m, BatchStatus.Disposed, id: 88);
        Assert.Throws<InvalidStateTransitionException>(() => disposedBatch.ReverseRestoredStock(1, cancelTime));

        var lowStockBatch = new DrugBatch(1, 1, "LOT-LOW", new DateTime(2025, 1, 1), new DateTime(2027, 1, 1), 20, 2, 40_000m, BatchStatus.Active, id: 89);
        Assert.Throws<InsufficientStockException>(() => lowStockBatch.ReverseRestoredStock(3, cancelTime));
        Assert.Equal(2, lowStockBatch.QuantityOnHand);

        // Biên đúng bằng QuantityOnHand (2 == 2) -> về 0 & chuyển Depleted
        lowStockBatch.ReverseRestoredStock(2, cancelTime);
        Assert.Equal(0, lowStockBatch.QuantityOnHand);
        Assert.Equal(BatchStatus.Depleted, lowStockBatch.Status);
    }

    [Fact]
    public void CreateAndCompleteReturn_NonReturnableColdChainDrug_ThrowsBusinessRuleException()
    {
        DateTime saleDate = new(2026, 4, 1, 9, 0, 0);
        DateTime returnDate = new(2026, 4, 3, 10, 0, 0);
        Invoice invoice = CreateCompletedInvoice(801, "HD-COLD-01", saleDate, customerId: null, [(15, 30, 2, 420_000m, 350_000m)]);

        var returnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepo.Setup(r => r.GetByCode("PDT-COLD-01", null)).Returns((ReturnReceipt?)null);
        returnRepo.Setup(r => r.GetReturnedQuantitiesByInvoiceId(801, null)).Returns(new Dictionary<int, int>());

        var invoiceRepo = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        invoiceRepo.Setup(r => r.GetById(801, null)).Returns(invoice);

        var queryService = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryService.Setup(q => q.GetDrugInfo(15)).Returns(new DrugSummaryDto(
            DrugId: 15,
            DrugCode: "TH015",
            DrugName: "Insulin Mixtard 30/70",
            DrugGroupId: 3,
            ActiveIngredient: "Insulin Human",
            Unit: "Hộp 5 bút",
            ListPrice: 420_000m,
            MinimumStockLevel: 10,
            TotalAvailableStock: 20,
            IsActive: true,
            StorageCondition: "Bảo quản lạnh 2-8°C",
            IsReturnable: false));

        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var service = new ReturnExchangeService(
            returnRepo.Object,
            invoiceRepo.Object,
            new Mock<ICustomerRepository>(MockBehavior.Strict).Object,
            new Mock<IInventoryService>(MockBehavior.Strict).Object,
            new Mock<IUnitOfWork>(MockBehavior.Strict).Object,
            new Mock<IPharmacyEventBus>(MockBehavior.Strict).Object,
            pharmacistContext,
            queryService.Object);

        var req = new CreateReturnExchangeRequest(
            "PDT-COLD-01",
            801,
            ReturnExchangeType.Return,
            "Khách đổi ý",
            [new ReturnExchangeItemRequest(15, 30, 1, RestockToInventory: true)],
            ReturnDate: returnDate);

        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() => service.CreateAndCompleteReturn(req));
        Assert.Contains("Bảo quản lạnh 2-8°C", ex.Message);
    }

    [Fact]
    public void CreateAndCompleteReturn_DefectiveItem_RecordsDisposalWithoutRestocking()
    {
        DateTime saleDate = new(2026, 4, 1, 9, 0, 0);
        DateTime returnDate = new(2026, 4, 3, 10, 0, 0);
        Invoice invoice = CreateCompletedInvoice(802, "HD-DEF-01", saleDate, customerId: null, [(1, 10, 3, 65_000m, 45_000m)]);

        var returnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepo.Setup(r => r.GetByCode("PDT-DEF-01", null)).Returns((ReturnReceipt?)null);
        returnRepo.Setup(r => r.GetReturnedQuantitiesByInvoiceId(802, null)).Returns(new Dictionary<int, int>());
        returnRepo.Setup(r => r.Insert(It.IsAny<ReturnReceipt>(), It.IsAny<IUnitOfWork?>()))
            .Callback<ReturnReceipt, IUnitOfWork?>((doc, _) => doc.SetId(902))
            .Returns(902);

        var invoiceRepo = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        invoiceRepo.Setup(r => r.GetById(802, null)).Returns(invoice);

        var uow = new Mock<IUnitOfWork>(MockBehavior.Strict);
        uow.Setup(u => u.BeginTransaction());
        uow.Setup(u => u.Commit());

        var inventoryService = new Mock<IInventoryService>(MockBehavior.Strict);
        inventoryService.Setup(s => s.RecordDefectiveReturnForDisposal(
            "PDT-DEF-01",
            It.Is<IReadOnlyList<BatchRestoreRequest>>(l => l.Count == 1 && l[0].BatchId == 10 && l[0].Quantity == 2),
            3,
            returnDate,
            uow.Object));

        var eventBus = new Mock<IPharmacyEventBus>(MockBehavior.Strict);
        eventBus.Setup(b => b.Publish(It.IsAny<ReturnExchangeCompletedEvent>()));

        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var service = new ReturnExchangeService(
            returnRepo.Object,
            invoiceRepo.Object,
            new Mock<ICustomerRepository>(MockBehavior.Strict).Object,
            inventoryService.Object,
            uow.Object,
            eventBus.Object,
            pharmacistContext);

        var req = new CreateReturnExchangeRequest(
            "PDT-DEF-01",
            802,
            ReturnExchangeType.Return,
            "Vỉ thuốc bị rách niêm phong từ NSX",
            [new ReturnExchangeItemRequest(1, 10, 2, RestockToInventory: false)],
            ReturnDate: returnDate);

        ReturnExchangeResult result = service.CreateAndCompleteReturn(req);

        Assert.Equal(130_000m, result.ReturnDocument.TotalRefundAmount);
        Assert.Equal(0, result.RestoredBatchCount);
        inventoryService.Verify(s => s.RestoreBatchStock(It.IsAny<IReadOnlyList<BatchRestoreRequest>>(), It.IsAny<IUnitOfWork>()), Times.Never);
        inventoryService.Verify(s => s.RecordDefectiveReturnForDisposal(
            "PDT-DEF-01",
            It.IsAny<IReadOnlyList<BatchRestoreRequest>>(),
            3,
            returnDate,
            uow.Object), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
    }

    [Fact]
    public void GetReturnableLinesForInvoice_DiscountedInvoice_ComputesEffectiveRefundUnitPriceAndDrugFlags()
    {
        DateTime saleDate = new(2026, 4, 1, 9, 0, 0);
        var invoice = new Invoice("HD-DISC-01", saleDate, createdByUserId: 3, customerId: null, id: 803, createdAt: saleDate);
        invoice.AddLineItem(1, 10, 2, 100_000m, 70_000m, saleDate);
        invoice.ApplyDiscountAmount(20_000m, "KM:TEST", saleDate);
        invoice.Complete(0, saleDate); // Subtotal 200,000, TotalAmount 180,000 => effective unit price = 90,000

        var returnRepo = new Mock<IReturnReceiptRepository>(MockBehavior.Strict);
        returnRepo.Setup(r => r.GetReturnedQuantitiesByInvoiceId(803, null)).Returns(new Dictionary<int, int>());

        var invoiceRepo = new Mock<IInvoiceRepository>(MockBehavior.Strict);
        invoiceRepo.Setup(r => r.GetById(803, null)).Returns(invoice);

        var queryService = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryService.Setup(q => q.GetDrugInfo(1)).Returns(new DrugSummaryDto(
            1, "TH001", "Paracetamol 500mg", 1, "Paracetamol", "Hộp", 100_000m, 10, 50, true, "Thường", true));

        var pharmacistContext = new CurrentUserContext();
        pharmacistContext.SetCurrentUser(3, "banhang01", "Dược sĩ An", UserRole.Pharmacist);

        var service = new ReturnExchangeService(
            returnRepo.Object,
            invoiceRepo.Object,
            new Mock<ICustomerRepository>(MockBehavior.Strict).Object,
            new Mock<IInventoryService>(MockBehavior.Strict).Object,
            new Mock<IUnitOfWork>(MockBehavior.Strict).Object,
            new Mock<IPharmacyEventBus>(MockBehavior.Strict).Object,
            pharmacistContext,
            queryService.Object);

        IReadOnlyList<ReturnableInvoiceLineDto> lines = service.GetReturnableLinesForInvoice(803);
        ReturnableInvoiceLineDto single = Assert.Single(lines);
        Assert.Equal(100_000m, single.HistoricalUnitPrice);
        Assert.Equal(90_000m, single.EffectiveRefundUnitPrice);
        Assert.Equal("Paracetamol 500mg", single.DrugName);
        Assert.True(single.IsReturnable);
    }

    private static Invoice CreateCompletedInvoice(
        int id,
        string invoiceCode,
        DateTime saleDate,
        int? customerId,
        IReadOnlyList<(int DrugId, int BatchId, int Quantity, decimal SellPrice, decimal CostPrice)> lines)
    {
        var invoice = new Invoice(invoiceCode, saleDate, createdByUserId: 3, customerId: customerId, id: id, createdAt: saleDate);
        foreach (var line in lines)
        {
            invoice.AddLineItem(line.DrugId, line.BatchId, line.Quantity, line.SellPrice, line.CostPrice, saleDate);
        }

        invoice.Complete(0, saleDate);
        return invoice;
    }
}
