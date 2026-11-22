using Pharmacy.Shared.Domain;

namespace Pharmacy.Shared.Security;

/// <summary>
/// Ngữ cảnh người dùng hiện tại đang đăng nhập để kiểm soát RBAC tại tầng Service.
/// </summary>
public interface ICurrentUserContext
{
    int? UserId { get; }
    string? Username { get; }
    string? FullName { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }

    void SetCurrentUser(int userId, string username, string fullName, UserRole role);
    void Clear();
}
