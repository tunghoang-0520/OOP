using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("customers")]
[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    public sealed record CreateCustomerRequest(
        string CustomerCode,
        string FullName,
        string? PhoneNumber,
        int? CustomerGroupId = null,
        DateTime? DateOfBirth = null,
        byte? Gender = null,
        string? Address = null,
        string? CitizenId = null,
        string? HealthInsuranceNumber = null,
        string? AllergyNotes = null,
        decimal CurrentDebt = 0m);

    public sealed record UpdateCustomerRequest(
        string FullName,
        string? PhoneNumber,
        int? CustomerGroupId = null,
        DateTime? DateOfBirth = null,
        byte? Gender = null,
        string? Address = null,
        string? CitizenId = null,
        string? HealthInsuranceNumber = null,
        string? AllergyNotes = null,
        decimal? CurrentDebt = null);

    public sealed record SetActiveRequest(bool IsActive);

    public sealed record QuickCreateCustomerRequest(
        string PhoneNumber,
        string FullName);

    private readonly CustomerService _customerService;

    public CustomersController(CustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<Customer>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] CustomerTier? tier = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int? customerGroupId = null)
    {
        return Ok(_customerService.Search(keyword, tier, includeInactive ? null : true, customerGroupId));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Customer> GetById(int id)
    {
        Customer? customer = _customerService.GetById(id);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet("by-phone")]
    public ActionResult<Customer> GetByPhone([FromQuery] string phone)
    {
        Customer? customer = _customerService.GetByPhone(phone);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost("quick")]
    public ActionResult<Customer> QuickCreate([FromBody] QuickCreateCustomerRequest request)
    {
        Customer customer = _customerService.QuickCreateByPhone(request.PhoneNumber, request.FullName);
        return Ok(customer);
    }

    [HttpPost]
    public ActionResult<Customer> Create([FromBody] CreateCustomerRequest request)
    {
        Customer customer = _customerService.CreateCustomer(
            request.CustomerCode,
            request.FullName,
            request.PhoneNumber,
            request.CustomerGroupId,
            request.DateOfBirth,
            request.Gender,
            request.Address,
            request.CitizenId,
            request.HealthInsuranceNumber,
            request.AllergyNotes,
            request.CurrentDebt);
        return Ok(customer);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Customer> Update(int id, [FromBody] UpdateCustomerRequest request)
    {
        Customer customer = _customerService.UpdateCustomer(
            id,
            request.FullName,
            request.PhoneNumber,
            request.CustomerGroupId,
            request.DateOfBirth,
            request.Gender,
            request.Address,
            request.CitizenId,
            request.HealthInsuranceNumber,
            request.AllergyNotes,
            request.CurrentDebt);
        return Ok(customer);
    }

    [HttpPatch("{id:int}/active")]
    public ActionResult<Customer> SetActive(int id, [FromBody] SetActiveRequest request)
    {
        return Ok(_customerService.SetCustomerActive(id, request.IsActive));
    }
}
