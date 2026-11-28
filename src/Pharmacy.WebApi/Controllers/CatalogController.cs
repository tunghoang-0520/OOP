using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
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
        bool IsPrescriptionOnly);

    public sealed record UpdateDrugRequest(
        string DrugName,
        int DrugGroupId,
        string ActiveIngredient,
        string Unit,
        decimal ListPrice,
        int MinimumStockLevel,
        bool IsPrescriptionOnly);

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

    private readonly CatalogService _catalogService;

    public CatalogController(CatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet("categories")]
    public ActionResult<IReadOnlyList<DrugCategory>> GetCategories([FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.GetAllGroups(includeInactive));
    }

    [HttpPost("categories")]
    public IActionResult CreateCategory([FromBody] CreateCategoryRequest request)
    {
        var category = new DrugCategory(request.GroupCode, request.GroupName, request.Description);
        int id = _catalogService.CreateGroup(category);
        return Ok(new { id });
    }

    [HttpPut("categories/{id:int}")]
    public IActionResult UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
    {
        _catalogService.UpdateGroup(id, request.GroupName, request.Description);
        return Ok(new { message = "Cập nhật nhóm thuốc thành công." });
    }

    [HttpPatch("categories/{id:int}/active")]
    public IActionResult SetCategoryActive(int id, [FromBody] SetActiveRequest request)
    {
        _catalogService.SetGroupActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái nhóm thuốc thành công." });
    }

    [HttpGet("drugs")]
    public ActionResult<IReadOnlyList<DrugSummaryDto>> SearchDrugs(
        [FromQuery] string? keyword = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool? isPrescriptionOnly = null,
        [FromQuery] bool onlyBelowMinStock = false,
        [FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.SearchDrugs(
            keyword: keyword,
            drugGroupId: categoryId,
            isPrescriptionOnly: isPrescriptionOnly,
            onlyBelowMinimum: onlyBelowMinStock,
            includeInactive: includeInactive));
    }

    [HttpPost("drugs")]
    public IActionResult CreateDrug([FromBody] CreateDrugRequest request)
    {
        var drug = new Drug(
            drugCode: request.DrugCode,
            drugName: request.DrugName,
            drugGroupId: request.DrugGroupId,
            activeIngredient: request.ActiveIngredient,
            unit: request.Unit,
            listPrice: request.ListPrice,
            minimumStockLevel: request.MinimumStockLevel,
            isPrescriptionOnly: request.IsPrescriptionOnly);
        int id = _catalogService.CreateDrug(drug);
        return Ok(new { id });
    }

    [HttpPut("drugs/{id:int}")]
    public IActionResult UpdateDrug(int id, [FromBody] UpdateDrugRequest request)
    {
        _catalogService.UpdateDrug(
            id,
            request.DrugName,
            request.DrugGroupId,
            request.ActiveIngredient,
            request.Unit,
            request.ListPrice,
            request.MinimumStockLevel,
            request.IsPrescriptionOnly);
        return Ok(new { message = "Cập nhật thuốc thành công." });
    }

    [HttpPatch("drugs/{id:int}/active")]
    public IActionResult SetDrugActive(int id, [FromBody] SetActiveRequest request)
    {
        _catalogService.SetDrugActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái thuốc thành công." });
    }

    [HttpGet("suppliers")]
    public ActionResult<IReadOnlyList<Supplier>> GetSuppliers(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false)
    {
        return Ok(_catalogService.GetSuppliers(keyword, includeInactive));
    }

    [HttpPost("suppliers")]
    public IActionResult CreateSupplier([FromBody] CreateSupplierRequest request)
    {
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

    [HttpPut("suppliers/{id:int}")]
    public IActionResult UpdateSupplier(int id, [FromBody] UpdateSupplierRequest request)
    {
        _catalogService.UpdateSupplier(
            id,
            request.SupplierName,
            request.TaxCode,
            request.PhoneNumber,
            request.Email,
            request.Address);
        return Ok(new { message = "Cập nhật nhà cung cấp thành công." });
    }

    [HttpPatch("suppliers/{id:int}/active")]
    public IActionResult SetSupplierActive(int id, [FromBody] SetActiveRequest request)
    {
        _catalogService.SetSupplierActiveState(id, request.IsActive);
        return Ok(new { message = "Cập nhật trạng thái nhà cung cấp thành công." });
    }
}
