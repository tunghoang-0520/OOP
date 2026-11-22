using System.Security.Cryptography;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Security;

/// <summary>
/// Cài đặt chuẩn PBKDF2-HMAC-SHA256 kèm salt ngẫu nhiên 16 bytes và so sánh constant-time
/// (<see cref="CryptographicOperations.FixedTimeEquals"/>) nhằm chống tấn công Rainbow Table &amp; Timing Attack.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const string AlgorithmIdentifier = "PBKDF2-SHA256";
    private const char Delimiter = '$';
    private const int SaltSizeBytes = 16;
    private const int KeySizeBytes = 32;
    private const int DefaultIterations = 100_000;
    private const int MinAllowedIterations = 10_000;

    private readonly int _iterations;

    public Pbkdf2PasswordHasher(int iterations = DefaultIterations)
    {
        if (iterations < MinAllowedIterations)
        {
            throw new ValidationDomainException(
                $"Số vòng lặp PBKDF2 phải tối thiểu {MinAllowedIterations:N0} để đảm bảo an toàn mật khẩu.");
        }

        _iterations = iterations;
    }

    /// <inheritdoc />
    public string HashPassword(string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword))
        {
            throw new ValidationDomainException("Mật khẩu cần băm không được để trống.");
        }

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] derivedKey = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            _iterations,
            HashAlgorithmName.SHA256,
            KeySizeBytes);

        return string.Join(
            Delimiter,
            AlgorithmIdentifier,
            _iterations.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(derivedKey));
    }

    /// <inheritdoc />
    public bool VerifyPassword(string plainPassword, string storedHash)
    {
        if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        string[] parts = storedHash.Trim().Split(Delimiter);
        if (parts.Length != 4)
        {
            return false;
        }

        if (!string.Equals(parts[0], AlgorithmIdentifier, StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(
                parts[1],
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out int iterations)
            || iterations < MinAllowedIterations)
        {
            return false;
        }

        if (!TryDecodeBase64(parts[2], out byte[] salt) || salt.Length < SaltSizeBytes)
        {
            return false;
        }

        if (!TryDecodeBase64(parts[3], out byte[] expectedKey) || expectedKey.Length == 0)
        {
            return false;
        }

        byte[] actualKey = Rfc2898DeriveBytes.Pbkdf2(
            plainPassword,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }

    private static bool TryDecodeBase64(string base64, out byte[] bytes)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            bytes = Array.Empty<byte>();
            return false;
        }

        byte[] buffer = new byte[(base64.Length * 3 / 4) + 3];
        if (!Convert.TryFromBase64String(base64, buffer, out int bytesWritten))
        {
            bytes = Array.Empty<byte>();
            return false;
        }

        bytes = buffer[..bytesWritten];
        return true;
    }
}
