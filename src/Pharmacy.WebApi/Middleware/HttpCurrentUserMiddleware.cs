using System.Security.Claims;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;

namespace Pharmacy.WebApi.Middleware;

/// <summary>
/// Đồng bộ Claims từ Cookie HttpOnly sang Scoped ICurrentUserContext để RoleGuard tại tầng Service C# hoạt động chuẩn xác.
/// </summary>
public sealed class HttpCurrentUserMiddleware
{
    private readonly RequestDelegate _next;

    public HttpCurrentUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentUserContext currentUserContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            string? idRaw = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            string? username = context.User.FindFirstValue(ClaimTypes.Name);
            string? fullName = context.User.FindFirstValue("FullName");
            string? roleRaw = context.User.FindFirstValue(ClaimTypes.Role);

            if (int.TryParse(idRaw, out int userId) &&
                !string.IsNullOrWhiteSpace(username) &&
                !string.IsNullOrWhiteSpace(fullName) &&
                Enum.TryParse<UserRole>(roleRaw, ignoreCase: true, out UserRole role))
            {
                currentUserContext.SetCurrentUser(userId, username, fullName, role);
            }
            else
            {
                currentUserContext.Clear();
            }
        }
        else
        {
            currentUserContext.Clear();
        }

        await _next(context);
    }
}
