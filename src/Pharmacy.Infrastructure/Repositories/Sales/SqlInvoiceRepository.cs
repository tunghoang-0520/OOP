using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho Invoice &amp; InvoiceItem.
/// Tham gia chung SqlUnitOfWork ACID Transaction với phân hệ Kho (TV1) khi bán và hủy hóa đơn.
/// </summary>
public sealed class SqlInvoiceRepository : IInvoiceRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlInvoiceRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Invoice? GetById(int invoiceId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT InvoiceId, InvoiceCode, DocumentDate, CustomerId, PrescriptionId, CreatedByUserId,
                       PaymentMethod, DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount,
                       EarnedPoints, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.Invoice
                WHERE InvoiceId = @InvoiceId;
                """;

            Invoice? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@InvoiceId", SqlDbType.Int, invoiceId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                invoice = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, invoice);
            return invoice;
        });
    }

    public Invoice? GetByCode(string invoiceCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT InvoiceId, InvoiceCode, DocumentDate, CustomerId, PrescriptionId, CreatedByUserId,
                       PaymentMethod, DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount,
                       EarnedPoints, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.Invoice
                WHERE InvoiceCode = @InvoiceCode;
                """;

            Invoice? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@InvoiceCode", SqlDbType.NVarChar, invoiceCode.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                invoice = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, invoice);
            return invoice;
        });
    }

    public IReadOnlyList<Invoice> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        int? createdByUserId = null,
        DocumentStatus? status = null,
        bool? isPrescriptionSale = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT inv.InvoiceId, inv.InvoiceCode, inv.DocumentDate, inv.CustomerId, inv.PrescriptionId, inv.CreatedByUserId,
                       inv.PaymentMethod, inv.DiscountStrategyCode, inv.Subtotal, inv.DiscountAmount, inv.TotalAmount,
                       inv.EarnedPoints, inv.Status, inv.CancelReason, inv.CancelledByUserId, inv.CancelledAt, inv.Notes,
                       inv.CreatedAt, inv.UpdatedAt
                FROM dbo.Invoice inv
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                WHERE (@FromDate IS NULL OR inv.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR inv.DocumentDate < @ToDateExclusive)
                  AND (@CustomerId IS NULL OR inv.CustomerId = @CustomerId)
                  AND (@CreatedByUserId IS NULL OR inv.CreatedByUserId = @CreatedByUserId)
                  AND (@Status IS NULL OR inv.Status = @Status)
                  AND (@IsPrescriptionSale IS NULL
                       OR (@IsPrescriptionSale = 1 AND inv.PrescriptionId IS NOT NULL)
                       OR (@IsPrescriptionSale = 0 AND inv.PrescriptionId IS NULL))
                  AND (@Keyword IS NULL
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern
                       OR ISNULL(c.PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY inv.DocumentDate DESC, inv.InvoiceId DESC;
                """;

            var invoicesById = new Dictionary<int, Invoice>();
            var ordered = new List<Invoice>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, customerId, createdByUserId, status, isPrescriptionSale, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var invoice = MapHeader(reader);
                    invoicesById[invoice.Id] = invoice;
                    ordered.Add(invoice);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<Invoice>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT item.InvoiceItemId, item.InvoiceId, item.DrugId, item.DrugBatchId,
                       item.Quantity, item.HistoricalUnitPrice, item.HistoricalCostPrice
                FROM dbo.InvoiceItem item
                INNER JOIN dbo.Invoice inv ON inv.InvoiceId = item.InvoiceId
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                WHERE (@FromDate IS NULL OR inv.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR inv.DocumentDate < @ToDateExclusive)
                  AND (@CustomerId IS NULL OR inv.CustomerId = @CustomerId)
                  AND (@CreatedByUserId IS NULL OR inv.CreatedByUserId = @CreatedByUserId)
                  AND (@Status IS NULL OR inv.Status = @Status)
                  AND (@IsPrescriptionSale IS NULL
                       OR (@IsPrescriptionSale = 1 AND inv.PrescriptionId IS NOT NULL)
                       OR (@IsPrescriptionSale = 0 AND inv.PrescriptionId IS NULL))
                  AND (@Keyword IS NULL
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern
                       OR ISNULL(c.PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY item.InvoiceItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, customerId, createdByUserId, status, isPrescriptionSale, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (invoicesById.TryGetValue(line.InvoiceId, out var owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<Invoice>)ordered.AsReadOnly();
        });
    }

    public int Insert(Invoice invoice, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.Invoice
                    (InvoiceCode, DocumentDate, CustomerId, PrescriptionId, CreatedByUserId, PaymentMethod,
                     DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount, EarnedPoints,
                     Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt)
                VALUES
                    (@InvoiceCode, @DocumentDate, @CustomerId, @PrescriptionId, @CreatedByUserId, @PaymentMethod,
                     @DiscountStrategyCode, @Subtotal, @DiscountAmount, @TotalAmount, @EarnedPoints,
                     @Status, @CancelReason, @CancelledByUserId, @CancelledAt, @Notes, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@InvoiceCode", SqlDbType.NVarChar, invoice.InvoiceCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, invoice.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, invoice.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionId", SqlDbType.Int, invoice.PrescriptionId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, invoice.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@PaymentMethod", SqlDbType.TinyInt, (byte)invoice.PaymentMethod);
                SqlRepositoryHelper.AddParam(cmd, "@DiscountStrategyCode", SqlDbType.NVarChar, invoice.DiscountStrategyCode);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@Subtotal", invoice.Subtotal);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@DiscountAmount", invoice.DiscountAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TotalAmount", invoice.TotalAmount);
                SqlRepositoryHelper.AddParam(cmd, "@EarnedPoints", SqlDbType.Int, invoice.EarnedPoints);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)invoice.Status);
                SqlRepositoryHelper.AddParam(cmd, "@CancelReason", SqlDbType.NVarChar, invoice.CancelReason);
                SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, invoice.CancelledByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, invoice.CancelledAt);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, invoice.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, invoice.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, invoice.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            invoice.SetId(newId);

            const string lineSql = """
                INSERT INTO dbo.InvoiceItem
                    (InvoiceId, DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice)
                VALUES
                    (@InvoiceId, @DrugId, @DrugBatchId, @Quantity, @HistoricalUnitPrice, @HistoricalCostPrice);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (InvoiceItem line in invoice.Items)
            {
                line.AttachToInvoice(newId);

                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@InvoiceId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@DrugId", SqlDbType.Int, line.DrugId);
                SqlRepositoryHelper.AddParam(lineCmd, "@DrugBatchId", SqlDbType.Int, line.BatchId);
                SqlRepositoryHelper.AddParam(lineCmd, "@Quantity", SqlDbType.Int, line.Quantity);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@HistoricalUnitPrice", line.HistoricalUnitPrice);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@HistoricalCostPrice", line.HistoricalCostPrice);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                if (line.Id == 0)
                {
                    line.SetId(lineId);
                }
            }

            return newId;
        });
    }

    public void UpdateStatusAndCancellation(Invoice invoice, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Invoice
                SET Status = @Status,
                    CancelReason = @CancelReason,
                    CancelledByUserId = @CancelledByUserId,
                    CancelledAt = @CancelledAt,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE InvoiceId = @InvoiceId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@InvoiceId", SqlDbType.Int, invoice.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)invoice.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CancelReason", SqlDbType.NVarChar, invoice.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, invoice.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, invoice.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, invoice.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, invoice.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, Invoice invoice)
    {
        const string linesSql = """
            SELECT InvoiceItemId, InvoiceId, DrugId, DrugBatchId, Quantity, HistoricalUnitPrice, HistoricalCostPrice
            FROM dbo.InvoiceItem
            WHERE InvoiceId = @InvoiceId
            ORDER BY InvoiceItemId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@InvoiceId", SqlDbType.Int, invoice.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            invoice.LoadExistingLineItem(MapLine(lineReader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? customerId,
        int? createdByUserId,
        DocumentStatus? status,
        bool? isPrescriptionSale,
        string? keyword)
    {
        DateTime? toDateExclusive = toDate.HasValue
            ? (toDate.Value.TimeOfDay == TimeSpan.Zero ? toDate.Value.Date.AddDays(1) : toDate.Value.AddSeconds(1))
            : null;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
        SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customerId);
        SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, createdByUserId);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionSale", SqlDbType.Bit, isPrescriptionSale);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static Invoice MapHeader(SqlDataReader reader)
    {
        return new Invoice(
            invoiceCode: reader.GetString(1),
            documentDate: reader.GetDateTime(2),
            createdByUserId: reader.GetInt32(5),
            customerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            prescriptionId: reader.IsDBNull(4) ? null : reader.GetInt32(4),
            paymentMethod: (PaymentMethod)reader.GetByte(6),
            discountStrategyCode: reader.GetString(7),
            status: (DocumentStatus)reader.GetByte(12),
            subtotal: reader.GetDecimal(8),
            discountAmount: reader.GetDecimal(9),
            totalAmount: reader.GetDecimal(10),
            earnedPoints: reader.GetInt32(11),
            cancelReason: reader.IsDBNull(13) ? null : reader.GetString(13),
            cancelledByUserId: reader.IsDBNull(14) ? null : reader.GetInt32(14),
            cancelledAt: reader.IsDBNull(15) ? null : reader.GetDateTime(15),
            notes: reader.IsDBNull(16) ? null : reader.GetString(16),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(17),
            updatedAt: reader.IsDBNull(18) ? null : reader.GetDateTime(18));
    }

    private static InvoiceItem MapLine(SqlDataReader reader)
    {
        return new InvoiceItem(
            invoiceId: reader.GetInt32(1),
            drugId: reader.GetInt32(2),
            batchId: reader.GetInt32(3),
            quantity: reader.GetInt32(4),
            historicalUnitPrice: reader.GetDecimal(5),
            historicalCostPrice: reader.GetDecimal(6),
            id: reader.GetInt32(0));
    }
}
