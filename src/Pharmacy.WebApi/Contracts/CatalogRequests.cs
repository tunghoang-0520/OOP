namespace Pharmacy.WebApi.Contracts;

public sealed record SetActiveRequest(bool IsActive);

public sealed record CreateDrugRequest(
    string DrugCode,
    string DrugName,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    string? StorageCondition = null,
    bool IsReturnable = true,
    string? Barcode = null,
    int? MaximumStockLevel = null,
    string? RegistrationNumber = null,
    string? DosageForm = null,
    string? Concentration = null,
    string? Manufacturer = null,
    bool IsPrescriptionDrug = false,
    string? StorageLocation = null);

public sealed record UpdateDrugRequest(
    string DrugName,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    string? StorageCondition = null,
    bool? IsReturnable = null,
    string? Barcode = null,
    int? MaximumStockLevel = null,
    string? RegistrationNumber = null,
    string? DosageForm = null,
    string? Concentration = null,
    string? Manufacturer = null,
    bool? IsPrescriptionDrug = null,
    string? StorageLocation = null);

public sealed record CreateSupplierRequest(
    string SupplierCode,
    string SupplierName,
    string? TaxCode,
    string? PhoneNumber,
    string? Email,
    string? Address,
    string? ContactPerson = null,
    int PaymentTermDays = 30);

public sealed record UpdateSupplierRequest(
    string SupplierName,
    string? TaxCode,
    string? PhoneNumber,
    string? Email,
    string? Address,
    string? ContactPerson = null,
    int PaymentTermDays = 30);

public sealed record UnitConversionItemRequest(
    string UnitName,
    int ConversionFactor,
    decimal SellingPrice,
    bool IsBaseUnit = false);

public sealed record SaveUnitConversionsRequest(IReadOnlyList<UnitConversionItemRequest> Items);

public sealed record InventoryRulesRuntimeDto(
    IReadOnlyList<string> StandardUnits,
    int DefaultMinStockThreshold,
    string DefaultStockOutStrategy,
    int NearExpiryWarningDays,
    int NearExpiryLockDays,
    bool AllowAdminOverrideNearExpiryLock);
