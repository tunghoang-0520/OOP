using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Security;

public sealed class OtpSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
    public bool EnableDemoFallback { get; set; } = true;
}

/// <summary>
/// Gửi mã OTP ở chế độ mô phỏng (Demo) cho cả hai kênh Email và SĐT (SMS).
/// </summary>
public sealed class SmtpAndDemoOtpSender : IOtpSender
{
    public SmtpAndDemoOtpSender(
        OtpSettings? settings = null,
        ISystemConfigProvider? systemConfigProvider = null)
    {
        _ = settings;
        _ = systemConfigProvider;
    }

    public OtpDispatchResult SendOtp(User user, OtpChannel channel, string otpCode, int expiresInSeconds)
    {
        string target = channel == OtpChannel.Email
            ? (user.Email ?? string.Empty)
            : (user.PhoneNumber ?? string.Empty);

        Console.WriteLine(
            $"[OTP-DEMO] Channel={channel} | User={user.Username} | Target={target} | OTP={otpCode} | TTL={expiresInSeconds}s");

        return new OtpDispatchResult(IsDemoFallback: true, DemoOtpCode: otpCode);
    }
}
