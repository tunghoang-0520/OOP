using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Shared.Security;

/// <summary>
/// Cổng kiểm tra phân quyền RBAC bắt buộc tại đầu mỗi phương thức Service.
/// </summary>
public static class RoleGuard
{
    private static readonly AsyncLocal<IReadOnlySet<UserRole>?> DynamicFeatureAllowedRoles = new();

    /// <summary>
    /// Mở phạm vi kiểm tra phân quyền động theo ma trận RBAC cho luồng xử lý hiện tại.
    /// Khi giải phóng (Dispose), phạm vi trở về kiểm tra tĩnh mặc định.
    /// </summary>
    public static IDisposable BeginDynamicFeatureScope(IEnumerable<UserRole> allowedRoles)
    {
        ArgumentNullException.ThrowIfNull(allowedRoles);
        IReadOnlySet<UserRole>? previous = DynamicFeatureAllowedRoles.Value;
        DynamicFeatureAllowedRoles.Value = new HashSet<UserRole>(allowedRoles);
        return new DynamicScopeHandle(previous);
    }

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

        // Never allow feature-level dynamic RBAC scope to escalate an Admin-only governance guard.
        bool isAdminOnlyGuard = allowedRoles.Length == 1 && allowedRoles[0] == UserRole.Admin;
        IReadOnlySet<UserRole>? dynamicRoles = DynamicFeatureAllowedRoles.Value;
        bool isAllowed = isAdminOnlyGuard
            ? context.Role!.Value == UserRole.Admin
            : (dynamicRoles is not null
                ? dynamicRoles.Contains(context.Role!.Value)
                : allowedRoles.Contains(context.Role!.Value));

        if (!isAllowed)
        {
            UserRole[] effectiveExpected = isAdminOnlyGuard || dynamicRoles is null
                ? allowedRoles
                : dynamicRoles.ToArray();
            throw new UnauthorizedAccessDomainException(effectiveExpected, context.Role);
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

        bool isAdminOnlyGuard = allowedRoles.Length == 1 && allowedRoles[0] == UserRole.Admin;
        if (isAdminOnlyGuard)
        {
            return context.Role.Value == UserRole.Admin;
        }

        IReadOnlySet<UserRole>? dynamicRoles = DynamicFeatureAllowedRoles.Value;
        return dynamicRoles is not null
            ? dynamicRoles.Contains(context.Role.Value)
            : allowedRoles.Contains(context.Role.Value);
    }

    private sealed class DynamicScopeHandle : IDisposable
    {
        private readonly IReadOnlySet<UserRole>? _previous;
        private bool _disposed;

        public DynamicScopeHandle(IReadOnlySet<UserRole>? previous)
        {
            _previous = previous;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DynamicFeatureAllowedRoles.Value = _previous;
        }
    }
}
