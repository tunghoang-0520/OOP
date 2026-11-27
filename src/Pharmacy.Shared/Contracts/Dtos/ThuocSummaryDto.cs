namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Thông tin tóm tắt thuốc và tồn khả dụng truyền sang phân hệ Bán thuốc.
/// </summary>
public sealed record ThuocSummaryDto(
    int DrugId,
    string DrugCode,
    string DrugName,
    int DrugGroupId,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    bool IsPrescriptionOnly,
    int TotalAvailableStock,
    bool IsActive);
