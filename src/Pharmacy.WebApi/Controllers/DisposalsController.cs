using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("disposals")]
[ApiController]
[Route("api/disposals")]
public sealed class DisposalsController : ControllerBase
{
    public sealed record DisposalLineInput(int BatchId, int DisposedQuantity, decimal HistoricalCostPrice);

    public sealed record SaveDisposalDraftRequest(
        string DisposalReceiptCode,
        DateTime DocumentDate,
        string DisposalReason,
        string? Notes,
        IReadOnlyList<DisposalLineInput> Items,
        DisposalType DisposalType = DisposalType.ExpiredOrDamaged);

    public sealed record EvaluateStockCountRequest(
        DateTime? ReferenceDate,
        IReadOnlyList<StockCountLineInput> Lines);

    public sealed record CreateStockAdjustmentRequest(
        string? AdjustmentCode,
        DateTime? DocumentDate,
        string Reason,
        string? Notes,
        IReadOnlyList<StockAdjustmentLineInput> Items);

    public sealed record CancelDisposalRequest(string? Reason);

    private readonly StockDisposalService _disposalService;
    private readonly ICurrentUserContext _userContext;

    public DisposalsController(StockDisposalService disposalService, ICurrentUserContext userContext)
    {
        _disposalService = disposalService;
        _userContext = userContext;
    }

    [HttpGet("disposable-batches")]
    public ActionResult<IReadOnlyList<StockBatchReportRow>> GetDisposableBatches()
    {
        return Ok(_disposalService.GetDisposableBatches());
    }

    [HttpPost("stock-count/evaluate")]
    public ActionResult<StockCountEvaluationResult> EvaluateStockCount([FromBody] EvaluateStockCountRequest request)
    {
        return Ok(_disposalService.EvaluateStockCount(request.Lines, request.ReferenceDate));
    }

    [HttpGet("stock-adjustments")]
    public ActionResult<IReadOnlyList<StockAdjustmentReceipt>> GetStockAdjustments(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_disposalService.GetStockAdjustments(fromDate, toDate, status));
    }

    [HttpPost("stock-adjustments")]
    public ActionResult<StockAdjustmentReceipt> CreateStockAdjustment([FromBody] CreateStockAdjustmentRequest request)
    {
        var command = new CreateStockAdjustmentCommand(
            AdjustmentCode: request.AdjustmentCode,
            DocumentDate: request.DocumentDate,
            Reason: request.Reason,
            Notes: request.Notes,
            Items: request.Items);

        StockAdjustmentReceipt receipt = _disposalService.BalanceStockCount(command, DateTime.Now);
        return Ok(receipt);
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<DisposalReceipt>> GetAll(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_disposalService.GetDisposals(fromDate, toDate, status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<DisposalReceipt> GetById(int id)
    {
        DisposalReceipt? receipt = _disposalService.GetDisposalById(id);
        return receipt is null ? NotFound() : Ok(receipt);
    }

    [HttpPost]
    public IActionResult CreateDraft([FromBody] SaveDisposalDraftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu xuất hủy phải có ít nhất 1 dòng lô thuốc.");
        }

        var receipt = new DisposalReceipt(
            disposalReceiptCode: request.DisposalReceiptCode,
            documentDate: request.DocumentDate,
            createdByUserId: userId,
            disposalReason: request.DisposalReason,
            status: DocumentStatus.Draft,
            notes: request.Notes,
            disposalType: request.DisposalType);

        foreach (DisposalLineInput item in request.Items)
        {
            receipt.AddLineItem(item.BatchId, item.DisposedQuantity, item.HistoricalCostPrice);
        }

        int id = _disposalService.CreateDraft(receipt);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateDraft(int id, [FromBody] SaveDisposalDraftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu xuất hủy phải có ít nhất 1 dòng lô thuốc.");
        }

        var receipt = new DisposalReceipt(
            disposalReceiptCode: request.DisposalReceiptCode,
            documentDate: request.DocumentDate,
            createdByUserId: userId,
            disposalReason: request.DisposalReason,
            status: DocumentStatus.Draft,
            notes: request.Notes,
            id: id,
            disposalType: request.DisposalType);

        foreach (DisposalLineInput item in request.Items)
        {
            receipt.AddLineItem(item.BatchId, item.DisposedQuantity, item.HistoricalCostPrice);
        }

        _disposalService.UpdateDraft(receipt);
        return Ok(new { message = "Cập nhật phiếu xuất hủy nháp thành công." });
    }

    [HttpPost("{id:int}/approve")]
    public IActionResult Approve(int id)
    {
        _disposalService.ApproveDisposal(id, DateTime.Now);
        return Ok(new { message = "Duyệt xuất hủy thành công." });
    }

    [HttpPost("{id:int}/cancel")]
    public IActionResult Cancel(int id, [FromBody] CancelDisposalRequest? request)
    {
        _disposalService.CancelDraft(id, request?.Reason, DateTime.Now);
        return Ok(new { message = "Hủy phiếu xuất hủy nháp thành công." });
    }
}
