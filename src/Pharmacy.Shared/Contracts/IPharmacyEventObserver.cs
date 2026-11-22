namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Giao diện Observer tổng quát lắng nghe sự kiện miền qua EventBus.
/// </summary>
public interface IPharmacyEventObserver<in TEvent>
{
    void Handle(TEvent domainEvent);
}
