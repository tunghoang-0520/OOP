namespace Pharmacy.Shared.Events;

/// <summary>
/// Sự kiện thay đổi tồn kho để kích hoạt cảnh báo thiếu hàng / cận date.
/// </summary>
public sealed record StockChangedEvent(
    int DrugId,
    string DrugName,
    int CurrentStockQuantity,
    int MinimumStockLevel,
    string Reason,
    DateTime OccurredAt,
    DateTime? NearestExpiryDate = null);
