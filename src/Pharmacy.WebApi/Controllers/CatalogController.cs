using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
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
        int? MaximumStockLevel = null);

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
        int? MaximumStockLevel = null);

    public sealed record CreateSupplierRequest(
        string SupplierCode,
        string SupplierName,
        string? TaxCode,
        string? PhoneNumber,
        string? Email,
        string? Address);

    public sealed record UpdateSupplierRequest(
        string SupplierName,
        string? TaxCode,
        string? PhoneNumber,
        string? Email,
        string? Address);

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
        [FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.SearchDrugs(
            keyword: keyword,
            drugGroupId: categoryId,
            onlyBelowMinimum: onlyBelowMinStock,
            includeInactive: includeInactive));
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
            maximumStockLevel: request.MaximumStockLevel);
        int id = _catalogService.CreateDrug(drug);
        return Ok(new { id });
    }

    [HttpPut("drugs/{id:int}")]
    public IActionResult UpdateDrug(int id, [FromBody] UpdateDrugRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _catalogService.UpdateDrug(
            id,
            request.DrugName,
            request.DrugGroupId,
            request.ActiveIngredient,
            request.Unit,
            request.ListPrice,
            request.MinimumStockLevel,
            request.StorageCondition,
            request.IsReturnable,
            request.Barcode,
            request.MaximumStockLevel);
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

    [RbacFeature("suppliers")]
    [HttpGet("suppliers")]
    public ActionResult<IReadOnlyList<Supplier>> GetSuppliers(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.GetSuppliers(keyword, includeInactive));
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
            address: request.Address);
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
            request.Address);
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
