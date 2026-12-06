using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("imports")]
[ApiController]
[Route("api/supplier-returns")]
public sealed class SupplierReturnsController : ControllerBase
{
    public sealed record CreateSupplierReturnRequest(
        string ReturnCode,
        int SupplierId,
        string Reason,
        IReadOnlyList<SupplierReturnItemInput> Items,
        string? Notes = null,
        DateTime? DocumentDate = null);

    public sealed record CancelSupplierReturnRequest(string Reason);

    private readonly SupplierReturnService _supplierReturnService;

    public SupplierReturnsController(SupplierReturnService supplierReturnService)
    {
        _supplierReturnService = supplierReturnService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<SupplierReturnReceipt>> GetAll(
        [FromQuery] int? supplierId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_supplierReturnService.Search(supplierId, fromDate, toDate, status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<SupplierReturnReceipt> GetById(int id)
    {
        SupplierReturnReceipt? receipt = _supplierReturnService.GetById(id);
        return receipt is null ? NotFound() : Ok(receipt);
    }

    [HttpPost]
    public ActionResult<SupplierReturnReceipt> Create([FromBody] CreateSupplierReturnRequest request)
    {
        SupplierReturnReceipt created = _supplierReturnService.CreateAndComplete(
            returnCode: request.ReturnCode,
            supplierId: request.SupplierId,
            reason: request.Reason,
            items: request.Items,
            notes: request.Notes,
            documentDate: request.DocumentDate);

        return Ok(created);
    }

    [HttpPost("{id:int}/complete")]
    public ActionResult<SupplierReturnReceipt> Complete(int id)
    {
        SupplierReturnReceipt completed = _supplierReturnService.CompleteDraft(id);
        return Ok(completed);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<SupplierReturnReceipt> Cancel(int id, [FromBody] CancelSupplierReturnRequest request)
    {
        SupplierReturnReceipt cancelled = _supplierReturnService.Cancel(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
