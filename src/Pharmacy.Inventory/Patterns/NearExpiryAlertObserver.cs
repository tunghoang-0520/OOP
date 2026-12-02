using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Inventory.Patterns;

/// <summary>
/// Observer theo dõi lô thuốc cận hạn sử dụng / hết hạn và đồng bộ sự kiện hoàn tất hóa đơn từ TV2.
/// </summary>
public sealed class NearExpiryAlertObserver :
    IPharmacyEventObserver<StockChangedEvent>,
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IDisposable
{
    private readonly IPharmacyEventBus _eventBus;
    private readonly int _warningDays;
    private readonly Func<int>? _warningDaysProvider;
    private readonly Dictionary<int, InventoryAlertItem> _activeAlerts = new();
    private readonly object _syncRoot = new();
    private bool _subscribed;

    public DateTime? LastInvoiceCompletedAt { get; private set; }
    public string? LastInvoiceCode { get; private set; }

    public event Action<IReadOnlyList<InventoryAlertItem>>? AlertsChanged;

    public NearExpiryAlertObserver(
        IPharmacyEventBus eventBus,
        int warningDays = 30,
        bool autoSubscribe = true,
        Func<int>? warningDaysProvider = null)
    {
        ArgumentNullException.ThrowIfNull(eventBus);

        if (warningDays <= 0)
        {
            throw new ValidationDomainException("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        _eventBus = eventBus;
        _warningDays = warningDays;
        _warningDaysProvider = warningDaysProvider;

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

            _eventBus.Subscribe<StockChangedEvent>(this);
            _eventBus.Subscribe<InvoiceCompletedEvent>(this);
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

            _eventBus.Unsubscribe<StockChangedEvent>(this);
            _eventBus.Unsubscribe<InvoiceCompletedEvent>(this);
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
            DateTime refDate = domainEvent.OccurredAt.Date;
            if (domainEvent.CurrentStockQuantity > 0 && domainEvent.NearestExpiryDate.HasValue)
            {
                DateTime expiry = domainEvent.NearestExpiryDate.Value.Date;
                int daysRemaining = (expiry - refDate).Days;

                int effectiveWarningDays = _warningDaysProvider?.Invoke() ?? _warningDays;
                if (effectiveWarningDays <= 0)
                {
                    effectiveWarningDays = _warningDays;
                }

                if (daysRemaining <= effectiveWarningDays)
                {
                    InventoryAlertSeverity severity = daysRemaining <= 0
                        ? InventoryAlertSeverity.Critical
                        : InventoryAlertSeverity.Warning;

                    string title = daysRemaining <= 0
                        ? $"Lô hết hạn: {domainEvent.DrugName}"
                        : $"Lô cận date ({daysRemaining} ngày): {domainEvent.DrugName}";

                    string message =
                        $"HSD gần nhất: {expiry:dd/MM/yyyy} | Tồn khả dụng: {domainEvent.CurrentStockQuantity:#,##0}.";

                    _activeAlerts[domainEvent.DrugId] = new InventoryAlertItem(
                        Category: "Hạn sử dụng (FEFO)",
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

    public void Handle(InvoiceCompletedEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        IReadOnlyList<InventoryAlertItem> snapshot;
        lock (_syncRoot)
        {
            LastInvoiceCompletedAt = domainEvent.CompletedAt;
            LastInvoiceCode = domainEvent.InvoiceCode;

            snapshot = _activeAlerts.Values
                .OrderByDescending(a => a.Severity)
                .ThenByDescending(a => a.OccurredAt)
                .ToList()
                .AsReadOnly();
        }

        AlertsChanged?.Invoke(snapshot);
    }

    public void Dispose()
    {
        Detach();
    }
}
