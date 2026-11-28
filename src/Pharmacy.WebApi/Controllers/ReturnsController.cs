using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/returns")]
public sealed class ReturnsController : ControllerBase
{
    public sealed record CancelReturnRequest(string Reason);

    private readonly ReturnExchangeService _returnService;
    private readonly SalesService _salesService;

    public ReturnsController(ReturnExchangeService returnService, SalesService salesService)
    {
        _returnService = returnService;
        _salesService = salesService;
    }

    [HttpGet("eligible-invoices")]
    public ActionResult<IReadOnlyList<Invoice>> GetEligibleInvoices()
    {
        DateTime fromDate = DateTime.Today.AddDays(-ReturnReceipt.MaxReturnWindowDays);
        DateTime toDate = DateTime.Today;
        IReadOnlyList<Invoice> invoices = _salesService.SearchInvoices(
            fromDate: fromDate,
            toDate: toDate,
            status: DocumentStatus.Completed);

        return Ok(invoices.OrderByDescending(i => i.DocumentDate).ToList());
    }

    [HttpGet("invoices/{invoiceId:int}/returnable-lines")]
    public ActionResult<IReadOnlyList<ReturnableInvoiceLineDto>> GetReturnableLines(int invoiceId)
    {
        return Ok(_returnService.GetReturnableLinesForInvoice(invoiceId));
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<ReturnReceipt>> Search(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? originalInvoiceId = null,
        [FromQuery] ReturnExchangeType? transactionType = null,
        [FromQuery] DocumentStatus? status = null,
        [FromQuery] string? keyword = null)
    {
        return Ok(_returnService.Search(
            fromDate,
            toDate,
            originalInvoiceId,
            transactionType,
            status,
            keyword));
    }

    [HttpGet("{id:int}")]
    public ActionResult<ReturnReceipt> GetById(int id)
    {
        ReturnReceipt? receipt = _returnService.GetById(id);
        return receipt is null ? NotFound() : Ok(receipt);
    }

    [HttpPost]
    public ActionResult<ReturnExchangeResult> CreateAndComplete([FromBody] CreateReturnExchangeRequest request)
    {
        ReturnExchangeResult result = _returnService.CreateAndCompleteReturn(request);
        return Ok(result);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<ReturnReceipt> Cancel(int id, [FromBody] CancelReturnRequest request)
    {
        ReturnReceipt cancelled = _returnService.CancelReturn(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
