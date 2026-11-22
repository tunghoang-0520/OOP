namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Kênh phát/đăng ký sự kiện liên phân hệ (Observer Pattern cầu nối TV1 ↔ TV2).
/// </summary>
public interface IPharmacyEventBus
{
    void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);
    void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer);
    void Publish<TEvent>(TEvent domainEvent);
}
