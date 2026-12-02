using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/customer-debt-payments")]
public sealed class CustomerDebtPaymentsController : ControllerBase
{
    public sealed record CreateCustomerDebtPaymentRequest(
        string PaymentCode,
        int CustomerId,
        decimal PaymentAmount,
        PaymentMethod PaymentMethod,
        string? ReferenceNumber,
        string? Notes,
        DateTime? PaymentDate);

    public sealed record CancelCustomerDebtPaymentRequest(string Reason);

    private readonly CustomerDebtPaymentService _debtPaymentService;

    public CustomerDebtPaymentsController(CustomerDebtPaymentService debtPaymentService)
    {
        _debtPaymentService = debtPaymentService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<CustomerDebtPayment>> Search(
        [FromQuery] int? customerId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DocumentStatus? status = null)
    {
        return Ok(_debtPaymentService.Search(customerId, fromDate, toDate, status));
    }

    [HttpGet("{id:int}")]
    public ActionResult<CustomerDebtPayment> GetById(int id)
    {
        CustomerDebtPayment? payment = _debtPaymentService.GetById(id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public ActionResult<CustomerDebtPayment> Create([FromBody] CreateCustomerDebtPaymentRequest request)
    {
        CustomerDebtPayment payment = _debtPaymentService.CreateAndComplete(
            paymentCode: request.PaymentCode,
            customerId: request.CustomerId,
            paymentAmount: request.PaymentAmount,
            paymentMethod: request.PaymentMethod,
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            paymentDate: request.PaymentDate);

        return Ok(payment);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<CustomerDebtPayment> Cancel(int id, [FromBody] CancelCustomerDebtPaymentRequest request)
    {
        CustomerDebtPayment cancelled = _debtPaymentService.Cancel(id, request.Reason, DateTime.Now);
        return Ok(cancelled);
    }
}
