using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pharmacy.WebApi.Tests;

[Collection("SequentialDb")]
public sealed class SalesWebApiEndpointsTests : IClassFixture<PharmacyWebApiFactory>, IAsyncLifetime
{
    private readonly PharmacyWebApiFactory _factory;

    public SalesWebApiEndpointsTests(PharmacyWebApiFactory factory)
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
                // Chờ ResetDatabase.ps1 từ Pharmacy.IntegrationTests hoàn tất khi chạy song song toàn Solution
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

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password)
    {
        return client.PostAsJsonAsync("/api/auth/login", new { username, password });
    }

    [Fact]
    public async Task ClinicalSafety_DuplicateParacetamolAndInteraction_ReturnsWarningsWithFullContract()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // TH062 (62: Paracetamol), TH063 (63: Paracetamol), TH101 (101: Amoxicillin), TH102 (102: Diosmectite)
        HttpResponseMessage res = await client.PostAsJsonAsync("/api/sales/clinical-safety", new
        {
            drugIds = new[] { 62, 63, 101, 102 }
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        JsonElement root = doc.RootElement;

        Assert.True(root.GetProperty("hasCritical").GetBoolean());
        Assert.True(root.GetProperty("hasWarnings").GetBoolean());

        JsonElement warnings = root.GetProperty("warnings");
        Assert.True(warnings.GetArrayLength() >= 2);

        bool foundDuplicateParacetamol = false;
        bool foundInteraction = false;

        foreach (JsonElement warning in warnings.EnumerateArray())
        {
            string severity = warning.GetProperty("severity").GetString() ?? string.Empty;
            string category = warning.GetProperty("category").GetString() ?? string.Empty;
            string title = warning.GetProperty("title").GetString() ?? string.Empty;
            string detail = warning.GetProperty("detail").GetString() ?? string.Empty;
            string recommendation = warning.GetProperty("recommendation").GetString() ?? string.Empty;

            Assert.False(string.IsNullOrWhiteSpace(severity));
            Assert.False(string.IsNullOrWhiteSpace(category));
            Assert.False(string.IsNullOrWhiteSpace(title));
            Assert.False(string.IsNullOrWhiteSpace(detail));
            Assert.False(string.IsNullOrWhiteSpace(recommendation));

            string combined = $"{category} {title} {detail}";
            if (severity == "Critical" &&
                combined.Contains("Paracetamol", StringComparison.OrdinalIgnoreCase))
            {
                foundDuplicateParacetamol = true;
            }

            if (combined.Contains("Diosmectite", StringComparison.OrdinalIgnoreCase) &&
                combined.Contains("Amoxicillin", StringComparison.OrdinalIgnoreCase))
            {
                foundInteraction = true;
            }
        }

        Assert.True(foundDuplicateParacetamol, "Phải phát hiện cảnh báo Critical trùng hoạt chất Paracetamol (BR11).");
        Assert.True(foundInteraction, "Phải phát hiện cảnh báo tương tác Diosmectite ↔ Amoxicillin (BR11).");
    }

    [Fact]
    public async Task PreviewDiscount_MemberTierBulkOrderAndNearExpiry_ReturnsExactAmountsAndEstimatedPoints()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // 1. MEMBER_TIER: KH002 (ID=2, Silver 3%) trên 333,350đ -> giảm 10,001đ (AwayFromZero), còn 323,349đ, điểm = 32
        await AssertDiscountPreviewAsync(
            client,
            subtotal: 333_350m,
            strategyCode: "MEMBER_TIER",
            customerId: 2,
            expectedDiscount: 10_001m,
            expectedTotal: 323_349m,
            expectedPoints: 32);

        // 2. BULK_ORDER: biên 1,000,000đ -> giảm 5% = 50,000đ, còn 950,000đ, KH002 nhận 95 điểm
        await AssertDiscountPreviewAsync(
            client,
            subtotal: 1_000_000m,
            strategyCode: "BULK_ORDER",
            customerId: 2,
            expectedDiscount: 50_000m,
            expectedTotal: 950_000m,
            expectedPoints: 95);

        // 3. NEAR_EXPIRY_10 (BR12): 1,500,000đ -> giảm 10% chạm trần 150,000đ, còn 1,350,000đ, khách vãng lai = 0 điểm
        await AssertDiscountPreviewAsync(
            client,
            subtotal: 1_500_000m,
            strategyCode: "NEAR_EXPIRY_10",
            customerId: null,
            expectedDiscount: 150_000m,
            expectedTotal: 1_350_000m,
            expectedPoints: 0);
    }

    [Fact]
    public async Task Rbac_SalesEndpoints_BlockUnauthorizedRolesWith403()
    {
        // Pharmacist bị chặn tạo khuyến mãi (BR14) và xem dự báo nhập hàng (5.4)
        using var pharmacistClient = CreateCookieClient();
        HttpResponseMessage salesLogin = await LoginAsync(pharmacistClient, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, salesLogin.StatusCode);

        HttpResponseMessage createPromoRes = await pharmacistClient.PostAsJsonAsync("/api/promotions", new
        {
            promotionCode = "KM-RBAC-DENY",
            programName = "Khuyến mãi test RBAC",
            discountType = "Percentage",
            discountValue = 10m,
            maxDiscountAmount = 50_000m,
            minOrderAmount = 100_000m,
            startDate = "2026-11-01",
            endDate = "2026-12-31",
            description = "Kiểm tra chặn Pharmacist"
        });
        Assert.Equal(HttpStatusCode.Forbidden, createPromoRes.StatusCode);

        HttpResponseMessage forecastRes = await pharmacistClient.GetAsync(
            "/api/reports/forecast?fromDate=2026-09-01&toDate=2026-12-01&targetCoverDays=30");
        Assert.Equal(HttpStatusCode.Forbidden, forecastRes.StatusCode);

        // WarehouseManager bị chặn lập hóa đơn POS (4.2) và lập phiếu đổi trả (4.3)
        using var warehouseClient = CreateCookieClient();
        HttpResponseMessage khoLogin = await LoginAsync(warehouseClient, "kho01", "Kho@123");
        Assert.Equal(HttpStatusCode.OK, khoLogin.StatusCode);

        HttpResponseMessage createInvoiceRes = await warehouseClient.PostAsJsonAsync("/api/sales/invoices", new
        {
            invoiceCode = "HD-RBAC-DENY",
            items = new[] { new { drugId = 1, quantity = 1 } },
            paymentMethod = "Cash"
        });
        Assert.Equal(HttpStatusCode.Forbidden, createInvoiceRes.StatusCode);

        HttpResponseMessage createReturnRes = await warehouseClient.PostAsJsonAsync("/api/returns", new
        {
            returnDocumentCode = "PDT-RBAC-DENY",
            originalInvoiceId = 1,
            transactionType = "Return",
            reason = "Kiểm tra chặn WarehouseManager",
            items = new[] { new { drugId = 1, batchId = 1, returnedQuantity = 1, restockToInventory = true } }
        });
        Assert.Equal(HttpStatusCode.Forbidden, createReturnRes.StatusCode);
    }

    [Fact]
    public async Task SalesAndForecastExports_Bc03Bc05ForecastAndClearance_ReturnValidExcelAndPdfStreams()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "admin", "Admin@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        (string ReportType, string Query)[] targets =
        [
            ("bc03", "fromDate=2026-09-01&toDate=2026-12-01"),
            ("bc05", "fromDate=2026-09-01&toDate=2026-12-01"),
            ("forecast", "fromDate=2026-09-01&toDate=2026-12-01&targetCoverDays=30"),
            ("clearance", "referenceDate=2026-12-01&warningDays=30")
        ];

        foreach ((string reportType, string query) in targets)
        {
            HttpResponseMessage excelRes = await client.GetAsync($"/api/reports/export/{reportType}?format=EXCEL&{query}");
            Assert.Equal(HttpStatusCode.OK, excelRes.StatusCode);
            byte[] excelBytes = await excelRes.Content.ReadAsByteArrayAsync();
            Assert.True(excelBytes.Length > 100, $"File Excel của {reportType} không được rỗng.");
            Assert.Equal((byte)'P', excelBytes[0]);
            Assert.Equal((byte)'K', excelBytes[1]);

            HttpResponseMessage pdfRes = await client.GetAsync($"/api/reports/export/{reportType}?format=PDF&{query}");
            Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
            byte[] pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 100, $"File PDF của {reportType} không được rỗng.");
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }
    }

    [Fact]
    public async Task GetUsers_AsAdmin_DoesNotExposePasswordHash()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "admin", "Admin@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        HttpResponseMessage res = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        string json = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", json, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        Assert.True(doc.RootElement.GetArrayLength() > 0);
    }

    [Fact]
    public async Task PutUserRole_AsNonAdmin_ReturnsForbidden()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        HttpResponseMessage res = await client.PutAsJsonAsync("/api/users/2/role", new { role = 2 });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task GetCustomers_DefaultQuery_ReturnsActiveCustomers()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        HttpResponseMessage res = await client.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        JsonElement root = doc.RootElement;
        Assert.Equal(JsonValueKind.Array, root.ValueKind);
        Assert.True(root.GetArrayLength() >= 12);

        foreach (JsonElement customer in root.EnumerateArray())
        {
            Assert.True(customer.GetProperty("isActive").GetBoolean());
        }
    }

    [Fact]
    public async Task CreateImportAndDisposal_WithNullItems_Returns400Not500()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "kho01", "Kho@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        using var importPayload = new StringContent(
            """
            {
              "importReceiptCode": "PN-TEST-NULL-ITEMS",
              "documentDate": "2026-12-01T10:00:00",
              "supplierId": 1,
              "notes": "Test null items",
              "items": null
            }
            """,
            Encoding.UTF8,
            "application/json");
        HttpResponseMessage importRes = await client.PostAsync("/api/imports", importPayload);
        Assert.Equal(HttpStatusCode.BadRequest, importRes.StatusCode);

        using var disposalPayload = new StringContent(
            """
            {
              "disposalReceiptCode": "PXH-TEST-NULL-ITEMS",
              "documentDate": "2026-12-01T10:00:00",
              "disposalReason": "Kiểm tra items null",
              "notes": "Test null items",
              "items": null
            }
            """,
            Encoding.UTF8,
            "application/json");
        HttpResponseMessage disposalRes = await client.PostAsync("/api/disposals", disposalPayload);
        Assert.Equal(HttpStatusCode.BadRequest, disposalRes.StatusCode);
    }

    [Fact]
    public async Task EventsMetrics_AsWarehouseManager_Returns403()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "kho01", "Kho@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        HttpResponseMessage res = await client.GetAsync("/api/events/metrics");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    private static async Task AssertDiscountPreviewAsync(
        HttpClient client,
        decimal subtotal,
        string strategyCode,
        int? customerId,
        decimal expectedDiscount,
        decimal expectedTotal,
        int expectedPoints)
    {
        HttpResponseMessage res = await client.PostAsJsonAsync("/api/sales/preview-discount", new
        {
            subtotal,
            strategyCode,
            customerId
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        JsonElement root = doc.RootElement;

        Assert.Equal(expectedDiscount, root.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(expectedTotal, root.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(expectedPoints, root.GetProperty("estimatedPoints").GetInt32());
    }

    [Fact]
    public async Task VietQrEndpoints_EnforceRbacAndGenerateDynamicPayload()
    {
        // Pharmacist cannot update VietQR settings
        using (var pharmacistClient = CreateCookieClient())
        {
            HttpResponseMessage loginRes = await LoginAsync(pharmacistClient, "banhang01", "BanHang@123");
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

            HttpResponseMessage putForbidden = await pharmacistClient.PutAsJsonAsync("/api/vietqr/settings", new
            {
                bankBin = "970422",
                bankShortName = "MBBank",
                accountNumber = "8888999900",
                accountName = "NHA THUOC TEST",
                transferPrefix = "TEST"
            });
            Assert.Equal(HttpStatusCode.Forbidden, putForbidden.StatusCode);
        }

        // Admin updates VietQR settings and Pharmacist generates dynamic QR
        using var adminClient = CreateCookieClient();
        HttpResponseMessage adminLogin = await LoginAsync(adminClient, "admin", "Admin@123");
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        HttpResponseMessage putOk = await adminClient.PutAsJsonAsync("/api/vietqr/settings", new
        {
            bankBin = "970436",
            bankShortName = "Vietcombank",
            accountNumber = "0123456789",
            accountName = "NHA THUOC PHARMCARE PRO",
            transferPrefix = "PHARMCARE"
        });
        Assert.Equal(HttpStatusCode.OK, putOk.StatusCode);

        HttpResponseMessage getRes = await adminClient.GetAsync("/api/vietqr/settings");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        using (var getDoc = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync()))
        {
            Assert.True(getDoc.RootElement.GetProperty("configured").GetBoolean());
            Assert.Equal("970436", getDoc.RootElement.GetProperty("setting").GetProperty("bankBin").GetString());
        }

        HttpResponseMessage genRes = await adminClient.PostAsJsonAsync("/api/vietqr/generate", new
        {
            invoiceCode = "HD-20261201",
            amount = 245000
        });
        Assert.Equal(HttpStatusCode.OK, genRes.StatusCode);
        using var genDoc = JsonDocument.Parse(await genRes.Content.ReadAsStringAsync());
        JsonElement genRoot = genDoc.RootElement;
        string qrPayload = genRoot.GetProperty("qrPayload").GetString()!;
        Assert.StartsWith("000201010212", qrPayload);
        Assert.Contains("245000", qrPayload);
        Assert.Contains("PHARMCARE HD-20261201", qrPayload);
        Assert.Equal("PHARMCARE HD-20261201", genRoot.GetProperty("transferContent").GetString());
    }

    [Fact]
    public async Task SalesScanEndpoints_ParseQrAndScanImageDemoFallback_ReturnMatchedItems()
    {
        using var client = CreateCookieClient();
        HttpResponseMessage loginRes = await LoginAsync(client, "banhang01", "BanHang@123");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        string qrJson = """
            {"bac_si":"BS. Test","co_so_kham_chua_benh":"BV Test","chan_doan":"Cảm cúm","thong_tin_don_thuoc":[{"ten_thuoc":"Paracetamol","ham_luong":"500mg","so_luong":2,"cach_dung":"Ngày 2 lần"}]}
            """;

        HttpResponseMessage qrRes = await client.PostAsJsonAsync("/api/sales/parse-prescription-qr", new
        {
            qrPayload = qrJson
        });
        Assert.Equal(HttpStatusCode.OK, qrRes.StatusCode);

        using (var qrDoc = JsonDocument.Parse(await qrRes.Content.ReadAsStringAsync()))
        {
            JsonElement root = qrDoc.RootElement;
            Assert.Equal("QrCode", root.GetProperty("sourceMode").GetString());
            JsonElement items = root.GetProperty("items");
            Assert.Equal(1, items.GetArrayLength());
            Assert.True(items[0].GetProperty("matchedDrugId").GetInt32() > 0);
        }

        byte[] minimalPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(minimalPng);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "image", "rx.png");

        HttpResponseMessage scanRes = await client.PostAsync("/api/sales/scan-prescription-image", form);
        Assert.Equal(HttpStatusCode.OK, scanRes.StatusCode);

        using var scanDoc = JsonDocument.Parse(await scanRes.Content.ReadAsStringAsync());
        JsonElement scanRoot = scanDoc.RootElement;
        Assert.True(scanRoot.GetProperty("items").GetArrayLength() >= 1);
    }
}
