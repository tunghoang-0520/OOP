using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Services;

public enum OtpChannel
{
    Email = 1,
    Sms = 2
}

public sealed record OtpDispatchResult(bool IsDemoFallback, string? DemoOtpCode);

public sealed record OtpRequestResult(
    string MaskedDestination,
    int ExpiresInSeconds,
    bool IsDemoFallback,
    string? DemoOtpCode);

public interface IOtpSender
{
    OtpDispatchResult SendOtp(User user, OtpChannel channel, string otpCode, int expiresInSeconds);
}

public interface IPasswordResetOtpStore
{
    TimeSpan OtpLifetime { get; }

    void SaveOtp(string username, OtpChannel channel, string otpCode, DateTime utcNow);

    void VerifyAndConsume(string username, string otpCode, DateTime utcNow);
}
