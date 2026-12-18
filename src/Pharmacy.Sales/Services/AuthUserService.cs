using System.Security.Cryptography;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Xác thực đăng nhập PBKDF2-SHA256, đổi/quên mật khẩu OTP giả lập và quản trị tài khoản RBAC (F1.1).
/// </summary>
public sealed partial class AuthUserService
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _userContext;
    private readonly IPasswordResetOtpStore? _otpStore;
    private readonly IOtpSender? _otpSender;

    public AuthUserService(
        IUserRepository userRepo,
        IPasswordHasher passwordHasher,
        ICurrentUserContext userContext,
        IPasswordResetOtpStore? otpStore = null,
        IOtpSender? otpSender = null)
    {
        ArgumentNullException.ThrowIfNull(userRepo);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(userContext);

        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _userContext = userContext;
        _otpStore = otpStore;
        _otpSender = otpSender;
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

    public void ChangeOwnPassword(string currentPlainPassword, string newPlainPassword)
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        User user = _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");

        user.ChangePassword(currentPlainPassword, newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    public OtpRequestResult RequestPasswordResetOtp(string username, OtpChannel channel, DateTime? utcNow = null)
    {
        if (_otpStore is null || _otpSender is null)
        {
            throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ cấp mã OTP quên mật khẩu.");
        }

        if (string.IsNullOrWhiteSpace(username)) throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");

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

        return new OtpRequestResult(MaskDestination(destination, channel), expiresInSeconds, dispatch.IsDemoFallback, dispatch.DemoOtpCode);
    }

    public void ResetPasswordWithOtp(string username, string otpCode, string newPlainPassword, DateTime? utcNow = null)
    {
        if (_otpStore is null) throw new BusinessRuleException("Hệ thống chưa cấu hình dịch vụ xác thực OTP.");
        if (string.IsNullOrWhiteSpace(username)) throw new ValidationDomainException("Vui lòng nhập tên đăng nhập.");
        if (string.IsNullOrWhiteSpace(otpCode)) throw new ValidationDomainException("Vui lòng nhập mã OTP.");

        string trimmedUsername = username.Trim();
        User user = _userRepo.GetByUsername(trimmedUsername)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản phù hợp.");

        user.EnsureAccountActive();
        _otpStore.VerifyAndConsume(trimmedUsername, otpCode, utcNow ?? DateTime.UtcNow);

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
    }

    private static string MaskDestination(string destination, OtpChannel channel)
    {
        string value = destination.Trim();
        if (channel == OtpChannel.Email)
        {
            int atIndex = value.IndexOf('@');
            return atIndex <= 1 ? $"***{(atIndex >= 0 ? value[atIndex..] : string.Empty)}" : $"{value[0]}***{value[(atIndex - 1)..]}";
        }

        return value.Length <= 4 ? new string('*', value.Length) : $"{value[..3]}***{value[^3..]}";
    }
}
