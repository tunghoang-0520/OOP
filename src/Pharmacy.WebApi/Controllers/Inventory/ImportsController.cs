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
[Route("api/imports")]
public sealed class ImportsController : ControllerBase
{
    public sealed record ImportLineInput(
        int DrugId,
        string BatchNumber,
        DateTime ManufactureDate,
        DateTime ExpiryDate,
        int Quantity,
        decimal UnitImportPrice);

    public sealed record SaveImportDraftRequest(
        string ImportReceiptCode,
        DateTime DocumentDate,
        int SupplierId,
        string? Notes,
        IReadOnlyList<ImportLineInput> Items,
        decimal DiscountAmount = 0m,
        decimal VatPercent = 0m,
        decimal PaidAmount = 0m);

    public sealed record CancelImportRequest(string? Reason);

    private readonly ProcurementService _procurementService;
    private readonly ICurrentUserContext _userContext;

    public ImportsController(
        ProcurementService procurementService,
        ICurrentUserContext userContext)
    {
        _procurementService = procurementService;
        _userContext = userContext;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<ImportReceipt>> GetAll(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_procurementService.GetImports(fromDate, toDate, supplierId, status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<ImportReceipt> GetById(int id)
    {
        ImportReceipt? receipt = _procurementService.GetImportById(id);
        return receipt is null ? NotFound() : Ok(receipt);
    }

    [HttpPost]
    public IActionResult CreateDraft([FromBody] SaveImportDraftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu nhập kho phải có ít nhất 1 dòng thuốc.");
        }

        var receipt = new ImportReceipt(
            importReceiptCode: request.ImportReceiptCode,
            documentDate: request.DocumentDate,
            supplierId: request.SupplierId,
            createdByUserId: userId,
            status: DocumentStatus.Draft,
            notes: request.Notes);

        foreach (ImportLineInput item in request.Items)
        {
            receipt.AddLineItem(
                item.DrugId,
                item.BatchNumber,
                item.ManufactureDate,
                item.ExpiryDate,
                item.Quantity,
                item.UnitImportPrice);
        }

        receipt.SetFinancialTerms(request.DiscountAmount, request.VatPercent, request.PaidAmount);

        int id = _procurementService.CreateDraft(receipt);
        return Ok(new { id });
    }

    [HttpPut("{id:int}")]
    public IActionResult UpdateDraft(int id, [FromBody] SaveImportDraftRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu nhập kho phải có ít nhất 1 dòng thuốc.");
        }

        var receipt = new ImportReceipt(
            importReceiptCode: request.ImportReceiptCode,
            documentDate: request.DocumentDate,
            supplierId: request.SupplierId,
            createdByUserId: userId,
            status: DocumentStatus.Draft,
            notes: request.Notes,
            id: id);

        foreach (ImportLineInput item in request.Items)
        {
            receipt.AddLineItem(
                item.DrugId,
                item.BatchNumber,
                item.ManufactureDate,
                item.ExpiryDate,
                item.Quantity,
                item.UnitImportPrice);
        }

        receipt.SetFinancialTerms(request.DiscountAmount, request.VatPercent, request.PaidAmount);

        _procurementService.UpdateDraft(receipt);
        return Ok(new { message = "Cập nhật phiếu nhập nháp thành công." });
    }

    [HttpPost("{id:int}/approve")]
    public ActionResult<IReadOnlyList<DrugBatch>> Approve(int id)
    {
        IReadOnlyList<DrugBatch> batches = _procurementService.ApproveImport(id, DateTime.Now);
        return Ok(batches);
    }

    [HttpPost("{id:int}/cancel")]
    public IActionResult Cancel(int id, [FromBody] CancelImportRequest? request)
    {
        _procurementService.CancelImport(id, request?.Reason, DateTime.Now);
        return Ok(new { message = "Hủy phiếu nhập thành công." });
    }
}
