namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Kênh phát/đăng ký sự kiện 
/// </summary>
public interface IPharmacyEventBus
{
    void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);
    void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);
    void Publish<TEvent>(TEvent domainEvent);
}
