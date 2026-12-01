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
        IReadOnlyList<int> DrugIds);

    public sealed record CancelInvoiceRequest(string Reason);

    public sealed record ParsePrescriptionQrRequest(string QrPayload);

    private readonly SalesService _salesService;
    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly ClinicalSafetyAdvisor _clinicalSafetyAdvisor;
    private readonly PrescriptionScanService _scanService;

    public SalesController(
        SalesService salesService,
        PharmacyCheckoutFacade checkoutFacade,
        ClinicalSafetyAdvisor clinicalSafetyAdvisor,
        PrescriptionScanService scanService)
    {
        _salesService = salesService;
        _checkoutFacade = checkoutFacade;
        _clinicalSafetyAdvisor = clinicalSafetyAdvisor;
        _scanService = scanService;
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
        return Ok(_clinicalSafetyAdvisor.EvaluateCart(request.DrugIds ?? []));
    }

    [HttpGet("invoices")]
    public ActionResult<IReadOnlyList<Invoice>> SearchInvoices(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? customerId = null,
        [FromQuery] int? createdByUserId = null,
        [FromQuery] DocumentStatus? status = null,
        [FromQuery] string? keyword = null)
    {
        return Ok(_salesService.SearchInvoices(
            fromDate,
            toDate,
            customerId,
            createdByUserId,
            status,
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

    [HttpPost("parse-prescription-qr")]
    public ActionResult<PrescriptionScanResult> ParsePrescriptionQr([FromBody] ParsePrescriptionQrRequest request)
    {
        return Ok(_scanService.ParseQrPayload(request.QrPayload));
    }

    [HttpPost("scan-prescription-image")]
    [RequestSizeLimit(PrescriptionScanService.MaxImageBytes)]
    public async Task<ActionResult<PrescriptionScanResult>> ScanPrescriptionImage(
        [FromForm] IFormFile? image,
        [FromForm] string? extractedQrText = null,
        CancellationToken cancellationToken = default)
    {
        if (image is null || image.Length == 0)
        {
            return BadRequest(new { errorCode = "VALIDATION_ERROR", message = "Vui lòng chọn tệp ảnh đơn thuốc." });
        }

        await using var ms = new MemoryStream();
        await image.CopyToAsync(ms, cancellationToken);
        PrescriptionScanResult result = await _scanService.ScanImageAsync(
            ms.ToArray(),
            image.ContentType,
            cancellationToken,
            extractedQrText);
        return Ok(result);
    }
}
