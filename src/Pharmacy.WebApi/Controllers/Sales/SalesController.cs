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

    public sealed record CancelInvoiceRequest(string Reason);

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
    private readonly ISystemConfigProvider _systemConfigProvider;
    private readonly ICurrentUserContext _userContext;

    public SalesController(
        SalesService salesService,
        PharmacyCheckoutFacade checkoutFacade,
        ISystemConfigProvider systemConfigProvider,
        ICurrentUserContext userContext)
    {
        _salesService = salesService;
        _checkoutFacade = checkoutFacade;
        _systemConfigProvider = systemConfigProvider;
        _userContext = userContext;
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
        return Ok(_salesService.SearchManagementSummaries(fromDate, toDate, status, paymentMethod, keyword));
    }

    [RbacFeature("invoices")]
    [HttpGet("invoices/{id:int}/detail")]
    public ActionResult<InvoiceManagementDetailDto> GetInvoiceManagementDetail(int id)
    {
        InvoiceManagementDetailDto? detail = _salesService.GetManagementDetail(id);
        return detail is null ? NotFound() : Ok(detail);
    }

    [RbacFeature("pos")]
    [HttpPost("invoices")]
    public ActionResult<CompleteSaleResult> CompleteSale([FromBody] CompleteSaleRequest request)
    {
        CompleteSaleResult result = _checkoutFacade.CompleteSale(request);
        return Ok(result);
    }

    [RbacFeature("invoices")]
    [HttpPost("invoices/{id:int}/cancel")]
    public ActionResult<Invoice> CancelInvoice(int id, [FromBody] CancelInvoiceRequest request)
    {
        Invoice cancelled = _salesService.CancelInvoice(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
