using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Events;

namespace Pharmacy.Inventory.Patterns;

/// <summary>
/// Observer theo dõi tồn kho tối thiểu khi có biến động nhập/xuất/hủy qua IPharmacyEventBus.
/// </summary>
public sealed class LowStockAlertObserver : IPharmacyEventObserver<StockChangedEvent>, IDisposable
{
    private readonly IPharmacyEventBus _eventBus;
    private readonly Dictionary<int, InventoryAlertItem> _activeAlerts = new();
    private readonly object _syncRoot = new();
    private bool _subscribed;

    public event Action<IReadOnlyList<InventoryAlertItem>>? AlertsChanged;

    public LowStockAlertObserver(IPharmacyEventBus eventBus, bool autoSubscribe = true)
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

            _eventBus.Subscribe(this);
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

            _eventBus.Unsubscribe(this);
            _subscribed = false;
        }
    }

    public IReadOnlyList<InventoryAlertItem> GetCurrentAlerts()
    {
        lock (_syncRoot)
        {
            return _activeAlerts.Values
                .OrderByDescending(a => a.Severity)
                .ThenByDescending(a => a.OccurredAt)
                .ToList()
                .AsReadOnly();
        }
    }

    public void Handle(StockChangedEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        IReadOnlyList<InventoryAlertItem> snapshot;
        bool changed = false;

        lock (_syncRoot)
        {
            if (domainEvent.CurrentStockQuantity <= domainEvent.MinimumStockLevel)
            {
                InventoryAlertSeverity severity = domainEvent.CurrentStockQuantity == 0
                    ? InventoryAlertSeverity.Critical
                    : InventoryAlertSeverity.Warning;

                string title = domainEvent.CurrentStockQuantity == 0
                    ? $"Hết hàng: {domainEvent.DrugName}"
                    : $"Tồn thấp: {domainEvent.DrugName}";

                string message =
                    $"Tồn khả dụng: {domainEvent.CurrentStockQuantity:#,##0} (định mức: {domainEvent.MinimumStockLevel:#,##0}) — {domainEvent.Reason}.";

                _activeAlerts[domainEvent.DrugId] = new InventoryAlertItem(
                    Category: "Tồn kho tối thiểu",
                    Severity: severity,
                    DrugId: domainEvent.DrugId,
                    Title: title,
                    Message: message,
                    OccurredAt: domainEvent.OccurredAt);
                changed = true;
            }
            else if (_activeAlerts.Remove(domainEvent.DrugId))
            {
                changed = true;
            }

            snapshot = _activeAlerts.Values
                .OrderByDescending(a => a.Severity)
                .ThenByDescending(a => a.OccurredAt)
                .ToList()
                .AsReadOnly();
        }

        if (changed)
        {
            AlertsChanged?.Invoke(snapshot);
        }
    }

    public void Dispose()
    {
        Detach();
    }
}
