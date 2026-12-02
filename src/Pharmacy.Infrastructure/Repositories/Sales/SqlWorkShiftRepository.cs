using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần cho bảng dbo.WorkShift (Quản lý Mở ca, Đóng ca, Đối soát két tiền POS).
/// </summary>
public sealed class SqlWorkShiftRepository : IWorkShiftRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlWorkShiftRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public WorkShift? GetCurrentOpen(IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT TOP 1
                       WorkShiftId, ShiftCode, OpenedByUserId, OpenedAt, OpeningCash,
                       ClosedByUserId, ClosedAt, ExpectedCash, ActualClosingCash, CashVariance,
                       Status, OpenNotes, CloseNotes, CreatedAt, UpdatedAt
                FROM dbo.WorkShift
                WHERE Status = @OpenStatus
                ORDER BY WorkShiftId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@OpenStatus", SqlDbType.TinyInt, (byte)WorkShiftStatus.Open);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapShift(reader) : null;
        });
    }

    public WorkShift? GetById(int shiftId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT WorkShiftId, ShiftCode, OpenedByUserId, OpenedAt, OpeningCash,
                       ClosedByUserId, ClosedAt, ExpectedCash, ActualClosingCash, CashVariance,
                       Status, OpenNotes, CloseNotes, CreatedAt, UpdatedAt
                FROM dbo.WorkShift
                WHERE WorkShiftId = @WorkShiftId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@WorkShiftId", SqlDbType.Int, shiftId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapShift(reader) : null;
        });
    }

    public WorkShift? GetByCode(string shiftCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT WorkShiftId, ShiftCode, OpenedByUserId, OpenedAt, OpeningCash,
                       ClosedByUserId, ClosedAt, ExpectedCash, ActualClosingCash, CashVariance,
                       Status, OpenNotes, CloseNotes, CreatedAt, UpdatedAt
                FROM dbo.WorkShift
                WHERE ShiftCode = @ShiftCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ShiftCode", SqlDbType.NVarChar, shiftCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapShift(reader) : null;
        });
    }

    public IReadOnlyList<WorkShift> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        WorkShiftStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT ws.WorkShiftId, ws.ShiftCode, ws.OpenedByUserId, ws.OpenedAt, ws.OpeningCash,
                       ws.ClosedByUserId, ws.ClosedAt, ws.ExpectedCash, ws.ActualClosingCash, ws.CashVariance,
                       ws.Status, ws.OpenNotes, ws.CloseNotes, ws.CreatedAt, ws.UpdatedAt
                FROM dbo.WorkShift ws
                LEFT JOIN dbo.[User] ou ON ou.UserId = ws.OpenedByUserId
                LEFT JOIN dbo.[User] cu ON cu.UserId = ws.ClosedByUserId
                WHERE (@FromDate IS NULL OR ws.OpenedAt >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR ws.OpenedAt < @ToDateExclusive)
                  AND (@Status IS NULL OR ws.Status = @Status)
                  AND (@Keyword IS NULL
                       OR ws.ShiftCode LIKE @KeywordPattern
                       OR ISNULL(ou.FullName, N'') LIKE @KeywordPattern
                       OR ISNULL(cu.FullName, N'') LIKE @KeywordPattern)
                ORDER BY ws.OpenedAt DESC, ws.WorkShiftId DESC;
                """;

            DateTime? toDateExclusive = toDate.HasValue
                ? (toDate.Value.TimeOfDay == TimeSpan.Zero ? toDate.Value.Date.AddDays(1) : toDate.Value.AddSeconds(1))
                : null;
            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<WorkShift>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapShift(reader));
            }

            return (IReadOnlyList<WorkShift>)list.AsReadOnly();
        });
    }

    public WorkShiftSummaryMetrics GetShiftMetrics(int shiftId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                DECLARE @CashInTotal DECIMAL(18,2) = 0;
                DECLARE @CashOutTotal DECIMAL(18,2) = 0;

                IF OBJECT_ID(N'dbo.WorkShiftCashFlow', N'U') IS NOT NULL
                BEGIN
                    SELECT
                        @CashInTotal = ISNULL(SUM(CASE WHEN FlowType = 1 THEN Amount ELSE 0 END), 0),
                        @CashOutTotal = ISNULL(SUM(CASE WHEN FlowType = 2 THEN Amount ELSE 0 END), 0)
                    FROM dbo.WorkShiftCashFlow
                    WHERE WorkShiftId = @ShiftId;
                END

                SELECT
                    ISNULL((SELECT COUNT(*) FROM dbo.Invoice WHERE ShiftId = @ShiftId AND Status = @CompletedStatus), 0) AS CompletedInvoiceCount,
                    ISNULL((SELECT COUNT(*) FROM dbo.Invoice WHERE ShiftId = @ShiftId AND Status = @CancelledStatus), 0) AS CancelledInvoiceCount,
                    ISNULL((SELECT SUM(TotalAmount) FROM dbo.Invoice WHERE ShiftId = @ShiftId AND Status = @CompletedStatus AND PaymentMethod = @CashMethod), 0) AS CashSalesTotal,
                    ISNULL((SELECT SUM(TotalAmount) FROM dbo.Invoice WHERE ShiftId = @ShiftId AND Status = @CompletedStatus AND PaymentMethod = @BankMethod), 0) AS BankTransferSalesTotal,
                    ISNULL((SELECT COUNT(*) FROM dbo.ReturnReceipt WHERE ShiftId = @ShiftId AND Status = @CompletedStatus), 0) AS ReturnReceiptCount,
                    ISNULL((SELECT SUM(TotalRefundAmount) FROM dbo.ReturnReceipt WHERE ShiftId = @ShiftId AND Status = @CompletedStatus), 0) AS CashRefundTotal,
                    @CashInTotal AS CashInTotal,
                    @CashOutTotal AS CashOutTotal,
                    ISNULL((SELECT COUNT(*) FROM dbo.Invoice WHERE ShiftId = @ShiftId AND Status = @DraftStatus), 0) AS PendingInvoiceCount;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ShiftId", SqlDbType.Int, shiftId);
            SqlRepositoryHelper.AddParam(cmd, "@CompletedStatus", SqlDbType.TinyInt, (byte)DocumentStatus.Completed);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledStatus", SqlDbType.TinyInt, (byte)DocumentStatus.Cancelled);
            SqlRepositoryHelper.AddParam(cmd, "@DraftStatus", SqlDbType.TinyInt, (byte)DocumentStatus.Draft);
            SqlRepositoryHelper.AddParam(cmd, "@CashMethod", SqlDbType.TinyInt, (byte)PaymentMethod.Cash);
            SqlRepositoryHelper.AddParam(cmd, "@BankMethod", SqlDbType.TinyInt, (byte)PaymentMethod.BankTransfer);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                return new WorkShiftSummaryMetrics(0, 0, 0m, 0m, 0, 0m, 0m, 0m, 0);
            }

            return new WorkShiftSummaryMetrics(
                CompletedInvoiceCount: reader.GetInt32(0),
                CancelledInvoiceCount: reader.GetInt32(1),
                CashSalesTotal: reader.GetDecimal(2),
                BankTransferSalesTotal: reader.GetDecimal(3),
                ReturnReceiptCount: reader.GetInt32(4),
                CashRefundTotal: reader.GetDecimal(5),
                CashInTotal: reader.GetDecimal(6),
                CashOutTotal: reader.GetDecimal(7),
                PendingInvoiceCount: reader.GetInt32(8));
        });
    }

    public int Insert(WorkShift shift, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(shift);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.WorkShift
                    (ShiftCode, OpenedByUserId, OpenedAt, OpeningCash, ClosedByUserId, ClosedAt,
                     ExpectedCash, ActualClosingCash, CashVariance, Status, OpenNotes, CloseNotes, CreatedAt, UpdatedAt)
                VALUES
                    (@ShiftCode, @OpenedByUserId, @OpenedAt, @OpeningCash, @ClosedByUserId, @ClosedAt,
                     @ExpectedCash, @ActualClosingCash, @CashVariance, @Status, @OpenNotes, @CloseNotes, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ShiftCode", SqlDbType.NVarChar, shift.ShiftCode);
            SqlRepositoryHelper.AddParam(cmd, "@OpenedByUserId", SqlDbType.Int, shift.OpenedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@OpenedAt", SqlDbType.DateTime2, shift.OpenedAt);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@OpeningCash", shift.OpeningCash);
            SqlRepositoryHelper.AddParam(cmd, "@ClosedByUserId", SqlDbType.Int, shift.ClosedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@ClosedAt", SqlDbType.DateTime2, shift.ClosedAt);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ExpectedCash", shift.ExpectedCash);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ActualClosingCash", shift.ActualClosingCash);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CashVariance", shift.CashVariance);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)shift.Status);
            SqlRepositoryHelper.AddParam(cmd, "@OpenNotes", SqlDbType.NVarChar, shift.OpenNotes);
            SqlRepositoryHelper.AddParam(cmd, "@CloseNotes", SqlDbType.NVarChar, shift.CloseNotes);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, shift.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, shift.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            shift.SetId(newId);
            return newId;
        });
    }

    public void Update(WorkShift shift, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(shift);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.WorkShift
                SET ClosedByUserId = @ClosedByUserId,
                    ClosedAt = @ClosedAt,
                    ExpectedCash = @ExpectedCash,
                    ActualClosingCash = @ActualClosingCash,
                    CashVariance = @CashVariance,
                    Status = @Status,
                    CloseNotes = @CloseNotes,
                    UpdatedAt = @UpdatedAt
                WHERE WorkShiftId = @WorkShiftId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@WorkShiftId", SqlDbType.Int, shift.Id);
            SqlRepositoryHelper.AddParam(cmd, "@ClosedByUserId", SqlDbType.Int, shift.ClosedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@ClosedAt", SqlDbType.DateTime2, shift.ClosedAt);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ExpectedCash", shift.ExpectedCash);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ActualClosingCash", shift.ActualClosingCash);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CashVariance", shift.CashVariance);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)shift.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CloseNotes", SqlDbType.NVarChar, shift.CloseNotes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, shift.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    public int InsertCashFlow(WorkShiftCashFlow cashFlow, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(cashFlow);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.WorkShiftCashFlow
                    (WorkShiftId, FlowType, Amount, Reason, CreatedByUserId, CreatedAt)
                VALUES
                    (@WorkShiftId, @FlowType, @Amount, @Reason, @CreatedByUserId, @CreatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@WorkShiftId", SqlDbType.Int, cashFlow.WorkShiftId);
            SqlRepositoryHelper.AddParam(cmd, "@FlowType", SqlDbType.TinyInt, (byte)cashFlow.FlowType);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@Amount", cashFlow.Amount);
            SqlRepositoryHelper.AddParam(cmd, "@Reason", SqlDbType.NVarChar, cashFlow.Reason);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, cashFlow.CreatedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, cashFlow.CreatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            cashFlow.SetId(newId);
            return newId;
        });
    }

    public IReadOnlyList<WorkShiftCashFlow> GetCashFlows(int shiftId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                IF OBJECT_ID(N'dbo.WorkShiftCashFlow', N'U') IS NULL
                    RETURN;

                SELECT CashFlowId, WorkShiftId, FlowType, Amount, Reason, CreatedByUserId, CreatedAt
                FROM dbo.WorkShiftCashFlow
                WHERE WorkShiftId = @WorkShiftId
                ORDER BY CreatedAt DESC, CashFlowId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@WorkShiftId", SqlDbType.Int, shiftId);

            using var reader = cmd.ExecuteReader();
            var list = new List<WorkShiftCashFlow>();
            while (reader.Read())
            {
                list.Add(new WorkShiftCashFlow(
                    workShiftId: reader.GetInt32(1),
                    flowType: (CashFlowType)reader.GetByte(2),
                    amount: reader.GetDecimal(3),
                    reason: reader.GetString(4),
                    createdByUserId: reader.GetInt32(5),
                    id: reader.GetInt32(0),
                    createdAt: reader.GetDateTime(6)));
            }
            return list;
        });
    }

    private static WorkShift MapShift(SqlDataReader reader)
    {
        return new WorkShift(
            shiftCode: reader.GetString(1),
            openedByUserId: reader.GetInt32(2),
            openedAt: reader.GetDateTime(3),
            openingCash: reader.GetDecimal(4),
            status: (WorkShiftStatus)reader.GetByte(10),
            closedByUserId: reader.IsDBNull(5) ? null : reader.GetInt32(5),
            closedAt: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            expectedCash: reader.IsDBNull(7) ? null : reader.GetDecimal(7),
            actualClosingCash: reader.IsDBNull(8) ? null : reader.GetDecimal(8),
            cashVariance: reader.IsDBNull(9) ? null : reader.GetDecimal(9),
            openNotes: reader.IsDBNull(11) ? null : reader.GetString(11),
            closeNotes: reader.IsDBNull(12) ? null : reader.GetString(12),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(13),
            updatedAt: reader.IsDBNull(14) ? null : reader.GetDateTime(14));
    }
}
