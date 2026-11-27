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

        // Act & Assert 4 — Cross-Module LSP: truyền PhieuDoiTra (TV2) & PhieuNhap (TV1) vào DocumentAuditEngine (0 cast)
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
