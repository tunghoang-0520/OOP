using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ quản lý Khách hàng, tiền sử dị ứng (BR07) và hạng điểm tích lũy (BR10).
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

    public IReadOnlyList<Customer> Search(
        string? keyword = null,
        CustomerTier? memberTier = null,
        bool? isActive = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _customerRepo.Search(keyword, memberTier, isActive);
    }

    public Customer CreateCustomer(
        string customerCode,
        string fullName,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        DateTime? dateOfBirth = null,
        string? allergyHistory = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (!string.IsNullOrWhiteSpace(customerCode) && _customerRepo.GetByCode(customerCode.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã khách hàng '{customerCode.Trim()}' đã tồn tại.");
        }

        var customer = new Customer(
            customerCode: customerCode,
            fullName: fullName,
            phoneNumber: phoneNumber,
            email: email,
            address: address,
            dateOfBirth: dateOfBirth,
            allergyHistory: allergyHistory,
            loyaltyPoints: 0,
            isActive: true,
            createdAt: DateTime.Now);

        _customerRepo.Insert(customer);
        return customer;
    }

    public Customer UpdateCustomer(
        int customerId,
        string fullName,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        DateTime? dateOfBirth = null,
        string? allergyHistory = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        Customer customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        DateTime now = DateTime.Now;
        customer.UpdateContactInfo(fullName, phoneNumber, email, address, now);
        customer.UpdateMedicalProfile(dateOfBirth, allergyHistory, now);

        _customerRepo.Update(customer);
        return customer;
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

    public void EnsureNoAllergyConflict(int customerId, string activeIngredient)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        Customer customer = _customerRepo.GetById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{customerId}.");

        customer.EnsureNoAllergyConflict(activeIngredient);
    }
}
