using Microsoft.AspNetCore.Mvc.Filters;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.WebApi.Middleware;

/// <summary>
/// Đánh dấu Controller hoặc Action thuộc về một FeatureKey trong ma trận phân quyền RBAC động.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class RbacFeatureAttribute : Attribute
{
    public RbacFeatureAttribute(string featureKey)
    {
        FeatureKey = featureKey;
    }

    public string FeatureKey { get; }
}

/// <summary>
/// Bộ lọc kiểm tra và áp dụng quyền truy cập động theo ma trận phân quyền RBAC hiện hành.
/// </summary>
public sealed class RbacMatrixActionFilter : IAsyncActionFilter
{
    private readonly IRbacMatrixProvider _rbacMatrixProvider;
    private readonly ICurrentUserContext _userContext;

    public RbacMatrixActionFilter(
        IRbacMatrixProvider rbacMatrixProvider,
        ICurrentUserContext userContext)
    {
        _rbacMatrixProvider = rbacMatrixProvider;
        _userContext = userContext;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        RbacFeatureAttribute? featureAttr = context.ActionDescriptor.EndpointMetadata
            .OfType<RbacFeatureAttribute>()
            .LastOrDefault();

        if (featureAttr is null || string.IsNullOrWhiteSpace(featureAttr.FeatureKey))
        {
            await next();
            return;
        }

        if (!_userContext.IsAuthenticated || _userContext.Role is null)
        {
            await next();
            return;
        }

        IReadOnlyList<UserRole> allowedRoles = _rbacMatrixProvider.GetAllowedRoles(featureAttr.FeatureKey);
        if (!allowedRoles.Contains(_userContext.Role.Value))
        {
            throw new UnauthorizedAccessDomainException(
                allowedRoles,
                _userContext.Role,
                $"Vai trò '{_userContext.Role.Value}' không có quyền truy cập chức năng '{featureAttr.FeatureKey}' theo ma trận phân quyền hiện tại.");
        }

        using (RoleGuard.BeginDynamicFeatureScope(allowedRoles))
        {
            await next();
        }
    }
}
