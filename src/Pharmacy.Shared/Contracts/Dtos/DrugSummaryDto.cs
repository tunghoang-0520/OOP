namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Thông tin tóm tắt thuốc và tồn khả dụng truyền sang phân hệ Bán thuốc.
/// </summary>
public sealed record DrugSummaryDto(
    int DrugId,
    string DrugCode,
    string DrugName,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    int TotalAvailableStock,
    bool IsActive,
    string StorageCondition = "Thường",
    bool IsReturnable = true,
    string? Barcode = null,
    int? MaximumStockLevel = null,
    string? RegistrationNumber = null,
    string? DosageForm = null,
    string? Concentration = null,
    string? Manufacturer = null,
    bool IsPrescriptionDrug = false,
    string? StorageLocation = null);
