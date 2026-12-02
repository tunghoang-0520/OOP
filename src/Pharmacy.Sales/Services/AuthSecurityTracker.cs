using System.Collections.Concurrent;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Theo dõi trạng thái khóa đăng nhập (Account Lockout), lịch sử mật khẩu
/// và kiểm tra chính sách bảo mật (độ phức tạp mật khẩu, IP/thiết bị quầy).
/// </summary>
public sealed class AuthSecurityTracker
{
    private sealed class FailedAttemptState
    {
        public int FailedCount { get; set; }
        public DateTime? LockedUntilUtc { get; set; }
        public bool IsLockedIndefinitely { get; set; }
        public object Sync { get; } = new();
    }

    private readonly ConcurrentDictionary<string, FailedAttemptState> _failedAttempts = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, List<string>> _passwordHistory = new();

    public void EnsureNotLocked(string username, DateTime utcNow)
    {
        if (!_failedAttempts.TryGetValue(username, out FailedAttemptState? state))
        {
            return;
        }

        lock (state.Sync)
        {
            if (state.IsLockedIndefinitely)
            {
                throw new BusinessRuleException(
                    "Tài khoản đã bị khóa do nhập sai mật khẩu quá số lần quy định. Vui lòng liên hệ Quản trị viên (Admin) để mở khóa.");
            }

            if (state.LockedUntilUtc.HasValue)
            {
                if (state.LockedUntilUtc.Value > utcNow)
                {
                    int remainingMinutes = Math.Max(1, (int)Math.Ceiling((state.LockedUntilUtc.Value - utcNow).TotalMinutes));
                    throw new BusinessRuleException(
                        $"Tài khoản tạm thời bị khóa do nhập sai mật khẩu quá nhiều lần. Vui lòng thử lại sau {remainingMinutes} phút hoặc liên hệ Admin mở khóa.");
                }

                // Hết thời gian khóa tự động -> reset bộ đếm
                state.FailedCount = 0;
                state.LockedUntilUtc = null;
            }
        }
    }

    public (bool JustLocked, int FailedCount, bool Indefinite) RecordFailedAttempt(
        string username,
        int maxAttempts,
        int lockoutMinutes,
        DateTime utcNow)
    {
        FailedAttemptState state = _failedAttempts.GetOrAdd(username, _ => new FailedAttemptState());
        lock (state.Sync)
        {
            state.FailedCount++;
            if (state.FailedCount >= maxAttempts)
            {
                if (lockoutMinutes <= 0)
                {
                    state.IsLockedIndefinitely = true;
                    state.LockedUntilUtc = null;
                    return (true, state.FailedCount, true);
                }

                state.LockedUntilUtc = utcNow.AddMinutes(lockoutMinutes);
                state.IsLockedIndefinitely = false;
                return (true, state.FailedCount, false);
            }

            return (false, state.FailedCount, false);
        }
    }

    public void ResetFailedAttempts(string username)
    {
        if (_failedAttempts.TryGetValue(username, out FailedAttemptState? state))
        {
            lock (state.Sync)
            {
                state.FailedCount = 0;
                state.LockedUntilUtc = null;
                state.IsLockedIndefinitely = false;
            }
        }
    }

    public static void ValidatePasswordComplexity(string plainPassword, SystemBusinessConfig config)
    {
        if (string.IsNullOrEmpty(plainPassword) || plainPassword.Length < config.PasswordMinLength)
        {
            throw new ValidationDomainException($"Mật khẩu phải có ít nhất {config.PasswordMinLength} ký tự.");
        }

        if (config.PasswordRequireUppercase && !plainPassword.Any(char.IsUpper))
        {
            throw new ValidationDomainException("Mật khẩu phải chứa ít nhất 1 chữ cái viết hoa (A-Z).");
        }

        if (config.PasswordRequireDigit && !plainPassword.Any(char.IsDigit))
        {
            throw new ValidationDomainException("Mật khẩu phải chứa ít nhất 1 chữ số (0-9).");
        }

        if (config.PasswordRequireSpecialChar && !plainPassword.Any(c => !char.IsLetterOrDigit(c)))
        {
            throw new ValidationDomainException("Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt (VD: !@#$%^&*).");
        }
    }

    public void EnsureNotInPasswordHistory(
        int userId,
        string currentPasswordHash,
        string newPlainPassword,
        int historyCount,
        IPasswordHasher hasher)
    {
        if (historyCount <= 0)
        {
            return;
        }

        List<string> hashes = _passwordHistory.GetOrAdd(userId, _ => [currentPasswordHash]);
        List<string> snapshot;
        lock (hashes)
        {
            if (!hashes.Contains(currentPasswordHash, StringComparer.Ordinal))
            {
                hashes.Insert(0, currentPasswordHash);
            }
            snapshot = hashes.Take(historyCount).ToList();
        }

        foreach (string oldHash in snapshot)
        {
            if (hasher.VerifyPassword(newPlainPassword, oldHash))
            {
                throw new ValidationDomainException(
                    $"Mật khẩu mới không được trùng với {historyCount} mật khẩu gần nhất đã sử dụng.");
            }
        }
    }

    public void RecordPasswordHash(int userId, string passwordHash, int maxKeep = 20)
    {
        List<string> hashes = _passwordHistory.GetOrAdd(userId, _ => []);
        lock (hashes)
        {
            hashes.RemoveAll(h => string.Equals(h, passwordHash, StringComparison.Ordinal));
            hashes.Insert(0, passwordHash);
            if (hashes.Count > maxKeep)
            {
                hashes.RemoveRange(maxKeep, hashes.Count - maxKeep);
            }
        }
    }

    public static bool IsCounterAccessAllowed(
        UserRole role,
        string? clientIp,
        string? deviceId,
        SystemBusinessConfig config)
    {
        if (!config.RestrictCashierByIpOrDevice || role == UserRole.Admin)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(clientIp) && string.IsNullOrWhiteSpace(deviceId))
        {
            return true;
        }

        var allowed = (config.AllowedCounterIpsOrDevices ?? string.Empty)
            .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (allowed.Length == 0)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(clientIp) &&
            allowed.Any(a => string.Equals(a, clientIp.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(deviceId) &&
            allowed.Any(a => string.Equals(a, deviceId.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    public static bool IsPasswordExpired(User user, SystemBusinessConfig config, DateTime now)
    {
        if (config.PasswordExpirationDays <= 0)
        {
            return false;
        }

        DateTime lastChanged = user.UpdatedAt ?? user.CreatedAt;
        return (now - lastChanged).TotalDays > config.PasswordExpirationDays;
    }
}
