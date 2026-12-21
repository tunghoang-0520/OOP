using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Pharmacy.WebApi.DependencyInjection;
using Pharmacy.WebApi.Middleware;
using Pharmacy.WebApi.Services;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://localhost:5000");
}

builder.Services.AddPharmacyServices(builder.Environment.ContentRootPath);

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<RbacMatrixActionFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "PharmCare.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            return ctx.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                errorCode = "UNAUTHENTICATED",
                message = "Phiên đăng nhập đã hết hạn hoặc chưa đăng nhập."
            }));
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            return ctx.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                errorCode = "UNAUTHORIZED_ACCESS",
                message = "Bạn không có quyền truy cập tài nguyên này."
            }));
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

var app = builder.Build();

// Khởi tạo sớm 3 Observers & SSE Broadcaster để luôn lắng nghe IPharmacyEventBus
app.Services.GetRequiredService<Pharmacy.Inventory.Patterns.LowStockAlertObserver>();
app.Services.GetRequiredService<Pharmacy.Inventory.Patterns.NearExpiryAlertObserver>();
app.Services.GetRequiredService<Pharmacy.Sales.Patterns.DashboardMetricsObserver>();
app.Services.GetRequiredService<RealtimeEventBroadcaster>();

app.UseMiddleware<DomainExceptionMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<HttpCurrentUserMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

if (!app.Environment.IsEnvironment("Testing") &&
    !string.Equals(Environment.GetEnvironmentVariable("PHARMACY_NO_BROWSER"), "1", StringComparison.OrdinalIgnoreCase))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        string url = app.Urls.FirstOrDefault() ?? "http://localhost:5000";
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            app.Logger.LogWarning(ex, "Không thể tự động mở trình duyệt cho URL {Url}.", url);
        }
    });
}

app.Run();

public partial class Program
{
}
