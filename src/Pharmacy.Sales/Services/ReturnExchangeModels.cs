using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Services;

public sealed record ReturnExchangeItemRequest(
    int DrugId,
    int BatchId,
    int ReturnedQuantity,
    bool RestockToInventory = true);

public sealed record CreateReturnExchangeRequest(
    string ReturnDocumentCode,
    int OriginalInvoiceId,
    ReturnExchangeType TransactionType,
    string Reason,
    IReadOnlyList<ReturnExchangeItemRequest> Items,
    string? Notes = null,
    DateTime? ReturnDate = null);

public sealed record ReturnExchangeResult(
    ReturnReceipt ReturnDocument,
    int PointsDeducted,
    int RestoredBatchCount);

public sealed record ReturnableInvoiceLineDto(
    int DrugId,
    int BatchId,
    int PurchasedQuantity,
    int AlreadyReturnedQuantity,
    int RemainingReturnableQuantity,
    decimal HistoricalUnitPrice,
    decimal EffectiveRefundUnitPrice = 0m,
    string? DrugName = null,
    string StorageCondition = "Thường",
    bool IsReturnable = true);
