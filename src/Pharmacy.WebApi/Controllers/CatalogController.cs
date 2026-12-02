using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Export;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("drugs")]
[ApiController]
[Route("api/catalog")]
public sealed class CatalogController : ControllerBase
{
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

    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;
    private readonly ISystemConfigProvider _systemConfigProvider;

    public CatalogController(
        CatalogService catalogService,
        ICurrentUserContext userContext,
        ISystemConfigProvider systemConfigProvider)
    {
        _catalogService = catalogService;
        _userContext = userContext;
        _systemConfigProvider = systemConfigProvider;
    }

    [HttpGet("inventory-rules")]
    public ActionResult<InventoryRulesRuntimeDto> GetInventoryRules()
    {
        RoleGuard.RequireAuthenticated(_userContext);
        SystemBusinessConfig cfg = _systemConfigProvider.Current;
        string[] units = cfg.StandardUnits
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return Ok(new InventoryRulesRuntimeDto(
            StandardUnits: units,
            DoseRoundingMode: cfg.DoseRoundingMode,
            DefaultMinStockThreshold: cfg.DefaultMinStockThreshold,
            DefaultMaxStockThreshold: cfg.DefaultMaxStockThreshold,
            DefaultStockOutStrategy: cfg.DefaultStockOutStrategy,
            NearExpiryWarningDays: cfg.NearExpiryWarningDays,
            NearExpiryLockDays: cfg.NearExpiryLockDays,
            AllowAdminOverrideNearExpiryLock: cfg.AllowAdminOverrideNearExpiryLock));
    }

    [HttpGet("categories")]
    public ActionResult<IReadOnlyList<DrugCategory>> GetCategories([FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.GetAllGroups(includeInactive));
    }

    [HttpPost("categories")]
    public IActionResult CreateCategory([FromBody] CreateCategoryRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        var category = new DrugCategory(request.GroupCode, request.GroupName, request.Description);
        int id = _catalogService.CreateGroup(category);
        return Ok(new { id });
    }

    [HttpPut("categories/{id:int}")]
    public IActionResult UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.UpdateGroup(id, request.GroupName, request.Description);
        return Ok(new { message = "Cập nhật nhóm thuốc thành công." });
    }

    [HttpPatch("categories/{id:int}/active")]
    public IActionResult SetCategoryActive(int id, [FromBody] SetActiveRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.SetGroupActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái nhóm thuốc thành công." });
    }

    [HttpGet("drugs")]
    public ActionResult<IReadOnlyList<DrugSummaryDto>> SearchDrugs(
        [FromQuery] string? keyword = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool onlyBelowMinStock = false,
        [FromQuery] bool includeInactive = false,
        [FromQuery] bool? isPrescriptionDrug = null)
    {
        return Ok(_catalogService.SearchDrugs(
            keyword: keyword,
            drugGroupId: categoryId,
            onlyBelowMinimum: onlyBelowMinStock,
            includeInactive: includeInactive,
            isPrescriptionDrug: isPrescriptionDrug));
    }

    [HttpPost("drugs")]
    public IActionResult CreateDrug([FromBody] CreateDrugRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        var drug = new Drug(
            drugCode: request.DrugCode,
            drugName: request.DrugName,
            drugGroupId: request.DrugGroupId,
            activeIngredient: request.ActiveIngredient,
            unit: request.Unit,
            listPrice: request.ListPrice,
            minimumStockLevel: request.MinimumStockLevel,
            storageCondition: request.StorageCondition,
            isReturnable: request.IsReturnable,
            barcode: request.Barcode,
            maximumStockLevel: request.MaximumStockLevel,
            nationalDrugCode: request.NationalDrugCode,
            registrationNumber: request.RegistrationNumber,
            dosageForm: request.DosageForm,
            concentration: request.Concentration,
            manufacturer: request.Manufacturer,
            countryOfOrigin: request.CountryOfOrigin,
            isPrescriptionDrug: request.IsPrescriptionDrug,
            shortName: request.ShortName,
            storageLocation: request.StorageLocation);
        ApplyAutoGppEnrichment(drug);
        int id = _catalogService.CreateDrug(drug);
        return Ok(new { id });
    }

    [HttpPut("drugs/{id:int}")]
    public IActionResult UpdateDrug(int id, [FromBody] UpdateDrugRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.UpdateDrug(
            drugId: id,
            drugName: request.DrugName,
            drugGroupId: request.DrugGroupId,
            activeIngredient: request.ActiveIngredient,
            unit: request.Unit,
            listPrice: request.ListPrice,
            minimumStockLevel: request.MinimumStockLevel,
            storageCondition: request.StorageCondition,
            isReturnable: request.IsReturnable,
            barcode: request.Barcode,
            maximumStockLevel: request.MaximumStockLevel,
            nationalDrugCode: request.NationalDrugCode,
            registrationNumber: request.RegistrationNumber,
            dosageForm: request.DosageForm,
            concentration: request.Concentration,
            manufacturer: request.Manufacturer,
            countryOfOrigin: request.CountryOfOrigin,
            isPrescriptionDrug: request.IsPrescriptionDrug,
            shortName: request.ShortName,
            storageLocation: request.StorageLocation);
        return Ok(new { message = "Cập nhật thuốc thành công." });
    }

    [HttpPatch("drugs/{id:int}/active")]
    public IActionResult SetDrugActive(int id, [FromBody] SetActiveRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.SetDrugActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái thuốc thành công." });
    }

    [HttpGet("drugs/units")]
    public ActionResult<IReadOnlyDictionary<int, IReadOnlyList<DrugUnitConversion>>> GetAllDrugUnitConversions()
    {
        return Ok(_catalogService.GetAllDrugUnitConversions());
    }

    [HttpGet("drugs/{id:int}/units")]
    public ActionResult<IReadOnlyList<DrugUnitConversion>> GetDrugUnitConversions(int id)
    {
        return Ok(_catalogService.GetDrugUnitConversions(id));
    }

    [HttpPut("drugs/{id:int}/units")]
    public ActionResult<IReadOnlyList<DrugUnitConversion>> SaveDrugUnitConversions(
        int id,
        [FromBody] SaveUnitConversionsRequest request)
    {
        var items = (request?.Items ?? [])
            .Select((x, idx) => new DrugUnitConversion(
                drugId: id,
                unitName: x.UnitName,
                conversionFactor: x.ConversionFactor,
                sellingPrice: x.SellingPrice,
                barcode: x.Barcode,
                isBaseUnit: x.IsBaseUnit,
                sortOrder: idx))
            .ToList();

        return Ok(_catalogService.SaveDrugUnitConversions(id, items));
    }

    [HttpGet("drugs/national-reference")]
    public ActionResult<IReadOnlyList<NationalDrugReferenceItem>> SearchNationalDrugReference([FromQuery] string? keyword = null)
    {
        return Ok(NationalDrugReferenceProvider.Search(keyword));
    }

    [HttpPost("drugs/auto-enrich-gpp")]
    public IActionResult AutoEnrichGppMetadata()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        IReadOnlyList<DrugSummaryDto> allDrugs = _catalogService.SearchDrugs(includeInactive: true);
        int enrichedCount = 0;
        int skippedCount = 0;

        foreach (DrugSummaryDto summary in allDrugs)
        {
            Drug? drug = _catalogService.GetDrugByCode(summary.DrugCode);
            if (drug is null)
            {
                skippedCount++;
                continue;
            }

            GppEnrichmentResult enrichment = NationalDrugReferenceProvider.BuildGppEnrichment(drug);
            if (!enrichment.HasChanges)
            {
                skippedCount++;
                continue;
            }

            _catalogService.UpdateDrug(
                drugId: drug.Id,
                drugName: drug.DrugName,
                drugGroupId: drug.DrugGroupId,
                activeIngredient: drug.ActiveIngredient,
                unit: drug.Unit,
                listPrice: drug.ListPrice,
                minimumStockLevel: drug.MinimumStockLevel,
                storageCondition: drug.StorageCondition,
                isReturnable: drug.IsReturnable,
                barcode: drug.Barcode,
                maximumStockLevel: drug.MaximumStockLevel,
                nationalDrugCode: enrichment.NationalDrugCode,
                registrationNumber: enrichment.RegistrationNumber,
                dosageForm: enrichment.DosageForm,
                concentration: enrichment.Concentration,
                manufacturer: enrichment.Manufacturer,
                countryOfOrigin: enrichment.CountryOfOrigin,
                isPrescriptionDrug: drug.IsPrescriptionDrug,
                shortName: enrichment.ShortName,
                storageLocation: enrichment.StorageLocation);
            enrichedCount++;
        }

        return Ok(new
        {
            totalScanned = allDrugs.Count,
            enrichedCount,
            skippedCount
        });
    }

    [HttpGet("drugs/export")]
    public IActionResult ExportDrugs(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? keyword = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool onlyBelowMinStock = false,
        [FromQuery] bool includeInactive = false,
        [FromQuery] bool? isPrescriptionDrug = null)
    {
        IReadOnlyList<DrugSummaryDto> drugs = _catalogService.SearchDrugs(
            keyword: keyword,
            drugGroupId: categoryId,
            onlyBelowMinimum: onlyBelowMinStock,
            includeInactive: includeInactive,
            isPrescriptionDrug: isPrescriptionDrug);

        byte[] content = DrugCatalogFileService.ExportDrugs(drugs, format);
        string normalizedFormat = (format ?? "xlsx").Trim().ToLowerInvariant();
        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

        if (normalizedFormat == "csv")
        {
            return File(content, "text/csv; charset=utf-8", $"danh-muc-thuoc-{timestamp}.csv");
        }

        return File(
            content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"danh-muc-thuoc-{timestamp}.xlsx");
    }

    [HttpPost("drugs/import")]
    public IActionResult ImportDrugs(IFormFile? file)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp .xlsx hoặc .csv để nhập danh mục thuốc.");
        }

        using Stream stream = file.OpenReadStream();
        IReadOnlyList<DrugImportRow> rows = DrugCatalogFileService.ParseImportFile(stream, file.FileName);

        int importedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;
        var errors = new List<object>();

        foreach (DrugImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, drugCode = row.DrugCode, message = row.ValidationError });
                continue;
            }

            try
            {
                bool existed = _catalogService.GetDrugByCode(row.DrugCode) is not null;
                var drug = new Drug(
                    drugCode: row.DrugCode,
                    drugName: row.DrugName,
                    drugGroupId: row.DrugGroupId,
                    activeIngredient: row.ActiveIngredient,
                    unit: row.Unit,
                    listPrice: row.ListPrice,
                    minimumStockLevel: row.MinimumStockLevel,
                    storageCondition: row.StorageCondition,
                    isReturnable: row.IsReturnable,
                    barcode: row.Barcode,
                    nationalDrugCode: row.NationalDrugCode,
                    registrationNumber: row.RegistrationNumber,
                    dosageForm: row.DosageForm,
                    concentration: row.Concentration,
                    manufacturer: row.Manufacturer,
                    countryOfOrigin: row.CountryOfOrigin,
                    isPrescriptionDrug: row.IsPrescriptionDrug,
                    shortName: row.ShortName,
                    storageLocation: row.StorageLocation);

                ApplyAutoGppEnrichment(drug);
                _catalogService.ImportDrugUpsert(drug);
                if (existed)
                {
                    updatedCount++;
                }
                else
                {
                    importedCount++;
                }
            }
            catch (PharmacyDomainException ex)
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, drugCode = row.DrugCode, message = ex.Message });
            }
        }

        return Ok(new { importedCount, updatedCount, skippedCount, errors });
    }

    [HttpGet("supplier-groups")]
    public ActionResult<IReadOnlyList<SupplierGroup>> GetSupplierGroups([FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.GetSupplierGroups(includeInactive));
    }

    [HttpPost("supplier-groups")]
    public IActionResult CreateSupplierGroup([FromBody] CreateSupplierGroupRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        var group = new SupplierGroup(request.GroupCode, request.GroupName, request.Description);
        int id = _catalogService.CreateSupplierGroup(group);
        return Ok(new { id });
    }

    [HttpPut("supplier-groups/{id:int}")]
    public IActionResult UpdateSupplierGroup(int id, [FromBody] UpdateSupplierGroupRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.UpdateSupplierGroup(id, request.GroupName, request.Description);
        return Ok(new { message = "Cập nhật nhóm nhà cung cấp thành công." });
    }

    [HttpPatch("supplier-groups/{id:int}/active")]
    public IActionResult SetSupplierGroupActive(int id, [FromBody] SetActiveRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.SetSupplierGroupActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái nhóm nhà cung cấp thành công." });
    }

    [RbacFeature("suppliers")]
    [HttpGet("suppliers")]
    public ActionResult<IReadOnlyList<Supplier>> GetSuppliers(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int? supplierGroupId = null)
    {
        return Ok(_catalogService.GetSuppliers(keyword, includeInactive, supplierGroupId));
    }

    [HttpGet("suppliers/export")]
    public IActionResult ExportSuppliers(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int? supplierGroupId = null)
    {
        IReadOnlyList<Supplier> suppliers = _catalogService.GetSuppliers(keyword, includeInactive, supplierGroupId);
        IReadOnlyDictionary<int, string> groupNames = _catalogService
            .GetSupplierGroups(includeInactive: true)
            .ToDictionary(g => g.Id, g => g.GroupName);

        byte[] content = SupplierCatalogFileService.ExportSuppliers(suppliers, groupNames);
        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

        return File(
            content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"danh-muc-nha-cung-cap-{timestamp}.xlsx");
    }

    [HttpPost("suppliers/import")]
    public IActionResult ImportSuppliers(IFormFile? file)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp .xlsx hoặc .csv để nhập danh mục nhà cung cấp.");
        }

        using Stream stream = file.OpenReadStream();
        IReadOnlyList<SupplierImportRow> rows = SupplierCatalogFileService.ParseImportFile(stream, file.FileName);

        Dictionary<string, SupplierGroup> groupByCode = _catalogService
            .GetSupplierGroups(includeInactive: true)
            .ToDictionary(g => g.GroupCode, StringComparer.OrdinalIgnoreCase);

        Dictionary<string, Supplier> existingByCode = _catalogService
            .GetSuppliers(includeInactive: true)
            .ToDictionary(s => s.SupplierCode, StringComparer.OrdinalIgnoreCase);

        int importedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;
        var errors = new List<object>();

        foreach (SupplierImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, supplierCode = row.SupplierCode, message = row.ValidationError });
                continue;
            }

            try
            {
                int? resolvedGroupId = row.SupplierGroupId;
                if (!resolvedGroupId.HasValue && !string.IsNullOrWhiteSpace(row.GroupCode))
                {
                    if (!groupByCode.TryGetValue(row.GroupCode, out SupplierGroup? group))
                    {
                        throw new ValidationDomainException($"Không tìm thấy nhóm nhà cung cấp có mã '{row.GroupCode}'.");
                    }

                    resolvedGroupId = group.Id;
                }

                if (existingByCode.TryGetValue(row.SupplierCode, out Supplier? existing))
                {
                    _catalogService.UpdateSupplier(
                        supplierId: existing.Id,
                        supplierName: row.SupplierName,
                        taxCode: row.TaxCode,
                        phoneNumber: row.PhoneNumber,
                        email: row.Email,
                        address: row.Address,
                        supplierGroupId: resolvedGroupId ?? existing.SupplierGroupId,
                        contactPerson: row.ContactPerson,
                        paymentTermDays: row.PaymentTermDays);
                    updatedCount++;
                }
                else
                {
                    var supplier = new Supplier(
                        supplierCode: row.SupplierCode,
                        supplierName: row.SupplierName,
                        taxCode: row.TaxCode,
                        phoneNumber: row.PhoneNumber,
                        email: row.Email,
                        address: row.Address,
                        supplierGroupId: resolvedGroupId,
                        contactPerson: row.ContactPerson,
                        paymentTermDays: row.PaymentTermDays);
                    _catalogService.CreateSupplier(supplier);
                    existingByCode[row.SupplierCode] = supplier;
                    importedCount++;
                }
            }
            catch (PharmacyDomainException ex)
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, supplierCode = row.SupplierCode, message = ex.Message });
            }
        }

        return Ok(new { importedCount, updatedCount, skippedCount, errors });
    }

    [RbacFeature("suppliers")]
    [HttpPost("suppliers")]
    public IActionResult CreateSupplier([FromBody] CreateSupplierRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        var supplier = new Supplier(
            supplierCode: request.SupplierCode,
            supplierName: request.SupplierName,
            taxCode: request.TaxCode,
            phoneNumber: request.PhoneNumber,
            email: request.Email,
            address: request.Address,
            supplierGroupId: request.SupplierGroupId,
            contactPerson: request.ContactPerson,
            paymentTermDays: request.PaymentTermDays);
        int id = _catalogService.CreateSupplier(supplier);
        return Ok(new { id });
    }

    [RbacFeature("suppliers")]
    [HttpPut("suppliers/{id:int}")]
    public IActionResult UpdateSupplier(int id, [FromBody] UpdateSupplierRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.UpdateSupplier(
            id,
            request.SupplierName,
            request.TaxCode,
            request.PhoneNumber,
            request.Email,
            request.Address,
            request.SupplierGroupId,
            request.ContactPerson,
            request.PaymentTermDays);
        return Ok(new { message = "Cập nhật nhà cung cấp thành công." });
    }

    [RbacFeature("suppliers")]
    [HttpPatch("suppliers/{id:int}/active")]
    public IActionResult SetSupplierActive(int id, [FromBody] SetActiveRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.SetSupplierActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái nhà cung cấp thành công." });
    }

    private static void ApplyAutoGppEnrichment(Drug drug)
    {
        GppEnrichmentResult enrichment = NationalDrugReferenceProvider.BuildGppEnrichment(drug);
        if (!enrichment.HasChanges)
        {
            return;
        }

        drug.UpdateDetails(
            drug.DrugName,
            drug.DrugGroupId,
            drug.ActiveIngredient,
            drug.Unit,
            storageCondition: drug.StorageCondition,
            isReturnable: drug.IsReturnable,
            barcode: drug.Barcode,
            nationalDrugCode: enrichment.NationalDrugCode,
            registrationNumber: enrichment.RegistrationNumber,
            dosageForm: enrichment.DosageForm,
            concentration: enrichment.Concentration,
            manufacturer: enrichment.Manufacturer,
            countryOfOrigin: enrichment.CountryOfOrigin,
            isPrescriptionDrug: drug.IsPrescriptionDrug,
            shortName: enrichment.ShortName,
            storageLocation: enrichment.StorageLocation);
    }
}
