using Pharmacy.Infrastructure.Ai;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Infrastructure.Repositories.Sales;
using Pharmacy.Infrastructure.Security;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Contracts;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Services;

namespace Pharmacy.WebApi.DependencyInjection;

/// <summary>
/// Điểm lắp ráp Dependency Injection (DI) duy nhất cho ASP.NET Core Web API (TV1 ↔ TV2).
/// - Đọc 01 tệp cấu hình duy nhất qua AppConfigLoader (0 hard-code).
/// - Đăng ký đủ 4 mẫu GoF (Factory Method, Strategy, Observer, Facade) và 2 điểm mở Live OCP 1 dòng.
/// - Phân tách chuẩn Singleton (stateless repos, config, event bus, observers) và Scoped (ICurrentUserContext, IUnitOfWork, Services).
/// </summary>
public static class PharmacyComposition
{
    public static IServiceCollection AddPharmacyServices(
        this IServiceCollection services,
        string contentRootPath)
    {
        string configPath = ResolveConfigPath(contentRootPath);
        PharmacyAppConfig config = AppConfigLoader.Load(configPath);

        services.AddSingleton(config);
        services.AddSingleton<SqlConnectionFactory>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IPharmacyEventBus, PharmacyEventBus>();
        services.AddSingleton<DocumentAuditEngine>();
        services.AddSingleton<FefoAllocator>();

        // GoF Factory Method — Live OCP #1 (TV1): thêm CsvReportExporter chỉ cần 1 dòng tại đây
        services.AddSingleton(_ => new ReportExporterFactory(
        [
            new ExcelReportExporter(),
            new PdfReportExporter()
        ]));

        // GoF Observer (Singleton gắn với IPharmacyEventBus)
        services.AddSingleton(sp => new LowStockAlertObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            autoSubscribe: true));
        services.AddSingleton(sp => new NearExpiryAlertObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            config.NearExpiryWarningDays,
            autoSubscribe: true));
        services.AddSingleton(sp => new DashboardMetricsObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            autoSubscribe: true));
        services.AddSingleton<RealtimeEventBroadcaster>();

        // 13 ADO.NET Repositories (stateless, dùng SqlConnectionFactory)
        services.AddSingleton<IDrugRepository, SqlDrugRepository>();
        services.AddSingleton<IDrugBatchRepository, SqlDrugBatchRepository>();
        services.AddSingleton<ISupplierRepository, SqlSupplierRepository>();
        services.AddSingleton<IImportReceiptRepository, SqlImportReceiptRepository>();
        services.AddSingleton<IDisposalReceiptRepository, SqlDisposalReceiptRepository>();
        services.AddSingleton<ISupplierDebtPaymentRepository, SqlSupplierDebtPaymentRepository>();

        services.AddSingleton<IUserRepository, SqlUserRepository>();
        services.AddSingleton<ICustomerRepository, SqlCustomerRepository>();
        services.AddSingleton<IPromotionRepository, SqlPromotionRepository>();
        services.AddSingleton<IInvoiceRepository, SqlInvoiceRepository>();
        services.AddSingleton<IReturnReceiptRepository, SqlReturnReceiptRepository>();
        services.AddSingleton<IConsolidatedReportRepository, SqlConsolidatedReportRepository>();
        services.AddSingleton<IVietQrSettingRepository, SqlVietQrSettingRepository>();

        // Scoped per HTTP request: RBAC Context & ACID UnitOfWork
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<IUnitOfWork, SqlUnitOfWork>();

        // GoF Strategy — Live OCP #2 (TV2): thêm HolidayDiscountStrategy chỉ cần 1 dòng tại đây
        services.AddScoped(sp => new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], sp.GetRequiredService<IPromotionRepository>()));

        // Services TV1 (Inventory)
        services.AddScoped<InventoryService>();
        services.AddScoped<IInventoryService>(sp => sp.GetRequiredService<InventoryService>());
        services.AddScoped<IInventoryQueryService>(sp => sp.GetRequiredService<InventoryService>());
        services.AddScoped<CatalogService>();
        services.AddScoped<ProcurementService>();
        services.AddScoped<StockDisposalService>();
        services.AddScoped<SupplierDebtPaymentService>();
        services.AddScoped<InventoryBatchService>();
        services.AddScoped<InventoryReportService>();

        // GoF Facade (Cầu nối TV2 → TV1 trong 1 ACID Transaction)
        services.AddScoped<PharmacyCheckoutFacade>();

        // Services TV2 (Sales & Consolidated Reports)
        services.AddScoped<AuthUserService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<PromotionService>();
        services.AddScoped<IPrescriptionQrParserStrategy, JsonPrescriptionQrStrategy>();
        services.AddScoped<IPrescriptionQrParserStrategy, InternalCodePrescriptionQrStrategy>();
        services.AddScoped<IPrescriptionQrParserStrategy, NationalUrlPrescriptionQrStrategy>();
        services.AddScoped<PrescriptionDrugMatcher>();
        services.AddHttpClient<IPrescriptionOcrProvider, GeminiPrescriptionOcrProvider>((sp, client) =>
        {
            GeminiAiConfig geminiConfig = sp.GetRequiredService<PharmacyAppConfig>().EffectiveGeminiAi;
            client.Timeout = TimeSpan.FromSeconds(geminiConfig.TimeoutSeconds);
        });
        services.AddScoped<PrescriptionScanService>();
        services.AddScoped<SalesService>();
        services.AddScoped<ReturnExchangeService>();
        services.AddScoped<ConsolidatedReportService>();
        services.AddScoped<ClinicalSafetyAdvisor>();
        services.AddScoped<SmartReorderForecastService>();
        services.AddScoped<VietQrService>();

        return services;
    }

    private static string ResolveConfigPath(string contentRootPath)
    {
        string? envPath = Environment.GetEnvironmentVariable(AppConfigLoader.ConfigPathEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath.Trim()))
        {
            return Path.GetFullPath(envPath.Trim());
        }

        string[] candidates =
        [
            Path.Combine(contentRootPath, AppConfigLoader.DefaultConfigFileName),
            Path.Combine(AppContext.BaseDirectory, AppConfigLoader.DefaultConfigFileName),
            Path.Combine(contentRootPath, "appsettings.example.json"),
            Path.Combine(AppContext.BaseDirectory, "appsettings.example.json")
        ];

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return AppConfigLoader.ResolveConfigFilePath();
    }
}
