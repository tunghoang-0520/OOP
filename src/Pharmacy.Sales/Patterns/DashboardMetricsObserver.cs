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
/// GoF Observer phía TV2 lắng nghe InvoiceCompletedEvent &amp; InvoiceCancelledEvent
/// để cập nhật KPI doanh thu thời gian thực cho Dashboard / Form báo cáo (luôn Detach khi đóng Form).
/// </summary>
public sealed class DashboardMetricsObserver :
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IPharmacyEventObserver<InvoiceCancelledEvent>,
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
            _completedRevenue += domainEvent.TongThanhToan;
            _lastUpdatedAt = domainEvent.CompletedAt;

            EnqueueActivity(
                $"[{domainEvent.CompletedAt:HH:mm:ss}] Hoàn tất HĐ {domainEvent.MaHoaDon}: +{domainEvent.TongThanhToan:#,##0} VNĐ");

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
            _cancelledAmount += domainEvent.TongThanhToan;
            _lastUpdatedAt = domainEvent.CancelledAt;

            EnqueueActivity(
                $"[{domainEvent.CancelledAt:HH:mm:ss}] Hủy HĐ {domainEvent.MaHoaDon}: -{domainEvent.TongThanhToan:#,##0} VNĐ ({domainEvent.Reason})");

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
            NetSessionRevenue: _completedRevenue - _cancelledAmount,
            LastUpdatedAt: _lastUpdatedAt,
            RecentActivities: _recentActivities.Reverse().ToList().AsReadOnly());
    }
}
