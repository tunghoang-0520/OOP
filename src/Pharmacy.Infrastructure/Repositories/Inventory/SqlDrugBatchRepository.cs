using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho DrugBatch (tối ưu truy vấn FEFO &amp; báo cáo BC01).
/// </summary>
public sealed class SqlDrugBatchRepository : IDrugBatchRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugBatchRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public DrugBatch? GetById(int batchId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate,
                       InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt
                FROM dbo.DrugBatch
                WHERE DrugBatchId = @DrugBatchId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugBatchId", SqlDbType.Int, batchId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapBatch(reader) : null;
        });
    }

    public IReadOnlyList<DrugBatch> GetSellableBatchesByDrugId(int drugId, DateTime saleDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate,
                       InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt
                FROM dbo.DrugBatch
                WHERE DrugId = @DrugId
                  AND Status = 1
                  AND ExpiryDate > @SaleDate
                  AND QuantityOnHand > 0
                ORDER BY ExpiryDate ASC, DrugBatchId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@SaleDate", SqlDbType.Date, saleDate.Date);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate,
                       InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt
                FROM dbo.DrugBatch
                WHERE ImportReceiptId = @ImportReceiptId
                ORDER BY DrugBatchId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, importReceiptId);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetBatchesWithStock(IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate,
                       InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt
                FROM dbo.DrugBatch
                WHERE QuantityOnHand > 0 AND Status <> 4
                ORDER BY ExpiryDate ASC, DrugBatchId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<StockBatchReportRow> GetStockReportRows(
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT db.DrugBatchId, db.DrugId, d.DrugCode, d.DrugName, dc.GroupName, d.ActiveIngredient, d.Unit,
                       db.BatchNumber, db.ManufactureDate, db.ExpiryDate, db.InitialQuantity, db.QuantityOnHand,
                       db.HistoricalCostPrice, d.ListPrice, db.Status, d.MinimumStockLevel
                FROM dbo.DrugBatch db
                INNER JOIN dbo.Drug d ON d.DrugId = db.DrugId
                INNER JOIN dbo.DrugCategory dc ON dc.DrugCategoryId = d.DrugCategoryId
                WHERE (@DrugId IS NULL OR db.DrugId = @DrugId)
                  AND (@DrugCategoryId IS NULL OR d.DrugCategoryId = @DrugCategoryId)
                  AND (@Status IS NULL OR db.Status = @Status)
                ORDER BY db.ExpiryDate ASC, d.DrugName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);

            var results = new List<StockBatchReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new StockBatchReportRow(
                    BatchId: reader.GetInt32(reader.GetOrdinal("DrugBatchId")),
                    DrugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
                    DrugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
                    DrugName: reader.GetString(reader.GetOrdinal("DrugName")),
                    GroupName: reader.GetString(reader.GetOrdinal("GroupName")),
                    ActiveIngredient: reader.GetString(reader.GetOrdinal("ActiveIngredient")),
                    Unit: reader.GetString(reader.GetOrdinal("Unit")),
                    BatchNumber: reader.GetString(reader.GetOrdinal("BatchNumber")),
                    ManufactureDate: reader.GetDateTime(reader.GetOrdinal("ManufactureDate")),
                    ExpiryDate: reader.GetDateTime(reader.GetOrdinal("ExpiryDate")),
                    InitialQuantity: reader.GetInt32(reader.GetOrdinal("InitialQuantity")),
                    QuantityOnHand: reader.GetInt32(reader.GetOrdinal("QuantityOnHand")),
                    HistoricalCostPrice: reader.GetDecimal(reader.GetOrdinal("HistoricalCostPrice")),
                    ListPrice: reader.GetDecimal(reader.GetOrdinal("ListPrice")),
                    Status: (BatchStatus)reader.GetByte(reader.GetOrdinal("Status")),
                    MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("MinimumStockLevel"))));
            }

            return (IReadOnlyList<StockBatchReportRow>)results;
        });
    }

    public IReadOnlyList<BatchManagementRow> GetBatchManagementRows(
        string? keyword = null,
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
        bool onlyInStock = false,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT db.DrugBatchId, db.DrugId, d.DrugCode, d.DrugName, d.DrugCategoryId, dc.GroupName,
                       d.ActiveIngredient, d.Unit, db.ImportReceiptId, ir.ImportReceiptCode, ir.DocumentDate AS ImportDate,
                       s.SupplierCode, s.SupplierName, db.BatchNumber, db.ManufactureDate, db.ExpiryDate,
                       db.InitialQuantity, db.QuantityOnHand, db.HistoricalCostPrice, d.ListPrice,
                       db.Status, d.MinimumStockLevel
                FROM dbo.DrugBatch db
                INNER JOIN dbo.Drug d ON d.DrugId = db.DrugId
                INNER JOIN dbo.DrugCategory dc ON dc.DrugCategoryId = d.DrugCategoryId
                INNER JOIN dbo.ImportReceipt ir ON ir.ImportReceiptId = db.ImportReceiptId
                INNER JOIN dbo.Supplier s ON s.SupplierId = ir.SupplierId
                WHERE (@Keyword IS NULL
                       OR db.BatchNumber LIKE N'%' + @Keyword + N'%'
                       OR d.DrugCode LIKE N'%' + @Keyword + N'%'
                       OR d.DrugName LIKE N'%' + @Keyword + N'%'
                       OR d.ActiveIngredient LIKE N'%' + @Keyword + N'%'
                       OR ir.ImportReceiptCode LIKE N'%' + @Keyword + N'%'
                       OR s.SupplierCode LIKE N'%' + @Keyword + N'%'
                       OR s.SupplierName LIKE N'%' + @Keyword + N'%')
                  AND (@DrugId IS NULL OR db.DrugId = @DrugId)
                  AND (@DrugCategoryId IS NULL OR d.DrugCategoryId = @DrugCategoryId)
                  AND (@Status IS NULL OR db.Status = @Status)
                  AND (@OnlyInStock = 0 OR db.QuantityOnHand > 0)
                ORDER BY db.ExpiryDate ASC, d.DrugName ASC, db.DrugBatchId ASC;
                """;

            string? trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, trimmedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyInStock", SqlDbType.Bit, onlyInStock ? 1 : 0);

            var results = new List<BatchManagementRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new BatchManagementRow(
                    BatchId: reader.GetInt32(reader.GetOrdinal("DrugBatchId")),
                    DrugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
                    DrugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
                    DrugName: reader.GetString(reader.GetOrdinal("DrugName")),
                    DrugGroupId: reader.GetInt32(reader.GetOrdinal("DrugCategoryId")),
                    GroupName: reader.GetString(reader.GetOrdinal("GroupName")),
                    ActiveIngredient: reader.GetString(reader.GetOrdinal("ActiveIngredient")),
                    Unit: reader.GetString(reader.GetOrdinal("Unit")),
                    ImportReceiptId: reader.GetInt32(reader.GetOrdinal("ImportReceiptId")),
                    ImportReceiptCode: reader.GetString(reader.GetOrdinal("ImportReceiptCode")),
                    ImportDate: reader.GetDateTime(reader.GetOrdinal("ImportDate")),
                    SupplierCode: reader.GetString(reader.GetOrdinal("SupplierCode")),
                    SupplierName: reader.GetString(reader.GetOrdinal("SupplierName")),
                    BatchNumber: reader.GetString(reader.GetOrdinal("BatchNumber")),
                    ManufactureDate: reader.GetDateTime(reader.GetOrdinal("ManufactureDate")),
                    ExpiryDate: reader.GetDateTime(reader.GetOrdinal("ExpiryDate")),
                    InitialQuantity: reader.GetInt32(reader.GetOrdinal("InitialQuantity")),
                    QuantityOnHand: reader.GetInt32(reader.GetOrdinal("QuantityOnHand")),
                    HistoricalCostPrice: reader.GetDecimal(reader.GetOrdinal("HistoricalCostPrice")),
                    ListPrice: reader.GetDecimal(reader.GetOrdinal("ListPrice")),
                    Status: (BatchStatus)reader.GetByte(reader.GetOrdinal("Status")),
                    MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("MinimumStockLevel"))));
            }

            return (IReadOnlyList<BatchManagementRow>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugBatchId, DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate,
                       InitialQuantity, QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt
                FROM dbo.DrugBatch
                WHERE Status = 1
                  AND ExpiryDate <= @ReferenceDate
                ORDER BY ExpiryDate ASC, DrugBatchId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ReferenceDate", SqlDbType.Date, referenceDate.Date);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public int GetTotalAvailableStock(int drugId, DateTime asOfDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT COALESCE(SUM(QuantityOnHand), 0)
                FROM dbo.DrugBatch
                WHERE DrugId = @DrugId
                  AND Status = 1
                  AND ExpiryDate > @AsOfDate
                  AND QuantityOnHand > 0;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, asOfDate.Date);
            return (int)cmd.ExecuteScalar()!;
        });
    }

    public int Add(DrugBatch batch, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.DrugBatch
                    (DrugId, ImportReceiptId, BatchNumber, ManufactureDate, ExpiryDate, InitialQuantity,
                     QuantityOnHand, HistoricalCostPrice, Status, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.DrugBatchId
                VALUES
                    (@DrugId, @ImportReceiptId, @BatchNumber, @ManufactureDate, @ExpiryDate, @InitialQuantity,
                     @QuantityOnHand, @HistoricalCostPrice, @Status, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, batch.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, batch.ImportReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@BatchNumber", SqlDbType.NVarChar, batch.BatchNumber);
            SqlRepositoryHelper.AddParam(cmd, "@ManufactureDate", SqlDbType.Date, batch.ManufactureDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@ExpiryDate", SqlDbType.Date, batch.ExpiryDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@InitialQuantity", SqlDbType.Int, batch.InitialQuantity);
            SqlRepositoryHelper.AddParam(cmd, "@QuantityOnHand", SqlDbType.Int, batch.QuantityOnHand);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@HistoricalCostPrice", batch.HistoricalCostPrice);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)batch.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, batch.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, batch.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            batch.SetId(newId);
            return newId;
        });
    }

    public void Update(DrugBatch batch, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.DrugBatch
                SET QuantityOnHand = @QuantityOnHand,
                    Status = @Status,
                    UpdatedAt = @UpdatedAt
                WHERE DrugBatchId = @DrugBatchId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugBatchId", SqlDbType.Int, batch.Id);
            SqlRepositoryHelper.AddParam(cmd, "@QuantityOnHand", SqlDbType.Int, batch.QuantityOnHand);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)batch.Status);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, batch.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public void DeleteByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = "DELETE FROM dbo.DrugBatch WHERE ImportReceiptId = @ImportReceiptId;";
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, importReceiptId);
            cmd.ExecuteNonQuery();
        });
    }

    private static DrugBatch MapBatch(SqlDataReader reader)
    {
        return new DrugBatch(
            drugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            importReceiptId: reader.GetInt32(reader.GetOrdinal("ImportReceiptId")),
            batchNumber: reader.GetString(reader.GetOrdinal("BatchNumber")),
            manufactureDate: reader.GetDateTime(reader.GetOrdinal("ManufactureDate")),
            expiryDate: reader.GetDateTime(reader.GetOrdinal("ExpiryDate")),
            initialQuantity: reader.GetInt32(reader.GetOrdinal("InitialQuantity")),
            quantityOnHand: reader.GetInt32(reader.GetOrdinal("QuantityOnHand")),
            historicalCostPrice: reader.GetDecimal(reader.GetOrdinal("HistoricalCostPrice")),
            status: (BatchStatus)reader.GetByte(reader.GetOrdinal("Status")),
            id: reader.GetInt32(reader.GetOrdinal("DrugBatchId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
