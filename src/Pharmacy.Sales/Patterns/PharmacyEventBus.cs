using Pharmacy.Shared.Contracts;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Cài đặt GoF Observer Bus cầu nối liên phân hệ TV1 ↔ TV2.
/// Hỗ trợ Subscribe / Unsubscribe / Publish an toàn đa luồng bằng bản sao snapshot khi phát sự kiện.
/// </summary>
public sealed class PharmacyEventBus : IPharmacyEventBus
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<Type, List<object>> _subscribers = new();

    public void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        lock (_syncRoot)
        {
            Type eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out List<object>? list))
            {
                list = new List<object>();
                _subscribers[eventType] = list;
            }

            if (!list.Contains(observer))
            {
                list.Add(observer);
            }
        }
    }

    public void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        lock (_syncRoot)
        {
            Type eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out List<object>? list))
            {
                return;
            }

            list.Remove(observer);
            if (list.Count == 0)
            {
                _subscribers.Remove(eventType);
            }
        }
    }

    public void Publish<TEvent>(TEvent domainEvent)
    {
        if (domainEvent is null)
        {
            throw new ArgumentNullException(nameof(domainEvent));
        }

        IPharmacyEventObserver<TEvent>[] snapshot;
        lock (_syncRoot)
        {
            if (!_subscribers.TryGetValue(typeof(TEvent), out List<object>? list) || list.Count == 0)
            {
                return;
            }

            snapshot = list.OfType<IPharmacyEventObserver<TEvent>>().ToArray();
        }

        foreach (IPharmacyEventObserver<TEvent> observer in snapshot)
        {
            observer.Handle(domainEvent);
        }
    }

    public int GetSubscriberCount<TEvent>()
    {
        lock (_syncRoot)
        {
            return _subscribers.TryGetValue(typeof(TEvent), out List<object>? list) ? list.Count : 0;
        }
    }
}
