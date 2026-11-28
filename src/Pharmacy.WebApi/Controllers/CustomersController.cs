using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    public sealed record CreateCustomerRequest(
        string CustomerCode,
        string FullName,
        string? PhoneNumber,
        string? Email,
        string? Address,
        DateTime? DateOfBirth,
        string? AllergyHistory);

    public sealed record UpdateCustomerRequest(
        string FullName,
        string? PhoneNumber,
        string? Email,
        string? Address,
        DateTime? DateOfBirth,
        string? AllergyHistory);

    public sealed record SetActiveRequest(bool IsActive);

    private readonly CustomerService _customerService;

    public CustomersController(CustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<Customer>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] CustomerTier? tier = null,
        [FromQuery] bool includeInactive = false)
    {
        return Ok(_customerService.Search(keyword, tier, includeInactive));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Customer> GetById(int id)
    {
        Customer? customer = _customerService.GetById(id);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public ActionResult<Customer> Create([FromBody] CreateCustomerRequest request)
    {
        Customer customer = _customerService.CreateCustomer(
            request.CustomerCode,
            request.FullName,
            request.PhoneNumber,
            request.Email,
            request.Address,
            request.DateOfBirth,
            request.AllergyHistory);
        return Ok(customer);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Customer> Update(int id, [FromBody] UpdateCustomerRequest request)
    {
        Customer customer = _customerService.UpdateCustomer(
            id,
            request.FullName,
            request.PhoneNumber,
            request.Email,
            request.Address,
            request.DateOfBirth,
            request.AllergyHistory);
        return Ok(customer);
    }

    [HttpPatch("{id:int}/active")]
    public ActionResult<Customer> SetActive(int id, [FromBody] SetActiveRequest request)
    {
        return Ok(_customerService.SetCustomerActive(id, request.IsActive));
    }
}
