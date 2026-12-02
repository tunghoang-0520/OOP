using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Lưu trữ mã OTP quên mật khẩu trên bộ nhớ (hết hạn sau 2 phút, cooldown gửi lại 60 giây, tối đa 5 lần nhập sai).
/// </summary>
public sealed class InMemoryPasswordResetOtpStore : IPasswordResetOtpStore
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    private sealed class OtpEntry
    {
        public string OtpCode { get; init; } = string.Empty;
        public OtpChannel Channel { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public DateTime ExpiresAtUtc { get; init; }
        public int FailedAttempts { get; set; }
    }

    private readonly ConcurrentDictionary<string, OtpEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public TimeSpan OtpLifetime { get; }

    public InMemoryPasswordResetOtpStore()
        : this(TimeSpan.FromMinutes(2))
    {
    }

    public InMemoryPasswordResetOtpStore(TimeSpan otpLifetime)
    {
        OtpLifetime = otpLifetime;
    }

    public void SaveOtp(string username, OtpChannel channel, string otpCode, DateTime utcNow)
    {
        string key = NormalizeKey(username);
        if (_entries.TryGetValue(key, out OtpEntry? existing))
        {
            TimeSpan elapsed = utcNow - existing.CreatedAtUtc;
            if (elapsed < ResendCooldown && utcNow < existing.ExpiresAtUtc)
            {
                int waitSeconds = Math.Max(1, (int)Math.Ceiling((ResendCooldown - elapsed).TotalSeconds));
                throw new BusinessRuleException($"Vui lòng đợi {waitSeconds} giây trước khi yêu cầu gửi lại mã OTP.");
            }
        }

        _entries[key] = new OtpEntry
        {
            OtpCode = otpCode,
            Channel = channel,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = utcNow.Add(OtpLifetime),
            FailedAttempts = 0
        };
    }

    public void VerifyAndConsume(string username, string otpCode, DateTime utcNow)
    {
        string key = NormalizeKey(username);
        if (!_entries.TryGetValue(key, out OtpEntry? entry))
        {
            throw new BusinessRuleException("Mã OTP không tồn tại hoặc đã hết hạn. Vui lòng yêu cầu mã mới.");
        }

        lock (entry)
        {
            if (utcNow > entry.ExpiresAtUtc)
            {
                _entries.TryRemove(key, out _);
                throw new BusinessRuleException("Mã OTP đã hết hạn (quá 2 phút). Vui lòng yêu cầu gửi lại mã mới.");
            }

            if (!FixedTimeEquals(entry.OtpCode, otpCode.Trim()))
            {
                entry.FailedAttempts++;
                if (entry.FailedAttempts >= MaxFailedAttempts)
                {
                    _entries.TryRemove(key, out _);
                    throw new BusinessRuleException("Bạn đã nhập sai mã OTP quá 5 lần. Mã OTP đã bị hủy, vui lòng yêu cầu mã mới.");
                }

                int remaining = MaxFailedAttempts - entry.FailedAttempts;
                throw new BusinessRuleException($"Mã OTP không chính xác. Bạn còn {remaining} lần thử.");
            }

            _entries.TryRemove(key, out _);
        }
    }

    private static string NormalizeKey(string username) => username.Trim().ToLowerInvariant();

    private static bool FixedTimeEquals(string a, string b)
    {
        byte[] bytesA = Encoding.UTF8.GetBytes(a);
        byte[] bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
