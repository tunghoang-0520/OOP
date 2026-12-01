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
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _userContext;

    public AuthUserService(
        IUserRepository userRepo,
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

    public User Login(string username, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        }

        if (string.IsNullOrEmpty(plainPassword))
        {
            throw new ValidationDomainException("Vui lòng nhập mật khẩu.");
        }

        User? user = _userRepo.GetByUsername(username.Trim());
        if (user is null)
        {
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        user.EnsureAccountActive();

        if (!user.VerifyPassword(plainPassword, _passwordHasher))
        {
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        _userContext.SetCurrentUser(user.Id, user.Username, user.FullName, user.Role);
        return user;
    }

    public void Logout()
    {
        _userContext.Clear();
    }

    public User GetCurrentUserProfile()
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        return _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");
    }

    public User UpdateOwnProfile(
        string fullName,
        string? phoneNumber = null,
        string? email = null,
        string? address = null)
    {
        User user = GetCurrentUserProfile();
        user.UpdateContactInfo(fullName, phoneNumber, email, address, DateTime.Now);
        _userRepo.Update(user);
        _userContext.SetCurrentUser(user.Id, user.Username, user.FullName, user.Role);
        return user;
    }

    public void ChangeOwnPassword(string currentPlainPassword, string newPlainPassword)
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        User user = _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");

        user.ChangePassword(currentPlainPassword, newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    public IReadOnlyList<User> SearchUsers(
        string? keyword = null,
        UserRole? role = null,
        bool? isActive = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return _userRepo.Search(keyword, role, isActive);
    }

    public User CreateUser(
        string userCode,
        string username,
        string plainPassword,
        string fullName,
        UserRole role,
        string? phoneNumber = null,
        string? email = null,
        string? address = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (!string.IsNullOrWhiteSpace(userCode) && _userRepo.GetByCode(userCode.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã người dùng '{userCode.Trim()}' đã tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(username) && _userRepo.GetByUsername(username.Trim()) is not null)
        {
            throw new BusinessRuleException($"Tên đăng nhập '{username.Trim()}' đã tồn tại.");
        }

        User user = User.CreateWithPlainPassword(
            userCode: userCode,
            username: username,
            plainPassword: plainPassword,
            fullName: fullName,
            role: role,
            passwordHasher: _passwordHasher,
            phoneNumber: phoneNumber,
            email: email,
            address: address,
            now: DateTime.Now);

        _userRepo.Insert(user);
        return user;
    }

    public User UpdateUser(
        int userId,
        string fullName,
        UserRole role,
        string? phoneNumber = null,
        string? email = null,
        string? address = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (_userContext.UserId == user.Id && role != UserRole.Admin)
        {
            throw new BusinessRuleException("Quản trị viên không thể tự hạ vai trò Admin của chính mình.");
        }

        DateTime now = DateTime.Now;
        user.UpdateContactInfo(fullName, phoneNumber, email, address, now);
        user.ChangeRole(role, now);
        _userRepo.Update(user);
        return user;
    }

    public void ResetUserPassword(int userId, string newPlainPassword)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    public User LockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (_userContext.UserId == userId)
        {
            throw new BusinessRuleException("Không thể tự khóa tài khoản đang đăng nhập.");
        }

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.LockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }

    public User UnlockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        user.UnlockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }
}
