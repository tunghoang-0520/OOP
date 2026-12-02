namespace Pharmacy.Shared.Contracts.Dtos;

/// <summary>
/// Thông tin tóm tắt thuốc và tồn khả dụng truyền sang phân hệ Bán thuốc.
/// </summary>
public sealed record DrugSummaryDto(
    int DrugId,
    string DrugCode,
    string DrugName,
    int DrugGroupId,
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
    string? NationalDrugCode = null,
    string? RegistrationNumber = null,
    string? DosageForm = null,
    string? Concentration = null,
    string? Manufacturer = null,
    string? CountryOfOrigin = null,
    bool IsPrescriptionDrug = false,
    string? ShortName = null,
    string? StorageLocation = null,
    int PendingReceiveQuantity = 0);
