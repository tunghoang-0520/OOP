using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho PurchaseOrder &amp; PurchaseOrderItem (0 N+1 query).
/// </summary>
public sealed class SqlPurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPurchaseOrderRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PurchaseOrder? GetById(int purchaseOrderId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT po.PurchaseOrderId, po.OrderCode, po.DocumentDate, po.ExpectedDeliveryDate,
                       po.SupplierId, s.SupplierName, po.CreatedByUserId, po.ApprovedByUserId,
                       po.ApprovedAt, po.Status, po.TotalEstimatedAmount, po.Notes, po.CreatedAt, po.UpdatedAt
                FROM dbo.PurchaseOrder po
                INNER JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId
                WHERE po.PurchaseOrderId = @PurchaseOrderId;
                """;

            PurchaseOrder? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PurchaseOrderId", SqlDbType.Int, purchaseOrderId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadItemsForOrder(conn, tx, doc);
            return doc;
        });
    }

    public PurchaseOrder? GetByCode(string orderCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT po.PurchaseOrderId, po.OrderCode, po.DocumentDate, po.ExpectedDeliveryDate,
                       po.SupplierId, s.SupplierName, po.CreatedByUserId, po.ApprovedByUserId,
                       po.ApprovedAt, po.Status, po.TotalEstimatedAmount, po.Notes, po.CreatedAt, po.UpdatedAt
                FROM dbo.PurchaseOrder po
                INNER JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId
                WHERE po.OrderCode = @OrderCode;
                """;

            PurchaseOrder? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@OrderCode", SqlDbType.NVarChar, orderCode.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadItemsForOrder(conn, tx, doc);
            return doc;
        });
    }

    public IReadOnlyList<PurchaseOrder> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        PurchaseOrderStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT po.PurchaseOrderId, po.OrderCode, po.DocumentDate, po.ExpectedDeliveryDate,
                       po.SupplierId, s.SupplierName, po.CreatedByUserId, po.ApprovedByUserId,
                       po.ApprovedAt, po.Status, po.TotalEstimatedAmount, po.Notes, po.CreatedAt, po.UpdatedAt
                FROM dbo.PurchaseOrder po
                INNER JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId
                WHERE (@FromDate IS NULL OR po.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR po.DocumentDate <= @ToDate)
                  AND (@SupplierId IS NULL OR po.SupplierId = @SupplierId)
                  AND (@Status IS NULL OR po.Status = @Status)
                ORDER BY po.DocumentDate DESC, po.PurchaseOrderId DESC;
                """;

            var docsById = new Dictionary<int, PurchaseOrder>();
            var ordered = new List<PurchaseOrder>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, supplierId, status);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    PurchaseOrder doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<PurchaseOrder>)ordered;
            }

            const string linesSql = """
                SELECT poi.PurchaseOrderItemId, poi.PurchaseOrderId, poi.DrugId, poi.OrderedQuantity,
                       poi.ReceivedQuantity, poi.EstimatedUnitPrice,
                       d.DrugCode, d.DrugName, d.Unit
                FROM dbo.PurchaseOrderItem poi
                INNER JOIN dbo.PurchaseOrder po ON po.PurchaseOrderId = poi.PurchaseOrderId
                INNER JOIN dbo.Drug d ON d.DrugId = poi.DrugId
                WHERE (@FromDate IS NULL OR po.DocumentDate >= @FromDate)
                  AND (@ToDate IS NULL OR po.DocumentDate <= @ToDate)
                  AND (@SupplierId IS NULL OR po.SupplierId = @SupplierId)
                  AND (@Status IS NULL OR po.Status = @Status)
                ORDER BY poi.PurchaseOrderItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, supplierId, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    PurchaseOrderItem line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.PurchaseOrderId, out PurchaseOrder? parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<PurchaseOrder>)ordered;
        });
    }

    public int Add(PurchaseOrder purchaseOrder, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(purchaseOrder);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.PurchaseOrder
                    (OrderCode, DocumentDate, ExpectedDeliveryDate, SupplierId, CreatedByUserId,
                     ApprovedByUserId, ApprovedAt, Status, TotalEstimatedAmount, Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.PurchaseOrderId
                VALUES
                    (@OrderCode, @DocumentDate, @ExpectedDeliveryDate, @SupplierId, @CreatedByUserId,
                     @ApprovedByUserId, @ApprovedAt, @Status, @TotalEstimatedAmount, @Notes, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@OrderCode", SqlDbType.NVarChar, purchaseOrder.OrderCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, purchaseOrder.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@ExpectedDeliveryDate", SqlDbType.Date, purchaseOrder.ExpectedDeliveryDate?.Date);
                SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, purchaseOrder.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, purchaseOrder.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedByUserId", SqlDbType.Int, purchaseOrder.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedAt", SqlDbType.DateTime2, purchaseOrder.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)purchaseOrder.OrderStatus);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalEstimatedAmount", purchaseOrder.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, purchaseOrder.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, purchaseOrder.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, purchaseOrder.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                purchaseOrder.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, purchaseOrder.Items);
            return newId;
        });
    }

    public void Update(PurchaseOrder purchaseOrder, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(purchaseOrder);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PurchaseOrder
                SET ExpectedDeliveryDate = @ExpectedDeliveryDate,
                    SupplierId = @SupplierId,
                    ApprovedByUserId = @ApprovedByUserId,
                    ApprovedAt = @ApprovedAt,
                    Status = @Status,
                    TotalEstimatedAmount = @TotalEstimatedAmount,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE PurchaseOrderId = @PurchaseOrderId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PurchaseOrderId", SqlDbType.Int, purchaseOrder.Id);
                SqlRepositoryHelper.AddParam(cmd, "@ExpectedDeliveryDate", SqlDbType.Date, purchaseOrder.ExpectedDeliveryDate?.Date);
                SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, purchaseOrder.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedByUserId", SqlDbType.Int, purchaseOrder.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@ApprovedAt", SqlDbType.DateTime2, purchaseOrder.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)purchaseOrder.OrderStatus);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalEstimatedAmount", purchaseOrder.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, purchaseOrder.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, purchaseOrder.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (purchaseOrder.OrderStatus == PurchaseOrderStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.PurchaseOrderItem WHERE PurchaseOrderId = @PurchaseOrderId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@PurchaseOrderId", SqlDbType.Int, purchaseOrder.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, purchaseOrder.Id, purchaseOrder.Items);
            }
            else
            {
                const string updateLineSql = """
                    UPDATE dbo.PurchaseOrderItem
                    SET ReceivedQuantity = @ReceivedQuantity
                    WHERE PurchaseOrderItemId = @PurchaseOrderItemId;
                    """;

                foreach (PurchaseOrderItem item in purchaseOrder.Items)
                {
                    if (item.Id <= 0)
                    {
                        continue;
                    }

                    using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateLineSql, _connectionFactory.CommandTimeoutSeconds);
                    SqlRepositoryHelper.AddParam(lineCmd, "@PurchaseOrderItemId", SqlDbType.Int, item.Id);
                    SqlRepositoryHelper.AddParam(lineCmd, "@ReceivedQuantity", SqlDbType.Int, item.ReceivedQuantity);
                    lineCmd.ExecuteNonQuery();
                }
            }
        });
    }

    private void LoadItemsForOrder(SqlConnection conn, SqlTransaction? tx, PurchaseOrder doc)
    {
        const string linesSql = """
            SELECT poi.PurchaseOrderItemId, poi.PurchaseOrderId, poi.DrugId, poi.OrderedQuantity,
                   poi.ReceivedQuantity, poi.EstimatedUnitPrice,
                   d.DrugCode, d.DrugName, d.Unit
            FROM dbo.PurchaseOrderItem poi
            INNER JOIN dbo.Drug d ON d.DrugId = poi.DrugId
            WHERE poi.PurchaseOrderId = @PurchaseOrderId
            ORDER BY poi.PurchaseOrderItemId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@PurchaseOrderId", SqlDbType.Int, doc.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            doc.AddRehydratedLineItem(MapLine(lineReader));
        }
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int purchaseOrderId,
        IReadOnlyList<PurchaseOrderItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.PurchaseOrderItem
                (PurchaseOrderId, DrugId, OrderedQuantity, ReceivedQuantity, EstimatedUnitPrice)
            OUTPUT INSERTED.PurchaseOrderItemId
            VALUES
                (@PurchaseOrderId, @DrugId, @OrderedQuantity, @ReceivedQuantity, @EstimatedUnitPrice);
            """;

        foreach (PurchaseOrderItem line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PurchaseOrderId", SqlDbType.Int, purchaseOrderId);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@OrderedQuantity", SqlDbType.Int, line.OrderedQuantity);
            SqlRepositoryHelper.AddParam(cmd, "@ReceivedQuantity", SqlDbType.Int, line.ReceivedQuantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@EstimatedUnitPrice", line.EstimatedUnitPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignPurchaseOrderId(purchaseOrderId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? supplierId,
        PurchaseOrderStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    public IReadOnlyList<SuggestedPurchasePrice> GetSuggestedPrices(int? supplierId = null, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT d.DrugId,
                       COALESCE(supImp.UnitImportPrice, anyImp.UnitImportPrice, bat.UnitImportPrice, 0) AS SuggestedPrice,
                       CASE
                           WHEN supImp.UnitImportPrice IS NOT NULL THEN N'LastSupplierImport'
                           WHEN anyImp.UnitImportPrice IS NOT NULL THEN N'LastImport'
                           WHEN bat.UnitImportPrice IS NOT NULL THEN N'LatestBatch'
                           ELSE N'None'
                       END AS PriceSource
                FROM dbo.Drug d
                OUTER APPLY (
                    SELECT TOP (1) iri.UnitImportPrice
                    FROM dbo.ImportReceiptItem iri
                    INNER JOIN dbo.ImportReceipt ir ON ir.ImportReceiptId = iri.ImportReceiptId
                    WHERE iri.DrugId = d.DrugId
                      AND ir.Status = 2
                      AND @SupplierId IS NOT NULL
                      AND ir.SupplierId = @SupplierId
                    ORDER BY ir.DocumentDate DESC, iri.ImportReceiptItemId DESC
                ) supImp
                OUTER APPLY (
                    SELECT TOP (1) iri.UnitImportPrice
                    FROM dbo.ImportReceiptItem iri
                    INNER JOIN dbo.ImportReceipt ir ON ir.ImportReceiptId = iri.ImportReceiptId
                    WHERE iri.DrugId = d.DrugId
                      AND ir.Status = 2
                    ORDER BY ir.DocumentDate DESC, iri.ImportReceiptItemId DESC
                ) anyImp
                OUTER APPLY (
                    SELECT TOP (1) db.UnitImportPrice
                    FROM dbo.DrugBatch db
                    WHERE db.DrugId = d.DrugId
                    ORDER BY db.CreatedAt DESC, db.DrugBatchId DESC
                ) bat
                WHERE d.IsActive = 1;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);

            var results = new List<SuggestedPurchasePrice>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new SuggestedPurchasePrice(
                    DrugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
                    SuggestedPrice: reader.GetDecimal(reader.GetOrdinal("SuggestedPrice")),
                    Source: reader.GetString(reader.GetOrdinal("PriceSource"))));
            }

            return (IReadOnlyList<SuggestedPurchasePrice>)results;
        });
    }

    private static PurchaseOrder MapHeader(SqlDataReader reader)
    {
        return new PurchaseOrder(
            orderCode: reader.GetString(reader.GetOrdinal("OrderCode")),
            documentDate: reader.GetDateTime(reader.GetOrdinal("DocumentDate")),
            supplierId: reader.GetInt32(reader.GetOrdinal("SupplierId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("CreatedByUserId")),
            expectedDeliveryDate: reader.IsDBNull(reader.GetOrdinal("ExpectedDeliveryDate")) ? null : reader.GetDateTime(reader.GetOrdinal("ExpectedDeliveryDate")),
            orderStatus: (PurchaseOrderStatus)reader.GetByte(reader.GetOrdinal("Status")),
            approvedByUserId: reader.IsDBNull(reader.GetOrdinal("ApprovedByUserId")) ? null : reader.GetInt32(reader.GetOrdinal("ApprovedByUserId")),
            approvedAt: reader.IsDBNull(reader.GetOrdinal("ApprovedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("ApprovedAt")),
            totalEstimatedAmount: reader.GetDecimal(reader.GetOrdinal("TotalEstimatedAmount")),
            supplierName: reader.IsDBNull(reader.GetOrdinal("SupplierName")) ? null : reader.GetString(reader.GetOrdinal("SupplierName")),
            notes: reader.IsDBNull(reader.GetOrdinal("Notes")) ? null : reader.GetString(reader.GetOrdinal("Notes")),
            id: reader.GetInt32(reader.GetOrdinal("PurchaseOrderId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static PurchaseOrderItem MapLine(SqlDataReader reader)
    {
        return new PurchaseOrderItem(
            drugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            orderedQuantity: reader.GetInt32(reader.GetOrdinal("OrderedQuantity")),
            estimatedUnitPrice: reader.GetDecimal(reader.GetOrdinal("EstimatedUnitPrice")),
            receivedQuantity: reader.GetInt32(reader.GetOrdinal("ReceivedQuantity")),
            purchaseOrderId: reader.GetInt32(reader.GetOrdinal("PurchaseOrderId")),
            id: reader.GetInt32(reader.GetOrdinal("PurchaseOrderItemId")),
            drugCode: reader.IsDBNull(reader.GetOrdinal("DrugCode")) ? null : reader.GetString(reader.GetOrdinal("DrugCode")),
            drugName: reader.IsDBNull(reader.GetOrdinal("DrugName")) ? null : reader.GetString(reader.GetOrdinal("DrugName")),
            unit: reader.IsDBNull(reader.GetOrdinal("Unit")) ? null : reader.GetString(reader.GetOrdinal("Unit")));
    }
}
