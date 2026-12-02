using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho SupplierReturnReceipt &amp; SupplierReturnReceiptItem (0 N+1 query).
/// </summary>
public sealed class SqlSupplierReturnRepository : ISupplierReturnRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlSupplierReturnRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public SupplierReturnReceipt? GetById(int id, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT SupplierReturnReceiptId, ReturnCode, DocumentDate, SupplierId, CreatedByUserId,
                       Status, TotalReturnAmount, Reason, CancelledByUserId, CancelledAt,
                       Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierReturnReceipt
                WHERE SupplierReturnReceiptId = @SupplierReturnReceiptId;
                """;

            SupplierReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@SupplierReturnReceiptId", SqlDbType.Int, id);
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

    public SupplierReturnReceipt? GetByCode(string returnCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(returnCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT SupplierReturnReceiptId, ReturnCode, DocumentDate, SupplierId, CreatedByUserId,
                       Status, TotalReturnAmount, Reason, CancelledByUserId, CancelledAt,
                       Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierReturnReceipt
                WHERE ReturnCode = @ReturnCode;
                """;

            SupplierReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ReturnCode", SqlDbType.NVarChar, returnCode.Trim());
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

    public IReadOnlyList<SupplierReturnReceipt> Search(
        int? supplierId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT SupplierReturnReceiptId, ReturnCode, DocumentDate, SupplierId, CreatedByUserId,
                       Status, TotalReturnAmount, Reason, CancelledByUserId, CancelledAt,
                       Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierReturnReceipt
                WHERE (@SupplierId IS NULL OR SupplierId = @SupplierId)
                  AND (@FromDate IS NULL OR DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY DocumentDate DESC, SupplierReturnReceiptId DESC;
                """;

            var docsById = new Dictionary<int, SupplierReturnReceipt>();
            var ordered = new List<SupplierReturnReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, supplierId, fromDate, toDate, status);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    SupplierReturnReceipt doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<SupplierReturnReceipt>)ordered;
            }

            const string linesSql = """
                SELECT item.SupplierReturnReceiptItemId, item.SupplierReturnReceiptId, item.DrugId, item.DrugBatchId,
                       item.Quantity, item.UnitReturnPrice,
                       d.DrugCode, d.DrugName, db.BatchNumber, db.ExpiryDate
                FROM dbo.SupplierReturnReceiptItem item
                INNER JOIN dbo.SupplierReturnReceipt sr ON sr.SupplierReturnReceiptId = item.SupplierReturnReceiptId
                INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
                INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = item.DrugBatchId
                WHERE (@SupplierId IS NULL OR sr.SupplierId = @SupplierId)
                  AND (@FromDate IS NULL OR sr.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR sr.DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR sr.Status = @Status)
                ORDER BY item.SupplierReturnReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, supplierId, fromDate, toDate, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    SupplierReturnReceiptItem line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.SupplierReturnReceiptId, out SupplierReturnReceipt? parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<SupplierReturnReceipt>)ordered;
        });
    }

    public int Insert(SupplierReturnReceipt receipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.SupplierReturnReceipt
                    (ReturnCode, DocumentDate, SupplierId, CreatedByUserId, Status, TotalReturnAmount,
                     Reason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.SupplierReturnReceiptId
                VALUES
                    (@ReturnCode, @DocumentDate, @SupplierId, @CreatedByUserId, @Status, @TotalReturnAmount,
                     @Reason, @CancelledByUserId, @CancelledAt, @Notes, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ReturnCode", SqlDbType.NVarChar, receipt.ReturnCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, receipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, receipt.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, receipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)receipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalReturnAmount", receipt.TotalReturnAmount);
                SqlRepositoryHelper.AddParam(cmd, "@Reason", SqlDbType.NVarChar, receipt.Reason);
                SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, receipt.CancelledByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, receipt.CancelledAt);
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

    public void Update(SupplierReturnReceipt receipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.SupplierReturnReceipt
                SET Status = @Status,
                    TotalReturnAmount = @TotalReturnAmount,
                    Reason = @Reason,
                    CancelledByUserId = @CancelledByUserId,
                    CancelledAt = @CancelledAt,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE SupplierReturnReceiptId = @SupplierReturnReceiptId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierReturnReceiptId", SqlDbType.Int, receipt.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)receipt.Status);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalReturnAmount", receipt.TotalReturnAmount);
            SqlRepositoryHelper.AddParam(cmd, "@Reason", SqlDbType.NVarChar, receipt.Reason);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, receipt.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, receipt.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, receipt.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, receipt.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForReceipt(SqlConnection conn, SqlTransaction? tx, SupplierReturnReceipt doc)
    {
        const string linesSql = """
            SELECT item.SupplierReturnReceiptItemId, item.SupplierReturnReceiptId, item.DrugId, item.DrugBatchId,
                   item.Quantity, item.UnitReturnPrice,
                   d.DrugCode, d.DrugName, db.BatchNumber, db.ExpiryDate
            FROM dbo.SupplierReturnReceiptItem item
            INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
            INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = item.DrugBatchId
            WHERE item.SupplierReturnReceiptId = @SupplierReturnReceiptId
            ORDER BY item.SupplierReturnReceiptItemId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@SupplierReturnReceiptId", SqlDbType.Int, doc.Id);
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
        IReadOnlyList<SupplierReturnReceiptItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.SupplierReturnReceiptItem
                (SupplierReturnReceiptId, DrugId, DrugBatchId, Quantity, UnitReturnPrice)
            OUTPUT INSERTED.SupplierReturnReceiptItemId
            VALUES
                (@SupplierReturnReceiptId, @DrugId, @DrugBatchId, @Quantity, @UnitReturnPrice);
            """;

        foreach (SupplierReturnReceiptItem line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierReturnReceiptId", SqlDbType.Int, receiptId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugBatchId", SqlDbType.Int, line.DrugBatchId);
            SqlRepositoryHelper.AddParam(cmd, "@Quantity", SqlDbType.Int, line.Quantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@UnitReturnPrice", line.UnitReturnPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignSupplierReturnReceiptId(receiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        int? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static SupplierReturnReceipt MapHeader(SqlDataReader r)
    {
        int cancelledByIdx = r.GetOrdinal("CancelledByUserId");
        int cancelledAtIdx = r.GetOrdinal("CancelledAt");
        int notesIdx = r.GetOrdinal("Notes");
        int updatedAtIdx = r.GetOrdinal("UpdatedAt");

        return new SupplierReturnReceipt(
            returnCode: r.GetString(r.GetOrdinal("ReturnCode")),
            documentDate: r.GetDateTime(r.GetOrdinal("DocumentDate")),
            supplierId: r.GetInt32(r.GetOrdinal("SupplierId")),
            createdByUserId: r.GetInt32(r.GetOrdinal("CreatedByUserId")),
            reason: r.GetString(r.GetOrdinal("Reason")),
            status: (DocumentStatus)r.GetByte(r.GetOrdinal("Status")),
            totalReturnAmount: r.GetDecimal(r.GetOrdinal("TotalReturnAmount")),
            cancelledByUserId: r.IsDBNull(cancelledByIdx) ? null : r.GetInt32(cancelledByIdx),
            cancelledAt: r.IsDBNull(cancelledAtIdx) ? null : r.GetDateTime(cancelledAtIdx),
            notes: r.IsDBNull(notesIdx) ? null : r.GetString(notesIdx),
            id: r.GetInt32(r.GetOrdinal("SupplierReturnReceiptId")),
            createdAt: r.GetDateTime(r.GetOrdinal("CreatedAt")),
            updatedAt: r.IsDBNull(updatedAtIdx) ? null : r.GetDateTime(updatedAtIdx));
    }

    private static SupplierReturnReceiptItem MapLine(SqlDataReader r)
    {
        int drugCodeIdx = r.GetOrdinal("DrugCode");
        int drugNameIdx = r.GetOrdinal("DrugName");
        int batchNumberIdx = r.GetOrdinal("BatchNumber");
        int expiryDateIdx = r.GetOrdinal("ExpiryDate");

        return new SupplierReturnReceiptItem(
            drugId: r.GetInt32(r.GetOrdinal("DrugId")),
            drugBatchId: r.GetInt32(r.GetOrdinal("DrugBatchId")),
            quantity: r.GetInt32(r.GetOrdinal("Quantity")),
            unitReturnPrice: r.GetDecimal(r.GetOrdinal("UnitReturnPrice")),
            supplierReturnReceiptId: r.GetInt32(r.GetOrdinal("SupplierReturnReceiptId")),
            id: r.GetInt32(r.GetOrdinal("SupplierReturnReceiptItemId")),
            drugCode: r.IsDBNull(drugCodeIdx) ? null : r.GetString(drugCodeIdx),
            drugName: r.IsDBNull(drugNameIdx) ? null : r.GetString(drugNameIdx),
            batchNumber: r.IsDBNull(batchNumberIdx) ? null : r.GetString(batchNumberIdx),
            expiryDate: r.IsDBNull(expiryDateIdx) ? null : r.GetDateTime(expiryDateIdx));
    }
}
