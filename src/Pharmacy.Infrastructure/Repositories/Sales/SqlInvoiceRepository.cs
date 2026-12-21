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
                SELECT InvoiceId, InvoiceCode, DocumentDate, CustomerId, CreatedByUserId,
                       PaymentMethod, DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount,
                       EarnedPoints, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt, ShiftId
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
                SELECT InvoiceId, InvoiceCode, DocumentDate, CustomerId, CreatedByUserId,
                       PaymentMethod, DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount,
                       EarnedPoints, Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt, ShiftId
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
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT inv.InvoiceId, inv.InvoiceCode, inv.DocumentDate, inv.CustomerId, inv.CreatedByUserId,
                       inv.PaymentMethod, inv.DiscountStrategyCode, inv.Subtotal, inv.DiscountAmount, inv.TotalAmount,
                       inv.EarnedPoints, inv.Status, inv.CancelReason, inv.CancelledByUserId, inv.CancelledAt, inv.Notes,
                       inv.CreatedAt, inv.UpdatedAt, inv.ShiftId
                FROM dbo.Invoice inv
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                WHERE (@FromDate IS NULL OR inv.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR inv.DocumentDate < @ToDateExclusive)
                  AND (@CustomerId IS NULL OR inv.CustomerId = @CustomerId)
                  AND (@CreatedByUserId IS NULL OR inv.CreatedByUserId = @CreatedByUserId)
                  AND (@Status IS NULL OR inv.Status = @Status)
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
                AddSearchParams(cmd, fromDate, toDate, customerId, createdByUserId, status, keyword);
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
                  AND (@Keyword IS NULL
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern
                       OR ISNULL(c.PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY item.InvoiceItemId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, customerId, createdByUserId, status, keyword);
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

    public IReadOnlyList<InvoiceManagementSummaryDto> SearchManagementSummaries(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        PaymentMethod? paymentMethod = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT
                    inv.InvoiceId,
                    inv.InvoiceCode,
                    inv.DocumentDate,
                    inv.CustomerId,
                    ISNULL(c.FullName, N'Khách lẻ') AS CustomerName,
                    c.PhoneNumber AS CustomerPhone,
                    inv.ShiftId,
                    ws.ShiftCode,
                    inv.CreatedByUserId,
                    CASE WHEN cu.UserId IS NULL THEN CONCAT(N'User #', inv.CreatedByUserId)
                         ELSE CONCAT(cu.FullName, N' (', cu.Username, N')') END AS CreatedByUserName,
                    inv.PaymentMethod,
                    inv.DiscountStrategyCode,
                    inv.Subtotal,
                    inv.DiscountAmount,
                    inv.TotalAmount,
                    inv.EarnedPoints,
                    inv.Status,
                    inv.CancelReason,
                    CASE WHEN xu.UserId IS NULL THEN NULL
                         ELSE CONCAT(xu.FullName, N' (', xu.Username, N')') END AS CancelledByUserName,
                    inv.CancelledAt,
                    inv.Notes,
                    ISNULL(cnt.ItemCount, 0) AS ItemCount
                FROM dbo.Invoice inv
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                LEFT JOIN dbo.WorkShift ws ON ws.WorkShiftId = inv.ShiftId
                LEFT JOIN dbo.[User] cu ON cu.UserId = inv.CreatedByUserId
                LEFT JOIN dbo.[User] xu ON xu.UserId = inv.CancelledByUserId
                LEFT JOIN (
                    SELECT InvoiceId, COUNT(*) AS ItemCount
                    FROM dbo.InvoiceItem
                    GROUP BY InvoiceId
                ) cnt ON cnt.InvoiceId = inv.InvoiceId
                WHERE (@FromDate IS NULL OR inv.DocumentDate >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR inv.DocumentDate < @ToDateExclusive)
                  AND (@Status IS NULL OR inv.Status = @Status)
                  AND (@PaymentMethod IS NULL OR inv.PaymentMethod = @PaymentMethod)
                  AND (@Keyword IS NULL
                       OR inv.InvoiceCode LIKE @KeywordPattern
                       OR ISNULL(c.FullName, N'') LIKE @KeywordPattern
                       OR ISNULL(c.PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY inv.DocumentDate DESC, inv.InvoiceId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            AddSearchParams(cmd, fromDate, toDate, customerId: null, createdByUserId: null, status, keyword);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentMethod", SqlDbType.TinyInt, paymentMethod.HasValue ? (byte)paymentMethod.Value : null);

            var list = new List<InvoiceManagementSummaryDto>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapManagementSummary(reader));
            }

            return (IReadOnlyList<InvoiceManagementSummaryDto>)list.AsReadOnly();
        });
    }

    public InvoiceManagementDetailDto? GetManagementDetail(int invoiceId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT
                    inv.InvoiceId,
                    inv.InvoiceCode,
                    inv.DocumentDate,
                    inv.CustomerId,
                    ISNULL(c.FullName, N'Khách lẻ') AS CustomerName,
                    c.PhoneNumber AS CustomerPhone,
                    inv.ShiftId,
                    ws.ShiftCode,
                    inv.CreatedByUserId,
                    CASE WHEN cu.UserId IS NULL THEN CONCAT(N'User #', inv.CreatedByUserId)
                         ELSE CONCAT(cu.FullName, N' (', cu.Username, N')') END AS CreatedByUserName,
                    inv.PaymentMethod,
                    inv.DiscountStrategyCode,
                    inv.Subtotal,
                    inv.DiscountAmount,
                    inv.TotalAmount,
                    inv.EarnedPoints,
                    inv.Status,
                    inv.CancelReason,
                    CASE WHEN xu.UserId IS NULL THEN NULL
                         ELSE CONCAT(xu.FullName, N' (', xu.Username, N')') END AS CancelledByUserName,
                    inv.CancelledAt,
                    inv.Notes,
                    ISNULL((SELECT COUNT(*) FROM dbo.InvoiceItem WHERE InvoiceId = inv.InvoiceId), 0) AS ItemCount
                FROM dbo.Invoice inv
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                LEFT JOIN dbo.WorkShift ws ON ws.WorkShiftId = inv.ShiftId
                LEFT JOIN dbo.[User] cu ON cu.UserId = inv.CreatedByUserId
                LEFT JOIN dbo.[User] xu ON xu.UserId = inv.CancelledByUserId
                WHERE inv.InvoiceId = @InvoiceId;
                """;

            InvoiceManagementSummaryDto? header;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@InvoiceId", SqlDbType.Int, invoiceId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                header = MapManagementSummary(reader);
            }

            const string linesSql = """
                SELECT
                    item.DrugId,
                    ISNULL(d.DrugCode, CONCAT(N'TH#', item.DrugId)) AS DrugCode,
                    ISNULL(d.DrugName, CONCAT(N'Thuốc #', item.DrugId)) AS DrugName,
                    ISNULL(d.Unit, N'ĐV') AS Unit,
                    item.DrugBatchId,
                    item.Quantity,
                    item.HistoricalUnitPrice,
                    item.HistoricalCostPrice,
                    CAST(item.Quantity AS DECIMAL(18,2)) * item.HistoricalUnitPrice AS LineTotal
                FROM dbo.InvoiceItem item
                LEFT JOIN dbo.Drug d ON d.DrugId = item.DrugId
                WHERE item.InvoiceId = @InvoiceId
                ORDER BY item.InvoiceItemId ASC;
                """;

            var lines = new List<InvoiceManagementLineDto>();
            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(lineCmd, "@InvoiceId", SqlDbType.Int, invoiceId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    lines.Add(new InvoiceManagementLineDto(
                        DrugId: lineReader.GetInt32(0),
                        DrugCode: lineReader.GetString(1),
                        DrugName: lineReader.GetString(2),
                        Unit: lineReader.GetString(3),
                        BatchId: lineReader.GetInt32(4),
                        Quantity: lineReader.GetInt32(5),
                        HistoricalUnitPrice: lineReader.GetDecimal(6),
                        HistoricalCostPrice: lineReader.GetDecimal(7),
                        LineTotal: lineReader.GetDecimal(8)));
                }
            }

            return new InvoiceManagementDetailDto(header, lines.AsReadOnly());
        });
    }

    private static InvoiceManagementSummaryDto MapManagementSummary(SqlDataReader reader)
    {
        return new InvoiceManagementSummaryDto(
            Id: reader.GetInt32(0),
            InvoiceCode: reader.GetString(1),
            DocumentDate: reader.GetDateTime(2),
            CustomerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            CustomerName: reader.GetString(4),
            CustomerPhone: reader.IsDBNull(5) ? null : reader.GetString(5),
            ShiftId: reader.IsDBNull(6) ? null : reader.GetInt32(6),
            ShiftCode: reader.IsDBNull(7) ? null : reader.GetString(7),
            CreatedByUserId: reader.GetInt32(8),
            CreatedByUserName: reader.GetString(9),
            PaymentMethod: (PaymentMethod)reader.GetByte(10),
            DiscountStrategyCode: reader.GetString(11),
            Subtotal: reader.GetDecimal(12),
            DiscountAmount: reader.GetDecimal(13),
            TotalAmount: reader.GetDecimal(14),
            EarnedPoints: reader.GetInt32(15),
            Status: (DocumentStatus)reader.GetByte(16),
            CancelReason: reader.IsDBNull(17) ? null : reader.GetString(17),
            CancelledByUserName: reader.IsDBNull(18) ? null : reader.GetString(18),
            CancelledAt: reader.IsDBNull(19) ? null : reader.GetDateTime(19),
            Notes: reader.IsDBNull(20) ? null : reader.GetString(20),
            ItemCount: reader.GetInt32(21));
    }

    public int Insert(Invoice invoice, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.Invoice
                    (InvoiceCode, DocumentDate, CustomerId, CreatedByUserId, PaymentMethod,
                     DiscountStrategyCode, Subtotal, DiscountAmount, TotalAmount, EarnedPoints,
                     Status, CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt, ShiftId)
                VALUES
                    (@InvoiceCode, @DocumentDate, @CustomerId, @CreatedByUserId, @PaymentMethod,
                     @DiscountStrategyCode, @Subtotal, @DiscountAmount, @TotalAmount, @EarnedPoints,
                     @Status, @CancelReason, @CancelledByUserId, @CancelledAt, @Notes, @CreatedAt, @UpdatedAt, @ShiftId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@InvoiceCode", SqlDbType.NVarChar, invoice.InvoiceCode);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, invoice.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, invoice.CustomerId);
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
                SqlRepositoryHelper.AddParam(cmd, "@ShiftId", SqlDbType.Int, invoice.ShiftId);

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
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static Invoice MapHeader(SqlDataReader reader)
    {
        return new Invoice(
            invoiceCode: reader.GetString(1),
            documentDate: reader.GetDateTime(2),
            createdByUserId: reader.GetInt32(4),
            customerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            paymentMethod: (PaymentMethod)reader.GetByte(5),
            discountStrategyCode: reader.GetString(6),
            status: (DocumentStatus)reader.GetByte(11),
            subtotal: reader.GetDecimal(7),
            discountAmount: reader.GetDecimal(8),
            totalAmount: reader.GetDecimal(9),
            earnedPoints: reader.GetInt32(10),
            cancelReason: reader.IsDBNull(12) ? null : reader.GetString(12),
            cancelledByUserId: reader.IsDBNull(13) ? null : reader.GetInt32(13),
            cancelledAt: reader.IsDBNull(14) ? null : reader.GetDateTime(14),
            notes: reader.IsDBNull(15) ? null : reader.GetString(15),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(16),
            updatedAt: reader.IsDBNull(17) ? null : reader.GetDateTime(17),
            shiftId: reader.IsDBNull(18) ? null : reader.GetInt32(18));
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
