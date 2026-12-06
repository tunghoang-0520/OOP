using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;

using Pharmacy.WebApi.Middleware;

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
        DateTime? SaleDate,
        IReadOnlyList<PreviewCartLine>? Items = null);

    public sealed record ClinicalSafetyRequest(
        IReadOnlyList<int> DrugIds,
        int? CustomerId = null,
        string? AllergyNotes = null);

    public sealed record CancelInvoiceRequest(string Reason);

    public sealed record ParsePrescriptionQrRequest(string QrPayload);

    public sealed record InvoiceManagementSummaryDto(
        int Id,
        string InvoiceCode,
        DateTime DocumentDate,
        int? CustomerId,
        string CustomerName,
        string? CustomerPhone,
        int? ShiftId,
        string? ShiftCode,
        int CreatedByUserId,
        string CreatedByUserName,
        PaymentMethod PaymentMethod,
        string DiscountStrategyCode,
        decimal Subtotal,
        decimal DiscountAmount,
        decimal TotalAmount,
        int EarnedPoints,
        DocumentStatus Status,
        string? CancelReason,
        string? CancelledByUserName,
        DateTime? CancelledAt,
        string? Notes,
        int ItemCount);

    public sealed record InvoiceManagementLineDto(
        int DrugId,
        string DrugCode,
        string DrugName,
        string Unit,
        int BatchId,
        int Quantity,
        decimal HistoricalUnitPrice,
        decimal HistoricalCostPrice,
        decimal LineTotal);

    public sealed record InvoiceManagementDetailDto(
        InvoiceManagementSummaryDto Header,
        IReadOnlyList<InvoiceManagementLineDto> Items);

    public sealed record SalesPricingTaxRulesDto(
        int RxProfitMarginPercent,
        int OtcProfitMarginPercent,
        int SupplementProfitMarginPercent,
        int CosmeticProfitMarginPercent,
        bool AllowStaffManualDiscount,
        int DrugVatRatePercent,
        int MedicalSupplyCosmeticVatRatePercent,
        int ReturnWindowDays,
        bool RequireOriginalInvoiceForReturn,
        int LoyaltyEarnAmountPerPoint,
        int LoyaltyPointRedemptionValue,
        int MaxLoyaltyRedeemPercent);

    private readonly SalesService _salesService;
    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly ClinicalSafetyAdvisor _clinicalSafetyAdvisor;
    private readonly PrescriptionScanService _scanService;
    private readonly ISystemConfigProvider _systemConfigProvider;
    private readonly ICurrentUserContext _userContext;
    private readonly ICustomerRepository _customerRepo;
    private readonly IUserRepository _userRepo;
    private readonly IWorkShiftRepository _shiftRepo;
    private readonly IInventoryQueryService _inventoryQueryService;

    public SalesController(
        SalesService salesService,
        PharmacyCheckoutFacade checkoutFacade,
        ClinicalSafetyAdvisor clinicalSafetyAdvisor,
        PrescriptionScanService scanService,
        ISystemConfigProvider systemConfigProvider,
        ICurrentUserContext userContext,
        ICustomerRepository customerRepo,
        IUserRepository userRepo,
        IWorkShiftRepository shiftRepo,
        IInventoryQueryService inventoryQueryService)
    {
        _salesService = salesService;
        _checkoutFacade = checkoutFacade;
        _clinicalSafetyAdvisor = clinicalSafetyAdvisor;
        _scanService = scanService;
        _systemConfigProvider = systemConfigProvider;
        _userContext = userContext;
        _customerRepo = customerRepo;
        _userRepo = userRepo;
        _shiftRepo = shiftRepo;
        _inventoryQueryService = inventoryQueryService;
    }

    [HttpGet("sales-rules")]
    public ActionResult<SalesPricingTaxRulesDto> GetSalesRules()
    {
        RoleGuard.RequireAuthenticated(_userContext);
        SystemBusinessConfig cfg = _systemConfigProvider.Current;
        return Ok(new SalesPricingTaxRulesDto(
            RxProfitMarginPercent: cfg.RxProfitMarginPercent,
            OtcProfitMarginPercent: cfg.OtcProfitMarginPercent,
            SupplementProfitMarginPercent: cfg.SupplementProfitMarginPercent,
            CosmeticProfitMarginPercent: cfg.CosmeticProfitMarginPercent,
            AllowStaffManualDiscount: cfg.AllowStaffManualDiscount,
            DrugVatRatePercent: cfg.DrugVatRatePercent,
            MedicalSupplyCosmeticVatRatePercent: cfg.MedicalSupplyCosmeticVatRatePercent,
            ReturnWindowDays: cfg.ReturnWindowDays,
            RequireOriginalInvoiceForReturn: cfg.RequireOriginalInvoiceForReturn,
            LoyaltyEarnAmountPerPoint: cfg.LoyaltyEarnAmountPerPoint,
            LoyaltyPointRedemptionValue: cfg.LoyaltyPointRedemptionValue,
            MaxLoyaltyRedeemPercent: cfg.MaxLoyaltyRedeemPercent));
    }

    [RbacFeature("pos")]
    [HttpGet("discount-strategies")]
    public ActionResult<IReadOnlyList<DiscountStrategyOptionDto>> GetDiscountStrategies([FromQuery] DateTime? asOfDate = null)
    {
        var strategies = _salesService.GetAvailableDiscountStrategies(asOfDate)
            .Select(s => new DiscountStrategyOptionDto(s.Code, s.DisplayName))
            .ToList();
        return Ok(strategies);
    }

    [RbacFeature("pos")]
    [HttpPost("preview-discount")]
    public ActionResult<DiscountPreviewResult> PreviewDiscount([FromBody] PreviewDiscountRequest request)
    {
        return Ok(_salesService.PreviewDiscount(
            request.Subtotal,
            request.StrategyCode,
            request.CustomerId,
            request.SaleDate,
            request.Items));
    }

    [RbacFeature("pos")]
    [HttpPost("clinical-safety")]
    public ActionResult<ClinicalSafetyReport> EvaluateClinicalSafety([FromBody] ClinicalSafetyRequest request)
    {
        return Ok(_clinicalSafetyAdvisor.EvaluateCart(
            request.DrugIds ?? [],
            request.CustomerId,
            request.AllergyNotes));
    }

    [RbacFeature("invoices")]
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

    [RbacFeature("invoices")]
    [HttpGet("invoices/{id:int}")]
    public ActionResult<Invoice> GetInvoiceById(int id)
    {
        Invoice? invoice = _salesService.GetById(id);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [RbacFeature("invoices")]
    [HttpGet("invoices/management")]
    public ActionResult<IReadOnlyList<InvoiceManagementSummaryDto>> SearchInvoicesForManagement(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DocumentStatus? status = null,
        [FromQuery] PaymentMethod? paymentMethod = null,
        [FromQuery] string? keyword = null)
    {
        IReadOnlyList<Invoice> invoices = _salesService.SearchInvoices(
            fromDate,
            toDate,
            customerId: null,
            createdByUserId: null,
            status: status,
            keyword: keyword);

        if (paymentMethod.HasValue)
        {
            invoices = invoices.Where(i => i.PaymentMethod == paymentMethod.Value).ToList();
        }

        var customerCache = new Dictionary<int, Customer?>();
        var userCache = new Dictionary<int, User?>();
        var shiftCache = new Dictionary<int, WorkShift?>();

        var result = invoices
            .Select(inv => MapInvoiceSummary(inv, customerCache, userCache, shiftCache))
            .ToList();

        return Ok(result);
    }

    [RbacFeature("invoices")]
    [HttpGet("invoices/{id:int}/detail")]
    public ActionResult<InvoiceManagementDetailDto> GetInvoiceManagementDetail(int id)
    {
        Invoice? invoice = _salesService.GetById(id);
        if (invoice is null)
        {
            return NotFound();
        }

        var customerCache = new Dictionary<int, Customer?>();
        var userCache = new Dictionary<int, User?>();
        var shiftCache = new Dictionary<int, WorkShift?>();
        var drugCache = new Dictionary<int, DrugSummaryDto?>();

        InvoiceManagementSummaryDto header = MapInvoiceSummary(invoice, customerCache, userCache, shiftCache);
        var lines = invoice.Items.Select(item =>
        {
            if (!drugCache.TryGetValue(item.DrugId, out DrugSummaryDto? drug))
            {
                drug = _inventoryQueryService.GetDrugInfo(item.DrugId);
                drugCache[item.DrugId] = drug;
            }

            return new InvoiceManagementLineDto(
                DrugId: item.DrugId,
                DrugCode: drug?.DrugCode ?? $"TH#{item.DrugId}",
                DrugName: drug?.DrugName ?? $"Thuốc #{item.DrugId}",
                Unit: drug?.Unit ?? "ĐV",
                BatchId: item.BatchId,
                Quantity: item.Quantity,
                HistoricalUnitPrice: item.HistoricalUnitPrice,
                HistoricalCostPrice: item.HistoricalCostPrice,
                LineTotal: item.Quantity * item.HistoricalUnitPrice);
        }).ToList();

        return Ok(new InvoiceManagementDetailDto(header, lines));
    }

    private InvoiceManagementSummaryDto MapInvoiceSummary(
        Invoice inv,
        Dictionary<int, Customer?> customerCache,
        Dictionary<int, User?> userCache,
        Dictionary<int, WorkShift?> shiftCache)
    {
        Customer? customer = null;
        if (inv.CustomerId.HasValue && !customerCache.TryGetValue(inv.CustomerId.Value, out customer))
        {
            customer = _customerRepo.GetById(inv.CustomerId.Value);
            customerCache[inv.CustomerId.Value] = customer;
        }

        if (!userCache.TryGetValue(inv.CreatedByUserId, out User? creator))
        {
            creator = _userRepo.GetById(inv.CreatedByUserId);
            userCache[inv.CreatedByUserId] = creator;
        }

        User? canceller = null;
        if (inv.CancelledByUserId.HasValue && !userCache.TryGetValue(inv.CancelledByUserId.Value, out canceller))
        {
            canceller = _userRepo.GetById(inv.CancelledByUserId.Value);
            userCache[inv.CancelledByUserId.Value] = canceller;
        }

        WorkShift? shift = null;
        if (inv.ShiftId.HasValue && !shiftCache.TryGetValue(inv.ShiftId.Value, out shift))
        {
            shift = _shiftRepo.GetById(inv.ShiftId.Value);
            shiftCache[inv.ShiftId.Value] = shift;
        }

        return new InvoiceManagementSummaryDto(
            Id: inv.Id,
            InvoiceCode: inv.InvoiceCode,
            DocumentDate: inv.DocumentDate,
            CustomerId: inv.CustomerId,
            CustomerName: customer?.FullName ?? "Khách lẻ",
            CustomerPhone: customer?.PhoneNumber,
            ShiftId: inv.ShiftId,
            ShiftCode: shift?.ShiftCode,
            CreatedByUserId: inv.CreatedByUserId,
            CreatedByUserName: creator is null ? $"User #{inv.CreatedByUserId}" : $"{creator.FullName} ({creator.Username})",
            PaymentMethod: inv.PaymentMethod,
            DiscountStrategyCode: inv.DiscountStrategyCode,
            Subtotal: inv.Subtotal,
            DiscountAmount: inv.DiscountAmount,
            TotalAmount: inv.TotalAmount,
            EarnedPoints: inv.EarnedPoints,
            Status: inv.Status,
            CancelReason: inv.CancelReason,
            CancelledByUserName: canceller is null ? null : $"{canceller.FullName} ({canceller.Username})",
            CancelledAt: inv.CancelledAt,
            Notes: inv.Notes,
            ItemCount: inv.Items.Count);
    }

    [RbacFeature("pos")]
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

    [RbacFeature("pos")]
    [HttpPost("parse-prescription-qr")]
    public ActionResult<PrescriptionScanResult> ParsePrescriptionQr([FromBody] ParsePrescriptionQrRequest request)
    {
        return Ok(_scanService.ParseQrPayload(request.QrPayload));
    }

    [RbacFeature("pos")]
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
