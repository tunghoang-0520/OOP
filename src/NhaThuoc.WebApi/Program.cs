using System.ComponentModel;
using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.WebApi.TiemPhuThuoc;
using NhaThuoc.WebApi.TrungGian;
using NhaThuoc.WebApi.DichVu;

const string TenCookiePhien = "PharmCare.Session";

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
        tuyChon.Cookie.Name = TenCookiePhien;
        tuyChon.Cookie.HttpOnly = true;
        tuyChon.Cookie.SameSite = SameSiteMode.Lax;
        tuyChon.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        tuyChon.ExpireTimeSpan = TimeSpan.FromHours(12);
        tuyChon.SlidingExpiration = true;
        tuyChon.Events.OnValidatePrincipal = async nguCanh =>
        {
            string? idChuoi = nguCanh.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            string? vaiTroChuoi = nguCanh.Principal?.FindFirstValue(ClaimTypes.Role);
            if (!int.TryParse(idChuoi, out int idNguoiDung) ||
                !Enum.TryParse<VaiTroNguoiDung>(vaiTroChuoi, ignoreCase: true, out VaiTroNguoiDung vaiTroClaim))
            {
                nguCanh.RejectPrincipal();
                await nguCanh.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            IKhoNguoiDung khoNguoiDung = nguCanh.HttpContext.RequestServices.GetRequiredService<IKhoNguoiDung>();
            NguoiDung? nguoiDung = khoNguoiDung.LayTheoId(idNguoiDung);
            if (nguoiDung is null || !nguoiDung.DangHoatDong || nguoiDung.VaiTro != vaiTroClaim)
            {
                nguCanh.RejectPrincipal();
                await nguCanh.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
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

ungDung.Use(async (nguCanh, tiepTheo) =>
{
    nguCanh.Response.Headers["X-Content-Type-Options"] = "nosniff";
    nguCanh.Response.Headers["X-Frame-Options"] = "DENY";
    nguCanh.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await tiepTheo();
});

ungDung.UseDefaultFiles();
ungDung.UseStaticFiles();

ungDung.UseRouting();

ungDung.Use(async (nguCanh, tiepTheo) =>
{
    string phuongThuc = nguCanh.Request.Method;
    bool laThayDoiTrangThai =
        HttpMethods.IsPost(phuongThuc) ||
        HttpMethods.IsPut(phuongThuc) ||
        HttpMethods.IsPatch(phuongThuc) ||
        HttpMethods.IsDelete(phuongThuc);

    bool laEndpointDangNhap =
        HttpMethods.IsPost(phuongThuc) &&
        nguCanh.Request.Path.Equals("/api/xac-thuc/dang-nhap", StringComparison.OrdinalIgnoreCase);

    if (laThayDoiTrangThai &&
        !laEndpointDangNhap &&
        nguCanh.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) &&
        nguCanh.Request.Cookies.ContainsKey(TenCookiePhien))
    {
        string secFetchSite = nguCanh.Request.Headers["Sec-Fetch-Site"].ToString();
        bool biChanCsrf = string.Equals(secFetchSite.Trim(), "cross-site", StringComparison.OrdinalIgnoreCase);

        if (!biChanCsrf)
        {
            string origin = nguCanh.Request.Headers.Origin.ToString();
            if (!string.IsNullOrWhiteSpace(origin))
            {
                bool cungNguonGoc = false;
                if (Uri.TryCreate(origin.Trim(), UriKind.Absolute, out Uri? originUri))
                {
                    if (string.Equals(originUri.Authority, nguCanh.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        cungNguonGoc = true;
                    }
                    else
                    {
                        int? congRequest = nguCanh.Request.Host.Port;
                        int congMacDinhOrigin = string.Equals(originUri.Scheme, "https", StringComparison.OrdinalIgnoreCase) ? 443 : 80;
                        if (congRequest.HasValue &&
                            congRequest.Value == originUri.Port &&
                            originUri.Port == congMacDinhOrigin &&
                            string.Equals(originUri.Host, nguCanh.Request.Host.Host, StringComparison.OrdinalIgnoreCase))
                        {
                            cungNguonGoc = true;
                        }
                    }
                }

                if (!cungNguonGoc)
                {
                    biChanCsrf = true;
                }
            }
        }

        if (biChanCsrf)
        {
            nguCanh.Response.StatusCode = StatusCodes.Status403Forbidden;
            nguCanh.Response.ContentType = "application/json; charset=utf-8";
            await nguCanh.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                maLoi = "CSRF_BLOCKED",
                thongBao = "Yêu cầu không hợp lệ do nguồn gốc khác trang."
            }));
            return;
        }
    }

    await tiepTheo();
});

ungDung.UseRateLimiter();
ungDung.UseAuthentication();
ungDung.UseMiddleware<BoNapNguoiDungHienTaiMiddleware>();
ungDung.UseAuthorization();

ungDung.MapControllers();
ungDung.Map("/api/{**slug}", () => Results.Json(
    new
    {
        maLoi = "NOT_FOUND",
        thongBao = "Không tìm thấy endpoint API."
    },
    statusCode: StatusCodes.Status404NotFound));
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
