using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho StockAdjustmentReceipt &amp; StockAdjustmentItem (0 N+1 query).
/// </summary>
public sealed class SqlStockAdjustmentRepository : IStockAdjustmentRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlStockAdjustmentRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public StockAdjustmentReceipt? GetById(int id, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT StockAdjustmentReceiptId, AdjustmentCode, DocumentDate, CreatedByUserId,
                       Reason, Status, Notes, CreatedAt, UpdatedAt
                FROM dbo.StockAdjustmentReceipt
                WHERE StockAdjustmentReceiptId = @StockAdjustmentReceiptId;
                """;

            StockAdjustmentReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@StockAdjustmentReceiptId", SqlDbType.Int, id);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForReceipt(conn, tx, doc);
            return doc;
        });
    }

    public StockAdjustmentReceipt? GetByCode(string adjustmentCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(adjustmentCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT StockAdjustmentReceiptId, AdjustmentCode, DocumentDate, CreatedByUserId,
                       Reason, Status, Notes, CreatedAt, UpdatedAt
                FROM dbo.StockAdjustmentReceipt
                WHERE AdjustmentCode = @AdjustmentCode;
                """;

            StockAdjustmentReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@AdjustmentCode", SqlDbType.NVarChar, adjustmentCode.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForReceipt(conn, tx, doc);
            return doc;
        });
    }

    public IReadOnlyList<StockAdjustmentReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT StockAdjustmentReceiptId, AdjustmentCode, DocumentDate, CreatedByUserId,
                       Reason, Status, Notes, CreatedAt, UpdatedAt
                FROM dbo.StockAdjustmentReceipt
                WHERE (@FromDate IS NULL OR DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY DocumentDate DESC, StockAdjustmentReceiptId DESC;
                """;

            var docsById = new Dictionary<int, StockAdjustmentReceipt>();
            var ordered = new List<StockAdjustmentReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, status);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    StockAdjustmentReceipt doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<StockAdjustmentReceipt>)ordered;
            }

            const string linesSql = """
                SELECT item.StockAdjustmentItemId, item.StockAdjustmentReceiptId, item.DrugId, item.DrugBatchId,
                       item.SystemQuantity, item.ActualQuantity, item.QuantityDelta, item.UnitCostPrice,
                       d.DrugCode, d.DrugName, db.BatchNumber, db.ExpiryDate
                FROM dbo.StockAdjustmentItem item
                INNER JOIN dbo.StockAdjustmentReceipt sar ON sar.StockAdjustmentReceiptId = item.StockAdjustmentReceiptId
                INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
                INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = item.DrugBatchId
                WHERE (@FromDate IS NULL OR sar.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR sar.DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR sar.Status = @Status)
                ORDER BY item.StockAdjustmentItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    StockAdjustmentItem line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.StockAdjustmentReceiptId, out StockAdjustmentReceipt? parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<StockAdjustmentReceipt>)ordered;
        });
    }

    public int Add(StockAdjustmentReceipt receipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.StockAdjustmentReceipt
                    (AdjustmentCode, DocumentDate, CreatedByUserId, Reason, Status, Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.StockAdjustmentReceiptId
                VALUES
                    (@AdjustmentCode, @DocumentDate, @CreatedByUserId, @Reason, @Status, @Notes, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@AdjustmentCode", SqlDbType.NVarChar, receipt.AdjustmentCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, receipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, receipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@Reason", SqlDbType.NVarChar, receipt.Reason);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)receipt.Status);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, receipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, receipt.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, receipt.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                receipt.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, receipt.Items);
            return newId;
        });
    }

    private void LoadLinesForReceipt(SqlConnection conn, SqlTransaction? tx, StockAdjustmentReceipt doc)
    {
        const string linesSql = """
            SELECT item.StockAdjustmentItemId, item.StockAdjustmentReceiptId, item.DrugId, item.DrugBatchId,
                   item.SystemQuantity, item.ActualQuantity, item.QuantityDelta, item.UnitCostPrice,
                   d.DrugCode, d.DrugName, db.BatchNumber, db.ExpiryDate
            FROM dbo.StockAdjustmentItem item
            INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
            INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = item.DrugBatchId
            WHERE item.StockAdjustmentReceiptId = @StockAdjustmentReceiptId
            ORDER BY item.StockAdjustmentItemId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@StockAdjustmentReceiptId", SqlDbType.Int, doc.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            doc.AddRehydratedLineItem(MapLine(lineReader));
        }
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int receiptId,
        IReadOnlyList<StockAdjustmentItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.StockAdjustmentItem
                (StockAdjustmentReceiptId, DrugId, DrugBatchId, SystemQuantity, ActualQuantity, QuantityDelta, UnitCostPrice)
            OUTPUT INSERTED.StockAdjustmentItemId
            VALUES
                (@StockAdjustmentReceiptId, @DrugId, @DrugBatchId, @SystemQuantity, @ActualQuantity, @QuantityDelta, @UnitCostPrice);
            """;

        foreach (StockAdjustmentItem line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@StockAdjustmentReceiptId", SqlDbType.Int, receiptId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugBatchId", SqlDbType.Int, line.DrugBatchId);
            SqlRepositoryHelper.AddParam(cmd, "@SystemQuantity", SqlDbType.Int, line.SystemQuantity);
            SqlRepositoryHelper.AddParam(cmd, "@ActualQuantity", SqlDbType.Int, line.ActualQuantity);
            SqlRepositoryHelper.AddParam(cmd, "@QuantityDelta", SqlDbType.Int, line.QuantityDelta);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@UnitCostPrice", line.UnitCostPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignStockAdjustmentReceiptId(receiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static StockAdjustmentReceipt MapHeader(SqlDataReader r)
    {
        int notesIdx = r.GetOrdinal("Notes");
        int updatedAtIdx = r.GetOrdinal("UpdatedAt");

        return new StockAdjustmentReceipt(
            adjustmentCode: r.GetString(r.GetOrdinal("AdjustmentCode")),
            documentDate: r.GetDateTime(r.GetOrdinal("DocumentDate")),
            createdByUserId: r.GetInt32(r.GetOrdinal("CreatedByUserId")),
            reason: r.GetString(r.GetOrdinal("Reason")),
            status: (DocumentStatus)r.GetByte(r.GetOrdinal("Status")),
            notes: r.IsDBNull(notesIdx) ? null : r.GetString(notesIdx),
            id: r.GetInt32(r.GetOrdinal("StockAdjustmentReceiptId")),
            createdAt: r.GetDateTime(r.GetOrdinal("CreatedAt")),
            updatedAt: r.IsDBNull(updatedAtIdx) ? null : r.GetDateTime(updatedAtIdx));
    }

    private static StockAdjustmentItem MapLine(SqlDataReader r)
    {
        int drugCodeIdx = r.GetOrdinal("DrugCode");
        int drugNameIdx = r.GetOrdinal("DrugName");
        int batchNumberIdx = r.GetOrdinal("BatchNumber");
        int expiryDateIdx = r.GetOrdinal("ExpiryDate");

        return new StockAdjustmentItem(
            drugId: r.GetInt32(r.GetOrdinal("DrugId")),
            drugBatchId: r.GetInt32(r.GetOrdinal("DrugBatchId")),
            systemQuantity: r.GetInt32(r.GetOrdinal("SystemQuantity")),
            actualQuantity: r.GetInt32(r.GetOrdinal("ActualQuantity")),
            unitCostPrice: r.GetDecimal(r.GetOrdinal("UnitCostPrice")),
            stockAdjustmentReceiptId: r.GetInt32(r.GetOrdinal("StockAdjustmentReceiptId")),
            id: r.GetInt32(r.GetOrdinal("StockAdjustmentItemId")),
            drugCode: r.IsDBNull(drugCodeIdx) ? null : r.GetString(drugCodeIdx),
            drugName: r.IsDBNull(drugNameIdx) ? null : r.GetString(drugNameIdx),
            batchNumber: r.IsDBNull(batchNumberIdx) ? null : r.GetString(batchNumberIdx),
            expiryDate: r.IsDBNull(expiryDateIdx) ? null : r.GetDateTime(expiryDateIdx));
    }
}
