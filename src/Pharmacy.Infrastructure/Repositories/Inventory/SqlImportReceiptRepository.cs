using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho ImportReceipt &amp; ImportReceiptItem (0 N+1 query).
/// </summary>
public sealed class SqlImportReceiptRepository : IImportReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlImportReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public ImportReceipt? GetById(int importReceiptId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT ImportReceiptId, ImportReceiptCode, DocumentDate, SupplierId, PurchaseOrderId, CreatedByUserId,
                       Status, TotalImportAmount, DiscountAmount, VatPercent, VatAmount, PaidAmount,
                       Notes, CreatedAt, UpdatedAt
                FROM dbo.ImportReceipt
                WHERE ImportReceiptId = @ImportReceiptId;
                """;

            ImportReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, importReceiptId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            const string linesSql = """
                SELECT ImportReceiptItemId, ImportReceiptId, DrugId, BatchNumber, ManufactureDate, ExpiryDate, Quantity, UnitImportPrice
                FROM dbo.ImportReceiptItem
                WHERE ImportReceiptId = @ImportReceiptId
                ORDER BY ImportReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(lineCmd, "@ImportReceiptId", SqlDbType.Int, importReceiptId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<ImportReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT ImportReceiptId, ImportReceiptCode, DocumentDate, SupplierId, PurchaseOrderId, CreatedByUserId,
                       Status, TotalImportAmount, DiscountAmount, VatPercent, VatAmount, PaidAmount,
                       Notes, CreatedAt, UpdatedAt
                FROM dbo.ImportReceipt
                WHERE (@FromDate IS NULL OR DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR DocumentDate <= @ToDate)
                  AND (@SupplierId IS NULL OR SupplierId = @SupplierId)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY DocumentDate DESC, ImportReceiptId DESC;
                """;

            var docsById = new Dictionary<int, ImportReceipt>();
            var ordered = new List<ImportReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, supplierId, status);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<ImportReceipt>)ordered;
            }

            const string linesSql = """
                SELECT item.ImportReceiptItemId, item.ImportReceiptId, item.DrugId, item.BatchNumber,
                       item.ManufactureDate, item.ExpiryDate, item.Quantity, item.UnitImportPrice
                FROM dbo.ImportReceiptItem item
                INNER JOIN dbo.ImportReceipt ir ON ir.ImportReceiptId = item.ImportReceiptId
                WHERE (@FromDate IS NULL OR ir.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR ir.DocumentDate <= @ToDate)
                  AND (@SupplierId IS NULL OR ir.SupplierId = @SupplierId)
                  AND (@Status IS NULL OR ir.Status = @Status)
                ORDER BY item.ImportReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, supplierId, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.ImportReceiptId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<ImportReceipt>)ordered;
        });
    }

    public int Add(ImportReceipt importReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(importReceipt);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.ImportReceipt
                    (ImportReceiptCode, DocumentDate, SupplierId, PurchaseOrderId, CreatedByUserId, Status, TotalImportAmount,
                     DiscountAmount, VatPercent, VatAmount, PaidAmount, Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.ImportReceiptId
                VALUES
                    (@ImportReceiptCode, @DocumentDate, @SupplierId, @PurchaseOrderId, @CreatedByUserId, @Status, @TotalImportAmount,
                     @DiscountAmount, @VatPercent, @VatAmount, @PaidAmount, @Notes, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptCode", SqlDbType.NVarChar, importReceipt.ImportReceiptCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, importReceipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, importReceipt.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@PurchaseOrderId", SqlDbType.Int, importReceipt.PurchaseOrderId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, importReceipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)importReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalImportAmount", importReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddDecimalParam(cmd, "@DiscountAmount", importReceipt.DiscountAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@VatPercent", importReceipt.VatPercent);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@VatAmount", importReceipt.VatAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@PaidAmount", importReceipt.PaidAmount);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, importReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, importReceipt.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, importReceipt.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                importReceipt.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, importReceipt.Items);
            return newId;
        });
    }

    public void Update(ImportReceipt importReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(importReceipt);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.ImportReceipt
                SET SupplierId = @SupplierId,
                    PurchaseOrderId = @PurchaseOrderId,
                    Status = @Status,
                    TotalImportAmount = @TotalImportAmount,
                    DiscountAmount = @DiscountAmount,
                    VatPercent = @VatPercent,
                    VatAmount = @VatAmount,
                    PaidAmount = @PaidAmount,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE ImportReceiptId = @ImportReceiptId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, importReceipt.Id);
                SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, importReceipt.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@PurchaseOrderId", SqlDbType.Int, importReceipt.PurchaseOrderId);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)importReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalImportAmount", importReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddDecimalParam(cmd, "@DiscountAmount", importReceipt.DiscountAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@VatPercent", importReceipt.VatPercent);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@VatAmount", importReceipt.VatAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@PaidAmount", importReceipt.PaidAmount);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, importReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, importReceipt.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (importReceipt.Status == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ImportReceiptItem WHERE ImportReceiptId = @ImportReceiptId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@ImportReceiptId", SqlDbType.Int, importReceipt.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, importReceipt.Id, importReceipt.Items);
            }
        });
    }

    public IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT ir.ImportReceiptId, ir.ImportReceiptCode, ir.DocumentDate,
                       s.SupplierId, s.SupplierCode, s.SupplierName, s.CurrentDebt,
                       ir.Status, ir.TotalImportAmount,
                       COUNT(item.ImportReceiptItemId) AS LineCount
                FROM dbo.ImportReceipt ir
                INNER JOIN dbo.Supplier s ON s.SupplierId = ir.SupplierId
                LEFT JOIN dbo.ImportReceiptItem item ON item.ImportReceiptId = ir.ImportReceiptId
                WHERE ir.DocumentDate >= @FromDate
                  AND ir.DocumentDate <= @ToDate
                  AND (@SupplierId IS NULL OR ir.SupplierId = @SupplierId)
                GROUP BY ir.ImportReceiptId, ir.ImportReceiptCode, ir.DocumentDate,
                         s.SupplierId, s.SupplierCode, s.SupplierName, s.CurrentDebt,
                         ir.Status, ir.TotalImportAmount
                ORDER BY ir.DocumentDate DESC, ir.ImportReceiptId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);

            var results = new List<SupplierProcurementReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new SupplierProcurementReportRow(
                    ImportReceiptId: reader.GetInt32(reader.GetOrdinal("ImportReceiptId")),
                    ImportReceiptCode: reader.GetString(reader.GetOrdinal("ImportReceiptCode")),
                    DocumentDate: reader.GetDateTime(reader.GetOrdinal("DocumentDate")),
                    SupplierId: reader.GetInt32(reader.GetOrdinal("SupplierId")),
                    SupplierCode: reader.GetString(reader.GetOrdinal("SupplierCode")),
                    SupplierName: reader.GetString(reader.GetOrdinal("SupplierName")),
                    CurrentDebt: reader.GetDecimal(reader.GetOrdinal("CurrentDebt")),
                    Status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("Status")),
                    TotalImportAmount: reader.GetDecimal(reader.GetOrdinal("TotalImportAmount")),
                    LineCount: reader.GetInt32(reader.GetOrdinal("LineCount"))));
            }

            return (IReadOnlyList<SupplierProcurementReportRow>)results;
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int importReceiptId,
        IReadOnlyList<ImportReceiptItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.ImportReceiptItem
                (ImportReceiptId, DrugId, BatchNumber, ManufactureDate, ExpiryDate, Quantity, UnitImportPrice)
            OUTPUT INSERTED.ImportReceiptItemId
            VALUES
                (@ImportReceiptId, @DrugId, @BatchNumber, @ManufactureDate, @ExpiryDate, @Quantity, @UnitImportPrice);
            """;

        foreach (var line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ImportReceiptId", SqlDbType.Int, importReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@BatchNumber", SqlDbType.NVarChar, line.BatchNumber);
            SqlRepositoryHelper.AddParam(cmd, "@ManufactureDate", SqlDbType.Date, line.ManufactureDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@ExpiryDate", SqlDbType.Date, line.ExpiryDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@Quantity", SqlDbType.Int, line.Quantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@UnitImportPrice", line.UnitImportPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignImportReceiptId(importReceiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? supplierId,
        DocumentStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static ImportReceipt MapHeader(SqlDataReader reader)
    {
        return new ImportReceipt(
            importReceiptCode: reader.GetString(reader.GetOrdinal("ImportReceiptCode")),
            documentDate: reader.GetDateTime(reader.GetOrdinal("DocumentDate")),
            supplierId: reader.GetInt32(reader.GetOrdinal("SupplierId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("CreatedByUserId")),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("Status")),
            notes: reader.IsDBNull(reader.GetOrdinal("Notes")) ? null : reader.GetString(reader.GetOrdinal("Notes")),
            id: reader.GetInt32(reader.GetOrdinal("ImportReceiptId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
            discountAmount: reader.GetDecimal(reader.GetOrdinal("DiscountAmount")),
            vatPercent: reader.GetDecimal(reader.GetOrdinal("VatPercent")),
            vatAmount: reader.GetDecimal(reader.GetOrdinal("VatAmount")),
            paidAmount: reader.GetDecimal(reader.GetOrdinal("PaidAmount")),
            purchaseOrderId: reader.IsDBNull(reader.GetOrdinal("PurchaseOrderId")) ? null : reader.GetInt32(reader.GetOrdinal("PurchaseOrderId")));
    }

    private static ImportReceiptItem MapLine(SqlDataReader reader)
    {
        return new ImportReceiptItem(
            drugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            batchNumber: reader.GetString(reader.GetOrdinal("BatchNumber")),
            manufactureDate: reader.GetDateTime(reader.GetOrdinal("ManufactureDate")),
            expiryDate: reader.GetDateTime(reader.GetOrdinal("ExpiryDate")),
            quantity: reader.GetInt32(reader.GetOrdinal("Quantity")),
            unitImportPrice: reader.GetDecimal(reader.GetOrdinal("UnitImportPrice")),
            importReceiptId: reader.GetInt32(reader.GetOrdinal("ImportReceiptId")),
            id: reader.GetInt32(reader.GetOrdinal("ImportReceiptItemId")));
    }
}
