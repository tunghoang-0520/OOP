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
        // Arrange — Nạp sạch Seed Data; HD #8 (HD-202612-001) lập 2026-12-01 09:00,
        // bán Lô #62 (TH062, SL 5, tồn seed 45), KH #2 (KH002, 240 điểm Silver, cộng 22 điểm)
        _db.ResetToCleanSeed();

        DbInvoiceSnapshot? invoiceBefore = _db.GetInvoiceSnapshot(8);
        DbBatchSnapshot batch62Before = _db.GetBatchSnapshot(62);
        DbCustomerSnapshot customerBefore = _db.GetCustomerSnapshot(2);

        Assert.NotNull(invoiceBefore);
        Assert.Equal("HD-202612-001", invoiceBefore.InvoiceCode);
        Assert.Equal(DocumentStatus.Completed, invoiceBefore.Status);
        Assert.Equal(225_000m, invoiceBefore.TotalAmount);
        Assert.Equal(22, invoiceBefore.EarnedPoints);
        Assert.Equal(45, batch62Before.QuantityOnHand);
        Assert.Equal(240, customerBefore.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerBefore.MemberTier);

        using SalesIntegrationScope scope = _db.CreateScope();
        scope.SignInAsAdmin();

        var cancelledObserver = new RecordingObserver<InvoiceCancelledEvent>();
        scope.EventBus.Subscribe(cancelledObserver);

        var cancelTime = new DateTime(2026, 12, 1, 10, 0, 0); // Sau 1 giờ (<= biên 24h BR09)
        const string reason = "Khách yêu cầu trả hàng trong 1 giờ (IT02)";

        // Act — Admin gọi hủy hóa đơn Completed xuyên phân hệ TV2 -> TV1 trên SQL Server thật
        try
        {
            scope.SalesService.CancelInvoice(invoiceId: 8, reason: reason, cancelTime: cancelTime);
        }
        finally
        {
            scope.EventBus.Unsubscribe(cancelledObserver);
        }

        // Assert — Đọc lại từ kết nối SQL độc lập khẳng định Commit đầy đủ cả TV1 và TV2
        DbInvoiceSnapshot? invoiceAfter = _db.GetInvoiceSnapshot(8);
        DbBatchSnapshot batch62After = _db.GetBatchSnapshot(62);
        DbCustomerSnapshot customerAfter = _db.GetCustomerSnapshot(2);

        Assert.NotNull(invoiceAfter);
        Assert.Equal(DocumentStatus.Cancelled, invoiceAfter.Status);
        Assert.Equal(1, invoiceAfter.CancelledByUserId);
        Assert.Equal(cancelTime, invoiceAfter.CancelledAt);
        Assert.Equal(reason, invoiceAfter.CancelReason);

        // Tồn kho từng lô bên TV1 hoàn đủ 45 + 5 = 50
        Assert.Equal(50, batch62After.QuantityOnHand);
        Assert.Equal(BatchStatus.Active, batch62After.Status);

        // Điểm khách hàng giảm chính xác 240 - 22 = 218 (vẫn Silver >= 100)
        Assert.Equal(218, customerAfter.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customerAfter.MemberTier);

        // Observer phát sự kiện đúng 1 lần sau Commit
        InvoiceCancelledEvent published = Assert.Single(cancelledObserver.Events);
        Assert.Equal(8, published.InvoiceId);
        Assert.Equal("HD-202612-001", published.InvoiceCode);
        Assert.Equal(225_000m, published.TotalAmount);

        // Kiểm chứng thêm State Guard BR09 trên DB thật: hủy lần 2 phải ném InvalidStateTransitionException và không hoàn kho đúp
        Assert.Throws<InvalidStateTransitionException>(() =>
            scope.SalesService.CancelInvoice(invoiceId: 8, reason: "Hủy lặp lần 2", cancelTime: cancelTime.AddMinutes(5)));
        Assert.Equal(50, _db.GetBatchSnapshot(62).QuantityOnHand);
        Assert.Equal(218, _db.GetCustomerSnapshot(2).LoyaltyPoints);
    }

    [Fact]
    public void IT04_CompleteSale_WhenFaultInjectedAtLoyaltyStep_RollsBackTv1StockAndLeavesZeroOrphanRecords()
    {
        // Arrange — Nạp sạch Seed Data; bán cho KH008 (740đ Gold)
        // TH007 (SL 6 -> trừ Lô #7 tồn 40) và TH008 (SL 4 -> trừ Lô #8 tồn 50).
        // Tiêm FaultInjectingCustomerRepository nổ ở bước cuối UpdateLoyalty sau khi TV1 đã trừ kho & TV2 đã ghi HĐ.
        _db.ResetToCleanSeed();

        Assert.Equal(40, _db.GetBatchSnapshot(7).QuantityOnHand);
        Assert.Equal(50, _db.GetBatchSnapshot(8).QuantityOnHand);
        Assert.Equal(8, _db.GetInvoiceCount());
        Assert.Equal(8, _db.GetInvoiceLineCount());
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

        // Kiểm tra trực tiếp trên kết nối SQL độc lập: 0 dòng mồ côi, tồn TV1 & Customer giữ nguyên 100%
        Assert.Equal(40, _db.GetBatchSnapshot(7).QuantityOnHand);
        Assert.Equal(50, _db.GetBatchSnapshot(8).QuantityOnHand);
        Assert.Equal(8, _db.GetInvoiceCount());
        Assert.Equal(8, _db.GetInvoiceLineCount());
        Assert.False(_db.InvoiceCodeExists("HD-IT04-ROLLBACK"));

        DbCustomerSnapshot customerAfter = _db.GetCustomerSnapshot(8);
        Assert.Equal(740, customerAfter.LoyaltyPoints);
        Assert.Equal(CustomerTier.Gold, customerAfter.MemberTier);

        // Không phát sự kiện khi Transaction thất bại
        Assert.Empty(completedObserver.Events);
    }

    [Fact]
    public void IT06_CancelInvoice_WhenFaultInjectedAtLoyaltyStep_RollsBackInvoiceStatusAndTv1RestoredStock()
    {
        // Arrange — Nạp sạch Seed Data; hủy HD #8 (Completed) với FaultInjectingCustomerRepository nổ ở bước trừ điểm KH
        // sau khi SqlInvoiceRepository đã đổi Invoice=Cancelled và TV1 InventoryService đã hoàn tồn Lô #62.
        _db.ResetToCleanSeed();

        Assert.Equal(DocumentStatus.Completed, _db.GetInvoiceSnapshot(8)!.Status);
        Assert.Equal(45, _db.GetBatchSnapshot(62).QuantityOnHand);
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
                    invoiceId: 8,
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
        DbInvoiceSnapshot invoiceAfter = _db.GetInvoiceSnapshot(8)!;
        Assert.Equal(DocumentStatus.Completed, invoiceAfter.Status);
        Assert.Null(invoiceAfter.CancelledByUserId);
        Assert.Null(invoiceAfter.CancelledAt);
        Assert.Null(invoiceAfter.CancelReason);

        Assert.Equal(45, _db.GetBatchSnapshot(62).QuantityOnHand);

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
