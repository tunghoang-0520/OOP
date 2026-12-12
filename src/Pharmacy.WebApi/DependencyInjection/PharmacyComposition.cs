using Pharmacy.Infrastructure.Ai;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Infrastructure.Repositories.Sales;
using Pharmacy.Infrastructure.Repositories.System;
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
using Pharmacy.WebApi.BackgroundServices;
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
        services.AddSingleton<ISystemSettingRepository, SqlSystemSettingRepository>();
        services.AddSingleton<ISystemConfigProvider>(sp =>
        {
            ISystemSettingRepository repo = sp.GetRequiredService<ISystemSettingRepository>();
            IReadOnlyList<SystemSettingRecord> dbSettings = repo.GetAll();
            SystemBusinessConfig initial = SystemConfigProvider.BuildInitialConfig(config, dbSettings);
            return new SystemConfigProvider(initial);
        });
        services.AddSingleton<IRbacMatrixRepository, SqlRbacMatrixRepository>();
        services.AddSingleton<IRbacMatrixProvider>(sp =>
        {
            IRbacMatrixRepository repo = sp.GetRequiredService<IRbacMatrixRepository>();
            IReadOnlyList<RbacMatrixEntry> dbEntries = repo.GetAll(out DateTime? lastUpdatedAt, out string? lastUpdatedByName);
            IReadOnlyList<RbacMatrixEntry> initial = RbacMatrixProvider.BuildInitialEntries(RbacMatrixService.DefaultEntries, dbEntries);
            return new RbacMatrixProvider(initial, lastUpdatedAt, lastUpdatedByName);
        });
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IPharmacyEventBus, PharmacyEventBus>();
        services.AddSingleton<DocumentAuditEngine>();
        services.AddSingleton<FefoAllocator>();

        string templateStorageDir = Path.Combine(contentRootPath, "App_Data", "ReportTemplates");
        services.AddSingleton<IExcelReportTemplateProvider>(_ =>
            new FileSystemExcelReportTemplateProvider(templateStorageDir));

        // GoF Factory Method — Live OCP #1 (TV1): thêm CsvReportExporter chỉ cần 1 dòng tại đây
        services.AddSingleton(sp => new ReportExporterFactory(
        [
            new ExcelReportExporter(
                sp.GetRequiredService<IExcelReportTemplateProvider>(),
                sp.GetRequiredService<ISystemConfigProvider>()),
            new PdfReportExporter()
        ]));

        // GoF Observer (Singleton gắn với IPharmacyEventBus)
        services.AddSingleton(sp => new LowStockAlertObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            autoSubscribe: true));
        services.AddSingleton(sp => new NearExpiryAlertObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            config.NearExpiryWarningDays,
            autoSubscribe: true,
            warningDaysProvider: () => sp.GetRequiredService<ISystemConfigProvider>().Current.NearExpiryWarningDays));
        services.AddSingleton(sp => new DashboardMetricsObserver(
            sp.GetRequiredService<IPharmacyEventBus>(),
            autoSubscribe: true));
        services.AddSingleton<RealtimeEventBroadcaster>();

        // 19 core ADO.NET repositories (plus SystemSetting and RbacMatrix registered above = 21 total)
        services.AddSingleton<IDrugRepository, SqlDrugRepository>();
        services.AddSingleton<IDrugUnitConversionRepository, SqlDrugUnitConversionRepository>();
        services.AddSingleton<IDrugBatchRepository, SqlDrugBatchRepository>();
        services.AddSingleton<ISupplierRepository, SqlSupplierRepository>();
        services.AddSingleton<IImportReceiptRepository, SqlImportReceiptRepository>();
        services.AddSingleton<IDisposalReceiptRepository, SqlDisposalReceiptRepository>();
        services.AddSingleton<ISupplierDebtPaymentRepository, SqlSupplierDebtPaymentRepository>();
        services.AddSingleton<ISupplierReturnRepository, SqlSupplierReturnRepository>();
        services.AddSingleton<IStockAdjustmentRepository, SqlStockAdjustmentRepository>();

        services.AddSingleton<IUserRepository, SqlUserRepository>();
        services.AddSingleton<ICustomerRepository, SqlCustomerRepository>();
        services.AddSingleton<IPromotionRepository, SqlPromotionRepository>();
        services.AddSingleton<IPrescriptionTemplateRepository, SqlPrescriptionTemplateRepository>();
        services.AddSingleton<IInvoiceRepository, SqlInvoiceRepository>();
        services.AddSingleton<IReturnReceiptRepository, SqlReturnReceiptRepository>();
        services.AddSingleton<IWorkShiftRepository, SqlWorkShiftRepository>();
        services.AddSingleton<IConsolidatedReportRepository, SqlConsolidatedReportRepository>();
        services.AddSingleton<IVietQrSettingRepository, SqlVietQrSettingRepository>();
        services.AddSingleton<IPriceBookRepository, SqlPriceBookRepository>();

        // Scoped per HTTP request: RBAC Context & ACID UnitOfWork
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<IUnitOfWork, SqlUnitOfWork>();

        // GoF Strategy — Live OCP #2 (TV2): thêm HolidayDiscountStrategy chỉ cần 1 dòng tại đây
        services.AddScoped(sp => new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(sp.GetRequiredService<ISystemConfigProvider>()),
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
        services.AddScoped<SupplierReturnService>();
        services.AddScoped<InventoryBatchService>();
        services.AddScoped<InventoryReportService>();

        // GoF Facade (Cầu nối TV2 → TV1 trong 1 ACID Transaction)
        services.AddScoped<PharmacyCheckoutFacade>();

        // Services TV2 (Sales & Consolidated Reports)
        services.AddSingleton<IPasswordResetOtpStore, InMemoryPasswordResetOtpStore>();
        services.AddSingleton<IOtpSender>(sp =>
        {
            IConfiguration? cfg = sp.GetService<IConfiguration>();
            var otpSettings = new OtpSettings();
            cfg?.GetSection("OtpSettings").Bind(otpSettings);
            return new SmtpAndDemoOtpSender(otpSettings, sp.GetRequiredService<ISystemConfigProvider>());
        });
        services.AddScoped<AuthUserService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<PromotionService>();
        services.AddScoped<PrescriptionTemplateService>();
        services.AddScoped<IPrescriptionQrParserStrategy, JsonPrescriptionQrStrategy>();
        services.AddScoped<IPrescriptionQrParserStrategy, InternalCodePrescriptionQrStrategy>();
        services.AddScoped<IPrescriptionQrParserStrategy, NationalUrlPrescriptionQrStrategy>();
        services.AddScoped<PrescriptionDrugMatcher>();
        services.AddHttpClient<IPrescriptionOcrProvider, GeminiPrescriptionOcrProvider>((sp, client) =>
        {
            SystemBusinessConfig sysConfig = sp.GetRequiredService<ISystemConfigProvider>().Current;
            int timeoutSeconds = sysConfig.GeminiTimeoutSeconds > 0
                ? sysConfig.GeminiTimeoutSeconds
                : sp.GetRequiredService<PharmacyAppConfig>().EffectiveGeminiAi.TimeoutSeconds;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(timeoutSeconds, 120));
        });
        services.AddScoped<PrescriptionScanService>();
        services.AddScoped<SalesService>();
        services.AddScoped<WorkShiftService>();
        services.AddScoped<ReturnExchangeService>();
        services.AddScoped<ConsolidatedReportService>();
        services.AddScoped<ClinicalSafetyAdvisor>();
        services.AddScoped<SmartReorderForecastService>();
        services.AddScoped<VietQrService>();
        services.AddSingleton<AuthSecurityTracker>();
        services.AddSingleton<AuditLogService>();
        services.AddSingleton<IAuditLogService>(sp => sp.GetRequiredService<AuditLogService>());
        services.AddSingleton<IGoogleDriveBackupStorage, GoogleDriveBackupStorage>();
        services.AddScoped<SystemSettingService>();
        services.AddScoped<RbacMatrixService>();
        services.AddScoped<BackupRestoreService>();
        services.AddScoped<PriceBookService>();
        services.AddHostedService<GppAutoEnrichmentHostedService>();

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
