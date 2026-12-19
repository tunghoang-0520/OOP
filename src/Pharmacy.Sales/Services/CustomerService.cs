using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ quản lý Khách hàng và hạng điểm tích lũy (BR10).
/// Kiểm soát RBAC tại tầng Service: WarehouseManager chỉ được xem; Admin/Pharmacist được tạo và cập nhật.
/// </summary>
public sealed class CustomerService
{
    private readonly ICustomerRepository _customerRepo;
    private readonly ICurrentUserContext _userContext;

    public CustomerService(ICustomerRepository customerRepo, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(customerRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _customerRepo = customerRepo;
        _userContext = userContext;
    }

    public Customer? GetById(int customerId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (customerId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        return _customerRepo.GetById(customerId);
    }

    public Customer? GetByPhone(string phoneNumber)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ValidationDomainException("Số điện thoại cần tra cứu không được để trống.");
        }

        return _customerRepo.GetByPhone(phoneNumber.Trim());
    }

    public IReadOnlyList<CustomerGroup> GetAllGroups(bool? isActive = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _customerRepo.GetAllGroups(isActive);
    }

    public CustomerGroup? GetGroupById(int customerGroupId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (customerGroupId <= 0)
        {
            throw new ValidationDomainException("Mã nhóm khách hàng phải lớn hơn 0.");
        }

        return _customerRepo.GetGroupById(customerGroupId);
    }

    public CustomerGroup CreateGroup(string groupCode, string groupName, string? description = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        IReadOnlyList<CustomerGroup> existing = _customerRepo.GetAllGroups();
        string normalizedCode = groupCode?.Trim() ?? string.Empty;
        string normalizedName = groupName?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(normalizedCode)
            && existing.Any(g => string.Equals(g.GroupCode, normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Mã nhóm khách hàng '{normalizedCode}' đã tồn tại.");
        }

        if (!string.IsNullOrEmpty(normalizedName)
            && existing.Any(g => string.Equals(g.GroupName, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException($"Tên nhóm khách hàng '{normalizedName}' đã tồn tại.");
        }

        var group = new CustomerGroup(
            groupCode: groupCode ?? string.Empty,
            groupName: groupName ?? string.Empty,
            description: description,
            isActive: true,
            createdAt: DateTime.Now);

        _customerRepo.AddGroup(group);
        return group;
    }

    public CustomerGroup UpdateGroup(
        int customerGroupId,
        string groupName,
        string? description = null,
        bool? isActive = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        CustomerGroup group = _customerRepo.GetGroupById(customerGroupId)
            ?? throw new BusinessRuleException($"Không tìm thấy nhóm khách hàng #{customerGroupId}.");

        string normalizedName = groupName?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(normalizedName))
        {
            IReadOnlyList<CustomerGroup> existing = _customerRepo.GetAllGroups();
            if (existing.Any(g => g.Id != customerGroupId && string.Equals(g.GroupName, normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new BusinessRuleException($"Tên nhóm khách hàng '{normalizedName}' đã tồn tại.");
            }
        }

        DateTime now = DateTime.Now;
        group.UpdateInfo(groupName ?? string.Empty, description, now);
        if (isActive.HasValue)
        {
            if (isActive.Value)
            {
                group.Activate(now);
            }
            else
            {
                group.Deactivate(now);
            }
        }

        _customerRepo.UpdateGroup(group);
        return group;
    }

    public IReadOnlyList<Customer> Search(
        string? keyword = null,
        CustomerTier? memberTier = null,
        bool? isActive = null,
        int? customerGroupId = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _customerRepo.Search(keyword, memberTier, isActive, customerGroupId: customerGroupId);
    }

    public Customer CreateCustomer(
        string customerCode,
        string fullName,
        string? phoneNumber = null,
        int? customerGroupId = null,
        DateTime? dateOfBirth = null,
        byte? gender = null,
        string? address = null,
        string? citizenId = null,
        string? healthInsuranceNumber = null,
        string? allergyNotes = null,
        decimal currentDebt = 0m)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (!string.IsNullOrWhiteSpace(customerCode) && _customerRepo.GetByCode(customerCode.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã khách hàng '{customerCode.Trim()}' đã tồn tại.");
        }

        EnsureCustomerGroupExists(customerGroupId);

        var customer = new Customer(
            customerCode: customerCode,
            fullName: fullName,
            phoneNumber: phoneNumber,
            loyaltyPoints: 0,
            isActive: true,
            createdAt: DateTime.Now,
            customerGroupId: customerGroupId,
            dateOfBirth: dateOfBirth,
            gender: gender,
            address: address,
            citizenId: citizenId,
            healthInsuranceNumber: healthInsuranceNumber,
            allergyNotes: allergyNotes,
            currentDebt: currentDebt);

        _customerRepo.Insert(customer);
        return customer;
    }

    public Customer QuickCreateByPhone(string phoneNumber, string fullName)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ValidationDomainException("Số điện thoại khách hàng không được để trống.");
        }

        string trimmedPhone = phoneNumber.Trim();
        Customer? existing = _customerRepo.GetByPhone(trimmedPhone);
        if (existing is not null)
        {
            throw new BusinessRuleException(
                $"Số điện thoại '{trimmedPhone}' đã tồn tại ({existing.CustomerCode} - {existing.FullName}).");
        }

        string customerCode = GenerateUniqueCustomerCode();
        var customer = new Customer(
            customerCode: customerCode,
            fullName: fullName,
            phoneNumber: trimmedPhone,
            loyaltyPoints: 0,
            isActive: true,
            createdAt: DateTime.Now);

        _customerRepo.Insert(customer);
        return customer;
    }

    private string GenerateUniqueCustomerCode()
    {
        string baseCode = $"KH{DateTime.Now:yyMMddHHmmss}";
        if (_customerRepo.GetByCode(baseCode) is null)
        {
            return baseCode;
        }

        for (int i = 1; i <= 99; i++)
        {
            string candidate = $"{baseCode}{i:00}";
            if (_customerRepo.GetByCode(candidate) is null)
            {
                return candidate;
            }
        }

        return $"KH{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    public Customer UpdateCustomer(
        int customerId,
        string fullName,
        string? phoneNumber = null,
        int? customerGroupId = null,
        DateTime? dateOfBirth = null,
        byte? gender = null,
        string? address = null,
        string? citizenId = null,
        string? healthInsuranceNumber = null,
        string? allergyNotes = null,
        decimal? currentDebt = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        Customer customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        if (customerGroupId.HasValue)
        {
            EnsureCustomerGroupExists(customerGroupId);
        }

        int? effectiveCustomerGroupId = customerGroupId ?? customer.CustomerGroupId;
        DateTime? effectiveDateOfBirth = dateOfBirth ?? customer.DateOfBirth;
        byte? effectiveGender = gender ?? customer.Gender;
        string? effectiveAddress = address ?? customer.Address;
        string? effectiveCitizenId = citizenId ?? customer.CitizenId;
        string? effectiveHealthInsuranceNumber = healthInsuranceNumber ?? customer.HealthInsuranceNumber;
        decimal effectiveCurrentDebt = currentDebt ?? customer.CurrentDebt;
        string? effectiveAllergyNotes = allergyNotes is null
            ? customer.AllergyNotes
            : (string.IsNullOrWhiteSpace(allergyNotes) ? null : allergyNotes.Trim());

        DateTime now = DateTime.Now;
        customer.UpdateProfile(
            fullName: fullName,
            phoneNumber: phoneNumber,
            address: effectiveAddress,
            customerGroupId: effectiveCustomerGroupId,
            dateOfBirth: effectiveDateOfBirth,
            gender: effectiveGender,
            citizenId: effectiveCitizenId,
            healthInsuranceNumber: effectiveHealthInsuranceNumber,
            allergyNotes: effectiveAllergyNotes,
            currentDebt: effectiveCurrentDebt,
            now: now);

        _customerRepo.Update(customer);
        return customer;
    }

    private void EnsureCustomerGroupExists(int? customerGroupId)
    {
        if (customerGroupId.HasValue && _customerRepo.GetGroupById(customerGroupId.Value) is null)
        {
            throw new BusinessRuleException($"Không tìm thấy nhóm khách hàng #{customerGroupId.Value}.");
        }
    }

    public Customer SetCustomerActive(int customerId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        Customer customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        DateTime now = DateTime.Now;
        if (isActive)
        {
            customer.Activate(now);
        }
        else
        {
            customer.Deactivate(now);
        }

        _customerRepo.Update(customer);
        return customer;
    }
}
