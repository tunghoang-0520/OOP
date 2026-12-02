using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Thực thể Người dùng dùng chung cho xác thực và phân quyền RBAC xuyên phân hệ TV1 ↔ TV2.
/// Kế thừa PersonBase (cây kế thừa LSP #2), đóng gói chặt với private set và hành vi miền thực chất.
/// </summary>
public sealed class User : PersonBase
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 50;
    private const int MinPasswordLength = 6;
    private static readonly Regex UsernamePattern = new(@"^[A-Za-z0-9._\-]{3,50}$", RegexOptions.Compiled);

    public string UserCode => Code;
    public string Username { get; private set; }
    [JsonIgnore]
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public string? Degree { get; private set; }
    public string? DegreeNumber { get; private set; }
    public string? DegreeIssuedBy { get; private set; }
    public DateTime? DegreeIssuedDate { get; private set; }
    public string? DegreeImageUrl { get; private set; }

    public User(
        string userCode,
        string username,
        string passwordHash,
        string fullName,
        UserRole role,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        string? degree = null,
        string? degreeNumber = null,
        string? degreeIssuedBy = null,
        DateTime? degreeIssuedDate = null,
        string? degreeImageUrl = null)
        : base(userCode, fullName, phoneNumber, email, address, isActive, id, createdAt, updatedAt)
    {
        Username = ValidateUsername(username);
        PasswordHash = ValidatePasswordHash(passwordHash);
        Role = ValidateRole(role);
        Degree = NormalizeOptionalText(degree, 120, "Thông tin bằng cấp");
        DegreeNumber = NormalizeOptionalText(degreeNumber, 60, "Số hiệu bằng cấp/chứng chỉ");
        DegreeIssuedBy = NormalizeOptionalText(degreeIssuedBy, 150, "Nơi cấp bằng cấp/chứng chỉ");
        DegreeIssuedDate = NormalizeDegreeIssuedDate(degreeIssuedDate);
        DegreeImageUrl = NormalizeOptionalText(degreeImageUrl, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
    }

    /// <summary>
    /// Tạo mới người dùng từ mật khẩu thuần và băm an toàn qua IPasswordHasher.
    /// </summary>
    public static User CreateWithPlainPassword(
        string userCode,
        string username,
        string plainPassword,
        string fullName,
        UserRole role,
        IPasswordHasher passwordHasher,
        string? phoneNumber = null,
        string? email = null,
        string? address = null,
        DateTime? now = null,
        string? degree = null,
        string? degreeNumber = null,
        string? degreeIssuedBy = null,
        DateTime? degreeIssuedDate = null,
        string? degreeImageUrl = null)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ValidatePlainPassword(plainPassword);

        var hash = passwordHasher.HashPassword(plainPassword);
        return new User(
            userCode: userCode,
            username: username,
            passwordHash: hash,
            fullName: fullName,
            role: role,
            phoneNumber: phoneNumber,
            email: email,
            address: address,
            isActive: true,
            id: 0,
            createdAt: now ?? DateTime.Now,
            degree: degree,
            degreeNumber: degreeNumber,
            degreeIssuedBy: degreeIssuedBy,
            degreeIssuedDate: degreeIssuedDate,
            degreeImageUrl: degreeImageUrl);
    }

    public void UpdateDegree(
        string? degree,
        string? degreeNumber = null,
        string? degreeIssuedBy = null,
        DateTime? degreeIssuedDate = null,
        string? degreeImageUrl = null,
        DateTime? now = null)
    {
        Degree = NormalizeOptionalText(degree, 120, "Thông tin bằng cấp");
        DegreeNumber = NormalizeOptionalText(degreeNumber, 60, "Số hiệu bằng cấp/chứng chỉ");
        DegreeIssuedBy = NormalizeOptionalText(degreeIssuedBy, 150, "Nơi cấp bằng cấp/chứng chỉ");
        DegreeIssuedDate = NormalizeDegreeIssuedDate(degreeIssuedDate);
        DegreeImageUrl = NormalizeOptionalText(degreeImageUrl, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
        MarkUpdated(now);
    }

    public void UpdateDegreeImage(string? degreeImageUrl, DateTime? now = null)
    {
        DegreeImageUrl = NormalizeOptionalText(degreeImageUrl, 300, "Đường dẫn ảnh bằng cấp/chứng chỉ");
        MarkUpdated(now);
    }

    private static string? NormalizeOptionalText(string? value, int maxLength, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationDomainException($"{fieldLabel} không được vượt quá {maxLength} ký tự.");
        }

        return trimmed;
    }

    private static DateTime? NormalizeDegreeIssuedDate(DateTime? date)
    {
        if (!date.HasValue)
        {
            return null;
        }

        DateTime normalized = date.Value.Date;
        if (normalized > DateTime.Today)
        {
            throw new ValidationDomainException("Ngày cấp bằng cấp/chứng chỉ không được lớn hơn ngày hiện tại.");
        }

        return normalized;
    }

    /// <summary>
    /// Xác thực mật khẩu đầu vào so với chuỗi hash lưu trong thực thể.
    /// </summary>
    public bool VerifyPassword(string plainPassword, IPasswordHasher passwordHasher)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);

        if (string.IsNullOrEmpty(plainPassword))
        {
            return false;
        }

        return passwordHasher.VerifyPassword(plainPassword, PasswordHash);
    }

    /// <summary>
    /// Kiểm tra điều kiện tài khoản đang hoạt động trước khi cho phép đăng nhập hoặc thao tác.
    /// </summary>
    public void EnsureAccountActive()
    {
        if (!IsActive)
        {
            throw new BusinessRuleException($"Tài khoản '{Username}' đã bị khóa và không thể sử dụng.");
        }
    }

    /// <summary>
    /// Đổi mật khẩu của người dùng sau khi xác thực mật khẩu hiện tại.
    /// </summary>
    public void ChangePassword(
        string currentPlainPassword,
        string newPlainPassword,
        IPasswordHasher passwordHasher,
        DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);
        EnsureAccountActive();

        if (!VerifyPassword(currentPlainPassword, passwordHasher))
        {
            throw new BusinessRuleException("Mật khẩu hiện tại không chính xác.");
        }

        ValidatePlainPassword(newPlainPassword);

        if (string.Equals(currentPlainPassword, newPlainPassword, StringComparison.Ordinal))
        {
            throw new ValidationDomainException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        PasswordHash = ValidatePasswordHash(passwordHasher.HashPassword(newPlainPassword));
        MarkUpdated(now);
    }

    /// <summary>
    /// Đặt lại mật khẩu do Quản trị viên (Admin) thực hiện.
    /// </summary>
    public void ResetPassword(string newPlainPassword, IPasswordHasher passwordHasher, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ValidatePlainPassword(newPlainPassword);

        PasswordHash = ValidatePasswordHash(passwordHasher.HashPassword(newPlainPassword));
        MarkUpdated(now);
    }

    /// <summary>
    /// Khóa tài khoản người dùng (State Guard ngăn khóa lặp).
    /// </summary>
    public void LockAccount(DateTime? now = null)
    {
        if (!IsActive)
        {
            throw new InvalidStateTransitionException(
                "Locked",
                "Locked",
                $"Tài khoản '{Username}' đã bị khóa trước đó.");
        }

        Deactivate(now);
    }

    /// <summary>
    /// Mở khóa tài khoản người dùng (State Guard ngăn mở khóa lặp).
    /// </summary>
    public void UnlockAccount(DateTime? now = null)
    {
        if (IsActive)
        {
            throw new InvalidStateTransitionException(
                "Active",
                "Active",
                $"Tài khoản '{Username}' đang ở trạng thái hoạt động.");
        }

        Activate(now);
    }

    /// <summary>
    /// Thay đổi vai trò RBAC của người dùng.
    /// </summary>
    public void ChangeRole(UserRole newRole, DateTime? now = null)
    {
        Role = ValidateRole(newRole);
        MarkUpdated(now);
    }

    /// <summary>
    /// Kiểm tra người dùng có sở hữu đúng vai trò chỉ định hay không.
    /// </summary>
    public bool HasRole(UserRole role)
    {
        return Role == role;
    }

    /// <summary>
    /// Kiểm tra người dùng có thuộc một trong các vai trò được phép hay không.
    /// </summary>
    public bool HasAnyRole(params UserRole[] roles)
    {
        return roles is not null && roles.Contains(Role);
    }

    public override string GetDisplayProfile()
    {
        var status = IsActive ? "Hoạt động" : "Đã khóa";
        return $"[Người dùng] {UserCode} - {FullName} ({Username} | {Role} | {status})";
    }

    public override string GetContactSummary()
    {
        return $"{base.GetContactSummary()} | Tài khoản: {Username} | Vai trò: {Role}";
    }

    private static string ValidateUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Tên đăng nhập không được để trống.");
        }

        var trimmed = username.Trim();
        if (trimmed.Length < MinUsernameLength || trimmed.Length > MaxUsernameLength || !UsernamePattern.IsMatch(trimmed))
        {
            throw new ValidationDomainException(
                $"Tên đăng nhập '{trimmed}' không hợp lệ (3–50 ký tự gồm chữ, số, '.', '_', '-').");
        }

        return trimmed;
    }

    private static string ValidatePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ValidationDomainException("Chuỗi băm mật khẩu không được để trống.");
        }

        var trimmed = passwordHash.Trim();
        if (trimmed.Length > 256)
        {
            throw new ValidationDomainException("Chuỗi băm mật khẩu vượt quá độ dài tối đa 256 ký tự.");
        }

        return trimmed;
    }

    private static void ValidatePlainPassword(string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) || plainPassword.Length < MinPasswordLength)
        {
            throw new ValidationDomainException($"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự và không chỉ gồm khoảng trắng.");
        }
    }

    private static UserRole ValidateRole(UserRole role)
    {
        if (!Enum.IsDefined(typeof(UserRole), role))
        {
            throw new ValidationDomainException($"Vai trò người dùng '{role}' không hợp lệ.");
        }

        return role;
    }
}
