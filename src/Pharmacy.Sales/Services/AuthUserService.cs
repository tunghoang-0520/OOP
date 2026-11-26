using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ Xác thực đăng nhập &amp; Quản trị tài khoản RBAC (UC09).
/// Mọi hàm quản trị bắt buộc kiểm tra RoleGuard.RequireRoles(Admin) ở dòng đầu tiên.
/// </summary>
public sealed class AuthUserService
{
    private readonly INguoiDungRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _userContext;

    public AuthUserService(
        INguoiDungRepository userRepo,
        IPasswordHasher passwordHasher,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(userRepo);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(userContext);

        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _userContext = userContext;
    }

    public NguoiDung Login(string username, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        }

        if (string.IsNullOrEmpty(plainPassword))
        {
            throw new ValidationDomainException("Vui lòng nhập mật khẩu.");
        }

        NguoiDung? user = _userRepo.GetByUsername(username.Trim());
        if (user is null)
        {
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        user.EnsureAccountActive();

        if (!user.VerifyPassword(plainPassword, _passwordHasher))
        {
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        _userContext.SetCurrentUser(user.Id, user.TenDangNhap, user.HoTen, user.VaiTro);
        return user;
    }

    public void Logout()
    {
        _userContext.Clear();
    }

    public void ChangeOwnPassword(string currentPlainPassword, string newPlainPassword)
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        NguoiDung user = _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");

        user.ChangePassword(currentPlainPassword, newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    public IReadOnlyList<NguoiDung> SearchUsers(
        string? keyword = null,
        UserRole? vaiTro = null,
        bool? isActive = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return _userRepo.Search(keyword, vaiTro, isActive);
    }

    public NguoiDung GetUserById(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (userId <= 0)
        {
            throw new ValidationDomainException("Mã người dùng phải lớn hơn 0.");
        }

        return _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");
    }

    public NguoiDung CreateUser(
        string maNguoiDung,
        string tenDangNhap,
        string plainPassword,
        string hoTen,
        UserRole vaiTro,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (!string.IsNullOrWhiteSpace(maNguoiDung) && _userRepo.GetByCode(maNguoiDung.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã người dùng '{maNguoiDung.Trim()}' đã tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(tenDangNhap) && _userRepo.GetByUsername(tenDangNhap.Trim()) is not null)
        {
            throw new BusinessRuleException($"Tên đăng nhập '{tenDangNhap.Trim()}' đã tồn tại.");
        }

        NguoiDung user = NguoiDung.CreateWithPlainPassword(
            maNguoiDung: maNguoiDung,
            tenDangNhap: tenDangNhap,
            plainPassword: plainPassword,
            hoTen: hoTen,
            vaiTro: vaiTro,
            passwordHasher: _passwordHasher,
            soDienThoai: soDienThoai,
            email: email,
            diaChi: diaChi,
            now: DateTime.Now);

        _userRepo.Insert(user);
        return user;
    }

    public NguoiDung UpdateUser(
        int userId,
        string hoTen,
        UserRole vaiTro,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        NguoiDung user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (_userContext.UserId == user.Id && vaiTro != UserRole.Admin)
        {
            throw new BusinessRuleException("Quản trị viên không thể tự hạ vai trò Admin của chính mình.");
        }

        DateTime now = DateTime.Now;
        user.UpdateContactInfo(hoTen, soDienThoai, email, diaChi, now);
        user.ChangeRole(vaiTro, now);
        _userRepo.Update(user);
        return user;
    }

    public void ResetUserPassword(int userId, string newPlainPassword)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        NguoiDung user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    public NguoiDung LockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (_userContext.UserId == userId)
        {
            throw new BusinessRuleException("Không thể tự khóa tài khoản đang đăng nhập.");
        }

        NguoiDung user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.LockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }

    public NguoiDung UnlockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        NguoiDung user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.UnlockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }
}
