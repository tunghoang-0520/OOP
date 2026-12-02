using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu tài khoản Người dùng &amp; phân quyền RBAC (TV2 sở hữu).
/// </summary>
public interface IUserRepository
{
    User? GetById(int userId, IUnitOfWork? uow = null);
    User? GetByUsername(string username, IUnitOfWork? uow = null);
    User? GetByCode(string userCode, IUnitOfWork? uow = null);

    IReadOnlyList<User> Search(
        string? keyword = null,
        UserRole? role = null,
        bool? isActive = null,
        IUnitOfWork? uow = null);

    int Insert(User user, IUnitOfWork? uow = null);
    void Update(User user, IUnitOfWork? uow = null);
    void Delete(int userId, IUnitOfWork? uow = null);
}
