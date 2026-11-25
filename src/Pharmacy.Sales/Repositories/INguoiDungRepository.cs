using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu tài khoản Người dùng &amp; phân quyền RBAC (TV2 sở hữu).
/// </summary>
public interface INguoiDungRepository
{
    NguoiDung? GetById(int nguoiDungId, IUnitOfWork? uow = null);
    NguoiDung? GetByUsername(string tenDangNhap, IUnitOfWork? uow = null);
    NguoiDung? GetByCode(string maNguoiDung, IUnitOfWork? uow = null);

    IReadOnlyList<NguoiDung> Search(
        string? keyword = null,
        UserRole? vaiTro = null,
        bool? isActive = null,
        IUnitOfWork? uow = null);

    int Insert(NguoiDung user, IUnitOfWork? uow = null);
    void Update(NguoiDung user, IUnitOfWork? uow = null);
}
