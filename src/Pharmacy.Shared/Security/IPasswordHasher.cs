namespace Pharmacy.Shared.Security;

/// <summary>
/// Hợp đồng băm và xác thực mật khẩu an toàn (PBKDF2 + Salt).
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string plainPassword, string storedHash);
}
