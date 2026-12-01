namespace Pharmacy.Shared.Events;

/// <summary>
/// Sự kiện hủy hóa đơn và hoàn tồn kho thành công.
/// </summary>
public sealed record InvoiceCancelledEvent(
    int InvoiceId,
    string InvoiceCode,
    int? CustomerId,
    decimal TotalAmount,
    DateTime CancelledAt,
    string Reason,
    bool WasCompleted = true);
