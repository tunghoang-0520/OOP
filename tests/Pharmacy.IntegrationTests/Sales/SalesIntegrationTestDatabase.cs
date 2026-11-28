using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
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
/// Ảnh chụp trực tiếp bản ghi dbo.Invoice từ kết nối SQL độc lập (ngoài IUnitOfWork) để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record DbInvoiceSnapshot(
    int InvoiceId,
    string InvoiceCode,
    DocumentStatus Status,
    int? CancelledByUserId,
    DateTime? CancelledAt,
    string? CancelReason,
    decimal TotalAmount,
    int EarnedPoints);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.DrugBatch (phân hệ TV1) từ kết nối SQL độc lập.
/// </summary>
public sealed record DbBatchSnapshot(
    int BatchId,
    int DrugId,
    int InitialQuantity,
    int QuantityOnHand,
    BatchStatus Status);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.Customer từ kết nối SQL độc lập.
/// </summary>
public sealed record DbCustomerSnapshot(
    int CustomerId,
    string CustomerCode,
    int LoyaltyPoints,
    CustomerTier MemberTier);

/// <summary>
/// Ảnh chụp trực tiếp bản ghi dbo.ReturnReceipt từ kết nối SQL độc lập để kiểm chứng Commit/Rollback thật.
/// </summary>
public sealed record DbReturnDocSnapshot(
    int ReturnDocumentId,
    string ReturnDocumentCode,
    int OriginalInvoiceId,
    int? CustomerId,
    ReturnExchangeType TransactionType,
    decimal TotalRefundAmount,
    DocumentStatus Status);

/// <summary>
/// Hạ tầng quản lý SQL Server thật cho 7 Integration Tests TV2 (IT02, IT04, IT06, IT07, IT10, IT13, IT14).
/// Đọc duy nhất chuỗi kết nối từ appsettings.json qua AppConfigLoader (0 hard-code), nạp sạch Schema 3NF &amp; Seed 190 dòng.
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
    /// Cho phép bọc ICustomerRepository bằng FaultInjectingCustomerRepository (Decorator) để kiểm chứng ACID Rollback.
    /// </summary>
    public SalesIntegrationScope CreateScope(Func<ICustomerRepository, ICustomerRepository>? wrapCustomerRepo = null)
    {
        return new SalesIntegrationScope(ConnectionFactory, wrapCustomerRepo);
    }

    public DbBatchSnapshot GetBatchSnapshot(int batchId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT DrugBatchId, DrugId, InitialQuantity, QuantityOnHand, Status
            FROM dbo.DrugBatch
            WHERE DrugBatchId = @DrugBatchId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@DrugBatchId", SqlDbType.Int).Value = batchId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy DrugBatch #{batchId} trong CSDL.");
        }

        return new DbBatchSnapshot(
            BatchId: reader.GetInt32(0),
            DrugId: reader.GetInt32(1),
            InitialQuantity: reader.GetInt32(2),
            QuantityOnHand: reader.GetInt32(3),
            Status: (BatchStatus)reader.GetByte(4));
    }

    public DbInvoiceSnapshot? GetInvoiceSnapshot(int invoiceId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT InvoiceId, InvoiceCode, Status, CancelledByUserId, CancelledAt, CancelReason, TotalAmount, EarnedPoints
            FROM dbo.Invoice
            WHERE InvoiceId = @InvoiceId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@InvoiceId", SqlDbType.Int).Value = invoiceId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new DbInvoiceSnapshot(
            InvoiceId: reader.GetInt32(0),
            InvoiceCode: reader.GetString(1),
            Status: (DocumentStatus)reader.GetByte(2),
            CancelledByUserId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            CancelledAt: reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            CancelReason: reader.IsDBNull(5) ? null : reader.GetString(5),
            TotalAmount: reader.GetDecimal(6),
            EarnedPoints: reader.GetInt32(7));
    }

    public bool InvoiceCodeExists(string invoiceCode)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM dbo.Invoice WHERE InvoiceCode = @InvoiceCode;";
        cmd.Parameters.Add("@InvoiceCode", SqlDbType.NVarChar, 30).Value = invoiceCode;
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int GetInvoiceCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.Invoice;");

    public int GetInvoiceLineCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.InvoiceItem;");

    public int GetReturnDocCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.ReturnReceipt;");

    public int GetReturnLineCount() => ExecuteScalarInt("SELECT COUNT(1) FROM dbo.ReturnReceiptItem;");

    public bool ReturnCodeExists(string returnDocumentCode)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM dbo.ReturnReceipt WHERE ReturnDocumentCode = @ReturnDocumentCode;";
        cmd.Parameters.Add("@ReturnDocumentCode", SqlDbType.NVarChar, 30).Value = returnDocumentCode;
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public DbReturnDocSnapshot? GetReturnDocSnapshot(int returnDocumentId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT ReturnReceiptId, ReturnDocumentCode, OriginalInvoiceId, CustomerId, TransactionType, TotalRefundAmount, Status
            FROM dbo.ReturnReceipt
            WHERE ReturnReceiptId = @ReturnReceiptId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@ReturnReceiptId", SqlDbType.Int).Value = returnDocumentId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new DbReturnDocSnapshot(
            ReturnDocumentId: reader.GetInt32(0),
            ReturnDocumentCode: reader.GetString(1),
            OriginalInvoiceId: reader.GetInt32(2),
            CustomerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            TransactionType: (ReturnExchangeType)reader.GetByte(4),
            TotalRefundAmount: reader.GetDecimal(5),
            Status: (DocumentStatus)reader.GetByte(6));
    }

    public DbCustomerSnapshot GetCustomerSnapshot(int customerId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        const string sql = """
            SELECT CustomerId, CustomerCode, LoyaltyPoints, MemberTier
            FROM dbo.Customer
            WHERE CustomerId = @CustomerId;
            """;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

        using SqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException($"Không tìm thấy Customer #{customerId} trong CSDL.");
        }

        return new DbCustomerSnapshot(
            CustomerId: reader.GetInt32(0),
            CustomerCode: reader.GetString(1),
            LoyaltyPoints: reader.GetInt32(2),
            MemberTier: (CustomerTier)reader.GetByte(3));
    }

    public PrescriptionStatus GetPrescriptionStatus(int prescriptionId)
    {
        using SqlConnection conn = ConnectionFactory.CreateConnection();
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Status FROM dbo.Prescription WHERE PrescriptionId = @PrescriptionId;";
        cmd.Parameters.Add("@PrescriptionId", SqlDbType.Int).Value = prescriptionId;
        object? value = cmd.ExecuteScalar()
            ?? throw new InvalidOperationException($"Không tìm thấy Prescription #{prescriptionId} trong CSDL.");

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
    public ProcurementService ProcurementService { get; }
    public StockDisposalService StockDisposalService { get; }
    public SupplierDebtPaymentService SupplierDebtPaymentService { get; }
    public DocumentAuditEngine DocumentAuditEngine { get; }
    public IUserRepository UserRepository { get; }
    public IInvoiceRepository InvoiceRepository { get; }
    public IPrescriptionRepository PrescriptionRepository { get; }
    public ICustomerRepository CustomerRepository { get; }
    public IPromotionRepository PromotionRepository { get; }
    public IReturnReceiptRepository ReturnReceiptRepository { get; }
    public IConsolidatedReportRepository ConsolidatedReportRepository { get; }
    public PharmacyCheckoutFacade CheckoutFacade { get; }
    public AuthUserService AuthUserService { get; }
    public PrescriptionService PrescriptionService { get; }
    public PromotionService PromotionService { get; }
    public SalesService SalesService { get; }
    public ReturnExchangeService ReturnExchangeService { get; }
    public ConsolidatedReportService ConsolidatedReportService { get; }
    public SmartReorderForecastService SmartReorderForecastService { get; }

    public SalesIntegrationScope(
        SqlConnectionFactory connectionFactory,
        Func<ICustomerRepository, ICustomerRepository>? wrapCustomerRepo = null)
    {
        UnitOfWork = new SqlUnitOfWork(connectionFactory);
        UserContext = new CurrentUserContext();
        EventBus = new PharmacyEventBus();

        ReportExporterFactory = new ReportExporterFactory(
        [
            new ExcelReportExporter(),
            new PdfReportExporter()
        ]);

        IDrugRepository drugRepo = new SqlDrugRepository(connectionFactory);
        IDrugBatchRepository batchRepo = new SqlDrugBatchRepository(connectionFactory);
        ISupplierRepository supplierRepo = new SqlSupplierRepository(connectionFactory);
        IImportReceiptRepository importReceiptRepo = new SqlImportReceiptRepository(connectionFactory);
        IDisposalReceiptRepository disposalReceiptRepo = new SqlDisposalReceiptRepository(connectionFactory);
        ISupplierDebtPaymentRepository debtPaymentRepo = new SqlSupplierDebtPaymentRepository(connectionFactory);
        var inventoryImpl = new InventoryService(drugRepo, batchRepo, new FefoAllocator(), EventBus);
        InventoryService = inventoryImpl;
        InventoryQueryService = inventoryImpl;
        InventoryReportService = new InventoryReportService(
            batchRepo,
            importReceiptRepo,
            supplierRepo,
            UserContext,
            debtPaymentRepo);
        ProcurementService = new ProcurementService(importReceiptRepo, batchRepo, supplierRepo, drugRepo, UnitOfWork, UserContext, EventBus);
        StockDisposalService = new StockDisposalService(disposalReceiptRepo, batchRepo, drugRepo, UnitOfWork, UserContext, EventBus);
        SupplierDebtPaymentService = new SupplierDebtPaymentService(debtPaymentRepo, supplierRepo, UnitOfWork, UserContext);
        DocumentAuditEngine = new DocumentAuditEngine();

        UserRepository = new SqlUserRepository(connectionFactory);
        InvoiceRepository = new SqlInvoiceRepository(connectionFactory);
        PrescriptionRepository = new SqlPrescriptionRepository(connectionFactory);

        ICustomerRepository baseCustomerRepo = new SqlCustomerRepository(connectionFactory);
        CustomerRepository = wrapCustomerRepo is null ? baseCustomerRepo : wrapCustomerRepo(baseCustomerRepo);

        PromotionRepository = new SqlPromotionRepository(connectionFactory);
        ReturnReceiptRepository = new SqlReturnReceiptRepository(connectionFactory);
        ConsolidatedReportRepository = new SqlConsolidatedReportRepository(connectionFactory);

        DiscountStrategyResolver = new DiscountStrategyResolver(
        [
            new NoDiscountStrategy(),
            new MemberTierDiscountStrategy(),
            new BulkOrderDiscountStrategy(),
            new NearExpiryClearanceStrategy()
        ], PromotionRepository);

        CheckoutFacade = new PharmacyCheckoutFacade(
            inventoryService: InventoryService,
            inventoryQueryService: InventoryQueryService,
            invoiceRepo: InvoiceRepository,
            prescriptionRepo: PrescriptionRepository,
            customerRepo: CustomerRepository,
            discountStrategyResolver: DiscountStrategyResolver,
            uow: UnitOfWork,
            eventBus: EventBus,
            userContext: UserContext);

        AuthUserService = new AuthUserService(
            userRepo: UserRepository,
            passwordHasher: new Pbkdf2PasswordHasher(),
            userContext: UserContext);

        PrescriptionService = new PrescriptionService(
            prescriptionRepo: PrescriptionRepository,
            customerRepo: CustomerRepository,
            inventoryQueryService: InventoryQueryService,
            userContext: UserContext);

        PromotionService = new PromotionService(
            promotionRepo: PromotionRepository,
            userContext: UserContext);

        SalesService = new SalesService(
            invoiceRepo: InvoiceRepository,
            customerRepo: CustomerRepository,
            discountStrategyResolver: DiscountStrategyResolver,
            checkoutFacade: CheckoutFacade,
            userContext: UserContext);

        ReturnExchangeService = new ReturnExchangeService(
            returnRepo: ReturnReceiptRepository,
            invoiceRepo: InvoiceRepository,
            customerRepo: CustomerRepository,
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
