using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Khách hàng (hỗ trợ BR07 dị ứng &amp; BR10 tích điểm/thăng hạng).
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
        IUnitOfWork? uow = null);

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
}
