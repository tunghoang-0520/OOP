namespace Pharmacy.Inventory.Services;

public sealed record StockCountLineInput(
    int BatchId,
    int ActualQuantity,
    string? Note = null);

public sealed record StockAdjustmentLineInput(
    int BatchId,
    int ActualQuantity);

public sealed record CreateStockAdjustmentCommand(
    string? AdjustmentCode,
    DateTime? DocumentDate,
    string Reason,
    string? Notes,
    IReadOnlyList<StockAdjustmentLineInput> Items);

public sealed record StockCountDiscrepancyItem(
    int BatchId,
    string DrugCode,
    string DrugName,
    string BatchNumber,
    DateTime ExpiryDate,
    int BookQuantity,
    int ActualQuantity,
    int VarianceQuantity,
    decimal HistoricalCostPrice,
    decimal ShortageLossValue,
    bool IsExpired,
    int SuggestedDisposalQuantity,
    string StatusLabel,
    string? Note);

public sealed record StockCountEvaluationResult(
    DateTime ReferenceDate,
    int TotalCountedBatches,
    int MatchedBatchCount,
    int ShortageBatchCount,
    int SurplusBatchCount,
    int ExpiredBatchCount,
    int TotalShortageUnits,
    decimal TotalShortageLossValue,
    IReadOnlyList<StockCountDiscrepancyItem> Items);
