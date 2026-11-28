using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Events;

namespace Pharmacy.WebApi.Services;

/// <summary>
/// Cầu nối GoF Observer (IPharmacyEventBus) sang Server-Sent Events (SSE) cho React UI.
/// Tự động Unsubscribe trong Dispose để không rò rỉ tài nguyên.
/// </summary>
public sealed class RealtimeEventBroadcaster :
    IPharmacyEventObserver<StockChangedEvent>,
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IPharmacyEventObserver<InvoiceCancelledEvent>,
    IDisposable
{
    private readonly IPharmacyEventBus _eventBus;
    private readonly ConcurrentDictionary<Guid, Channel<string>> _clients = new();
    private bool _disposed;

    public RealtimeEventBroadcaster(IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        _eventBus = eventBus;
        _eventBus.Subscribe<StockChangedEvent>(this);
        _eventBus.Subscribe<InvoiceCompletedEvent>(this);
        _eventBus.Subscribe<InvoiceCancelledEvent>(this);
    }

    public (Guid ClientId, ChannelReader<string> Reader) Subscribe()
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        _clients[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid clientId)
    {
        if (_clients.TryRemove(clientId, out var channel))
        {
            channel.Writer.TryComplete();
        }
    }

    public void Handle(StockChangedEvent domainEvent)
    {
        Broadcast("alerts-updated", new
        {
            type = "stock-changed",
            drugId = domainEvent.DrugId,
            drugName = domainEvent.DrugName,
            currentStockQuantity = domainEvent.CurrentStockQuantity,
            reason = domainEvent.Reason,
            occurredAt = domainEvent.OccurredAt
        });
    }

    public void Handle(InvoiceCompletedEvent domainEvent)
    {
        Broadcast("metrics-updated", new
        {
            type = "invoice-completed",
            invoiceId = domainEvent.InvoiceId,
            invoiceCode = domainEvent.InvoiceCode,
            totalAmount = domainEvent.TotalAmount,
            occurredAt = domainEvent.CompletedAt
        });
    }

    public void Handle(InvoiceCancelledEvent domainEvent)
    {
        Broadcast("metrics-updated", new
        {
            type = "invoice-cancelled",
            invoiceId = domainEvent.InvoiceId,
            invoiceCode = domainEvent.InvoiceCode,
            totalAmount = domainEvent.TotalAmount,
            occurredAt = domainEvent.CancelledAt
        });
    }

    private void Broadcast(string eventName, object payload)
    {
        string json = JsonSerializer.Serialize(new { eventName, payload });
        foreach (var pair in _clients)
        {
            pair.Value.Writer.TryWrite(json);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _eventBus.Unsubscribe<StockChangedEvent>(this);
        _eventBus.Unsubscribe<InvoiceCompletedEvent>(this);
        _eventBus.Unsubscribe<InvoiceCancelledEvent>(this);

        foreach (var pair in _clients)
        {
            pair.Value.Writer.TryComplete();
        }
        _clients.Clear();
        _disposed = true;
    }
}
