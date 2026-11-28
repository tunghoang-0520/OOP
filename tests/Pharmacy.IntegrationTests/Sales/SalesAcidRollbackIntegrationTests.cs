using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.IntegrationTests.Sales;

/// <summary>
/// Bộ Integration Tests chạy trên SQL Server thật (01_CreateSchema_3NF.sql + 02_SeedData_120Plus.sql)
/// kiểm chứng giao dịch nguyên tử ACID xuyên phân hệ TV1 ↔ TV2 cho IT02, IT04 và IT06.
/// </summary>
[Collection(SalesIntegrationCollection.Name)]
public sealed class SalesAcidRollbackIntegrationTests
{
    private readonly SalesIntegrationTestDatabase _db;

    public SalesAcidRollbackIntegrationTests(SalesIntegrationTestDatabase db)
    {
        _db = db;
    }

    [Fact]
    public void IT02_CancelCompletedInvoice_RestoresTv1BatchStockAndDeductsCustomerPointsInRealDb()
    {
        // Arrange — Nạp sạch Seed Data 190 dòng; HD #18 (HD-202611-007) lập 2026-11-30 22:00,
        // bán Lô #1 (SL 6, tồn seed 65) + Lô #2 (SL 4, tồn seed 22), KH #2 (KH002, 240 điểm Silver, cộng 56 điểm)
        _db.ResetToCleanSeed();

        DbInvoiceSnapshot? invoiceBefore = _db.GetInvoiceSnapshot(18);
        DbBatchSnapshot batch1Before = _db.GetBatchSnapshot(1);
        DbBatchSnapshot batch2Before = _db.GetBatchSnapshot(2);
        DbCustomerSnapshot customerBefore = _db.GetCustomerSnapshot(2);

        Assert.NotNull(invoiceBefore);
        Assert.Equal("HD-202611-007", invoiceBefore.InvoiceCode);
        Assert.Equal(DocumentStatus.Completed, invoiceBefore.Status);
        Assert.Equal(564_540m, invoiceBefore.TotalAmount);
        Assert.Equal(56, invoiceBefore.EarnedPoints);
        Assert.Equal(65, batch1Before.QuantityOnHand);
        Assert.Equal(22, batch2Before.QuantityOnHand);
        Assert.Equal(240, customerBefore.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerBefore.MemberTier);

        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsAdmin();

        var cancelledObserver = new RecordingObserver<InvoiceCancelledEvent>();
        scope.EventBus.Subscribe(cancelledObserver);

        var cancelTime = new DateTime(2026, 12, 1, 10, 0, 0); // Sau 12 giờ (<= biên 24h BR09)
        const string reason = "Khách yêu cầu trả hàng trong 12 giờ (IT02)";

        // Act — Admin gọi hủy hóa đơn Completed xuyên phân hệ TV2 -> TV1 trên SQL Server thật
        try
        {
            scope.SalesService.CancelInvoice(invoiceId: 18, reason: reason, cancelTime: cancelTime);
        }
        finally
        {
            scope.EventBus.Unsubscribe(cancelledObserver);
        }

        // Assert — Đọc lại từ kết nối SQL độc lập khẳng định Commit đầy đủ cả TV1 và TV2
        DbInvoiceSnapshot? invoiceAfter = _db.GetInvoiceSnapshot(18);
        DbBatchSnapshot batch1After = _db.GetBatchSnapshot(1);
        DbBatchSnapshot batch2After = _db.GetBatchSnapshot(2);
        DbCustomerSnapshot customerAfter = _db.GetCustomerSnapshot(2);

        Assert.NotNull(invoiceAfter);
        Assert.Equal(DocumentStatus.Cancelled, invoiceAfter.Status);
        Assert.Equal(1, invoiceAfter.CancelledByUserId);
        Assert.Equal(cancelTime, invoiceAfter.CancelledAt);
        Assert.Equal(reason, invoiceAfter.CancelReason);

        // Tồn kho từng lô bên TV1 hoàn đủ 65 + 6 = 71 và 22 + 4 = 26
        Assert.Equal(71, batch1After.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch1After.Status);
        Assert.Equal(26, batch2After.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch2After.Status);

        // Điểm khách hàng giảm chính xác 240 - 56 = 184 (vẫn Silver >= 100)
        Assert.Equal(184, customerAfter.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerAfter.MemberTier);

        // Observer phát sự kiện đúng 1 lần sau Commit
        InvoiceCancelledEvent published = Assert.Single(cancelledObserver.Events);
        Assert.Equal(18, published.InvoiceId);
        Assert.Equal("HD-202611-007", published.InvoiceCode);
        Assert.Equal(564_540m, published.TotalAmount);

        // Kiểm chứng thêm State Guard BR09 trên DB thật: hủy lần 2 phải ném InvalidStateTransitionException và không hoàn kho đúp
        Assert.Throws<InvalidStateTransitionException>(() =>
            scope.SalesService.CancelInvoice(invoiceId: 18, reason: "Hủy lặp lần 2", cancelTime: cancelTime.AddMinutes(5)));
        Assert.Equal(71, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(26, _db.GetBatchSnapshot(2).QuantityOnHand);
        Assert.Equal(184, _db.GetCustomerSnapshot(2).LoyaltyPoints);
    }

    [Fact]
    public void IT04_CompleteSale_WhenFaultInjectedAtLoyaltyStep_RollsBackTv1StockAndLeavesZeroOrphanRecords()
    {
        // Arrange — Nạp sạch Seed Data; dùng Đơn thuốc Rx Pending #4 (DT-202611-002, KH008 = 740đ Gold)
        // kê TH007 (SL 6 -> trừ Lô #15 tồn 48) và TH008 (SL 4 -> trừ Lô #11 tồn 25).
        // Tiêm FaultInjectingCustomerRepository nổ ở bước cuối UpdateLoyalty sau khi TV1 đã trừ kho & TV2 đã ghi HĐ + Prescription.
        _db.ResetToCleanSeed();

        Assert.Equal(48, _db.GetBatchSnapshot(15).QuantityOnHand);
        Assert.Equal(25, _db.GetBatchSnapshot(11).QuantityOnHand);
        Assert.Equal(18, _db.GetInvoiceCount());
        Assert.Equal(36, _db.GetInvoiceLineCount());
        Assert.Equal(PrescriptionStatus.Pending, _db.GetPrescriptionStatus(4));
        Assert.Equal(740, _db.GetCustomerSnapshot(8).LoyaltyPoints);

        FaultInjectingCustomerRepository? faultDecorator = null;
        using SalesIntegrationScope scope = _db.CreateScope(inner =>
        {
            faultDecorator = new FaultInjectingCustomerRepository(inner, failOnUpdateLoyalty: true);
            return faultDecorator;
        });
        scope.SignInAsPharmacist();

        var completedObserver = new RecordingObserver<InvoiceCompletedEvent>();
        scope.EventBus.Subscribe(completedObserver);

        var saleTime = new DateTime(2026, 12, 1, 9, 30, 0); // Trong hạn 5 ngày của DT-202611-002 (ngày kê 28/11)

        // Act — Gọi CompleteSale xuyên TV2 -> TV1; bước cuối UpdateLoyalty bị tiêm lỗi DataAccessException
        DataAccessException ex;
        try
        {
            ex = Assert.Throws<DataAccessException>(() =>
                scope.CheckoutFacade.CompleteSale(new CompleteSaleRequest(
                    InvoiceCode: "HD-IT04-ROLLBACK",
                    Items:
                    [
                        new SaleItemRequest(DrugId: 7, Quantity: 6),
                        new SaleItemRequest(DrugId: 8, Quantity: 4)
                    ],
                    CustomerId: 8,
                    PrescriptionId: 4,
                    DiscountStrategyCode: MemberTierDiscountStrategy.StrategyCode,
                    PaymentMethod: PaymentMethod.Cash,
                    Notes: "Kiểm chứng ACID Rollback xuyên phân hệ IT04",
                    SaleDate: saleTime)));
        }
        finally
        {
            scope.EventBus.Unsubscribe(completedObserver);
        }

        // Assert — Xác nhận lỗi được tiêm đúng bước cuối và toàn bộ giao dịch đã Rollback sạch
        Assert.Contains("FAULT_INJECTION", ex.Message);
        Assert.NotNull(faultDecorator);
        Assert.Equal(1, faultDecorator.InjectedFailureCount);
        Assert.False(scope.UnitOfWork.HasActiveTransaction);

        // Kiểm tra trực tiếp trên kết nối SQL độc lập: 0 dòng mồ côi, tồn TV1 & Prescription & Customer giữ nguyên 100%
        Assert.Equal(48, _db.GetBatchSnapshot(15).QuantityOnHand);
        Assert.Equal(25, _db.GetBatchSnapshot(11).QuantityOnHand);
        Assert.Equal(18, _db.GetInvoiceCount());
        Assert.Equal(36, _db.GetInvoiceLineCount());
        Assert.False(_db.InvoiceCodeExists("HD-IT04-ROLLBACK"));
        Assert.Equal(PrescriptionStatus.Pending, _db.GetPrescriptionStatus(4));

        DbCustomerSnapshot customerAfter = _db.GetCustomerSnapshot(8);
        Assert.Equal(740, customerAfter.LoyaltyPoints);
        Assert.Equal(CustomerTier.Gold, customerAfter.MemberTier);

        // Không phát sự kiện khi Transaction thất bại
        Assert.Empty(completedObserver.Events);
    }

    [Fact]
    public void IT06_CancelInvoice_WhenFaultInjectedAtLoyaltyStep_RollsBackInvoiceStatusAndTv1RestoredStock()
    {
        // Arrange — Nạp sạch Seed Data; hủy HD #18 (Completed) với FaultInjectingCustomerRepository nổ ở bước trừ điểm KH
        // sau khi SqlInvoiceRepository đã đổi Invoice=Cancelled và TV1 InventoryService đã hoàn tồn Lô #1 & Lô #2.
        _db.ResetToCleanSeed();

        Assert.Equal(DocumentStatus.Completed, _db.GetInvoiceSnapshot(18)!.Status);
        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(22, _db.GetBatchSnapshot(2).QuantityOnHand);
        Assert.Equal(240, _db.GetCustomerSnapshot(2).LoyaltyPoints);

        FaultInjectingCustomerRepository? faultDecorator = null;
        using SalesIntegrationScope scope = _db.CreateScope(inner =>
        {
            faultDecorator = new FaultInjectingCustomerRepository(inner, failOnUpdateLoyalty: true);
            return faultDecorator;
        });
        scope.SignInAsAdmin();

        var cancelledObserver = new RecordingObserver<InvoiceCancelledEvent>();
        scope.EventBus.Subscribe(cancelledObserver);

        // Act
        DataAccessException ex;
        try
        {
            ex = Assert.Throws<DataAccessException>(() =>
                scope.SalesService.CancelInvoice(
                    invoiceId: 18,
                    reason: "Kiểm chứng ACID Rollback hủy hóa đơn IT06",
                    cancelTime: new DateTime(2026, 12, 1, 10, 0, 0)));
        }
        finally
        {
            scope.EventBus.Unsubscribe(cancelledObserver);
        }

        // Assert — Xác nhận lỗi tiêm đúng bước cuối UpdateLoyalty và Rollback sạch 100%
        Assert.Contains("FAULT_INJECTION", ex.Message);
        Assert.NotNull(faultDecorator);
        Assert.Equal(1, faultDecorator.InjectedFailureCount);
        Assert.False(scope.UnitOfWork.HasActiveTransaction);

        // Đọc lại từ SQL Server độc lập: Invoice giữ nguyên Completed, tồn kho TV1 không bị cộng đúp, điểm KH giữ nguyên
        DbInvoiceSnapshot invoiceAfter = _db.GetInvoiceSnapshot(18)!;
        Assert.Equal(DocumentStatus.Completed, invoiceAfter.Status);
        Assert.Null(invoiceAfter.CancelledByUserId);
        Assert.Null(invoiceAfter.CancelledAt);
        Assert.Null(invoiceAfter.CancelReason);

        Assert.Equal(65, _db.GetBatchSnapshot(1).QuantityOnHand);
        Assert.Equal(22, _db.GetBatchSnapshot(2).QuantityOnHand);

        DbCustomerSnapshot customerAfter = _db.GetCustomerSnapshot(2);
        Assert.Equal(240, customerAfter.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerAfter.MemberTier);

        Assert.Empty(cancelledObserver.Events);
    }

    private sealed class RecordingObserver<TEvent> : IPharmacyEventObserver<TEvent>
    {
        public List<TEvent> Events { get; } = [];

        public void Handle(TEvent domainEvent) => Events.Add(domainEvent);
    }
}
