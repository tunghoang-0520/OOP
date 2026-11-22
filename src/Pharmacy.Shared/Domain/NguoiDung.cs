using System.Text.RegularExpressions;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Shared.Domain;

/// <summary>
/// Thực thể Người dùng dùng chung cho xác thực và phân quyền RBAC xuyên phân hệ TV1 ↔ TV2.
/// Kế thừa PersonBase (cây kế thừa LSP #2), đóng gói chặt với private set và hành vi miền thực chất.
/// </summary>
public sealed class NguoiDung : PersonBase
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 50;
    private const int MinPasswordLength = 6;
    private static readonly Regex UsernamePattern = new(@"^[A-Za-z0-9._\-]{3,50}$", RegexOptions.Compiled);

    public string MaNguoiDung => MaDoiTuong;
    public string TenDangNhap { get; private set; }
    public string MatKhauHash { get; private set; }
    public UserRole VaiTro { get; private set; }

    public NguoiDung(
        string maNguoiDung,
        string tenDangNhap,
        string matKhauHash,
        string hoTen,
        UserRole vaiTro,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        bool isActive = true,
        int id = 0,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
        : base(maNguoiDung, hoTen, soDienThoai, email, diaChi, isActive, id, createdAt, updatedAt)
    {
        TenDangNhap = ValidateUsername(tenDangNhap);
        MatKhauHash = ValidatePasswordHash(matKhauHash);
        VaiTro = ValidateRole(vaiTro);
    }

    /// <summary>
    /// Tạo mới người dùng từ mật khẩu thuần và băm an toàn qua IPasswordHasher.
    /// </summary>
    public static NguoiDung CreateWithPlainPassword(
        string maNguoiDung,
        string tenDangNhap,
        string plainPassword,
        string hoTen,
        UserRole vaiTro,
        IPasswordHasher passwordHasher,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ValidatePlainPassword(plainPassword);

        var hash = passwordHasher.HashPassword(plainPassword);
        return new NguoiDung(
            maNguoiDung: maNguoiDung,
            tenDangNhap: tenDangNhap,
            matKhauHash: hash,
            hoTen: hoTen,
            vaiTro: vaiTro,
            soDienThoai: soDienThoai,
            email: email,
            diaChi: diaChi,
            isActive: true,
            id: 0,
            createdAt: now ?? DateTime.Now);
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

        return passwordHasher.VerifyPassword(plainPassword, MatKhauHash);
    }

    /// <summary>
    /// Kiểm tra điều kiện tài khoản đang hoạt động trước khi cho phép đăng nhập hoặc thao tác.
    /// </summary>
    public void EnsureAccountActive()
    {
        if (!IsActive)
        {
            throw new BusinessRuleException($"Tài khoản '{TenDangNhap}' đã bị khóa và không thể sử dụng.");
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

        MatKhauHash = ValidatePasswordHash(passwordHasher.HashPassword(newPlainPassword));
        MarkUpdated(now);
    }

    /// <summary>
    /// Đặt lại mật khẩu do Quản trị viên (Admin) thực hiện.
    /// </summary>
    public void ResetPassword(string newPlainPassword, IPasswordHasher passwordHasher, DateTime? now = null)
    {
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ValidatePlainPassword(newPlainPassword);

        MatKhauHash = ValidatePasswordHash(passwordHasher.HashPassword(newPlainPassword));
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
                $"Tài khoản '{TenDangNhap}' đã bị khóa trước đó.");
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
                $"Tài khoản '{TenDangNhap}' đang ở trạng thái hoạt động.");
        }

        Activate(now);
    }

    /// <summary>
    /// Thay đổi vai trò RBAC của người dùng.
    /// </summary>
    public void ChangeRole(UserRole newRole, DateTime? now = null)
    {
        VaiTro = ValidateRole(newRole);
        MarkUpdated(now);
    }

    /// <summary>
    /// Kiểm tra người dùng có sở hữu đúng vai trò chỉ định hay không.
    /// </summary>
    public bool HasRole(UserRole role)
    {
        return VaiTro == role;
    }

    /// <summary>
    /// Kiểm tra người dùng có thuộc một trong các vai trò được phép hay không.
    /// </summary>
    public bool HasAnyRole(params UserRole[] roles)
    {
        return roles is not null && roles.Contains(VaiTro);
    }

    public override string GetDisplayProfile()
    {
        var status = IsActive ? "Hoạt động" : "Đã khóa";
        return $"[Người dùng] {MaNguoiDung} - {HoTen} ({TenDangNhap} | {VaiTro} | {status})";
    }

    public override string GetContactSummary()
    {
        return $"{base.GetContactSummary()} | Tài khoản: {TenDangNhap} | Vai trò: {VaiTro}";
    }

    private static string ValidateUsername(string tenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap))
        {
            throw new ValidationDomainException("Tên đăng nhập không được để trống.");
        }

        var trimmed = tenDangNhap.Trim();
        if (trimmed.Length < MinUsernameLength || trimmed.Length > MaxUsernameLength || !UsernamePattern.IsMatch(trimmed))
        {
            throw new ValidationDomainException(
                $"Tên đăng nhập '{trimmed}' không hợp lệ (3–50 ký tự gồm chữ, số, '.', '_', '-').");
        }

        return trimmed;
    }

    private static string ValidatePasswordHash(string matKhauHash)
    {
        if (string.IsNullOrWhiteSpace(matKhauHash))
        {
            throw new ValidationDomainException("Chuỗi băm mật khẩu không được để trống.");
        }

        var trimmed = matKhauHash.Trim();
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
