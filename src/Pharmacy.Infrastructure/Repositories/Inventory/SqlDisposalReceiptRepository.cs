using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho DisposalReceipt &amp; DisposalReceiptItem (0 N+1 query).
/// </summary>
public sealed class SqlDisposalReceiptRepository : IDisposalReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDisposalReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public DisposalReceipt? GetById(int disposalReceiptId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DisposalReceiptId, DisposalReceiptCode, DocumentDate, CreatedByUserId, ApprovedByUserId, ApprovedAt,
                       DisposalReason, DisposalType, Status, TotalLossAmount, Notes, CreatedAt, UpdatedAt
                FROM dbo.DisposalReceipt
                WHERE DisposalReceiptId = @DisposalReceiptId;
                """;

            DisposalReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DisposalReceiptId", SqlDbType.Int, disposalReceiptId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            const string linesSql = """
                SELECT DisposalReceiptItemId, DisposalReceiptId, DrugBatchId, DisposedQuantity, HistoricalCostPrice
                FROM dbo.DisposalReceiptItem
                WHERE DisposalReceiptId = @DisposalReceiptId
                ORDER BY DisposalReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(lineCmd, "@DisposalReceiptId", SqlDbType.Int, disposalReceiptId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<DisposalReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DisposalReceiptId, DisposalReceiptCode, DocumentDate, CreatedByUserId, ApprovedByUserId, ApprovedAt,
                       DisposalReason, DisposalType, Status, TotalLossAmount, Notes, CreatedAt, UpdatedAt
                FROM dbo.DisposalReceipt
                WHERE (@FromDate IS NULL OR DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY DocumentDate DESC, DisposalReceiptId DESC;
                """;

            var docsById = new Dictionary<int, DisposalReceipt>();
            var ordered = new List<DisposalReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, status);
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
                return (IReadOnlyList<DisposalReceipt>)ordered;
            }

            const string linesSql = """
                SELECT item.DisposalReceiptItemId, item.DisposalReceiptId, item.DrugBatchId, item.DisposedQuantity, item.HistoricalCostPrice
                FROM dbo.DisposalReceiptItem item
                INNER JOIN dbo.DisposalReceipt dr ON dr.DisposalReceiptId = item.DisposalReceiptId
                WHERE (@FromDate IS NULL OR dr.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR dr.DocumentDate <= @ToDate)
                  AND (@Status IS NULL OR dr.Status = @Status)
                ORDER BY item.DisposalReceiptItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.DisposalReceiptId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<DisposalReceipt>)ordered;
        });
    }

    public int Add(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.DisposalReceipt
                    (DisposalReceiptCode, DocumentDate, CreatedByUserId, ApprovedByUserId, ApprovedAt, DisposalReason,
                     DisposalType, Status, TotalLossAmount, Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.DisposalReceiptId
                VALUES
                    (@DisposalReceiptCode, @DocumentDate, @CreatedByUserId, @ApprovedByUserId, @ApprovedAt, @DisposalReason,
                     @DisposalType, @Status, @TotalLossAmount, @Notes, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DisposalReceiptCode", SqlDbType.NVarChar, disposalReceipt.DisposalReceiptCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, disposalReceipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, disposalReceipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedByUserId", SqlDbType.Int, disposalReceipt.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedAt", SqlDbType.DateTime2, disposalReceipt.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@DisposalReason", SqlDbType.NVarChar, disposalReceipt.DisposalReason);
                SqlRepositoryHelper.AddParam(cmd, "@DisposalType", SqlDbType.TinyInt, (byte)disposalReceipt.DisposalType);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)disposalReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalLossAmount", disposalReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, disposalReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, disposalReceipt.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, disposalReceipt.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                disposalReceipt.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, disposalReceipt.Items);
            return newId;
        });
    }

    public void Update(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.DisposalReceipt
                SET ApprovedByUserId = @ApprovedByUserId,
                    ApprovedAt = @ApprovedAt,
                    DisposalReason = @DisposalReason,
                    DisposalType = @DisposalType,
                    Status = @Status,
                    TotalLossAmount = @TotalLossAmount,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE DisposalReceiptId = @DisposalReceiptId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DisposalReceiptId", SqlDbType.Int, disposalReceipt.Id);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedByUserId", SqlDbType.Int, disposalReceipt.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedAt", SqlDbType.DateTime2, disposalReceipt.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@DisposalReason", SqlDbType.NVarChar, disposalReceipt.DisposalReason);
                SqlRepositoryHelper.AddParam(cmd, "@DisposalType", SqlDbType.TinyInt, (byte)disposalReceipt.DisposalType);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)disposalReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalLossAmount", disposalReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, disposalReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, disposalReceipt.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (disposalReceipt.Status == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.DisposalReceiptItem WHERE DisposalReceiptId = @DisposalReceiptId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@DisposalReceiptId", SqlDbType.Int, disposalReceipt.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, disposalReceipt.Id, disposalReceipt.Items);
            }
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int disposalReceiptId,
        IReadOnlyList<DisposalReceiptItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.DisposalReceiptItem
                (DisposalReceiptId, DrugBatchId, DisposedQuantity, HistoricalCostPrice)
            OUTPUT INSERTED.DisposalReceiptItemId
            VALUES
                (@DisposalReceiptId, @DrugBatchId, @DisposedQuantity, @HistoricalCostPrice);
            """;

        foreach (var line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DisposalReceiptId", SqlDbType.Int, disposalReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugBatchId", SqlDbType.Int, line.BatchId);
            SqlRepositoryHelper.AddParam(cmd, "@DisposedQuantity", SqlDbType.Int, line.DisposedQuantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@HistoricalCostPrice", line.HistoricalCostPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignDisposalReceiptId(disposalReceiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentStatus? status)
    {
        DateTime? effectiveTo = toDate.HasValue && toDate.Value.TimeOfDay == TimeSpan.Zero
            ? toDate.Value.Date.AddDays(1).AddSeconds(-1)
            : toDate;
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, effectiveTo);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static DisposalReceipt MapHeader(SqlDataReader reader)
    {
        return new DisposalReceipt(
            disposalReceiptCode: reader.GetString(reader.GetOrdinal("DisposalReceiptCode")),
            documentDate: reader.GetDateTime(reader.GetOrdinal("DocumentDate")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("CreatedByUserId")),
            disposalReason: reader.GetString(reader.GetOrdinal("DisposalReason")),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("Status")),
            approvedByUserId: reader.IsDBNull(reader.GetOrdinal("ApprovedByUserId")) ? null : reader.GetInt32(reader.GetOrdinal("ApprovedByUserId")),
            approvedAt: reader.IsDBNull(reader.GetOrdinal("ApprovedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("ApprovedAt")),
            notes: reader.IsDBNull(reader.GetOrdinal("Notes")) ? null : reader.GetString(reader.GetOrdinal("Notes")),
            id: reader.GetInt32(reader.GetOrdinal("DisposalReceiptId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
            disposalType: (DisposalType)reader.GetByte(reader.GetOrdinal("DisposalType")));
    }

    private static DisposalReceiptItem MapLine(SqlDataReader reader)
    {
        return new DisposalReceiptItem(
            batchId: reader.GetInt32(reader.GetOrdinal("DrugBatchId")),
            disposedQuantity: reader.GetInt32(reader.GetOrdinal("DisposedQuantity")),
            historicalCostPrice: reader.GetDecimal(reader.GetOrdinal("HistoricalCostPrice")),
            disposalReceiptId: reader.GetInt32(reader.GetOrdinal("DisposalReceiptId")),
            id: reader.GetInt32(reader.GetOrdinal("DisposalReceiptItemId")));
    }
}
