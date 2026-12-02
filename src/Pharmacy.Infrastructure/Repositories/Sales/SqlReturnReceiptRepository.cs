using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho bảng dbo.ReturnReceipt &amp; dbo.ReturnReceiptItem (BFD 4.3, BR15).
/// </summary>
public sealed class SqlReturnReceiptRepository : IReturnReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlReturnReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public ReturnReceipt? GetById(int returnDocumentId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT ReturnReceiptId, ReturnDocumentCode, OriginalInvoiceId, CustomerId, CreatedByUserId, DocumentDate,
                       TransactionType, Reason, TotalRefundAmount, Status, Notes, CreatedAt, UpdatedAt, ShiftId
                FROM dbo.ReturnReceipt
                WHERE ReturnReceiptId = @ReturnReceiptId;
                """;

            ReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ReturnReceiptId", SqlDbType.Int, returnDocumentId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, doc);
            return doc;
        });
    }

    public ReturnReceipt? GetByCode(string returnDocumentCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT ReturnReceiptId, ReturnDocumentCode, OriginalInvoiceId, CustomerId, CreatedByUserId, DocumentDate,
                       TransactionType, Reason, TotalRefundAmount, Status, Notes, CreatedAt, UpdatedAt, ShiftId
                FROM dbo.ReturnReceipt
                WHERE ReturnDocumentCode = @ReturnDocumentCode;
                """;

            ReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ReturnDocumentCode", SqlDbType.NVarChar, returnDocumentCode.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, doc);
            return doc;
        });
    }

    public IReadOnlyList<ReturnReceipt> GetByOriginalInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null)
    {
        return Search(originalInvoiceId: originalInvoiceId, uow: uow);
    }

    public IReadOnlyDictionary<int, int> GetReturnedQuantitiesByInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT item.DrugBatchId, SUM(item.ReturnedQuantity) AS TotalReturnedQuantity
                FROM dbo.ReturnReceiptItem item
                INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = item.ReturnReceiptId
                WHERE rr.OriginalInvoiceId = @OriginalInvoiceId
                  AND rr.Status = 2
                GROUP BY item.DrugBatchId;
                """;

            var result = new Dictionary<int, int>();
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@OriginalInvoiceId", SqlDbType.Int, originalInvoiceId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result[reader.GetInt32(0)] = reader.GetInt32(1);
            }

            return (IReadOnlyDictionary<int, int>)result;
        });
    }

    public IReadOnlyList<ReturnReceipt> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? originalInvoiceId = null,
        ReturnExchangeType? transactionType = null,
        DocumentStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT rr.ReturnReceiptId, rr.ReturnDocumentCode, rr.OriginalInvoiceId, rr.CustomerId, rr.CreatedByUserId,
                       rr.DocumentDate, rr.TransactionType, rr.Reason, rr.TotalRefundAmount, rr.Status,
                       rr.Notes, rr.CreatedAt, rr.UpdatedAt, rr.ShiftId
                FROM dbo.ReturnReceipt rr
                INNER JOIN dbo.Invoice inv ON inv.InvoiceId = rr.OriginalInvoiceId
                LEFT JOIN dbo.Customer c ON c.CustomerId = rr.CustomerId
                WHERE (@FromDate IS NULL OR rr.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR rr.DocumentDate < @ToDateExclusive)
                  AND (@OriginalInvoiceId IS NULL OR rr.OriginalInvoiceId = @OriginalInvoiceId)
                  AND (@TransactionType IS NULL OR rr.TransactionType = @TransactionType)
                  AND (@Status IS NULL OR rr.Status = @Status)
                  AND (@Keyword IS NULL
                       OR rr.ReturnDocumentCode LIKE @KeywordPattern
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR rr.Reason LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern)
                ORDER BY rr.DocumentDate DESC, rr.ReturnReceiptId DESC;
                """;

            var docsById = new Dictionary<int, ReturnReceipt>();
            var ordered = new List<ReturnReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, originalInvoiceId, transactionType, status, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    ReturnReceipt doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<ReturnReceipt>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT item.ReturnReceiptItemId, item.ReturnReceiptId, item.DrugId, item.DrugBatchId,
                       item.ReturnedQuantity, item.HistoricalRefundUnitPrice, item.RestockToInventory
                FROM dbo.ReturnReceiptItem item
                INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = item.ReturnReceiptId
                INNER JOIN dbo.Invoice inv ON inv.InvoiceId = rr.OriginalInvoiceId
                LEFT JOIN dbo.Customer c ON c.CustomerId = rr.CustomerId
                WHERE (@FromDate IS NULL OR rr.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR rr.DocumentDate < @ToDateExclusive)
                  AND (@OriginalInvoiceId IS NULL OR rr.OriginalInvoiceId = @OriginalInvoiceId)
                  AND (@TransactionType IS NULL OR rr.TransactionType = @TransactionType)
                  AND (@Status IS NULL OR rr.Status = @Status)
                  AND (@Keyword IS NULL
                       OR rr.ReturnDocumentCode LIKE @KeywordPattern
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR rr.Reason LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern)
                ORDER BY item.ReturnReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, originalInvoiceId, transactionType, status, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    ReturnReceiptItem line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.ReturnDocumentId, out ReturnReceipt? owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<ReturnReceipt>)ordered.AsReadOnly();
        });
    }

    public int Insert(ReturnReceipt returnDoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(returnDoc);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.ReturnReceipt
                    (ReturnDocumentCode, OriginalInvoiceId, CustomerId, CreatedByUserId, DocumentDate,
                     TransactionType, Reason, TotalRefundAmount, Status, Notes, CreatedAt, UpdatedAt, ShiftId)
                VALUES
                    (@ReturnDocumentCode, @OriginalInvoiceId, @CustomerId, @CreatedByUserId, @DocumentDate,
                     @TransactionType, @Reason, @TotalRefundAmount, @Status, @Notes, @CreatedAt, @UpdatedAt, @ShiftId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@ReturnDocumentCode", SqlDbType.NVarChar, returnDoc.ReturnDocumentCode);
                SqlRepositoryHelper.AddParam(cmd, "@OriginalInvoiceId", SqlDbType.Int, returnDoc.OriginalInvoiceId);
                SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, returnDoc.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, returnDoc.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, returnDoc.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@TransactionType", SqlDbType.TinyInt, (byte)returnDoc.TransactionType);
                SqlRepositoryHelper.AddParam(cmd, "@Reason", SqlDbType.NVarChar, returnDoc.Reason);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalRefundAmount", returnDoc.TotalRefundAmount);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)returnDoc.Status);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, returnDoc.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, returnDoc.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, returnDoc.UpdatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@ShiftId", SqlDbType.Int, returnDoc.ShiftId);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            returnDoc.SetId(newId);

            const string lineSql = """
                INSERT INTO dbo.ReturnReceiptItem
                    (ReturnReceiptId, DrugId, DrugBatchId, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory)
                VALUES
                    (@ReturnReceiptId, @DrugId, @DrugBatchId, @ReturnedQuantity, @HistoricalRefundUnitPrice, @RestockToInventory);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (ReturnReceiptItem line in returnDoc.Items)
            {
                line.AttachToReturn(newId);
                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@ReturnReceiptId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@DrugId", SqlDbType.Int, line.DrugId);
                SqlRepositoryHelper.AddParam(lineCmd, "@DrugBatchId", SqlDbType.Int, line.BatchId);
                SqlRepositoryHelper.AddParam(lineCmd, "@ReturnedQuantity", SqlDbType.Int, line.ReturnedQuantity);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@HistoricalRefundUnitPrice", line.HistoricalRefundUnitPrice);
                SqlRepositoryHelper.AddParam(lineCmd, "@RestockToInventory", SqlDbType.Bit, line.RestockToInventory);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                line.SetId(lineId);
            }

            return newId;
        });
    }

    public void UpdateStatus(ReturnReceipt returnDoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(returnDoc);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.ReturnReceipt
                SET Status    = @Status,
                    Notes     = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE ReturnReceiptId = @ReturnReceiptId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ReturnReceiptId", SqlDbType.Int, returnDoc.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)returnDoc.Status);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, returnDoc.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, returnDoc.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, ReturnReceipt doc)
    {
        const string sql = """
            SELECT ReturnReceiptItemId, ReturnReceiptId, DrugId, DrugBatchId, ReturnedQuantity, HistoricalRefundUnitPrice, RestockToInventory
            FROM dbo.ReturnReceiptItem
            WHERE ReturnReceiptId = @ReturnReceiptId
            ORDER BY ReturnReceiptItemId ASC;
            """;

        using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(cmd, "@ReturnReceiptId", SqlDbType.Int, doc.Id);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            doc.LoadExistingLineItem(MapLine(reader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? originalInvoiceId,
        ReturnExchangeType? transactionType,
        DocumentStatus? status,
        string? keyword)
    {
        DateTime? toExclusive = toDate?.Date.AddDays(1);
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toExclusive);
        SqlRepositoryHelper.AddParam(cmd, "@OriginalInvoiceId", SqlDbType.Int, originalInvoiceId);
        SqlRepositoryHelper.AddParam(cmd, "@TransactionType", SqlDbType.TinyInt, transactionType.HasValue ? (byte)transactionType.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static ReturnReceipt MapHeader(SqlDataReader reader)
    {
        return new ReturnReceipt(
            returnDocumentCode: reader.GetString(1),
            originalInvoiceId: reader.GetInt32(2),
            documentDate: reader.GetDateTime(5),
            createdByUserId: reader.GetInt32(4),
            transactionType: (ReturnExchangeType)reader.GetByte(6),
            reason: reader.GetString(7),
            customerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            totalRefundAmount: reader.GetDecimal(8),
            status: (DocumentStatus)reader.GetByte(9),
            notes: reader.IsDBNull(10) ? null : reader.GetString(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            shiftId: reader.IsDBNull(13) ? null : reader.GetInt32(13));
    }

    private static ReturnReceiptItem MapLine(SqlDataReader reader)
    {
        return new ReturnReceiptItem(
            drugId: reader.GetInt32(2),
            batchId: reader.GetInt32(3),
            returnedQuantity: reader.GetInt32(4),
            historicalRefundUnitPrice: reader.GetDecimal(5),
            restockToInventory: reader.GetBoolean(6),
            returnDocumentId: reader.GetInt32(1),
            id: reader.GetInt32(0));
    }
}
