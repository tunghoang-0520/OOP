using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Xác thực đăng nhập PBKDF2-SHA256, đổi mật khẩu cá nhân và quản trị tài khoản RBAC (F1.1).
/// </summary>
public sealed partial class AuthUserService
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
        if (string.IsNullOrWhiteSpace(username)) throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        if (string.IsNullOrEmpty(plainPassword)) throw new ValidationDomainException("Vui lòng nhập mật khẩu.");

        string trimmedUsername = username.Trim();
        User? user = _userRepo.GetByUsername(trimmedUsername);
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

    public void Logout() => _userContext.Clear();

    public User GetCurrentUserProfile()
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        return _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");
    }

    public User UpdateOwnProfile(string fullName, string? phoneNumber = null, string? email = null, string? address = null)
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
}
