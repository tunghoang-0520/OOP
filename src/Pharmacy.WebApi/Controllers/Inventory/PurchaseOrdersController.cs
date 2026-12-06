using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("imports")]
[ApiController]
[Route("api/purchase-orders")]
public sealed class PurchaseOrdersController : ControllerBase
{
    public sealed record PurchaseOrderLineInput(
        int DrugId,
        int OrderedQuantity,
        decimal EstimatedUnitPrice);

    public sealed record SavePurchaseOrderRequest(
        string OrderCode,
        DateTime DocumentDate,
        DateTime? ExpectedDeliveryDate,
        int SupplierId,
        string? Notes,
        IReadOnlyList<PurchaseOrderLineInput> Items);

    private readonly PurchaseOrderService _purchaseOrderService;
    private readonly ICurrentUserContext _userContext;

    public PurchaseOrdersController(
        PurchaseOrderService purchaseOrderService,
        ICurrentUserContext userContext)
    {
        _purchaseOrderService = purchaseOrderService;
        _userContext = userContext;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PurchaseOrder>> GetAll(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] PurchaseOrderStatus? status = null)
    {
        return Ok(_purchaseOrderService.GetAll(fromDate, toDate, supplierId, status));
    }

    [HttpGet("suggested-prices")]
    public ActionResult<IReadOnlyList<Pharmacy.Inventory.Repositories.SuggestedPurchasePrice>> GetSuggestedPrices(
        [FromQuery] int? supplierId = null)
    {
        return Ok(_purchaseOrderService.GetSuggestedPrices(supplierId));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PurchaseOrder> GetById(int id)
    {
        PurchaseOrder? purchaseOrder = _purchaseOrderService.GetById(id);
        return purchaseOrder is null ? NotFound() : Ok(purchaseOrder);
    }

    [HttpPost]
    public IActionResult CreateDraft([FromBody] SavePurchaseOrderRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Đơn đặt hàng phải có ít nhất 1 dòng thuốc.");
        }

        var purchaseOrder = new PurchaseOrder(
            orderCode: request.OrderCode,
            documentDate: request.DocumentDate,
            supplierId: request.SupplierId,
            createdByUserId: userId,
            expectedDeliveryDate: request.ExpectedDeliveryDate,
            orderStatus: PurchaseOrderStatus.Draft,
            notes: request.Notes);

        foreach (PurchaseOrderLineInput item in request.Items)
        {
            purchaseOrder.AddLineItem(item.DrugId, item.OrderedQuantity, item.EstimatedUnitPrice);
        }

        int id = _purchaseOrderService.CreateDraft(purchaseOrder);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateDraft(int id, [FromBody] SavePurchaseOrderRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Đơn đặt hàng phải có ít nhất 1 dòng thuốc.");
        }

        var purchaseOrder = new PurchaseOrder(
            orderCode: request.OrderCode,
            documentDate: request.DocumentDate,
            supplierId: request.SupplierId,
            createdByUserId: userId,
            expectedDeliveryDate: request.ExpectedDeliveryDate,
            orderStatus: PurchaseOrderStatus.Draft,
            notes: request.Notes,
            id: id);

        foreach (PurchaseOrderLineInput item in request.Items)
        {
            purchaseOrder.AddLineItem(item.DrugId, item.OrderedQuantity, item.EstimatedUnitPrice);
        }

        _purchaseOrderService.UpdateDraft(purchaseOrder);
        return Ok(new { message = "Cập nhật đơn đặt hàng nháp thành công." });
    }

    [HttpPost("{id:int}/approve")]
    public ActionResult<PurchaseOrder> Approve(int id)
    {
        PurchaseOrder approved = _purchaseOrderService.Approve(id, DateTime.Now);
        return Ok(approved);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<PurchaseOrder> Cancel(int id)
    {
        PurchaseOrder cancelled = _purchaseOrderService.Cancel(id, DateTime.Now);
        return Ok(cancelled);
    }
}
