using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Events;

namespace Pharmacy.UnitTests.Sales;

public sealed class DashboardMetricsAndEventBusTests
{
    [Fact]
    public void DashboardMetricsObserver_TracksCompletedReturnExchangeAndDraftVsCompletedCancellations()
    {
        // Arrange
        var bus = new PharmacyEventBus();
        using var observer = new DashboardMetricsObserver(bus);
        var now = new DateTime(2026, 12, 1, 10, 0, 0);

        // Act & Assert — Completed invoice & return exchange adjust net revenue
        bus.Publish(new InvoiceCompletedEvent(1, "HD-001", null, 500_000m, now));
        bus.Publish(new ReturnExchangeCompletedEvent(10, "PDT-001", 1, null, 120_000m, true, now.AddMinutes(5)));
        Assert.Equal(380_000m, observer.GetSnapshot().NetSessionRevenue);

        bus.Publish(new ReturnExchangeCancelledEvent(10, "PDT-001", 1, 120_000m, now.AddMinutes(10), WasCompleted: true));
        Assert.Equal(500_000m, observer.GetSnapshot().NetSessionRevenue);

        // Act & Assert — Hủy hóa đơn Draft không được trừ oan doanh thu phiên
        bus.Publish(new InvoiceCancelledEvent(2, "HD-DRAFT", null, 300_000m, now.AddMinutes(12), "Hủy nháp", WasCompleted: false));
        DashboardMetricsSnapshot afterDraftCancel = observer.GetSnapshot();
        Assert.Equal(0m, afterDraftCancel.TotalCancelledAmount);
        Assert.Equal(500_000m, afterDraftCancel.NetSessionRevenue);

        // Act & Assert — Hủy hóa đơn Completed mới cộng vào TotalCancelledAmount và trừ NetSessionRevenue
        bus.Publish(new InvoiceCancelledEvent(1, "HD-001", null, 500_000m, now.AddMinutes(15), "Khách trả", WasCompleted: true));
        DashboardMetricsSnapshot afterCompletedCancel = observer.GetSnapshot();
        Assert.Equal(500_000m, afterCompletedCancel.TotalCancelledAmount);
        Assert.Equal(0m, afterCompletedCancel.NetSessionRevenue);

        // Act & Assert — Detach unsubscribes all event types
        observer.Detach();
        Assert.Equal(0, bus.GetSubscriberCount<InvoiceCompletedEvent>());
        Assert.Equal(0, bus.GetSubscriberCount<InvoiceCancelledEvent>());
        Assert.Equal(0, bus.GetSubscriberCount<ReturnExchangeCompletedEvent>());
        Assert.Equal(0, bus.GetSubscriberCount<ReturnExchangeCancelledEvent>());
    }

    [Fact]
    public void PharmacyEventBus_WhenOneSubscriberThrows_IsolatesErrorAndContinuesNotifyingOthers()
    {
        // Arrange
        var bus = new PharmacyEventBus();
        var throwingObserver = new ThrowingObserver<InvoiceCompletedEvent>();
        var healthyObserver = new RecordingObserver<InvoiceCompletedEvent>();

        bus.Subscribe(throwingObserver);
        bus.Subscribe(healthyObserver);

        var evt = new InvoiceCompletedEvent(99, "HD-099", null, 150_000m, new DateTime(2026, 12, 1, 11, 0, 0));

        // Act
        Exception? ex = Record.Exception(() => bus.Publish(evt));

        // Assert
        Assert.Null(ex);
        Assert.Single(healthyObserver.Events);
        Assert.Equal(99, healthyObserver.Events[0].InvoiceId);
    }

    private sealed class ThrowingObserver<TEvent> : IPharmacyEventObserver<TEvent>
    {
        public void Handle(TEvent domainEvent) => throw new InvalidOperationException("Simulated observer failure");
    }

    private sealed class RecordingObserver<TEvent> : IPharmacyEventObserver<TEvent>
    {
        public List<TEvent> Events { get; } = [];
        public void Handle(TEvent domainEvent) => Events.Add(domainEvent);
    }
}
