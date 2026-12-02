using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Khách hàng (hỗ trợ BR10 tích điểm/thăng hạng).
/// </summary>
public interface ICustomerRepository
{
    Customer? GetById(int customerId, IUnitOfWork? uow = null);
    Customer? GetByCode(string customerCode, IUnitOfWork? uow = null);
    Customer? GetByPhone(string phoneNumber, IUnitOfWork? uow = null);

    IReadOnlyList<Customer> Search(
        string? keyword = null,
        CustomerTier? memberTier = null,
        bool? isActive = null,
        IUnitOfWork? uow = null,
        int? customerGroupId = null);

    int Insert(Customer customer, IUnitOfWork? uow = null);
    void Update(Customer customer, IUnitOfWork? uow = null);

    /// <summary>
    /// Cập nhật nguyên tử điểm tích lũy và hạng thành viên trong cùng IUnitOfWork Transaction với hóa đơn &amp; tồn kho TV1.
    /// </summary>
    void UpdateLoyalty(
        int customerId,
        int loyaltyPoints,
        CustomerTier memberTier,
        DateTime updatedAt,
        IUnitOfWork? uow = null);

    IReadOnlyList<CustomerGroup> GetAllGroups(bool? isActive = null, IUnitOfWork? uow = null);
    CustomerGroup? GetGroupById(int customerGroupId, IUnitOfWork? uow = null);
    int AddGroup(CustomerGroup group, IUnitOfWork? uow = null);
    void UpdateGroup(CustomerGroup group, IUnitOfWork? uow = null);
}
