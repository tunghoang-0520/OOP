using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/sales")]
public sealed class SalesController : ControllerBase
{
    public sealed record DiscountStrategyOptionDto(string Code, string DisplayName);

    public sealed record PreviewDiscountRequest(
        decimal Subtotal,
        string? StrategyCode,
        int? CustomerId,
        DateTime? SaleDate);

    public sealed record ClinicalSafetyRequest(
        IReadOnlyList<int> DrugIds,
        int? CustomerId);

    public sealed record CancelInvoiceRequest(string Reason);

    private readonly SalesService _salesService;
    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly ClinicalSafetyAdvisor _clinicalSafetyAdvisor;

    public SalesController(
        SalesService salesService,
        PharmacyCheckoutFacade checkoutFacade,
        ClinicalSafetyAdvisor clinicalSafetyAdvisor)
    {
        _salesService = salesService;
        _checkoutFacade = checkoutFacade;
        _clinicalSafetyAdvisor = clinicalSafetyAdvisor;
    }

    [HttpGet("discount-strategies")]
    public ActionResult<IReadOnlyList<DiscountStrategyOptionDto>> GetDiscountStrategies([FromQuery] DateTime? asOfDate = null)
    {
        var strategies = _salesService.GetAvailableDiscountStrategies(asOfDate)
            .Select(s => new DiscountStrategyOptionDto(s.Code, s.DisplayName))
            .ToList();
        return Ok(strategies);
    }

    [HttpPost("preview-discount")]
    public ActionResult<DiscountPreviewResult> PreviewDiscount([FromBody] PreviewDiscountRequest request)
    {
        return Ok(_salesService.PreviewDiscount(
            request.Subtotal,
            request.StrategyCode,
            request.CustomerId,
            request.SaleDate));
    }

    [HttpPost("clinical-safety")]
    public ActionResult<ClinicalSafetyReport> EvaluateClinicalSafety([FromBody] ClinicalSafetyRequest request)
    {
        return Ok(_clinicalSafetyAdvisor.EvaluateCart(request.DrugIds ?? [], request.CustomerId));
    }

    [HttpGet("invoices")]
    public ActionResult<IReadOnlyList<Invoice>> SearchInvoices(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? customerId = null,
        [FromQuery] int? createdByUserId = null,
        [FromQuery] DocumentStatus? status = null,
        [FromQuery] bool? isPrescriptionSale = null,
        [FromQuery] string? keyword = null)
    {
        return Ok(_salesService.SearchInvoices(
            fromDate,
            toDate,
            customerId,
            createdByUserId,
            status,
            isPrescriptionSale,
            keyword));
    }

    [HttpGet("invoices/{id:int}")]
    public ActionResult<Invoice> GetInvoiceById(int id)
    {
        Invoice? invoice = _salesService.GetById(id);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpPost("invoices")]
    public ActionResult<CompleteSaleResult> CompleteSale([FromBody] CompleteSaleRequest request)
    {
        CompleteSaleResult result = _checkoutFacade.CompleteSale(request);
        return Ok(result);
    }

    [HttpPost("invoices/{id:int}/cancel")]
    public ActionResult<Invoice> CancelInvoice(int id, [FromBody] CancelInvoiceRequest request)
    {
        Invoice cancelled = _salesService.CancelInvoice(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
