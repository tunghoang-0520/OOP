using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed partial class AuthUserService
{
    public IReadOnlyList<User> SearchUsers(string? keyword = null, UserRole? role = null, bool? isActive = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (role == UserRole.Admin)
        {
            throw new BusinessRuleException("Trang quản lý nhân viên không hỗ trợ lọc hoặc quản lý tài khoản Quản trị viên (Admin).");
        }

        return _userRepo.Search(keyword, role, isActive)
            .Where(u => u.Role != UserRole.Admin)
            .ToList();
    }

    public User CreateUser(
        string userCode,
        string username,
        string plainPassword,
        string fullName,
        UserRole role = UserRole.Pharmacist,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        string? degree = null,
        string? degreeNumber = null,
        string? degreeIssuedBy = null,
        DateTime? degreeIssuedDate = null,
        string? degreeImageUrl = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể tạo tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        string effectiveUserCode = string.IsNullOrWhiteSpace(userCode) ? GenerateNextUserCode() : userCode.Trim();
        if (_userRepo.GetByCode(effectiveUserCode) is not null)
        {
            throw new BusinessRuleException($"Mã người dùng '{effectiveUserCode}' đã tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(username) && _userRepo.GetByUsername(username.Trim()) is not null)
        {
            throw new BusinessRuleException($"Tên đăng nhập '{username.Trim()}' đã tồn tại.");
        }

        if (_configProvider is not null)
        {
            AuthSecurityTracker.ValidatePasswordComplexity(plainPassword, _configProvider.Current);
        }

        User user = User.CreateWithPlainPassword(
            effectiveUserCode, username, plainPassword, fullName, role, _passwordHasher,
            phoneNumber, email, address, DateTime.Now, degree, degreeNumber, degreeIssuedBy, degreeIssuedDate, degreeImageUrl);

        _userRepo.Insert(user);
        return user;
    }

    public User UpdateUser(
        int userId,
        string fullName,
        UserRole? role = null,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        string? degree = null,
        string? degreeNumber = null,
        string? degreeIssuedBy = null,
        DateTime? degreeIssuedDate = null,
        string? degreeImageUrl = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể gán vai trò Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        User user = LoadNonAdminUser(userId, "Không thể chỉnh sửa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        DateTime now = DateTime.Now;
        user.UpdateContactInfo(fullName, phoneNumber, email, address, now);
        user.UpdateDegree(degree, degreeNumber, degreeIssuedBy, degreeIssuedDate, degreeImageUrl, now);
        if (role.HasValue) user.ChangeRole(role.Value, now);

        _userRepo.Update(user);
        return user;
    }

    public User ChangeUserRole(int userId, UserRole newRole)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (newRole == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể gán vai trò Quản trị viên (Admin) tại màn hình phân quyền nhân viên.");
        }

        User user = LoadNonAdminUser(userId, "Không thể thay đổi vai trò của tài khoản Quản trị viên (Admin).");
        UserRole oldRole = user.Role;
        user.ChangeRole(newRole, DateTime.Now);
        _userRepo.Update(user);

        if (oldRole != newRole)
        {
            _auditLogService?.Record("ROLE_CHANGED", "INFO", $"Admin đổi vai trò tài khoản '{user.Username}' từ {oldRole} sang {newRole}.", _userContext.UserId, _userContext.Username);
        }

        return user;
    }

    public void ResetUserPassword(int userId, string newPlainPassword)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        User user = LoadNonAdminUser(userId, "Không thể đặt lại mật khẩu tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");

        ValidatePasswordPolicyAndHistory(user, newPlainPassword);
        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
    }

    public User LockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (_userContext.UserId == userId) throw new BusinessRuleException("Không thể tự khóa tài khoản đang đăng nhập.");

        User user = LoadNonAdminUser(userId, "Không thể khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        user.LockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }

    public User UnlockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        User user = LoadNonAdminUser(userId, "Không thể mở khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");

        user.UnlockAccount(DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.ResetFailedAttempts(user.Username);
        _auditLogService?.Record("ACCOUNT_UNLOCKED", "INFO", $"Admin mở khóa tài khoản '{user.Username}'.", _userContext.UserId, _userContext.Username);
        return user;
    }

    public void DeleteUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        if (_userContext.UserId == userId) throw new BusinessRuleException("Không thể tự xóa tài khoản đang đăng nhập.");

        User user = LoadNonAdminUser(userId, "Không thể xóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        _userRepo.Delete(userId);
        _securityTracker.ResetFailedAttempts(user.Username);
        _auditLogService?.Record("ACCOUNT_DELETED", "WARNING", $"Admin xóa tài khoản '{user.Username}'.", _userContext.UserId, _userContext.Username);
    }

    private User LoadNonAdminUser(int userId, string adminErrorMessage)
    {
        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");
        if (user.Role == UserRole.Admin) throw new BusinessRuleException(adminErrorMessage);
        return user;
    }

    private string GenerateNextUserCode()
    {
        int maxNumber = 0;
        foreach (User existingUser in _userRepo.Search())
        {
            if (existingUser.UserCode.StartsWith("ND", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(existingUser.UserCode.AsSpan(2), out int num) &&
                num > maxNumber)
            {
                maxNumber = num;
            }
        }

        int next = maxNumber + 1;
        while (_userRepo.GetByCode($"ND{next:D3}") is not null) next++;
        return $"ND{next:D3}";
    }
}
