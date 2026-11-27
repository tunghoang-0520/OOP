using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Exporters;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Infrastructure.Repositories.Sales;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;

namespace Pharmacy.IntegrationTests.Sales;

/// <summary>
/// Gom toàn bộ Integration Tests bán thuốc vào một xUnit Collection tuần tự (DisableParallelization = true)
/// để mỗi ca kiểm thử nạp sạch 01_CreateSchema_3NF.sql + 02_SeedData_120Plus.sql mà không xung đột khóa DB.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SalesIntegrationCollection : ICollectionFixture<SalesIntegrationTestDatabase>
{
    public const string Name = "SalesSqlServerIntegration";
}

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.HoaDon từ kết nối SQL độc lập (ngoài IUnitOfWork) để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record DbInvoiceSnapshot(
    int HoaDonId,
    string MaHoaDon,
    DocumentStatus TrangThai,
    int? NguoiHuyId,
    DateTime? NgayHuy,
    string? LyDoHuy,
    decimal TongThanhToan,
    int DiemTichLuyCong);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.LoThuoc (phân hệ TV1) từ kết nối SQL độc lập.
/// </summary>
public sealed record DbBatchSnapshot(
    int LoThuocId,
    int ThuocId,
    int SoLuongNhapBanDau,
    int SoLuongTon,
    BatchStatus TrangThai);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.KhachHang từ kết nối SQL độc lập.
/// </summary>
public sealed record DbCustomerSnapshot(
    int KhachHangId,
    string MaKhachHang,
    int DiemTichLuy,
    CustomerTier HangThanhVien);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.PhieuDoiTra từ kết nối SQL độc lập để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record DbReturnDocSnapshot(
    int PhieuDoiTraId,
    string MaPhieuDoiTra,
    int HoaDonGocId,
    int? KhachHangId,
    ReturnExchangeType LoaiGiaoDich,
    decimal TongTienHoan,
    DocumentStatus TrangThai);

/// <summary>
/// Hạ tầng quản lý SQL Server thật cho 5 Integration Tests TV2 (IT02, IT04, IT06, IT07, IT10).
/// Đọc duy nhất chuỗi kết nối từ appsettings.json qua AppConfigLoader (0 hard-code), nạp sạch Schema 3NF &amp; Seed 178 dòng.
/// </summary>
public sealed class SalesIntegrationTestDatabase : IDisposable
{
    private static readonly Regex GoBatchSplitter = new(
        @"^\s*GO\s*(?:--.*)?$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex SafeDbNameRegex = new(
        @"^[A-Za-z0-9_]+$",
        RegexOptions.Compiled);

    public string RepositoryRoot { get; }
    public string SchemaScriptPath { get; }
    public string SeedScriptPath { get; }
    public PharmacyAppConfig AppConfig { get; }
    public SqlConnectionFactory ConnectionFactory { get; }
    public string DatabaseName { get; }

    public SalesIntegrationTestDatabase()
    {
        RepositoryRoot = FindRepositoryRoot();
        SchemaScriptPath = Path.Combine(RepositoryRoot, "Database", "01_CreateSchema_3NF.sql");
        SeedScriptPath = Path.Combine(RepositoryRoot, "Database", "02_SeedData_120Plus.sql");

        if (!File.Exists(SchemaScriptPath))
        {
            throw new FileNotFoundException($"Không tìm thấy script lược đồ 3NF: '{SchemaScriptPath}'.", SchemaScriptPath);
        }

        if (!File.Exists(SeedScriptPath))
        {
            throw new FileNotFoundException($"Không tìm thấy script dữ liệu mẫu: '{SeedScriptPath}'.", SeedScriptPath);
        }

        string configPath = ResolveConfigPath(RepositoryRoot);
        AppConfig = AppConfigLoader.Load(configPath);
        ConnectionFactory = new SqlConnectionFactory(AppConfig);

        var csBuilder = new SqlConnectionStringBuilder(AppConfig.ConnectionString);
        DatabaseName = string.IsNullOrWhiteSpace(csBuilder.InitialCatalog)
            ? "PharmacyManagementDB"
            : csBuilder.InitialCatalog.Trim();

        if (!SafeDbNameRegex.IsMatch(DatabaseName))
        {
            throw new InvalidOperationException($"Tên database '{DatabaseName}' không hợp lệ cho Integration Test.");
        }
    }

    /// <summary>
    /// Tái tạo sạch hoàn toàn cơ sở dữ liệu thật trên SQL Server bằng 01_CreateSchema_3NF.sql và 02_SeedData_120Plus.sql.
    /// </summary>
    public void ResetToCleanSeed()
    {
        SqlConnection.ClearAllPools();

        var masterBuilder = new SqlConnectionStringBuilder(AppConfig.ConnectionString)
        {
            InitialCatalog = "master",
            Pooling = false
        };

        using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
        {
            masterConn.Open();

            string recreateSql = $"""
                IF DB_ID(N'{DatabaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{DatabaseName}];
                END;
                CREATE DATABASE [{DatabaseName}];
                """;

            using var cmd = masterConn.CreateCommand();
            cmd.CommandText = recreateSql;
            cmd.CommandTimeout = 120;
            cmd.ExecuteNonQuery();
        }

        SqlConnection.ClearAllPools();

        ExecuteSqlScriptFile(SchemaScriptPath);
        ExecuteSqlScriptFile(SeedScriptPath);

        SqlConnection.ClearAllPools();
    }

    /// <summary>
    /// Khởi tạo cụm dịch vụ thật TV1 + TV2 + Infrastructure cho mỗi ca kiểm thử tích hợp.
    /// Cho phép bọc IKhachHangRepository bằng FaultInjectingKhachHangRepository (Decorator) để kiểm chứng ACID Rollback.
    /// </summary>
    public SalesIntegrationScope CreateScope(Func<IKhachHangRepository, IKhachHangRepository>? wrapCustomerRepo = null)
    {
        return new SalesIntegrationScope(ConnectionFactory, wrapCustomerRepo);
    }

    public DbBatchSnapshot GetBatchSnapshot(int loThuocId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT LoThuocId, ThuocId, SoLuongNhapBanDau, SoLuongTon, TrangThai
            FROM dbo.LoThuoc
            WHERE LoThuocId = @LoThuocId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@LoThuocId", SqlDbType.Int).Value = loThuocId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy LoThuoc #{loThuocId} trong CSDL.");
        }

        return new DbBatchSnapshot(
            LoThuocId: reader.GetInt32(0),
            ThuocId: reader.GetInt32(1),
            SoLuongNhapBanDau: reader.GetInt32(2),
            SoLuongTon: reader.GetInt32(3),
            TrangThai: (BatchStatus)reader.GetByte(4));
    }

    public DbInvoiceSnapshot? GetInvoiceSnapshot(int hoaDonId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT HoaDonId, MaHoaDon, TrangThai, NguoiHuyId, NgayHuy, LyDoHuy, TongThanhToan, DiemTichLuyCong
            FROM dbo.HoaDon
            WHERE HoaDonId = @HoaDonId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@HoaDonId", SqlDbType.Int).Value = hoaDonId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new DbInvoiceSnapshot(
            HoaDonId: reader.GetInt32(0),
            MaHoaDon: reader.GetString(1),
            TrangThai: (DocumentStatus)reader.GetByte(2),
            NguoiHuyId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            NgayHuy: reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            LyDoHuy: reader.IsDBNull(5) ? null : reader.GetString(5),
            TongThanhToan: reader.GetDecimal(6),
            DiemTichLuyCong: reader.GetInt32(7));
    }

    public bool InvoiceCodeExists(string maHoaDon)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM dbo.HoaDon WHERE MaHoaDon = @MaHoaDon;";
        cmd.Parameters.Add("@MaHoaDon", SqlDbType.NVarChar, 30).Value = maHoaDon;
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int GetInvoiceCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.HoaDon;");

    public int GetInvoiceLineCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.ChiTietHoaDon;");

    public int GetReturnDocCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.PhieuDoiTra;");

    public int GetReturnLineCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.ChiTietDoiTra;");

    public bool ReturnCodeExists(string maPhieuDoiTra)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM dbo.PhieuDoiTra WHERE MaPhieuDoiTra = @MaPhieuDoiTra;";
        cmd.Parameters.Add("@MaPhieuDoiTra", SqlDbType.NVarChar, 30).Value = maPhieuDoiTra;
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public DbReturnDocSnapshot? GetReturnDocSnapshot(int phieuDoiTraId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT PhieuDoiTraId, MaPhieuDoiTra, HoaDonGocId, KhachHangId, LoaiGiaoDich, TongTienHoan, TrangThai
            FROM dbo.PhieuDoiTra
            WHERE PhieuDoiTraId = @PhieuDoiTraId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@PhieuDoiTraId", SqlDbType.Int).Value = phieuDoiTraId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new DbReturnDocSnapshot(
            PhieuDoiTraId: reader.GetInt32(0),
            MaPhieuDoiTra: reader.GetString(1),
            HoaDonGocId: reader.GetInt32(2),
            KhachHangId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            LoaiGiaoDich: (ReturnExchangeType)reader.GetByte(4),
            TongTienHoan: reader.GetDecimal(5),
            TrangThai: (DocumentStatus)reader.GetByte(6));
    }

    public DbCustomerSnapshot GetCustomerSnapshot(int khachHangId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT KhachHangId, MaKhachHang, DiemTichLuy, HangThanhVien
            FROM dbo.KhachHang
            WHERE KhachHangId = @KhachHangId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@KhachHangId", SqlDbType.Int).Value = khachHangId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy KhachHang #{khachHangId} trong CSDL.");
        }

        return new DbCustomerSnapshot(
            KhachHangId: reader.GetInt32(0),
            MaKhachHang: reader.GetString(1),
            DiemTichLuy: reader.GetInt32(2),
            HangThanhVien: (CustomerTier)reader.GetByte(3));
    }

    public PrescriptionStatus GetPrescriptionStatus(int donThuocId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT TrangThai FROM dbo.DonThuoc WHERE DonThuocId = @DonThuocId;";
        cmd.Parameters.Add("@DonThuocId", SqlDbType.Int).Value = donThuocId;
        object? value = cmd.ExecuteScalar()
            ?? throw new InvalidOperationException($"Không tìm thấy DonThuoc #{donThuocId} trong CSDL.");

        return (PrescriptionStatus)Convert.ToByte(value);
    }

    public void Dispose()
    {
        // Đảm bảo sau khi chạy xong bộ test, CSDL PharmacyManagementDB quay lại trạng thái Seed chuẩn sạch
        try
        {
            ResetToCleanSeed();
        }
        catch
        {
            SqlConnection.ClearAllPools();
        }
    }

    private int ExecuteScalarInt(string sql)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private void ExecuteSqlScriptFile(string scriptPath)
    {
        string content = File.ReadAllText(scriptPath);
        string[] batches = GoBatchSplitter.Split(content);

        var dbBuilder = new SqlConnectionStringBuilder(AppConfig.ConnectionString)
        {
            Pooling = false
        };

        using var conn = new SqlConnection(dbBuilder.ConnectionString);
        conn.Open();

        foreach (string batch in batches)
        {
            string trimmed = batch.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = trimmed;
            cmd.CommandTimeout = 120;
            cmd.ExecuteNonQuery();
        }
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string schemaCandidate = Path.Combine(dir.FullName, "Database", "01_CreateSchema_3NF.sql");
            if (File.Exists(schemaCandidate))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Không thể xác định thư mục gốc chứa 'Database/01_CreateSchema_3NF.sql' từ '{AppContext.BaseDirectory}'.");
    }

    private static string ResolveConfigPath(string repoRoot)
    {
        string? envPath = Environment.GetEnvironmentVariable(AppConfigLoader.ConfigPathEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath.Trim()))
        {
            return Path.GetFullPath(envPath.Trim());
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, AppConfigLoader.DefaultConfigFileName),
            Path.Combine(repoRoot, "src", "Pharmacy.WinForms", AppConfigLoader.DefaultConfigFileName),
            Path.Combine(repoRoot, AppConfigLoader.DefaultConfigFileName),
            Path.Combine(repoRoot, "src", "Pharmacy.WinForms", "appsettings.example.json")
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

/// <summary>
/// Scope lắp ráp toàn bộ dịch vụ thật TV1 + TV2 + ADO.NET SQL Server cho từng ca kiểm thử tích hợp.
/// </summary>
public sealed class SalesIntegrationScope : IDisposable
{
    public SqlUnitOfWork UnitOfWork { get; }
    public CurrentUserContext UserContext { get; }
    public PharmacyEventBus EventBus { get; }
    public ReportExporterFactory ReportExporterFactory { get; }
    public DiscountStrategyResolver DiscountStrategyResolver { get; }
    public IInventoryService InventoryService { get; }
    public IInventoryQueryService InventoryQueryService { get; }
    public InventoryReportService InventoryReportService { get; }
    public IHoaDonRepository HoaDonRepository { get; }
    public IDonThuocRepository DonThuocRepository { get; }
    public IKhachHangRepository KhachHangRepository { get; }
    public IKhuyenMaiRepository KhuyenMaiRepository { get; }
    public IPhieuDoiTraRepository PhieuDoiTraRepository { get; }
    public IConsolidatedReportRepository ConsolidatedReportRepository { get; }
    public PharmacyCheckoutFacade CheckoutFacade { get; }
    public PromotionService PromotionService { get; }
    public SalesService SalesService { get; }
    public ReturnExchangeService ReturnExchangeService { get; }
    public ConsolidatedReportService ConsolidatedReportService { get; }
    public SmartReorderForecastService SmartReorderForecastService { get; }

    public SalesIntegrationScope(
        SqlConnectionFactory connectionFactory,
        Func<IKhachHangRepository, IKhachHangRepository>? wrapCustomerRepo = null)
    {
        UnitOfWork = new SqlUnitOfWork(connectionFactory);
        UserContext = new CurrentUserContext();
        EventBus = new PharmacyEventBus();

        ReportExporterFactory = new ReportExporterFactory(
        [
            new ExcelReportExporter(),
            new PdfReportExporter()
        ]);

        IThuocRepo thuocRepo = new SqlThuocRepo(connectionFactory);
        ILoThuocRepo loThuocRepo = new SqlLoThuocRepo(connectionFactory);
        INhaCungCapRepo nhaCungCapRepo = new SqlNhaCungCapRepo(connectionFactory);
        IPhieuNhapRepo phieuNhapRepo = new SqlPhieuNhapRepo(connectionFactory);
        IPhieuThanhToanCongNoRepo thanhToanCongNoRepo = new SqlPhieuThanhToanCongNoRepo(connectionFactory);
        var inventoryImpl = new InventoryService(thuocRepo, loThuocRepo, new FefoAllocator(), EventBus);
        InventoryService = inventoryImpl;
        InventoryQueryService = inventoryImpl;
        InventoryReportService = new InventoryReportService(
            loThuocRepo,
            phieuNhapRepo,
            nhaCungCapRepo,
            UserContext,
            thanhToanCongNoRepo);

        HoaDonRepository = new SqlHoaDonRepository(connectionFactory);
        DonThuocRepository = new SqlDonThuocRepository(connectionFactory);

        IKhachHangRepository baseCustomerRepo = new SqlKhachHangRepository(connectionFactory);
        KhachHangRepository = wrapCustomerRepo is null ? baseCustomerRepo : wrapCustomerRepo(baseCustomerRepo);

        KhuyenMaiRepository = new SqlKhuyenMaiRepository(connectionFactory);
        PhieuDoiTraRepository = new SqlPhieuDoiTraRepository(connectionFactory);
        ConsolidatedReportRepository = new SqlConsolidatedReportRepository(connectionFactory);

        DiscountStrategyResolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], KhuyenMaiRepository);

        CheckoutFacade = new PharmacyCheckoutFacade(
            inventoryService: InventoryService,
            inventoryQueryService: InventoryQueryService,
            hoaDonRepo: HoaDonRepository,
            donThuocRepo: DonThuocRepository,
            khachHangRepo: KhachHangRepository,
            discountStrategyResolver: DiscountStrategyResolver,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);

        PromotionService = new PromotionService(
            khuyenMaiRepo: KhuyenMaiRepository,
            userContext: UserContext);

        SalesService = new SalesService(
            hoaDonRepo: HoaDonRepository,
            khachHangRepo: KhachHangRepository,
            discountStrategyResolver: DiscountStrategyResolver,
            checkoutFacade: CheckoutFacade,
            userContext: UserContext);

        ReturnExchangeService = new ReturnExchangeService(
            returnRepo: PhieuDoiTraRepository,
            hoaDonRepo: HoaDonRepository,
            khachHangRepo: KhachHangRepository,
            inventoryService: InventoryService,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);

        ConsolidatedReportService = new ConsolidatedReportService(
            reportRepo: ConsolidatedReportRepository,
            userContext: UserContext);

        SmartReorderForecastService = new SmartReorderForecastService(
            reportRepo: ConsolidatedReportRepository,
            inventoryQueryService: InventoryQueryService,
            userContext: UserContext);
    }

    public void SignInAsAdmin() => UserContext.SetCurrentUser(1, "admin", "Nguyễn Quản Trị", UserRole.Admin);

    public void SignInAsWarehouseManager() => UserContext.SetCurrentUser(2, "kho01", "Trần Thủ Kho", UserRole.WarehouseManager);

    public void SignInAsPharmacist() => UserContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);

    public void Dispose()
    {
        UnitOfWork.Dispose();
    }
}
