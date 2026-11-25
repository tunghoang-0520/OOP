using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Security;

/// <summary>
/// Cài đặt an toàn đa luồng cho ngữ cảnh phiên người dùng đang đăng nhập (dùng chung TV1 ↔ TV2).
/// </summary>
public sealed class CurrentUserContext : ICurrentUserContext
{
    private readonly object _syncRoot = new();

    private int? _userId;
    private string? _username;
    private string? _fullName;
    private UserRole? _role;

    public int? UserId
    {
        get
        {
            lock (_syncRoot)
            {
                return _userId;
            }
        }
    }

    public string? Username
    {
        get
        {
            lock (_syncRoot)
            {
                return _username;
            }
        }
    }

    public string? FullName
    {
        get
        {
            lock (_syncRoot)
            {
                return _fullName;
            }
        }
    }

    public UserRole? Role
    {
        get
        {
            lock (_syncRoot)
            {
                return _role;
            }
        }
    }

    public bool IsAuthenticated
    {
        get
        {
            lock (_syncRoot)
            {
                return _userId is > 0 && _role.HasValue;
            }
        }
    }

    public void SetCurrentUser(int userId, string username, string fullName, UserRole role)
    {
        if (userId <= 0)
        {
            throw new ValidationDomainException("Mã người dùng trong phiên đăng nhập phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationDomainException("Tên đăng nhập không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ValidationDomainException("Họ tên người dùng không được để trống.");
        }

        if (!Enum.IsDefined(typeof(UserRole), role))
        {
            throw new ValidationDomainException($"Vai trò '{role}' không hợp lệ.");
        }

        lock (_syncRoot)
        {
            _userId = userId;
            _username = username.Trim();
            _fullName = fullName.Trim();
            _role = role;
        }
    }

    public void Clear()
    {
        lock (_syncRoot)
        {
            _userId = null;
            _username = null;
            _fullName = null;
            _role = null;
        }
    }
}
