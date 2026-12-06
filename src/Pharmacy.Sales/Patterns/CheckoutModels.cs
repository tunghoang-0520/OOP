using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Patterns;

public sealed record SaleItemRequest(
    int DrugId,
    int Quantity,
    int? UnitConversionId = null,
    int ConversionRate = 1,
    decimal? OverrideUnitPrice = null);

public sealed record CompleteSaleRequest(
    string InvoiceCode,
    IReadOnlyList<SaleItemRequest> Items,
    int? CustomerId = null,
    string? DiscountStrategyCode = null,
    PaymentMethod PaymentMethod = PaymentMethod.Cash,
    string? Notes = null,
    DateTime? SaleDate = null,
    bool OverrideNearExpiryLock = false,
    int RedeemedPoints = 0,
    decimal ManualDiscountAmount = 0m);

public sealed record CompleteSaleResult(
    Invoice Invoice,
    int PointsEarned,
    CustomerTier? PreviousTier,
    CustomerTier? CurrentTier);
