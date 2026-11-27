namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Kết quả phân bổ một lô thuốc theo FEFO kèm giá nhập lịch sử để snapshot vào ChiTietHoaDon.
/// </summary>
public sealed record BatchAllocationResult(
    int BatchId,
    int DrugId,
    string BatchNumber,
    DateTime ExpiryDate,
    int AllocatedQuantity,
    decimal HistoricalCostPrice);
