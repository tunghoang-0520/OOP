using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Infrastructure.Repositories.Sales;
using Pharmacy.Infrastructure.Security;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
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
        IThuocRepo thuocRepo = new SqlThuocRepo(ConnectionFactory);
        ILoThuocRepo loThuocRepo = new SqlLoThuocRepo(ConnectionFactory);
        INhaCungCapRepo nhaCungCapRepo = new SqlNhaCungCapRepo(ConnectionFactory);
        IPhieuNhapRepo phieuNhapRepo = new SqlPhieuNhapRepo(ConnectionFactory);
        IPhieuXuatHuyRepo phieuXuatHuyRepo = new SqlPhieuXuatHuyRepo(ConnectionFactory);
        IPhieuThanhToanCongNoRepo phieuThanhToanCongNoRepo = new SqlPhieuThanhToanCongNoRepo(ConnectionFactory);

        // Repositories TV2 (ADO.NET Parameterized)
        INguoiDungRepository nguoiDungRepo = new SqlNguoiDungRepository(ConnectionFactory);
        IKhachHangRepository khachHangRepo = new SqlKhachHangRepository(ConnectionFactory);
        IKhuyenMaiRepository khuyenMaiRepo = new SqlKhuyenMaiRepository(ConnectionFactory);
        IDonThuocRepository donThuocRepo = new SqlDonThuocRepository(ConnectionFactory);
        IHoaDonRepository hoaDonRepo = new SqlHoaDonRepository(ConnectionFactory);
        IPhieuDoiTraRepository phieuDoiTraRepo = new SqlPhieuDoiTraRepository(ConnectionFactory);
        IConsolidatedReportRepository consolidatedReportRepo = new SqlConsolidatedReportRepository(ConnectionFactory);

        // GoF Factory Method (Điểm Live OCP TV1: thêm CsvReportExporter chỉ cần 1 dòng tại đây)
        ReportExporterFactory = new ReportExporterFactory(
        [
            new ExcelReportExporter(),
            new PdfReportExporter()
        ]);

        // GoF Strategy (Điểm Live OCP TV2: thêm HolidayDiscountStrategy chỉ cần 1 dòng tại đây;
        // kết hợp tra cứu động CTKM từ danh mục dbo.KhuyenMai qua khuyenMaiRepo)
        DiscountStrategyResolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], khuyenMaiRepo);

        // GoF Observer (Cầu nối TV1 ↔ TV2 qua IPharmacyEventBus)
        LowStockObserver = new LowStockAlertObserver(EventBus, autoSubscribe: true);
        NearExpiryObserver = new NearExpiryAlertObserver(EventBus, config.NearExpiryWarningDays, autoSubscribe: true);
        DashboardMetricsObserver = new DashboardMetricsObserver(EventBus, autoSubscribe: true);

        // Services TV1
        var fefoAllocator = new FefoAllocator();
        var inventoryServiceImpl = new InventoryService(thuocRepo, loThuocRepo, fefoAllocator, EventBus);
        InventoryService = inventoryServiceImpl;
        InventoryQueryService = inventoryServiceImpl;
        CatalogService = new CatalogService(thuocRepo, nhaCungCapRepo, UserContext);
        ProcurementService = new ProcurementService(phieuNhapRepo, loThuocRepo, nhaCungCapRepo, thuocRepo, UnitOfWork, UserContext, EventBus);
        StockDisposalService = new StockDisposalService(phieuXuatHuyRepo, loThuocRepo, thuocRepo, UnitOfWork, UserContext, EventBus);
        SupplierDebtPaymentService = new SupplierDebtPaymentService(phieuThanhToanCongNoRepo, nhaCungCapRepo, UnitOfWork, UserContext);
        InventoryBatchService = new InventoryBatchService(loThuocRepo, thuocRepo, UnitOfWork, UserContext, EventBus);
        InventoryReportService = new InventoryReportService(loThuocRepo, phieuNhapRepo, nhaCungCapRepo, UserContext, phieuThanhToanCongNoRepo);
        DocumentAuditEngine = new DocumentAuditEngine();

        // GoF Facade (Cầu nối TV2 → TV1 trong 1 ACID Transaction)
        CheckoutFacade = new PharmacyCheckoutFacade(
            inventoryService: InventoryService,
            inventoryQueryService: InventoryQueryService,
            hoaDonRepo: hoaDonRepo,
            donThuocRepo: donThuocRepo,
            khachHangRepo: khachHangRepo,
            discountStrategyResolver: DiscountStrategyResolver,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);

        // Services TV2
        AuthUserService = new AuthUserService(nguoiDungRepo, PasswordHasher, UserContext);
        CustomerService = new CustomerService(khachHangRepo, UserContext);
        PromotionService = new PromotionService(khuyenMaiRepo, UserContext);
        PrescriptionService = new PrescriptionService(donThuocRepo, khachHangRepo, InventoryQueryService, UserContext);
        SalesService = new SalesService(hoaDonRepo, khachHangRepo, DiscountStrategyResolver, CheckoutFacade, UserContext);
        ReturnExchangeService = new ReturnExchangeService(
            returnRepo: phieuDoiTraRepo,
            hoaDonRepo: hoaDonRepo,
            khachHangRepo: khachHangRepo,
            inventoryService: InventoryService,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);
        ConsolidatedReportService = new ConsolidatedReportService(consolidatedReportRepo, UserContext);
        ClinicalSafetyAdvisor = new ClinicalSafetyAdvisor(InventoryQueryService, khachHangRepo, UserContext);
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
    public frm000_Login CreateLoginForm()
    {
        return new frm000_Login(AuthUserService);
    }

    /// <summary>
    /// Khởi tạo màn hình chính frm000_MainShell kèm bảng ánh xạ factory cho các Form nghiệp vụ TV1 &amp; TV2.
    /// </summary>
    public frm000_MainShell CreateMainShell()
    {
        var formFactories = new Dictionary<string, Func<Form>>(StringComparer.OrdinalIgnoreCase)
        {
            // Form phân hệ Kho thuốc (TV1)
            ["frm_dm_Thuoc"] = () => new frm_dm_Thuoc(CatalogService, UserContext),
            ["frm_dm_NhaCungCap"] = () => new frm_dm_NhaCungCap(CatalogService, UserContext),
            ["frm_nv_PhieuNhapKho"] = () => new frm_nv_PhieuNhapKho(ProcurementService, CatalogService, UserContext),
            ["frm_nv_QuanLyLoThuoc"] = () => new frm_nv_QuanLyLoThuoc(InventoryBatchService, CatalogService, UserContext),
            ["frm_nv_KiemKeXuatHuy"] = () => new frm_nv_KiemKeXuatHuy(StockDisposalService, UserContext),
            ["frm_nv_ThanhToanCongNo"] = () => new frm_nv_ThanhToanCongNo(SupplierDebtPaymentService, CatalogService, UserContext),
            ["frm_bc_TonKhoCanDate"] = () => new frm_bc_TonKhoCanDate(InventoryReportService, CatalogService, ReportExporterFactory, UserContext, initialTabIndex: 0),
            ["frm_bc_NhapHangCongNo"] = () => new frm_bc_TonKhoCanDate(InventoryReportService, CatalogService, ReportExporterFactory, UserContext, initialTabIndex: 1),

            // 8 Form phân hệ Bán thuốc, Khuyến mãi, Đổi trả, Báo cáo Tổng hợp & Trợ lý Lâm sàng (TV2)
            ["frm_dm_KhachHang"] = () => new frm_dm_KhachHang(CustomerService, UserContext),
            ["frm_dm_KhuyenMai"] = () => new frm_dm_KhuyenMai(PromotionService, UserContext),
            ["frm_nv_DonThuocRx"] = () => new frm_nv_DonThuocRx(PrescriptionService, CustomerService, InventoryQueryService, UserContext),
            ["frm_nv_BanThuocHoaDon"] = () => new frm_nv_BanThuocHoaDon(
                CheckoutFacade,
                SalesService,
                CustomerService,
                PrescriptionService,
                InventoryQueryService,
                DiscountStrategyResolver,
                EventBus,
                UserContext,
                ClinicalSafetyAdvisor),
            ["frm_nv_DoiTraThuoc"] = () => new frm_nv_DoiTraThuoc(
                ReturnExchangeService,
                SalesService,
                InventoryQueryService,
                UserContext),
            ["frm_nv_QuanLyNguoiDung"] = () => new frm_nv_QuanLyNguoiDung(AuthUserService, UserContext),
            ["frm_bc_DoanhThuLoiNhuan"] = () => new frm_bc_DoanhThuLoiNhuan(
                ConsolidatedReportService,
                AuthUserService,
                ReportExporterFactory,
                DashboardMetricsObserver,
                UserContext),
            ["frm_nv_TroLyLamSangVaDuBao"] = () => new frm_nv_TroLyLamSangVaDuBao(
                ClinicalSafetyAdvisor,
                SmartReorderForecastService,
                InventoryReportService,
                CustomerService,
                InventoryQueryService,
                ReportExporterFactory,
                UserContext)
        };

        return new frm000_MainShell(
            userContext: UserContext,
            lowStockObserver: LowStockObserver,
            nearExpiryObserver: NearExpiryObserver,
            formFactories: formFactories);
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
