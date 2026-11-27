namespace Pharmacy.Shared.Events;

/// <summary>
/// Sự kiện hoàn tất thanh toán hóa đơn bán thuốc.
/// </summary>
public sealed record InvoiceCompletedEvent(
    int InvoiceId,
    string InvoiceCode,
    int? CustomerId,
    decimal TotalAmount,
    DateTime CompletedAt);
