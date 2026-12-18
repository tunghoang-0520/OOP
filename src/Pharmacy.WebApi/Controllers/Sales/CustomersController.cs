using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.FileServices;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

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
        decimal CurrentDebt = 0m);

    public sealed record CreateCustomerGroupRequest(
        string GroupCode,
        string GroupName,
        string? Description = null);

    public sealed record UpdateCustomerGroupRequest(
        string GroupName,
        string? Description = null,
        bool? IsActive = null);

    public sealed record SetActiveRequest(bool IsActive);

    public sealed record QuickCreateCustomerRequest(
        string PhoneNumber,
        string FullName);

    private readonly CustomerService _customerService;
    private readonly ICurrentUserContext _userContext;

    public CustomersController(CustomerService customerService, ICurrentUserContext userContext)
    {
        _customerService = customerService;
        _userContext = userContext;
    }

    [HttpGet("groups")]
    public ActionResult<IReadOnlyList<CustomerGroup>> GetGroups([FromQuery] bool includeInactive = false)
    {
        return Ok(_customerService.GetAllGroups(includeInactive ? null : true));
    }

    [HttpGet("groups/{id:int}")]
    public ActionResult<CustomerGroup> GetGroupById(int id)
    {
        CustomerGroup? group = _customerService.GetGroupById(id);
        return group is null ? NotFound() : Ok(group);
    }

    [HttpPost("groups")]
    public ActionResult<CustomerGroup> CreateGroup([FromBody] CreateCustomerGroupRequest request)
    {
        CustomerGroup group = _customerService.CreateGroup(
            request.GroupCode,
            request.GroupName,
            request.Description);
        return Ok(group);
    }

    [HttpPut("groups/{id:int}")]
    public ActionResult<CustomerGroup> UpdateGroup(int id, [FromBody] UpdateCustomerGroupRequest request)
    {
        CustomerGroup group = _customerService.UpdateGroup(
            id,
            request.GroupName,
            request.Description,
            request.IsActive);
        return Ok(group);
    }

    [HttpPatch("groups/{id:int}/active")]
    public ActionResult<CustomerGroup> SetGroupActive(int id, [FromBody] SetActiveRequest request)
    {
        CustomerGroup existing = _customerService.GetGroupById(id)
            ?? throw new Pharmacy.Shared.Exceptions.ValidationDomainException($"Không tìm thấy nhóm khách hàng #{id}.");
        CustomerGroup updated = _customerService.UpdateGroup(id, existing.GroupName, existing.Description, request.IsActive);
        return Ok(updated);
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

    [HttpGet("export")]
    public IActionResult ExportCustomers(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? keyword = null,
        [FromQuery] CustomerTier? tier = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int? customerGroupId = null)
    {
        IReadOnlyList<Customer> customers = _customerService.Search(
            keyword,
            tier,
            includeInactive ? null : true,
            customerGroupId);

        byte[] content = CustomerCatalogFileService.ExportCustomers(customers, format);
        string normalizedFormat = (format ?? "xlsx").Trim().ToLowerInvariant();
        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

        if (normalizedFormat == "csv")
        {
            return File(content, "text/csv; charset=utf-8", $"danh-muc-khach-hang-{timestamp}.csv");
        }

        return File(
            content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"danh-muc-khach-hang-{timestamp}.xlsx");
    }

    [HttpPost("import")]
    public IActionResult ImportCustomers(IFormFile? file)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp .xlsx hoặc .csv để nhập danh mục khách hàng.");
        }

        using Stream stream = file.OpenReadStream();
        IReadOnlyList<CustomerImportRow> rows = CustomerCatalogFileService.ParseImportFile(stream, file.FileName);

        Dictionary<string, Customer> existingByCode = _customerService
            .Search(isActive: null)
            .ToDictionary(c => c.CustomerCode, StringComparer.OrdinalIgnoreCase);

        int importedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;
        var errors = new List<object>();

        foreach (CustomerImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, customerCode = row.CustomerCode, message = row.ValidationError });
                continue;
            }

            try
            {
                if (existingByCode.TryGetValue(row.CustomerCode, out Customer? existing))
                {
                    _customerService.UpdateCustomer(
                        customerId: existing.Id,
                        fullName: row.FullName,
                        phoneNumber: row.PhoneNumber,
                        customerGroupId: existing.CustomerGroupId,
                        dateOfBirth: row.DateOfBirth,
                        gender: row.Gender,
                        address: row.Address,
                        citizenId: row.CitizenId,
                        healthInsuranceNumber: row.HealthInsuranceNumber,
                        allergyNotes: row.AllergyNotes,
                        currentDebt: existing.CurrentDebt);
                    updatedCount++;
                }
                else
                {
                    Customer created = _customerService.CreateCustomer(
                        customerCode: row.CustomerCode,
                        fullName: row.FullName,
                        phoneNumber: row.PhoneNumber,
                        dateOfBirth: row.DateOfBirth,
                        gender: row.Gender,
                        address: row.Address,
                        citizenId: row.CitizenId,
                        healthInsuranceNumber: row.HealthInsuranceNumber,
                        allergyNotes: row.AllergyNotes);
                    existingByCode[row.CustomerCode] = created;
                    importedCount++;
                }
            }
            catch (PharmacyDomainException ex)
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, customerCode = row.CustomerCode, message = ex.Message });
            }
        }

        return Ok(new { importedCount, updatedCount, skippedCount, errors });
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
