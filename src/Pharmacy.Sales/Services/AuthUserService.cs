using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

// Xác thực đăng nhập (2FA/Lockout/IP) và quản trị tài khoản RBAC (UC09)
public sealed partial class AuthUserService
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
        if (string.IsNullOrWhiteSpace(username)) throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        if (string.IsNullOrEmpty(plainPassword)) throw new ValidationDomainException("Vui lòng nhập mật khẩu.");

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
            _auditLogService?.Record("LOGIN_FAILED", "WARNING", $"Đăng nhập thất bại: không tìm thấy tài khoản '{trimmedUsername}'.", actorUsername: trimmedUsername, ipAddress: clientIp, deviceId: deviceId);
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        user.EnsureAccountActive();

        if (!user.VerifyPassword(plainPassword, _passwordHasher))
        {
            HandleFailedPasswordAttempt(user, trimmedUsername, config, utcNow, clientIp, deviceId);
        }

        if (_configProvider is not null && !AuthSecurityTracker.IsCounterAccessAllowed(user.Role, clientIp, deviceId, config))
        {
            _auditLogService?.RecordAnomaly("UNAUTHORIZED_DEVICE_LOGIN", $"Từ chối đăng nhập tài khoản '{user.Username}' ({user.Role}) từ thiết bị/IP ngoài quầy (IP: {clientIp ?? "N/A"}, Device: {deviceId ?? "N/A"}).", user.Id, user.Username, clientIp, deviceId);
            throw new UnauthorizedAccessDomainException([UserRole.Admin], user.Role, "Tài khoản nhân viên chỉ được phép đăng nhập từ máy tính tại quầy của nhà thuốc (IP hoặc mã thiết bị hợp lệ).");
        }

        if (_configProvider is not null && config.RequireAdmin2FaLogin && user.Role == UserRole.Admin)
        {
            if (string.IsNullOrWhiteSpace(otpCode))
            {
                return new LoginSecurityResult(null, true, DispatchTwoFactorOtp(user, config, utcNow), false);
            }

            if (_otpStore is null) throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ xác thực OTP 2FA.");
            _otpStore.VerifyAndConsume(trimmedUsername, otpCode, utcNow);
        }

        _securityTracker.ResetFailedAttempts(trimmedUsername);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);

        bool passwordExpired = _configProvider is not null && AuthSecurityTracker.IsPasswordExpired(user, config, DateTime.Now);
        _userContext.SetCurrentUser(user.Id, user.Username, user.FullName, user.Role);
        _auditLogService?.Record("LOGIN_SUCCESS", "INFO", $"Đăng nhập thành công vào hệ thống ({user.Role}).", user.Id, user.Username, clientIp, deviceId);

        return new LoginSecurityResult(user, false, null, passwordExpired);
    }

    private void HandleFailedPasswordAttempt(User user, string trimmedUsername, SystemBusinessConfig config, DateTime utcNow, string? clientIp, string? deviceId)
    {
        if (_configProvider is not null)
        {
            var (justLocked, failedCount, indefinite) = _securityTracker.RecordFailedAttempt(trimmedUsername, config.MaxFailedLoginAttempts, config.AccountLockoutDurationMinutes, utcNow);
            if (justLocked)
            {
                string lockDesc = indefinite ? "Tài khoản bị khóa vô thời hạn chờ Admin mở khóa" : $"Tài khoản bị khóa {config.AccountLockoutDurationMinutes} phút";
                _auditLogService?.RecordAnomaly("ACCOUNT_LOCKED", $"Tài khoản '{trimmedUsername}' đã bị khóa sau {failedCount} lần nhập sai mật khẩu ({lockDesc}).", user.Id, user.Username, clientIp, deviceId);

                throw new BusinessRuleException(indefinite
                    ? $"Bạn đã nhập sai mật khẩu {failedCount} lần liên tiếp. Tài khoản đã bị khóa chờ Quản trị viên mở khóa."
                    : $"Bạn đã nhập sai mật khẩu {failedCount} lần liên tiếp. Tài khoản bị khóa trong {config.AccountLockoutDurationMinutes} phút.");
            }
        }

        _auditLogService?.Record("LOGIN_FAILED", "WARNING", $"Nhập sai mật khẩu cho tài khoản '{user.Username}'.", user.Id, user.Username, clientIp, deviceId);
        throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không chính xác.");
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
}
