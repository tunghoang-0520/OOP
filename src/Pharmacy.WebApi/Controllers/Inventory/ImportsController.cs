using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.FileServices;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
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
        decimal PaidAmount = 0m,
        int? PurchaseOrderId = null);

    public sealed record CancelImportRequest(string? Reason);

    private readonly ProcurementService _procurementService;
    private readonly IDrugRepository _drugRepository;
    private readonly ICurrentUserContext _userContext;

    public ImportsController(
        ProcurementService procurementService,
        IDrugRepository drugRepository,
        ICurrentUserContext userContext)
    {
        _procurementService = procurementService;
        _drugRepository = drugRepository;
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
            notes: request.Notes,
            purchaseOrderId: request.PurchaseOrderId);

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
            id: id,
            purchaseOrderId: request.PurchaseOrderId);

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

    [HttpPost("import-excel")]
    public IActionResult ImportExcel(IFormFile? file)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp .xlsx hoặc .csv để nhập chi tiết phiếu nhập.");
        }

        using Stream stream = file.OpenReadStream();
        IReadOnlyList<ImportLineImportRow> rows = ImportReceiptFileService.ParseImportFile(stream, file.FileName);

        var items = new List<object>();
        var errors = new List<object>();

        foreach (ImportLineImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                errors.Add(new { rowNumber = row.RowNumber, drugCode = row.DrugCode, message = row.ValidationError });
                continue;
            }

            Drug? drug = _drugRepository.GetByCode(row.DrugCode);
            if (drug is null)
            {
                errors.Add(new { rowNumber = row.RowNumber, drugCode = row.DrugCode, message = $"Không tìm thấy thuốc có mã '{row.DrugCode}'." });
                continue;
            }

            if (!drug.IsActive)
            {
                errors.Add(new { rowNumber = row.RowNumber, drugCode = row.DrugCode, message = $"Thuốc '{drug.DrugName}' đã ngừng kinh doanh." });
                continue;
            }

            items.Add(new
            {
                drugId = drug.Id,
                drugCode = drug.DrugCode,
                drugName = drug.DrugName,
                unit = drug.Unit,
                batchNumber = row.BatchNumber,
                manufactureDate = row.ManufactureDate,
                expiryDate = row.ExpiryDate,
                quantity = row.Quantity,
                unitImportPrice = row.UnitImportPrice
            });
        }

        return Ok(new { items, errors });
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
