using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using NhaThuoc.WebApi.TiemPhuThuoc;
using NhaThuoc.WebApi.TrungGian;
using NhaThuoc.WebApi.DichVu;

var boTaoUngDung = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    boTaoUngDung.WebHost.UseUrls("http://localhost:5000");
}

boTaoUngDung.Services.ThemDichVuNhaThuoc(boTaoUngDung.Environment.ContentRootPath);

boTaoUngDung.Services
    .AddControllers(tuyChon =>
    {
        tuyChon.Filters.Add<BoLocMaTranPhanQuyenFilter>();
    })
    .AddJsonOptions(tuyChon =>
    {
        tuyChon.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        tuyChon.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

boTaoUngDung.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(tuyChon =>
    {
        tuyChon.Cookie.Name = "PharmCare.Session";
        tuyChon.Cookie.HttpOnly = true;
        tuyChon.Cookie.SameSite = SameSiteMode.Lax;
        tuyChon.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        tuyChon.ExpireTimeSpan = TimeSpan.FromHours(12);
        tuyChon.SlidingExpiration = true;
        tuyChon.Events.OnRedirectToLogin = nguCanh =>
        {
            nguCanh.Response.StatusCode = StatusCodes.Status401Unauthorized;
            nguCanh.Response.ContentType = "application/json; charset=utf-8";
            return nguCanh.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                maLoi = "UNAUTHENTICATED",
                thongBao = "Phiên đăng nhập đã hết hạn hoặc chưa đăng nhập."
            }));
        };
        tuyChon.Events.OnRedirectToAccessDenied = nguCanh =>
        {
            nguCanh.Response.StatusCode = StatusCodes.Status403Forbidden;
            nguCanh.Response.ContentType = "application/json; charset=utf-8";
            return nguCanh.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                maLoi = "UNAUTHORIZED_ACCESS",
                thongBao = "Bạn không có quyền truy cập tài nguyên này."
            }));
        };
    });

boTaoUngDung.Services.AddAuthorization();

boTaoUngDung.Services.AddRateLimiter(tuyChon =>
{
    tuyChon.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    tuyChon.AddPolicy("auth-login", nguCanhHttp =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: nguCanhHttp.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

var ungDung = boTaoUngDung.Build();

// Khởi tạo sớm 3 Observers & SSE Broadcaster để luôn lắng nghe ITrucSuKienNhaThuoc
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatTonThapObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.KhoThuoc.MauThietKe.QuanSatCanHanObserver>();
ungDung.Services.GetRequiredService<NhaThuoc.BanHang.MauThietKe.QuanSatDashboardObserver>();
ungDung.Services.GetRequiredService<BoPhatSuKienThoiGianThuc>();

ungDung.UseMiddleware<BoXuLyNgoaiLeNghiepVuMiddleware>();

ungDung.UseDefaultFiles();
ungDung.UseStaticFiles();

ungDung.UseRouting();
ungDung.UseRateLimiter();
ungDung.UseAuthentication();
ungDung.UseMiddleware<BoNapNguoiDungHienTaiMiddleware>();
ungDung.UseAuthorization();

ungDung.MapControllers();
ungDung.MapFallbackToFile("index.html");

if (!ungDung.Environment.IsEnvironment("Testing") &&
    !string.Equals(Environment.GetEnvironmentVariable("PHARMACY_NO_BROWSER"), "1", StringComparison.OrdinalIgnoreCase))
{
    ungDung.Lifetime.ApplicationStarted.Register(() =>
    {
        string url = ungDung.Urls.FirstOrDefault() ?? "http://localhost:5000";
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ngoaiLe) when (ngoaiLe is Win32Exception or InvalidOperationException)
        {
            ungDung.Logger.LogWarning(ngoaiLe, "Không thể tự động mở trình duyệt cho URL {Url}.", url);
        }
    });
}

ungDung.Run();

public partial class Program
{
}
