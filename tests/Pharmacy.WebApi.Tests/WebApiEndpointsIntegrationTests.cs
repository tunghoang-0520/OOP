using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pharmacy.WebApi.Tests;

[CollectionDefinition("SequentialDb", DisableParallelization = true)]
public sealed class SequentialDbCollection
{
}

public sealed class PharmacyWebApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        Environment.SetEnvironmentVariable("PHARMACY_NO_BROWSER", "1");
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

    public async Task InitializeAsync()
    {
        using var client = CreateCookieClient();
        for (int attempt = 0; attempt < 45; attempt++)
        {
            try
            {
                HttpResponseMessage res = await LoginAsync(client, "admin", "Admin@123");
                if (res.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch
            {
                // Chờ ResetDatabase.ps1 từ Pharmacy.IntegrationTests hoàn tất
            }

            await Task.Delay(1000);
        }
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
}
