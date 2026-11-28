using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/batches")]
public sealed class BatchesController : ControllerBase
{
    public sealed record MarkExpiredRequest(DateTime? ReferenceDate);

    private readonly InventoryBatchService _batchService;
    private readonly PharmacyAppConfig _config;

    public BatchesController(InventoryBatchService batchService, PharmacyAppConfig config)
    {
        _batchService = batchService;
        _config = config;
    }

    [HttpGet]
    public ActionResult<BatchManagementResult> Search(
        [FromQuery] DateTime? referenceDate = null,
        [FromQuery] int? warningDays = null,
        [FromQuery] string? keyword = null,
        [FromQuery] int? drugId = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] BatchStatus? status = null,
        [FromQuery] bool onlyInStock = false,
        [FromQuery] bool onlyNearExpiryOrExpired = false)
    {
        BatchManagementResult result = _batchService.SearchBatches(
            referenceDate: referenceDate ?? DateTime.Today,
            warningDays: warningDays ?? _config.NearExpiryWarningDays,
            keyword: keyword,
            drugId: drugId,
            drugGroupId: categoryId,
            status: status,
            onlyInStock: onlyInStock,
            onlyNearExpiryOrExpired: onlyNearExpiryOrExpired);

        return Ok(result);
    }

    [HttpPost("mark-expired")]
    public IActionResult MarkExpired([FromBody] MarkExpiredRequest? request)
    {
        DateTime refDate = request?.ReferenceDate ?? DateTime.Today;
        int markedCount = _batchService.MarkExpiredBatches(refDate, DateTime.Now);
        return Ok(new { markedCount });
    }
}
