using System.Security.Cryptography;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed partial class AuthUserService
{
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

        return new OtpRequestResult(MaskDestination(destination, channel), expiresInSeconds, dispatch.IsDemoFallback, dispatch.DemoOtpCode);
    }

    public void ChangeOwnPassword(string currentPlainPassword, string newPlainPassword)
    {
        int currentUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        User user = _userRepo.GetById(currentUserId)
            ?? throw new BusinessRuleException("Không tìm thấy tài khoản hiện đang đăng nhập.");

        ValidatePasswordPolicyAndHistory(user, newPlainPassword);

        user.ChangePassword(currentPlainPassword, newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
        _auditLogService?.Record("PASSWORD_CHANGED", "INFO", $"Người dùng '{user.Username}' đã thay đổi mật khẩu cá nhân.", user.Id, user.Username);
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
        ValidatePasswordPolicyAndHistory(user, newPlainPassword);
        _otpStore.VerifyAndConsume(trimmedUsername, otpCode, utcNow ?? DateTime.UtcNow);

        user.ResetPassword(newPlainPassword, _passwordHasher, DateTime.Now);
        _userRepo.Update(user);
        _securityTracker.RecordPasswordHash(user.Id, user.PasswordHash);
        _securityTracker.ResetFailedAttempts(user.Username);
    }

    private void ValidatePasswordPolicyAndHistory(User user, string newPlainPassword)
    {
        if (_configProvider is null) return;
        SystemBusinessConfig config = _configProvider.Current;
        AuthSecurityTracker.ValidatePasswordComplexity(newPlainPassword, config);
        _securityTracker.EnsureNotInPasswordHistory(user.Id, user.PasswordHash, newPlainPassword, config.PasswordHistoryCount, _passwordHasher);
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
