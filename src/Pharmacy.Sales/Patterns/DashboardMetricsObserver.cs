using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Events;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Bản chụp chỉ số Dashboard thời gian thực được cập nhật qua GoF Observer.
/// </summary>
public sealed record DashboardMetricsSnapshot(
    int CompletedInvoiceCount,
    int CancelledInvoiceCount,
    decimal TotalCompletedRevenue,
    decimal TotalCancelledAmount,
    decimal NetSessionRevenue,
    DateTime? LastUpdatedAt,
    IReadOnlyList<string> RecentActivities);

/// <summary>
/// GoF Observer phía TV2 lắng nghe InvoiceCompletedEvent, InvoiceCancelledEvent,
/// ReturnExchangeCompletedEvent &amp; ReturnExchangeCancelledEvent
/// để cập nhật KPI doanh thu thời gian thực cho Dashboard / Form báo cáo (luôn Detach khi đóng Form).
/// </summary>
public sealed class DashboardMetricsObserver :
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IPharmacyEventObserver<InvoiceCancelledEvent>,
    IPharmacyEventObserver<ReturnExchangeCompletedEvent>,
    IPharmacyEventObserver<ReturnExchangeCancelledEvent>,
    IDisposable
{
    private const int MaxRecentActivities = 50;

    private readonly IPharmacyEventBus _eventBus;
    private readonly object _syncRoot = new();
    private readonly Queue<string> _recentActivities = new();

    private int _completedCount;
    private int _cancelledCount;
    private decimal _completedRevenue;
    private decimal _cancelledAmount;
    private decimal _returnRefundAmount;
    private DateTime? _lastUpdatedAt;
    private bool _subscribed;

    public event Action<DashboardMetricsSnapshot>? MetricsChanged;

    public DashboardMetricsObserver(IPharmacyEventBus eventBus, bool autoSubscribe = true)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        _eventBus = eventBus;

        if (autoSubscribe)
        {
            Attach();
        }
    }

    public void Attach()
    {
        lock (_syncRoot)
        {
            if (_subscribed)
            {
                return;
            }

            _eventBus.Subscribe<InvoiceCompletedEvent>(this);
            _eventBus.Subscribe<InvoiceCancelledEvent>(this);
            _eventBus.Subscribe<ReturnExchangeCompletedEvent>(this);
            _eventBus.Subscribe<ReturnExchangeCancelledEvent>(this);
            _subscribed = true;
        }
    }

    public void Detach()
    {
        lock (_syncRoot)
        {
            if (!_subscribed)
            {
                return;
            }

            _eventBus.Unsubscribe<InvoiceCompletedEvent>(this);
            _eventBus.Unsubscribe<InvoiceCancelledEvent>(this);
            _eventBus.Unsubscribe<ReturnExchangeCompletedEvent>(this);
            _eventBus.Unsubscribe<ReturnExchangeCancelledEvent>(this);
            _subscribed = false;
        }
    }

    public void Handle(InvoiceCompletedEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        DashboardMetricsSnapshot snapshot;
        lock (_syncRoot)
        {
            _completedCount++;
            _completedRevenue += domainEvent.TotalAmount;
            _lastUpdatedAt = domainEvent.CompletedAt;

            EnqueueActivity(
                $"[{domainEvent.CompletedAt:HH:mm:ss}] Hoàn tất HĐ {domainEvent.InvoiceCode}: +{domainEvent.TotalAmount:#,##0} VNĐ");

            snapshot = BuildSnapshotUnsafe();
        }

        MetricsChanged?.Invoke(snapshot);
    }

    public void Handle(InvoiceCancelledEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        DashboardMetricsSnapshot snapshot;
        lock (_syncRoot)
        {
            _cancelledCount++;
            if (domainEvent.WasCompleted)
            {
                _cancelledAmount += domainEvent.TotalAmount;
            }
            _lastUpdatedAt = domainEvent.CancelledAt;

            string amountText = domainEvent.WasCompleted
                ? $"-{domainEvent.TotalAmount:#,##0} VNĐ"
                : "HĐ nháp (0 VNĐ)";
            EnqueueActivity(
                $"[{domainEvent.CancelledAt:HH:mm:ss}] Hủy HĐ {domainEvent.InvoiceCode}: {amountText} ({domainEvent.Reason})");

            snapshot = BuildSnapshotUnsafe();
        }

        MetricsChanged?.Invoke(snapshot);
    }

    public void Handle(ReturnExchangeCompletedEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        DashboardMetricsSnapshot snapshot;
        lock (_syncRoot)
        {
            _returnRefundAmount += domainEvent.TotalRefundAmount;
            _lastUpdatedAt = domainEvent.CompletedAt;

            EnqueueActivity(
                $"[{domainEvent.CompletedAt:HH:mm:ss}] Hoàn tất đổi trả {domainEvent.ReturnDocumentCode}: -{domainEvent.TotalRefundAmount:#,##0} VNĐ");

            snapshot = BuildSnapshotUnsafe();
        }

        MetricsChanged?.Invoke(snapshot);
    }

    public void Handle(ReturnExchangeCancelledEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        DashboardMetricsSnapshot snapshot;
        lock (_syncRoot)
        {
            if (domainEvent.WasCompleted)
            {
                _returnRefundAmount -= domainEvent.TotalRefundAmount;
            }
            _lastUpdatedAt = domainEvent.CancelledAt;

            string amountText = domainEvent.WasCompleted
                ? $"+{domainEvent.TotalRefundAmount:#,##0} VNĐ"
                : "Phiếu nháp (0 VNĐ)";
            EnqueueActivity(
                $"[{domainEvent.CancelledAt:HH:mm:ss}] Hủy đổi trả {domainEvent.ReturnDocumentCode}: {amountText}");

            snapshot = BuildSnapshotUnsafe();
        }

        MetricsChanged?.Invoke(snapshot);
    }

    public DashboardMetricsSnapshot GetSnapshot()
    {
        lock (_syncRoot)
        {
            return BuildSnapshotUnsafe();
        }
    }

    public void ResetSessionMetrics()
    {
        DashboardMetricsSnapshot snapshot;
        lock (_syncRoot)
        {
            _completedCount = 0;
            _cancelledCount = 0;
            _completedRevenue = 0m;
            _cancelledAmount = 0m;
            _returnRefundAmount = 0m;
            _lastUpdatedAt = null;
            _recentActivities.Clear();
            snapshot = BuildSnapshotUnsafe();
        }

        MetricsChanged?.Invoke(snapshot);
    }

    public void Dispose()
    {
        Detach();
    }

    private void EnqueueActivity(string entry)
    {
        _recentActivities.Enqueue(entry);
        while (_recentActivities.Count > MaxRecentActivities)
        {
            _recentActivities.Dequeue();
        }
    }

    private DashboardMetricsSnapshot BuildSnapshotUnsafe()
    {
        return new DashboardMetricsSnapshot(
            CompletedInvoiceCount: _completedCount,
            CancelledInvoiceCount: _cancelledCount,
            TotalCompletedRevenue: _completedRevenue,
            TotalCancelledAmount: _cancelledAmount,
            NetSessionRevenue: _completedRevenue - _cancelledAmount - _returnRefundAmount,
            LastUpdatedAt: _lastUpdatedAt,
            RecentActivities: _recentActivities.Reverse().ToList().AsReadOnly());
    }
}
