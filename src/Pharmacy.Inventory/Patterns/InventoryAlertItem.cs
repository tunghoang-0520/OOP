namespace Pharmacy.Inventory.Patterns;

public enum InventoryAlertSeverity
{
    Info = 1,
    Warning = 2,
    Critical = 3
}

/// <summary>
/// Bản ghi cảnh báo kho thời gian thực hiển thị trên MainShell từ các Observer.
/// </summary>
public sealed record InventoryAlertItem(
    string Category,
    InventoryAlertSeverity Severity,
    int ThuocId,
    string Title,
    string Message,
    DateTime OccurredAt);
