using System.Security.Cryptography;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed record LoginSecurityResult(
    User? User,
    bool RequiresTwoFactor,
    OtpRequestResult? TwoFactorChallenge,
    bool PasswordExpired);

/// <summary>
/// Dịch vụ Xác thực đăng nhập &amp; Quản trị tài khoản RBAC (UC09).
/// Mọi hàm quản trị bắt buộc kiểm tra RoleGuard.RequireRoles(Admin) ở dòng đầu tiên.
/// </summary>
public sealed class AuthUserService
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _userContext;
    private readonly IPasswordResetOtpStore? _otpStore;
    private readonly IOtpSender? _otpSender;
    private readonly ISystemConfigProvider? _configProvider;
    private readonly AuthSecurityTracker _securityTracker;
    private readonly IAuditLogService? _auditLogService;

    public AuthUserService(
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        ICurrentUserContext userContext,
        IPasswordResetOtpStore? otpStore = null,
        IOtpSender? otpSender = null,
        ISystemConfigProvider? configProvider = null,
        AuthSecurityTracker? securityTracker = null,
        IAuditLogService? auditLogService = null)
    {
        ArgumentNullException.ThrowIfNull(userRepo);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(userContext);

        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _userContext = userContext;
        _otpStore = otpStore;
        _otpSender = otpSender;
        _configProvider = configProvider;
        _securityTracker = securityTracker ?? new AuthSecurityTracker();
        _auditLogService = auditLogService;
    }

    public User Login(string username, string plainPassword)
    {
        LoginSecurityResult result = LoginWithSecurity(username, plainPassword);
        if (result.RequiresTwoFactor || result.User is null)
        {
            throw new BusinessRuleException("Tài khoản yêu cầu xác thực đa yếu tố (2FA/OTP).");
        }

        return result.User;
    }

    public LoginSecurityResult LoginWithSecurity(
        string username,
        string plainPassword,
        string? clientIp = null,
        string? deviceId = null,
        string? otpCode = null)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        }

        if (string.IsNullOrEmpty(plainPassword))
        {
            throw new ValidationDomainException("Vui lòng nhập mật khẩu.");
        }

        string trimmedUsername = username.Trim();
        SystemBusinessConfig config = _configProvider?.Current ?? SystemBusinessConfig.Default;
        DateTime utcNow = DateTime.UtcNow;

        if (_configProvider is not null)
        {
            _securityTracker.EnsureNotLocked(trimmedUsername, utcNow);
        }

        User? user = _userRepo.GetByUsername(trimmedUsername);
        if (user is null)
        {
            _auditLogService?.Record(
                "LOGIN_FAILED",
                "WARNING",
                $"Đăng nhập thất bại: không tìm thấy tài khoản '{trimmedUsername}'.",
                actorUsername: trimmedUsername,
                ipAddress: clientIp,
                deviceId: deviceId);
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        user.EnsureAccountActive();

        if (!user.VerifyPassword(plainPassword, _passwordHasher))
        {
            if (_configProvider is not null)
            {
                var (justLocked, failedCount, indefinite) = _securityTracker.RecordFailedAttempt(
                    trimmedUsername,
                    config.MaxFailedLoginAttempts,
                    config.AccountLockoutDurationMinutes,
                    utcNow);

                if (justLocked)
                {
                    string lockDesc = indefinite
                        ? "Tài khoản bị khóa vô thời hạn chờ Admin mở khóa"
                        : $"Tài khoản bị khóa {config.AccountLockoutDurationMinutes} phút";
                    _auditLogService?.RecordAnomaly(
                        "ACCOUNT_LOCKED",
                        $"Tài khoản '{trimmedUsername}' đã bị khóa sau {failedCount} lần nhập sai mật khẩu ({lockDesc}).",
                        actorUserId: user.Id,
                        actorUsername: user.Username,
                        ipAddress: clientIp,
                        deviceId: deviceId);

                    throw new BusinessRuleException(indefinite
                        ? $"Bạn đã nhập sai mật khẩu {failedCount} lần liên tiếp. Tài khoản đã bị khóa chờ Quản trị viên mở khóa."
                        : $"Bạn đã nhập sai mật khẩu {failedCount} lần liên tiếp. Tài khoản bị khóa trong {config.AccountLockoutDurationMinutes} phút.");
                }
            }

            _auditLogService?.Record(
                "LOGIN_FAILED",
                "WARNING",
                $"Nhập sai mật khẩu cho tài khoản '{user.Username}'.",
                actorUserId: user.Id,
                actorUsername: user.Username,
                ipAddress: clientIp,
                deviceId: deviceId);

            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        if (_configProvider is not null && !AuthSecurityTracker.IsCounterAccessAllowed(user.Role, clientIp, deviceId, config))
        {
            _auditLogService?.RecordAnomaly(
                "UNAUTHORIZED_DEVICE_LOGIN",
                $"Từ chối đăng nhập tài khoản '{user.Username}' ({user.Role}) từ thiết bị/IP ngoài quầy (IP: {clientIp ?? "N/A"}, Device: {deviceId ?? "N/A"}).",
                actorUserId: user.Id,
                actorUsername: user.Username,
                ipAddress: clientIp,
                deviceId: deviceId);

            throw new UnauthorizedAccessDomainException(
                [UserRole.Admin],
                user.Role,
                "Tài khoản nhân viên chỉ được phép đăng nhập từ máy tính tại quầy của nhà thuốc (IP hoặc mã thiết bị hợp lệ).");
        }

        if (_configProvider is not null && config.RequireAdmin2FaLogin && user.Role == UserRole.Admin)
        {
            if (string.IsNullOrWhiteSpace(otpCode))
            {
                OtpRequestResult? challenge = DispatchTwoFactorOtp(user, config, utcNow);
                return new LoginSecurityResult(
                    User: null,
                    RequiresTwoFactor: true,
                    TwoFactorChallenge: challenge,
                    PasswordExpired: false);
            }

            if (_otpStore is null)
            {
                throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ xác thực OTP 2FA.");
            }

            _otpStore.VerifyAndConsume(trimmedUsername, otpCode, utcNow);
        }

        _securityTracker.ResetFailedAttempts(trimmedUsername);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);

        bool passwordExpired = _configProvider is not null &&
            AuthSecurityTracker.IsPasswordExpired(user, config, DateTime.Now);

        _userContext.SetCurrentUser(user.Id, user.Username, user.FullName, user.Role);
        _auditLogService?.Record(
            "LOGIN_SUCCESS",
            "INFO",
            $"Đăng nhập thành công vào hệ thống ({user.Role}).",
            actorUserId: user.Id,
            actorUsername: user.Username,
            ipAddress: clientIp,
            deviceId: deviceId);

        return new LoginSecurityResult(
            User: user,
            RequiresTwoFactor: false,
            TwoFactorChallenge: null,
            PasswordExpired: passwordExpired);
    }

    private OtpRequestResult DispatchTwoFactorOtp(User user, SystemBusinessConfig config, DateTime utcNow)
    {
        if (_otpStore is null || _otpSender is null)
        {
            throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ gửi OTP 2FA.");
        }

        OtpChannel channel = string.Equals(config.TwoFactorDeliveryChannel, "EMAIL", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(user.Email)
            ? OtpChannel.Email
            : OtpChannel.Sms;

        string destination = channel == OtpChannel.Email
            ? (user.Email ?? user.Username)
            : (user.PhoneNumber ?? user.Username);

        string otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        int expiresInSeconds = Math.Max(1, (int)_otpStore.OtpLifetime.TotalSeconds);

        _otpStore.SaveOtp(user.Username, channel, otpCode, utcNow);
        OtpDispatchResult dispatch = _otpSender.SendOtp(user, channel, otpCode, expiresInSeconds);

        return new OtpRequestResult(
            MaskedDestination: MaskDestination(destination, channel),
            ExpiresInSeconds: expiresInSeconds,
            IsDemoFallback: dispatch.IsDemoFallback,
            DemoOtpCode: dispatch.DemoOtpCode);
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

        if (_configProvider is not null)
        {
            SystemBusinessConfig config = _configProvider.Current;
            AuthSecurityTracker.ValidatePasswordComplexity(newPlainPassword, config);
            _securityTracker.EnsureNotInPasswordHistory(
                user.Id,
                user.PasswordHash,
                newPlainPassword,
                config.PasswordHistoryCount,
                _passwordHasher);
        }

        user.ChangePassword(currentPlainPassword, newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
        _auditLogService?.Record(
            "PASSWORD_CHANGED",
            "INFO",
            $"Người dùng '{user.Username}' đã thay đổi mật khẩu cá nhân.",
            actorUserId: user.Id,
            actorUsername: user.Username);
    }

    public IReadOnlyList<User> SearchUsers(
        string? keyword = null,
        UserRole? role = null,
        bool? isActive = null)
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

    private string GenerateNextUserCode()
    {
        var existing = _userRepo.Search();
        int maxNumber = 0;
        foreach (User existingUser in existing)
        {
            if (existingUser.UserCode.StartsWith("ND", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(existingUser.UserCode.AsSpan(2), out int num) &&
                num > maxNumber)
            {
                maxNumber = num;
            }
        }

        int next = maxNumber + 1;
        while (_userRepo.GetByCode($"ND{next:D3}") is not null)
        {
            next++;
        }

        return $"ND{next:D3}";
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

        string effectiveUserCode = string.IsNullOrWhiteSpace(userCode)
            ? GenerateNextUserCode()
            : userCode.Trim();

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
            userCode: effectiveUserCode,
            username: username,
            plainPassword: plainPassword,
            fullName: fullName,
            role: role,
            passwordHasher: _passwordHasher,
            phoneNumber: phoneNumber,
            email: email,
            address: address,
            now: DateTime.Now,
            degree: degree,
            degreeNumber: degreeNumber,
            degreeIssuedBy: degreeIssuedBy,
            degreeIssuedDate: degreeIssuedDate,
            degreeImageUrl: degreeImageUrl);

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

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể chỉnh sửa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        DateTime now = DateTime.Now;
        user.UpdateContactInfo(fullName, phoneNumber, email, address, now);
        user.UpdateDegree(degree, degreeNumber, degreeIssuedBy, degreeIssuedDate, degreeImageUrl, now);
        if (role.HasValue)
        {
            user.ChangeRole(role.Value, now);
        }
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

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể thay đổi vai trò của tài khoản Quản trị viên (Admin).");
        }

        UserRole oldRole = user.Role;
        user.ChangeRole(newRole, DateTime.Now);
        _userRepo.Update(user);

        if (oldRole != newRole)
        {
            _auditLogService?.Record(
                "ROLE_CHANGED",
                "INFO",
                $"Admin đổi vai trò tài khoản '{user.Username}' từ {oldRole} sang {newRole}.",
                actorUserId: _userContext.UserId,
                actorUsername: _userContext.Username);
        }

        return user;
    }

    public void ResetUserPassword(int userId, string newPlainPassword)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể đặt lại mật khẩu tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        if (_configProvider is not null)
        {
            SystemBusinessConfig config = _configProvider.Current;
            AuthSecurityTracker.ValidatePasswordComplexity(newPlainPassword, config);
            _securityTracker.EnsureNotInPasswordHistory(
                user.Id,
                user.PasswordHash,
                newPlainPassword,
                config.PasswordHistoryCount,
                _passwordHasher);
        }

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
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

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        user.LockAccount(DateTime.Now);
        _userRepo.Update(user);
        return user;
    }

    public User UnlockUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể mở khóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        user.UnlockAccount(DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.ResetFailedAttempts(user.Username);
        _auditLogService?.Record(
            "ACCOUNT_UNLOCKED",
            "INFO",
            $"Admin mở khóa tài khoản '{user.Username}'.",
            actorUserId: _userContext.UserId,
            actorUsername: _userContext.Username);
        return user;
    }

    public void DeleteUser(int userId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (_userContext.UserId == userId)
        {
            throw new BusinessRuleException("Không thể tự xóa tài khoản đang đăng nhập.");
        }

        User user = _userRepo.GetById(userId)
            ?? throw new BusinessRuleException($"Không tìm thấy tài khoản #{userId}.");

        if (user.Role == UserRole.Admin)
        {
            throw new BusinessRuleException("Không thể xóa tài khoản Quản trị viên (Admin) tại màn hình quản lý nhân viên.");
        }

        _userRepo.Delete(userId);
        _securityTracker.ResetFailedAttempts(user.Username);
        _auditLogService?.Record(
            "ACCOUNT_DELETED",
            "WARNING",
            $"Admin xóa tài khoản '{user.Username}'.",
            actorUserId: _userContext.UserId,
            actorUsername: _userContext.Username);
    }

    public OtpRequestResult RequestPasswordResetOtp(string username, OtpChannel channel, DateTime? utcNow = null)
    {
        if (_otpStore is null || _otpSender is null)
        {
            throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ cấp mã OTP quên mật khẩu.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        }

        string trimmedUsername = username.Trim();
        User user = _userRepo.GetByUsername(trimmedUsername)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản phù hợp.");

        user.EnsureAccountActive();

        string? destination = channel == OtpChannel.Email ? user.Email : user.PhoneNumber;
        if (string.IsNullOrWhiteSpace(destination))
        {
            string channelName = channel == OtpChannel.Email ? "email" : "số điện thoại";
            throw new BusinessRuleException($"Tài khoản chưa đăng ký {channelName}. Vui lòng chọn kênh khác hoặc liên hệ Quản trị viên.");
        }

        string otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        int expiresInSeconds = Math.Max(1, (int)_otpStore.OtpLifetime.TotalSeconds);
        DateTime nowUtc = utcNow ?? DateTime.UtcNow;

        _otpStore.SaveOtp(trimmedUsername, channel, otpCode, nowUtc);
        OtpDispatchResult dispatch = _otpSender.SendOtp(user, channel, otpCode, expiresInSeconds);

        return new OtpRequestResult(
            MaskedDestination: MaskDestination(destination, channel),
            ExpiresInSeconds: expiresInSeconds,
            IsDemoFallback: dispatch.IsDemoFallback,
            DemoOtpCode: dispatch.DemoOtpCode);
    }

    public void ResetPasswordWithOtp(string username, string otpCode, string newPlainPassword, DateTime? utcNow = null)
    {
        if (_otpStore is null)
        {
            throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ xác thực OTP.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        }

        if (string.IsNullOrWhiteSpace(otpCode))
        {
            throw new ValidationDomainException("Vui lòng nhập mã OTP.");
        }

        string trimmedUsername = username.Trim();
        User user = _userRepo.GetByUsername(trimmedUsername)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản phù hợp.");

        user.EnsureAccountActive();
        if (_configProvider is not null)
        {
            SystemBusinessConfig config = _configProvider.Current;
            AuthSecurityTracker.ValidatePasswordComplexity(newPlainPassword, config);
            _securityTracker.EnsureNotInPasswordHistory(
                user.Id,
                user.PasswordHash,
                newPlainPassword,
                config.PasswordHistoryCount,
                _passwordHasher);
        }
        _otpStore.VerifyAndConsume(trimmedUsername, otpCode, utcNow ?? DateTime.UtcNow);

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
        _securityTracker.ResetFailedAttempts(user.Username);
    }

    private static string MaskDestination(string destination, OtpChannel channel)
    {
        string value = destination.Trim();
        if (channel == OtpChannel.Email)
        {
            int atIndex = value.IndexOf('@');
            if (atIndex <= 1) return $"***{(atIndex >= 0 ? value[atIndex..] : string.Empty)}";
            return $"{value[0]}***{value[(atIndex - 1)..]}";
        }

        if (value.Length <= 4) return new string('*', value.Length);
        return $"{value[..3]}***{value[^3..]}";
    }
}
