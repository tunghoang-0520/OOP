using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Infrastructure.Repositories.Sales;
using Pharmacy.Infrastructure.Security;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Inventory;
using Pharmacy.WinForms.Sales;
using Pharmacy.WinForms.Shell;

namespace Pharmacy.WinForms;

/// <summary>
/// Điểm lắp ráp Dependency Injection (DI) duy nhất của toàn ứng dụng TV1 ↔ TV2.
/// Đọc 01 tệp cấu hình ngoài appsettings.json qua AppConfigLoader (0 hard-code),
/// đăng ký tập trung Repositories, Services, 4 mẫu GoF (Strategy, Factory Method, Observer, Facade)
/// và điểm mở Live OCP 1 dòng cho cả TV1 và TV2.
/// </summary>
public sealed class CompositionRoot : IDisposable
{
    private bool _disposed;

    public PharmacyAppConfig Config { get; }
    public SqlConnectionFactory ConnectionFactory { get; }
    public IUnitOfWork UnitOfWork { get; }
    public IPasswordHasher PasswordHasher { get; }
    public ICurrentUserContext UserContext { get; }
    public IPharmacyEventBus EventBus { get; }

    // GoF Patterns (4 mẫu thuộc đủ 3 nhóm)
    public ReportExporterFactory ReportExporterFactory { get; }
    public DiscountStrategyResolver DiscountStrategyResolver { get; }
    public LowStockAlertObserver LowStockObserver { get; }
    public NearExpiryAlertObserver NearExpiryObserver { get; }
    public DashboardMetricsObserver DashboardMetricsObserver { get; }
    public PharmacyCheckoutFacade CheckoutFacade { get; }

    // Services TV1 (Inventory)
    public IInventoryService InventoryService { get; }
    public IInventoryQueryService InventoryQueryService { get; }
    public CatalogService CatalogService { get; }
    public ProcurementService ProcurementService { get; }
    public StockDisposalService StockDisposalService { get; }
    public SupplierDebtPaymentService SupplierDebtPaymentService { get; }
    public InventoryBatchService InventoryBatchService { get; }
    public InventoryReportService InventoryReportService { get; }
    public DocumentAuditEngine DocumentAuditEngine { get; }

    // Services TV2 (Sales & Consolidated Reports)
    public AuthUserService AuthUserService { get; }
    public CustomerService CustomerService { get; }
    public PromotionService PromotionService { get; }
    public PrescriptionService PrescriptionService { get; }
    public SalesService SalesService { get; }
    public ReturnExchangeService ReturnExchangeService { get; }
    public ConsolidatedReportService ConsolidatedReportService { get; }
    public ClinicalSafetyAdvisor ClinicalSafetyAdvisor { get; }
    public SmartReorderForecastService SmartReorderForecastService { get; }

    private CompositionRoot(PharmacyAppConfig config)
    {
        Config = config;
        ConnectionFactory = new SqlConnectionFactory(config);
        UnitOfWork = new SqlUnitOfWork(ConnectionFactory);
        PasswordHasher = new Pbkdf2PasswordHasher();
        UserContext = new CurrentUserContext();
        EventBus = new PharmacyEventBus();

        // Repositories TV1 (ADO.NET Parameterized)
        IDrugRepository drugRepo = new SqlDrugRepository(ConnectionFactory);
        IDrugBatchRepository batchRepo = new SqlDrugBatchRepository(ConnectionFactory);
        ISupplierRepository supplierRepo = new SqlSupplierRepository(ConnectionFactory);
        IImportReceiptRepository importReceiptRepo = new SqlImportReceiptRepository(ConnectionFactory);
        IDisposalReceiptRepository disposalReceiptRepo = new SqlDisposalReceiptRepository(ConnectionFactory);
        ISupplierDebtPaymentRepository debtPaymentRepo = new SqlSupplierDebtPaymentRepository(ConnectionFactory);

        // Repositories TV2 (ADO.NET Parameterized)
        IUserRepository userRepo = new SqlUserRepository(ConnectionFactory);
        ICustomerRepository customerRepo = new SqlCustomerRepository(ConnectionFactory);
        IPromotionRepository promotionRepo = new SqlPromotionRepository(ConnectionFactory);
        IPrescriptionRepository prescriptionRepo = new SqlPrescriptionRepository(ConnectionFactory);
        IInvoiceRepository invoiceRepo = new SqlInvoiceRepository(ConnectionFactory);
        IReturnReceiptRepository returnReceiptRepo = new SqlReturnReceiptRepository(ConnectionFactory);
        IConsolidatedReportRepository consolidatedReportRepo = new SqlConsolidatedReportRepository(ConnectionFactory);

        // GoF Factory Method (Điểm Live OCP TV1: thêm CsvReportExporter chỉ cần 1 dòng tại đây)
        ReportExporterFactory = new ReportExporterFactory(
        [
            new ExcelReportExporter(),
            new PdfReportExporter()
        ]);

        // GoF Strategy (Điểm Live OCP TV2: thêm HolidayDiscountStrategy chỉ cần 1 dòng tại đây;
        // kết hợp tra cứu động CTKM từ danh mục dbo.Promotion qua promotionRepo)
        DiscountStrategyResolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], promotionRepo);

        // GoF Observer (Cầu nối TV1 ↔ TV2 qua IPharmacyEventBus)
        LowStockObserver = new LowStockAlertObserver(EventBus, autoSubscribe: true);
        NearExpiryObserver = new NearExpiryAlertObserver(EventBus, config.NearExpiryWarningDays, autoSubscribe: true);
        DashboardMetricsObserver = new DashboardMetricsObserver(EventBus, autoSubscribe: true);

        // Services TV1
        var fefoAllocator = new FefoAllocator();
        var inventoryServiceImpl = new InventoryService(drugRepo, batchRepo, fefoAllocator, EventBus);
        InventoryService = inventoryServiceImpl;
        InventoryQueryService = inventoryServiceImpl;
        CatalogService = new CatalogService(drugRepo, supplierRepo, UserContext);
        ProcurementService = new ProcurementService(importReceiptRepo, batchRepo, supplierRepo, drugRepo, UnitOfWork, UserContext, EventBus);
        StockDisposalService = new StockDisposalService(disposalReceiptRepo, batchRepo, drugRepo, UnitOfWork, UserContext, EventBus);
        SupplierDebtPaymentService = new SupplierDebtPaymentService(debtPaymentRepo, supplierRepo, UnitOfWork, UserContext);
        InventoryBatchService = new InventoryBatchService(batchRepo, drugRepo, UnitOfWork, UserContext, EventBus);
        InventoryReportService = new InventoryReportService(batchRepo, importReceiptRepo, supplierRepo, UserContext, debtPaymentRepo);
        DocumentAuditEngine = new DocumentAuditEngine();

        // GoF Facade (Cầu nối TV2 → TV1 trong 1 ACID Transaction)
        CheckoutFacade = new PharmacyCheckoutFacade(
            inventoryService: InventoryService,
            inventoryQueryService: InventoryQueryService,
            invoiceRepo: invoiceRepo,
            prescriptionRepo: prescriptionRepo,
            customerRepo: customerRepo,
            discountStrategyResolver: DiscountStrategyResolver,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);

        // Services TV2
        AuthUserService = new AuthUserService(userRepo, PasswordHasher, UserContext);
        CustomerService = new CustomerService(customerRepo, UserContext);
        PromotionService = new PromotionService(promotionRepo, UserContext);
        PrescriptionService = new PrescriptionService(prescriptionRepo, customerRepo, InventoryQueryService, UserContext);
        SalesService = new SalesService(invoiceRepo, customerRepo, DiscountStrategyResolver, CheckoutFacade, UserContext);
        ReturnExchangeService = new ReturnExchangeService(
            returnRepo: returnReceiptRepo,
            invoiceRepo: invoiceRepo,
            customerRepo: customerRepo,
            inventoryService: InventoryService,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);
        ConsolidatedReportService = new ConsolidatedReportService(consolidatedReportRepo, UserContext);
        ClinicalSafetyAdvisor = new ClinicalSafetyAdvisor(InventoryQueryService, customerRepo, UserContext);
        SmartReorderForecastService = new SmartReorderForecastService(consolidatedReportRepo, InventoryQueryService, UserContext);
    }

    public static CompositionRoot Build(string? configFilePath = null)
    {
        PharmacyAppConfig config = AppConfigLoader.Load(configFilePath);
        return new CompositionRoot(config);
    }

    /// <summary>
    /// Khởi tạo màn hình đăng nhập frm000_Login xác thực hash PBKDF2-SHA256.
    /// </summary>
    public LoginForm CreateLoginForm()
    {
        return new LoginForm(AuthUserService);
    }

    /// <summary>
    /// Khởi tạo màn hình chính frm000_MainShell kèm bảng ánh xạ factory cho các Form nghiệp vụ TV1 &amp; TV2.
    /// </summary>
    public MainShellForm CreateMainShell()
    {
        MainShellForm? shell = null;

        var formFactories = new Dictionary<string, Func<Form>>(StringComparer.OrdinalIgnoreCase)
        {
            // Form phân hệ Kho thuốc (TV1)
            ["DrugCatalogForm"] = () => new DrugCatalogForm(CatalogService, UserContext),
            ["SupplierCatalogForm"] = () => new SupplierCatalogForm(CatalogService, UserContext),
            ["ImportReceiptForm"] = () => new ImportReceiptForm(ProcurementService, CatalogService, UserContext),
            ["DrugBatchManagementForm"] = () => new DrugBatchManagementForm(InventoryBatchService, CatalogService, UserContext),
            ["StockDisposalForm"] = () => new StockDisposalForm(StockDisposalService, UserContext),
            ["SupplierDebtPaymentForm"] = () => new SupplierDebtPaymentForm(SupplierDebtPaymentService, CatalogService, UserContext),
            ["InventoryExpiryReportForm"] = () => new InventoryExpiryReportForm(InventoryReportService, CatalogService, ReportExporterFactory, UserContext, initialTabIndex: 0),
            ["ProcurementDebtReportForm"] = () => new InventoryExpiryReportForm(InventoryReportService, CatalogService, ReportExporterFactory, UserContext, initialTabIndex: 1),

            // 8 Form phân hệ Bán thuốc, Khuyến mãi, Đổi trả, Báo cáo Tổng hợp & Dự báo (TV2)
            ["CustomerCatalogForm"] = () => new CustomerCatalogForm(CustomerService, UserContext),
            ["PromotionCatalogForm"] = () => new PromotionCatalogForm(PromotionService, UserContext),
            ["PrescriptionForm"] = () => new PrescriptionForm(PrescriptionService, CustomerService, InventoryQueryService, UserContext),
            ["PosCheckoutForm"] = () => new PosCheckoutForm(
                CheckoutFacade,
                SalesService,
                CustomerService,
                PrescriptionService,
                InventoryQueryService,
                DiscountStrategyResolver,
                EventBus,
                UserContext,
                ClinicalSafetyAdvisor),
            ["ReturnExchangeForm"] = () => new ReturnExchangeForm(
                ReturnExchangeService,
                SalesService,
                InventoryQueryService,
                UserContext,
                onOpenPosForExchange: (customerId, exchangeNote, replacementDrugId, replacementQty) =>
                    shell?.OpenPosForExchange(customerId, exchangeNote, replacementDrugId, replacementQty)),
            ["UserManagementForm"] = () => new UserManagementForm(AuthUserService, UserContext),
            ["RevenueProfitReportForm"] = () => new RevenueProfitReportForm(
                ConsolidatedReportService,
                AuthUserService,
                ReportExporterFactory,
                DashboardMetricsObserver,
                UserContext,
                auditReportProvider: BuildCrossModuleAuditReport),
            ["ClinicalAdvisorAndForecastForm"] = () => new ClinicalAdvisorAndForecastForm(
                SmartReorderForecastService,
                InventoryReportService,
                ReportExporterFactory,
                UserContext)
        };

        shell = new MainShellForm(
            userContext: UserContext,
            lowStockObserver: LowStockObserver,
            nearExpiryObserver: NearExpiryObserver,
            formFactories: formFactories,
            dashboardDataProvider: BuildDashboardData,
            authUserService: AuthUserService);
        return shell;
    }

    private DocumentAuditReport BuildCrossModuleAuditReport(DateTime fromDate, DateTime toDate)
    {
        RoleGuard.RequireRoles(UserContext, UserRole.Admin);

        DateTime rangeStart = fromDate.Date;
        DateTime rangeEnd = toDate.Date.AddDays(1).AddSeconds(-1);

        var documents = new List<BaseDocument>();
        documents.AddRange(ProcurementService.GetImports(rangeStart, rangeEnd));
        documents.AddRange(StockDisposalService.GetDisposals(rangeStart, rangeEnd));
        documents.AddRange(SupplierDebtPaymentService.GetPayments(rangeStart, rangeEnd));
        documents.AddRange(PrescriptionService.Search(rangeStart, rangeEnd));
        documents.AddRange(SalesService.SearchInvoices(rangeStart, rangeEnd));
        documents.AddRange(ReturnExchangeService.Search(rangeStart, rangeEnd));

        return DocumentAuditEngine.GenerateAuditSummary(documents);
    }

    private ShellDashboardData BuildDashboardData()
    {
        DateTime today = DateTime.Today;
        UserRole? role = UserContext.Role;
        bool canReadInventoryReports = role is UserRole.Admin or UserRole.WarehouseManager;
        bool canReadSales = role is UserRole.Admin or UserRole.Pharmacist;

        BatchManagementResult batchResult = InventoryBatchService.SearchBatches(
            referenceDate: today,
            warningDays: Config.NearExpiryWarningDays,
            onlyInStock: false);

        IReadOnlyList<DrugSummaryDto> drugs = InventoryQueryService.SearchAvailableDrugs();
        int lowStockCount = drugs.Count(d => d.IsActive && d.TotalAvailableStock < d.MinimumStockLevel);

        var batchRows = batchResult.Items
            .OrderByDescending(b => b.Row.Status == BatchStatus.Active && b.Row.QuantityOnHand > 0)
            .ThenBy(b => b.Row.ExpiryDate)
            .Take(8)
            .Select(item =>
            {
                string statusBadge = item.Row.Status == BatchStatus.Disposed
                    ? "Đã xuất hủy"
                    : item.IsExpired
                        ? "Hết hạn"
                        : item.IsNearExpiry
                            ? $"Cận date ({Math.Max(0, item.DaysRemaining)}n)"
                            : item.Row.QuantityOnHand == 0
                                ? "Hết tồn"
                                : "An toàn";

                return new DashboardBatchPreviewRow(
                    item.Row.BatchNumber,
                    item.Row.DrugName,
                    $"{item.Row.ActiveIngredient} • {item.Row.GroupName}",
                    item.Row.SupplierName,
                    item.Row.QuantityOnHand,
                    item.Row.Unit,
                    item.Row.ManufactureDate,
                    item.Row.ExpiryDate,
                    item.DaysRemaining,
                    item.Row.HistoricalCostPrice,
                    item.Row.ListPrice,
                    statusBadge);
            })
            .ToList();

        var kpis = new List<DashboardKpiItem>
        {
            new(
                "Tổng giá trị tồn kho",
                $"{batchResult.TotalStockCostValue:#,##0}",
                "đ",
                $"{batchResult.TotalUnitsInStock:#,##0} ĐVT",
                "Giá vốn tồn kho khả dụng",
                "Primary",
                0.78f,
                canReadInventoryReports ? "InventoryExpiryReportForm" : "DrugBatchManagementForm"),
            new(
                "Mặt hàng tồn kho",
                $"{drugs.Count(d => d.IsActive):#,##0}",
                "loại thuốc",
                $"{lowStockCount} dưới ĐM",
                lowStockCount > 0 ? "cần nhập bổ sung" : "đạt định mức an toàn",
                lowStockCount > 0 ? "Warning" : "Success",
                0.90f,
                "DrugCatalogForm"),
            new(
                "Lô thuốc sắp hết hạn",
                $"{batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount:#,##0}",
                "lô thuốc",
                $"≤ {Config.NearExpiryWarningDays} ngày",
                "ưu tiên xuất FEFO / hủy",
                batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount > 0 ? "Danger" : "Success",
                Math.Clamp((batchResult.NearExpiryBatchCount + batchResult.ExpiredBatchCount) / 10f, 0.15f, 0.9f),
                "DrugBatchManagementForm")
        };

        var recentDocs = new List<DashboardRecentDocItem>();
        var scheduleItems = new List<DashboardScheduleItem>();
        string leftTitle;
        string leftActionLabel;
        string leftModuleKey;
        string rightTitle;
        string rightBadge;
        string rightFooterLabel;
        string rightFooterValue;

        if (canReadInventoryReports)
        {
            ProcurementDebtReportResult debtReport = InventoryReportService.GetProcurementAndDebtReport(
                today.AddMonths(-6),
                today);

            int debtPartnerCount = debtReport.SupplierSummaries.Count(s => s.CurrentDebt > 0m);
            kpis.Add(new(
                "Công nợ NCC hiện tại",
                $"{debtReport.TotalOutstandingDebt:#,##0}",
                "đ",
                $"{debtPartnerCount} đối tác",
                $"Đã trả {debtReport.TotalDebtPaidInPeriod:#,##0} đ",
                "PrimaryDark",
                0.65f,
                "SupplierDebtPaymentForm"));

            var supplierMap = CatalogService.GetSuppliers(includeInactive: true)
                .ToDictionary(s => s.Id, s => s.SupplierName);

            IReadOnlyList<ImportReceipt> recentImports = ProcurementService.GetImports(today.AddMonths(-6), today);
            foreach (ImportReceipt pn in recentImports.OrderByDescending(p => p.DocumentDate).Take(2))
            {
                string supName = supplierMap.TryGetValue(pn.SupplierId, out string? name) ? name : $"NCC #{pn.SupplierId}";
                string statusText = pn.Status == DocumentStatus.Completed
                    ? "Đã nhập kho"
                    : pn.Status == DocumentStatus.Draft
                        ? "Đang kiểm nhận"
                        : "Đã hủy";

                recentDocs.Add(new(
                    pn.ImportReceiptCode,
                    statusText,
                    $"Nhà cung cấp: {supName} ({pn.Items.Count} mặt hàng)",
                    $"Ngày lập: {pn.DocumentDate:dd/MM/yyyy HH:mm}",
                    $"{pn.CalculateTotalAmount():#,##0} đ",
                    pn.Status == DocumentStatus.Completed ? "Chi tiết phiếu" : "Đối soát lô",
                    "ImportReceiptForm"));
            }

            foreach (SupplierDebtSummary sup in debtReport.SupplierSummaries
                         .Where(s => s.CurrentDebt > 0m)
                         .OrderByDescending(s => s.CurrentDebt)
                         .Take(3))
            {
                bool urgent = sup.CurrentDebt >= 10_000_000m;
                scheduleItems.Add(new(
                    sup.SupplierName,
                    $"{sup.SupplierCode} • Nhập kỳ: {sup.TotalImportAmountInPeriod:#,##0} đ",
                    $"{sup.CurrentDebt:#,##0} đ",
                    urgent ? "Chi trả" : "Xem nợ",
                    urgent,
                    "SupplierDebtPaymentForm"));
            }

            leftTitle = "Phiếu Nhập Kho Gần Nhất";
            leftActionLabel = "Xem tất cả phiếu nhập →";
            leftModuleKey = "ImportReceiptForm";
            rightTitle = "Lịch Trả Công Nợ NCC";
            rightBadge = debtPartnerCount > 0 ? $"{debtPartnerCount} NCC còn nợ" : "Không có nợ";
            rightFooterLabel = "Tổng dư nợ cần thanh toán:";
            rightFooterValue = $"{debtReport.TotalOutstandingDebt:#,##0} đ";
        }
        else if (canReadSales)
        {
            IReadOnlyList<Invoice> recentInvoices = SalesService.SearchInvoices(today.AddMonths(-6), today);
            decimal completedRevenue = recentInvoices
                .Where(i => i.Status == DocumentStatus.Completed)
                .Sum(i => i.TotalAmount);
            int completedCount = recentInvoices.Count(i => i.Status == DocumentStatus.Completed);

            kpis.Add(new(
                "Doanh thu POS kỳ gần nhất",
                $"{completedRevenue:#,##0}",
                "đ",
                $"{completedCount} hóa đơn",
                "bán hàng OTC & đơn Rx",
                "PrimaryDark",
                0.72f,
                "RevenueProfitReportForm"));

            foreach (Invoice hd in recentInvoices.OrderByDescending(i => i.DocumentDate).Take(2))
            {
                string statusText = hd.Status == DocumentStatus.Completed
                    ? "Hoàn tất"
                    : hd.Status == DocumentStatus.Draft
                        ? "Nháp"
                        : "Đã hủy";

                recentDocs.Add(new(
                    hd.InvoiceCode,
                    statusText,
                    $"{(hd.PrescriptionId.HasValue ? "Bán theo đơn Rx" : "Bán lẻ OTC")} • {hd.Items.Count} mặt hàng",
                    $"Ngày lập: {hd.DocumentDate:dd/MM/yyyy HH:mm}",
                    $"{hd.TotalAmount:#,##0} đ",
                    "Mở POS",
                    "PosCheckoutForm"));
            }

            IReadOnlyList<Prescription> pendingRx = PrescriptionService.Search(status: PrescriptionStatus.Pending);
            foreach (Prescription rx in pendingRx.OrderBy(r => r.PrescriptionDate).Take(3))
            {
                bool urgent = (today - rx.PrescriptionDate.Date).TotalDays >= Config.PrescriptionValidityDays - 1;
                scheduleItems.Add(new(
                    $"{rx.PrescriptionCode} — BS. {rx.PrescribingDoctor}",
                    $"Ngày kê: {rx.PrescriptionDate:dd/MM/yyyy} • {rx.Items.Count} thuốc",
                    $"{rx.Items.Sum(i => i.PrescribedQuantity)} ĐVT",
                    "Cấp đơn",
                    urgent,
                    "PrescriptionForm"));
            }

            leftTitle = "Hóa Đơn POS Gần Nhất";
            leftActionLabel = "Mở màn hình POS →";
            leftModuleKey = "PosCheckoutForm";
            rightTitle = "Đơn Thuốc Rx Chờ Cấp";
            rightBadge = pendingRx.Count > 0 ? $"{pendingRx.Count} đơn chờ" : "Đã cấp hết";
            rightFooterLabel = "Doanh thu phiên hiện tại:";
            rightFooterValue = $"{DashboardMetricsObserver.GetSnapshot().NetSessionRevenue:#,##0} đ";
        }
        else
        {
            kpis.Add(new(
                "Tổng lô đang lưu trữ",
                $"{batchResult.TotalBatches:#,##0}",
                "lô thuốc",
                $"{batchResult.ActiveBatches} Active",
                "sẵn sàng kiểm tra",
                "PrimaryDark",
                0.70f,
                "DrugBatchManagementForm"));

            leftTitle = "Hoạt Động Gần Nhất";
            leftActionLabel = "Xem danh mục →";
            leftModuleKey = "DrugCatalogForm";
            rightTitle = "Lịch Theo Dõi";
            rightBadge = "Sẵn sàng";
            rightFooterLabel = "Trạng thái phiên:";
            rightFooterValue = "Đang hoạt động";
        }

        return new ShellDashboardData(
            BannerTitle: "Kho Dược Trung Tâm - Đạt Chuẩn Thực Hành Tốt Bảo Quản Thuốc (GSP)",
            BannerSubtitle: "Đồng bộ dữ liệu thời gian thực cùng cảnh báo Lô FEFO, Dị ứng hoạt chất & Công nợ nhà cung cấp",
            UpdatedAtText: $"Cập nhật: {DateTime.Now:HH:mm} Hôm nay",
            Kpis: kpis,
            GridTitle: "Danh Mục Lô Thuốc Hiện Hành (FEFO)",
            GridCountBadge: $"{batchResult.TotalBatches:#,##0} Lô thực tế",
            Batches: batchRows,
            LeftFeedTitle: leftTitle,
            LeftFeedActionLabel: leftActionLabel,
            LeftFeedModuleKey: leftModuleKey,
            RecentDocs: recentDocs,
            RightFeedTitle: rightTitle,
            RightFeedBadge: rightBadge,
            ScheduleItems: scheduleItems,
            RightFooterLabel: rightFooterLabel,
            RightFooterValue: rightFooterValue);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        LowStockObserver.Dispose();
        NearExpiryObserver.Dispose();
        DashboardMetricsObserver.Dispose();
        UnitOfWork.Dispose();
        _disposed = true;
    }
}
