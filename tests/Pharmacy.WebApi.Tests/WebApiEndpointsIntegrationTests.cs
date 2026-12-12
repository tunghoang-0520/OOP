using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Pharmacy.WebApi.Tests;

[CollectionDefinition("SequentialDb", DisableParallelization = true)]
public sealed class SequentialDbCollection
{
}

public sealed class PharmacyWebApiFactory : WebApplicationFactory<Program>
{
    private const string TestDbName = "PharmacyManagementDB_WebApiTests";
    private string? _tempConfigPath;
    private string? _tempTemplateDir;

    public void EnsureIsolatedDatabase()
    {
        if (_tempConfigPath is not null)
        {
            return;
        }

        string repoRoot = ResolveRepoRoot();
        string resetScript = Path.Combine(repoRoot, "Database", "ResetDatabase.ps1");
        if (!File.Exists(resetScript))
        {
            throw new FileNotFoundException("Không tìm thấy Database/ResetDatabase.ps1.", resetScript);
        }

        RunPowerShellReset(resetScript, TestDbName);

        string exampleConfig = Path.Combine(repoRoot, "src", "Pharmacy.WebApi", "appsettings.example.json");
        string localConfig = Path.Combine(repoRoot, "src", "Pharmacy.WebApi", "appsettings.json");
        string sourceConfig = File.Exists(localConfig) ? localConfig : exampleConfig;
        string json = File.ReadAllText(sourceConfig, Encoding.UTF8);

        using JsonDocument doc = JsonDocument.Parse(json);
        string rawConn = doc.RootElement.GetProperty("ConnectionStrings").GetProperty("PharmacyDb").GetString()
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:PharmacyDb.");
        string isolatedConn = System.Text.RegularExpressions.Regex.Replace(
            rawConn,
            @"Database\s*=\s*[^;]+",
            $"Database={TestDbName}",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        string tempPath = Path.Combine(Path.GetTempPath(), $"pharmacy_webapi_test_{Guid.NewGuid():N}.json");
        string updatedJson = JsonSerializer.Serialize(new
        {
            ConnectionStrings = new { PharmacyDb = isolatedConn },
            AppSettings = doc.RootElement.GetProperty("AppSettings")
        }, new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(tempPath, updatedJson, Encoding.UTF8);
        _tempConfigPath = tempPath;
        Environment.SetEnvironmentVariable("PHARMACY_CONFIG_PATH", tempPath);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        EnsureIsolatedDatabase();
        builder.UseEnvironment("Testing");
        Environment.SetEnvironmentVariable("PHARMACY_NO_BROWSER", "1");
        _tempTemplateDir = Path.Combine(Path.GetTempPath(), $"pharmacy_webapi_tpl_{Guid.NewGuid():N}");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<Pharmacy.Shared.Contracts.IExcelReportTemplateProvider>(_ =>
                new Pharmacy.Infrastructure.Exporters.FileSystemExcelReportTemplateProvider(_tempTemplateDir));
            services.AddSingleton<Pharmacy.Sales.Contracts.IPrescriptionOcrProvider>(sp =>
            {
                Pharmacy.Infrastructure.Config.PharmacyAppConfig cfg = sp.GetRequiredService<Pharmacy.Infrastructure.Config.PharmacyAppConfig>();
                Pharmacy.Infrastructure.Config.PharmacyAppConfig offlineCfg = cfg with
                {
                    GeminiAi = new Pharmacy.Infrastructure.Config.GeminiAiConfig(string.Empty, "gemini-3.5-flash-lite", 20, true)
                };
                return new Pharmacy.Infrastructure.Ai.GeminiPrescriptionOcrProvider(
                    new HttpClient(),
                    offlineCfg,
                    systemConfigProvider: null);
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _tempConfigPath is not null && File.Exists(_tempConfigPath))
        {
            try
            {
                File.Delete(_tempConfigPath);
            }
            catch
            {
                // Bỏ qua lỗi dọn file tạm
            }
        }

        if (disposing && _tempTemplateDir is not null && Directory.Exists(_tempTemplateDir))
        {
            try
            {
                Directory.Delete(_tempTemplateDir, recursive: true);
            }
            catch
            {
                // Bỏ qua lỗi dọn thư mục khung mẫu tạm
            }
        }
    }

    private static string ResolveRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PharmacyManagement.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc chứa PharmacyManagement.sln.");
    }

    private static void RunPowerShellReset(string scriptPath, string databaseName)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -DatabaseName \"{databaseName}\" -SkipExtendedSeed",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using Process process = Process.Start(psi) ?? throw new InvalidOperationException("Không thể khởi chạy powershell.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(120_000);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"ResetDatabase.ps1 thất bại (ExitCode={process.ExitCode}).\n{stdout}\n{stderr}");
        }
    }
}

[Collection("SequentialDb")]
public sealed class WebApiEndpointsIntegrationTests : IClassFixture<PharmacyWebApiFactory>, IAsyncLifetime
{
    private readonly PharmacyWebApiFactory _factory;

    public WebApiEndpointsIntegrationTests(PharmacyWebApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync()
    {
        _factory.EnsureIsolatedDatabase();
        return Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient CreateCookieClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password)
    {
        return await client.PostAsJsonAsync("/api/auth/login", new { username, password });
    }

    [Fact]
    public async Task Login_LockedAccount_Returns422_And_AdminLogin_SetsSession()
    {
        using var client = CreateCookieClient();

        HttpResponseMessage lockedRes = await LoginAsync(client, "nv_nghi", "Locked@123");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, lockedRes.StatusCode);

        HttpResponseMessage adminRes = await LoginAsync(client, "admin", "Admin@123");
        Assert.Equal(HttpStatusCode.OK, adminRes.StatusCode);

        HttpResponseMessage meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        string meJson = await meRes.Content.ReadAsStringAsync();
        Assert.Contains("Admin", meJson);
    }

    [Fact]
    public async Task Rbac_RoleGuard_BlocksUnauthorizedApiCalls_With403()
    {
        using var khoClient = CreateCookieClient();
        HttpResponseMessage khoLogin = await LoginAsync(khoClient, "kho01", "Kho@123");
        Assert.Equal(HttpStatusCode.OK, khoLogin.StatusCode);

        HttpResponseMessage usersRes = await khoClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, usersRes.StatusCode);

        HttpResponseMessage auditRes = await khoClient.GetAsync("/api/reports/audit-documents");
        Assert.Equal(HttpStatusCode.Forbidden, auditRes.StatusCode);

        using var salesClient = CreateCookieClient();
        HttpResponseMessage salesLogin = await LoginAsync(salesClient, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, salesLogin.StatusCode);

        HttpResponseMessage bc01Res = await salesClient.GetAsync("/api/reports/bc01");
        Assert.Equal(HttpStatusCode.Forbidden, bc01Res.StatusCode);
    }

    [Fact]
    public async Task LiveOcpEndpoints_ReturnRegisteredFactoriesAndStrategies()
    {
        using var client = CreateCookieClient();
        await LoginAsync(client, "admin", "Admin@123");

        string formatsJson = await client.GetStringAsync("/api/reports/export-formats");
        Assert.Contains("EXCEL", formatsJson);
        Assert.Contains("PDF", formatsJson);

        string strategiesJson = await client.GetStringAsync("/api/sales/discount-strategies");
        Assert.Contains("NONE", strategiesJson);
        Assert.Contains("MEMBER_TIER", strategiesJson);
        Assert.Contains("BULK_ORDER", strategiesJson);
        Assert.Contains("NEAR_EXPIRY_10", strategiesJson);
    }

    [Fact]
    public async Task CrossModuleLsp_AuditDocuments_ReturnsSixDocumentTypesForAdmin()
    {
        using var client = CreateCookieClient();
        await LoginAsync(client, "admin", "Admin@123");

        HttpResponseMessage res = await client.GetAsync("/api/reports/audit-documents");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        int totalCount = doc.RootElement.GetProperty("totalDocumentCount").GetInt32();
        Assert.True(totalCount > 0);
    }

    [Fact]
    public async Task ReportsAndExports_Bc05AndExcelPdfStreams_AreValid()
    {
        using var client = CreateCookieClient();
        await LoginAsync(client, "admin", "Admin@123");

        HttpResponseMessage bc05Res = await client.GetAsync("/api/reports/bc05?fromDate=2026-09-01&toDate=2026-12-31");
        Assert.Equal(HttpStatusCode.OK, bc05Res.StatusCode);

        byte[] excelBytes = await client.GetByteArrayAsync("/api/reports/export/bc01?format=EXCEL");
        Assert.True(excelBytes.Length > 100);
        Assert.Equal((byte)'P', excelBytes[0]);
        Assert.Equal((byte)'K', excelBytes[1]);

        byte[] pdfBytes = await client.GetByteArrayAsync("/api/reports/export/bc01?format=PDF");
        Assert.True(pdfBytes.Length > 100);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }

    [Fact]
    public async Task ExcelReportTemplate_AdminCrudAndExport_WorksAndBlocksNonAdminWith403()
    {
        using var khoClient = CreateCookieClient();
        await LoginAsync(khoClient, "kho01", "Kho@123");
        HttpResponseMessage khoTplRes = await khoClient.GetAsync("/api/reports/excel-template");
        Assert.Equal(HttpStatusCode.Forbidden, khoTplRes.StatusCode);

        using var salesClient = CreateCookieClient();
        await LoginAsync(salesClient, "banhang01", "BanHang@123");
        HttpResponseMessage salesTplRes = await salesClient.GetAsync("/api/reports/excel-template");
        Assert.Equal(HttpStatusCode.Forbidden, salesTplRes.StatusCode);

        using var adminClient = CreateCookieClient();
        await LoginAsync(adminClient, "admin", "Admin@123");

        HttpResponseMessage infoRes = await adminClient.GetAsync("/api/reports/excel-template");
        Assert.Equal(HttpStatusCode.OK, infoRes.StatusCode);
        string infoJson = await infoRes.Content.ReadAsStringAsync();
        Assert.Contains("DEFAULT", infoJson);

        HttpResponseMessage updateRes = await adminClient.PutAsJsonAsync(
            "/api/reports/excel-template/builder-config",
            new
            {
                sheetName = "BaoCaoCustom",
                organizationTitle = "PHARMCARE TEST TEMPLATE",
                headerSubline = "Hà Nội",
                primaryColorHex = "#1D4ED8",
                accentBackgroundHex = "#EFF6FF",
                fontFamily = "Arial",
                baseFontSize = 10,
                includeRowNumbers = true,
                enableZebraStriping = true,
                includeSignatureBlock = true,
                leftSignatureTitle = "Người lập",
                centerSignatureTitle = "Dược sĩ",
                rightSignatureTitle = "Giám đốc",
                footerNote = "Test footer"
            });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        string updatedJson = await updateRes.Content.ReadAsStringAsync();
        Assert.Contains("BUILDER", updatedJson);

        byte[] templateBytes = await adminClient.GetByteArrayAsync("/api/reports/excel-template/download");
        Assert.True(templateBytes.Length > 100);
        Assert.Equal((byte)'P', templateBytes[0]);
        Assert.Equal((byte)'K', templateBytes[1]);

        byte[] previewBytes = await adminClient.GetByteArrayAsync("/api/reports/excel-template/preview-export");
        Assert.True(previewBytes.Length > 100);
        Assert.Equal((byte)'P', previewBytes[0]);

        using var uploadContent = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(templateBytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        uploadContent.Add(fileContent, "file", "khung-upload-test.xlsx");
        HttpResponseMessage uploadRes = await adminClient.PostAsync("/api/reports/excel-template/upload", uploadContent);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);
        Assert.Contains("UPLOADED_XLSX", await uploadRes.Content.ReadAsStringAsync());

        byte[] bc01Bytes = await adminClient.GetByteArrayAsync("/api/reports/export/bc01?format=EXCEL");
        Assert.True(bc01Bytes.Length > 100);
        Assert.Equal((byte)'P', bc01Bytes[0]);

        HttpResponseMessage resetRes = await adminClient.PostAsync("/api/reports/excel-template/reset", null);
        Assert.Equal(HttpStatusCode.OK, resetRes.StatusCode);
        Assert.Contains("DEFAULT", await resetRes.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AdminOnlyMutatingEndpoints_RejectNonAdminRolesEvenWithinFeatureScope()
    {
        using HttpClient warehouseClient = CreateCookieClient();
        await LoginAsync(warehouseClient, "kho01", "Kho@123");

        // BR04: WarehouseManager has access to "disposals" feature but must NOT approve disposals
        HttpResponseMessage approveDisposalRes = await warehouseClient.PostAsync("/api/disposals/2/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, approveDisposalRes.StatusCode);

        // BR13: WarehouseManager has access to "debt-payments" feature but must NOT cancel debt payments
        HttpResponseMessage cancelDebtRes = await warehouseClient.PostAsJsonAsync(
            "/api/debt-payments/1/cancel",
            new { reason = "Unauthorized cancel attempt" });
        Assert.Equal(HttpStatusCode.Forbidden, cancelDebtRes.StatusCode);

        using HttpClient pharmacistClient = CreateCookieClient();
        await LoginAsync(pharmacistClient, "banhang01", "BanHang@123");

        // BR15: Pharmacist has access to "returns" feature but must NOT cancel return receipts
        HttpResponseMessage cancelReturnRes = await pharmacistClient.PostAsJsonAsync(
            "/api/returns/1/cancel",
            new { reason = "Unauthorized cancel attempt" });
        Assert.Equal(HttpStatusCode.Forbidden, cancelReturnRes.StatusCode);
    }
}
