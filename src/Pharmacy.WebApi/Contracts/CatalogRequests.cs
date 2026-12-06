namespace Pharmacy.WebApi.Contracts;

public sealed record CreateCategoryRequest(string GroupCode, string GroupName, string? Description);
public sealed record UpdateCategoryRequest(string GroupName, string? Description);
public sealed record SetActiveRequest(bool IsActive);

public sealed record CreateDrugRequest(
    string DrugCode,
    string DrugName,
    int DrugGroupId,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    string? StorageCondition = null,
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
    string? StorageLocation = null);

public sealed record UpdateDrugRequest(
    string DrugName,
    int DrugGroupId,
    string ActiveIngredient,
    string Unit,
    decimal ListPrice,
    int MinimumStockLevel,
    string? StorageCondition = null,
    bool? IsReturnable = null,
    string? Barcode = null,
    int? MaximumStockLevel = null,
    string? NationalDrugCode = null,
    string? RegistrationNumber = null,
    string? DosageForm = null,
    string? Concentration = null,
    string? Manufacturer = null,
    string? CountryOfOrigin = null,
    bool? IsPrescriptionDrug = null,
    string? ShortName = null,
    string? StorageLocation = null);

public sealed record CreateSupplierGroupRequest(string GroupCode, string GroupName, string? Description);
public sealed record UpdateSupplierGroupRequest(string GroupName, string? Description);

public sealed record CreateSupplierRequest(
    string SupplierCode,
    string SupplierName,
    string? TaxCode,
    string? PhoneNumber,
    string? Email,
    string? Address,
    int? SupplierGroupId = null,
    string? ContactPerson = null,
    int PaymentTermDays = 30);

public sealed record UpdateSupplierRequest(
    string SupplierName,
    string? TaxCode,
    string? PhoneNumber,
    string? Email,
    string? Address,
    int? SupplierGroupId = null,
    string? ContactPerson = null,
    int PaymentTermDays = 30);

public sealed record UnitConversionItemRequest(
    string UnitName,
    int ConversionFactor,
    decimal SellingPrice,
    string? Barcode = null,
    bool IsBaseUnit = false);

public sealed record SaveUnitConversionsRequest(IReadOnlyList<UnitConversionItemRequest> Items);

public sealed record InventoryRulesRuntimeDto(
    IReadOnlyList<string> StandardUnits,
    string DoseRoundingMode,
    int DefaultMinStockThreshold,
    int DefaultMaxStockThreshold,
    string DefaultStockOutStrategy,
    int NearExpiryWarningDays,
    int NearExpiryLockDays,
    bool AllowAdminOverrideNearExpiryLock);
