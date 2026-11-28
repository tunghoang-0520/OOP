using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Security;

/// <summary>
/// Cổng kiểm tra phân quyền RBAC bắt buộc tại đầu mỗi phương thức Service.
/// </summary>
public static class RoleGuard
{
    public static void RequireAuthenticated(ICurrentUserContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.IsAuthenticated || context.UserId is null or <= 0 || context.Role is null)
        {
            throw new UnauthorizedAccessDomainException(
                Array.Empty<UserRole>(),
                null,
                "Phiên làm việc chưa đăng nhập. Vui lòng đăng nhập trước khi thao tác.");
        }
    }

    public static void RequireRoles(ICurrentUserContext context, params UserRole[] allowedRoles)
    {
        RequireAuthenticated(context);

        if (allowedRoles is null || allowedRoles.Length == 0)
        {
            throw new ArgumentException("Phải chỉ định ít nhất một vai trò hợp lệ.", nameof(allowedRoles));
        }

        if (!allowedRoles.Contains(context.Role!.Value))
        {
            throw new UnauthorizedAccessDomainException(allowedRoles, context.Role);
        }
    }

    /// <summary>
    /// Xác thực phiên đăng nhập hiện tại và trả về UserId hợp lệ để gán CreatedByUserId/CancelledByUserId.
    /// </summary>
    public static int RequireAuthenticatedUserId(ICurrentUserContext context)
    {
        RequireAuthenticated(context);
        return context.UserId!.Value;
    }

    /// <summary>
    /// Kiểm tra nhanh ngữ cảnh hiện tại có thuộc một trong các vai trò cho phép hay không (không ném ngoại lệ).
    /// </summary>
    public static bool HasAnyRole(ICurrentUserContext context, params UserRole[] allowedRoles)
    {
        if (context is null || !context.IsAuthenticated || context.Role is null || allowedRoles is null || allowedRoles.Length == 0)
        {
            return false;
        }

        return allowedRoles.Contains(context.Role.Value);
    }
}
