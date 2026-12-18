using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.FileServices;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

using Pharmacy.WebApi.Contracts;
using Pharmacy.WebApi.Middleware;
using Pharmacy.WebApi.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("drugs")]
[ApiController]
[Route("api/catalog")]
public sealed class CatalogController : ControllerBase
{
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
        CatalogImportCoordinator.ApplyAutoGppEnrichment(drug);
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
        GppAutoEnrichSummary summary = CatalogImportCoordinator.AutoEnrichGppMetadata(_catalogService);
        return Ok(new
        {
            totalScanned = summary.TotalScanned,
            enrichedCount = summary.EnrichedCount,
            skippedCount = summary.SkippedCount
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
        CatalogImportSummary summary = CatalogImportCoordinator.ImportDrugs(_catalogService, stream, file.FileName);
        return Ok(new
        {
            importedCount = summary.ImportedCount,
            updatedCount = summary.UpdatedCount,
            skippedCount = summary.SkippedCount,
            errors = summary.Errors
        });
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

    [RbacFeature("suppliers")]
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

    [RbacFeature("suppliers")]
    [HttpPost("suppliers/import")]
    public IActionResult ImportSuppliers(IFormFile? file)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp .xlsx hoặc .csv để nhập danh mục nhà cung cấp.");
        }

        using Stream stream = file.OpenReadStream();
        CatalogImportSummary summary = CatalogImportCoordinator.ImportSuppliers(_catalogService, stream, file.FileName);
        return Ok(new
        {
            importedCount = summary.ImportedCount,
            updatedCount = summary.UpdatedCount,
            skippedCount = summary.SkippedCount,
            errors = summary.Errors
        });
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
}
