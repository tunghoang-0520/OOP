using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("debt-payments")]
[ApiController]
[Route("api/debt-payments")]
public sealed class DebtPaymentsController : ControllerBase
{
    public sealed record CreateDebtPaymentRequest(
        string PaymentCode,
        int SupplierId,
        decimal PaymentAmount,
        PaymentMethod PaymentMethod,
        string? ReferenceNumber,
        string? Notes,
        DateTime? PaymentDate);

    public sealed record CancelDebtPaymentRequest(string Reason);

    private readonly SupplierDebtPaymentService _debtPaymentService;

    public DebtPaymentsController(SupplierDebtPaymentService debtPaymentService)
    {
        _debtPaymentService = debtPaymentService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<SupplierDebtPayment>> GetAll(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? supplierId = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_debtPaymentService.GetPayments(fromDate, toDate, supplierId, status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<SupplierDebtPayment> GetById(int id)
    {
        SupplierDebtPayment? payment = _debtPaymentService.GetById(id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public ActionResult<SupplierDebtPayment> Create([FromBody] CreateDebtPaymentRequest request)
    {
        SupplierDebtPayment payment = _debtPaymentService.PaySupplierDebt(
            paymentCode: request.PaymentCode,
            supplierId: request.SupplierId,
            paymentAmount: request.PaymentAmount,
            paymentMethod: request.PaymentMethod,
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            paymentDate: request.PaymentDate);

        return Ok(payment);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<SupplierDebtPayment> Cancel(int id, [FromBody] CancelDebtPaymentRequest request)
    {
        SupplierDebtPayment cancelled = _debtPaymentService.CancelPayment(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
