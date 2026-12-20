using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET 100% Parameterized SQL cho SupplierDebtPayment.
/// </summary>
public sealed class SqlSupplierDebtPaymentRepository : ISupplierDebtPaymentRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlSupplierDebtPaymentRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public SupplierDebtPayment? GetById(int paymentId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierDebtPaymentId, PaymentCode, SupplierId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierDebtPayment
                WHERE SupplierDebtPaymentId = @SupplierDebtPaymentId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierDebtPaymentId", SqlDbType.Int, paymentId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public SupplierDebtPayment? GetByCode(string paymentCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(paymentCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierDebtPaymentId, PaymentCode, SupplierId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierDebtPayment
                WHERE PaymentCode = @PaymentCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentCode", SqlDbType.NVarChar, paymentCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public IReadOnlyList<SupplierDebtPayment> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierDebtPaymentId, PaymentCode, SupplierId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.SupplierDebtPayment
                WHERE (@FromDate IS NULL OR PaymentDate >= @FromDate)
                  AND (@ToDate IS NULL OR PaymentDate <= @ToDate)
                  AND (@SupplierId IS NULL OR SupplierId = @SupplierId)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY PaymentDate DESC, SupplierDebtPaymentId DESC;
                """;

            DateTime? effectiveTo = toDate.HasValue && toDate.Value.TimeOfDay == TimeSpan.Zero
                ? toDate.Value.Date.AddDays(1).AddSeconds(-1)
                : toDate;
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, effectiveTo);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);

            var results = new List<SupplierDebtPayment>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapPayment(reader));
            }

            return (IReadOnlyList<SupplierDebtPayment>)results;
        });
    }

    public IReadOnlyDictionary<int, decimal> GetCompletedPaidTotalsBySupplier(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, COALESCE(SUM(PaymentAmount), 0) AS TotalPaid
                FROM dbo.SupplierDebtPayment
                WHERE Status = 2
                  AND PaymentDate >= @FromDate
                  AND PaymentDate <= @ToDate
                  AND (@SupplierId IS NULL OR SupplierId = @SupplierId)
                GROUP BY SupplierId;
                """;

            DateTime effectiveTo = toDate.TimeOfDay == TimeSpan.Zero
                ? toDate.Date.AddDays(1).AddSeconds(-1)
                : toDate;
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, effectiveTo);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);

            var totals = new Dictionary<int, decimal>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                totals[reader.GetInt32(0)] = reader.GetDecimal(1);
            }

            return (IReadOnlyDictionary<int, decimal>)totals;
        });
    }

    public int Add(SupplierDebtPayment payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.SupplierDebtPayment
                    (PaymentCode, SupplierId, CreatedByUserId, PaymentDate, PaymentAmount,
                     PaymentMethod, ReferenceNumber, Status, CancelReason, CancelledByUserId, CancelledAt,
                     Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.SupplierDebtPaymentId
                VALUES
                    (@PaymentCode, @SupplierId, @CreatedByUserId, @PaymentDate, @PaymentAmount,
                     @PaymentMethod, @ReferenceNumber, @Status, @CancelReason, @CancelledByUserId, @CancelledAt,
                     @Notes, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentCode", SqlDbType.NVarChar, payment.PaymentCode);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, payment.SupplierId);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, payment.CreatedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentDate", SqlDbType.DateTime2, payment.PaymentDate);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@PaymentAmount", payment.PaymentAmount);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentMethod", SqlDbType.TinyInt, (byte)payment.PaymentMethod);
            SqlRepositoryHelper.AddParam(cmd, "@ReferenceNumber", SqlDbType.NVarChar, payment.ReferenceNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)payment.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CancelReason", SqlDbType.NVarChar, payment.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, payment.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, payment.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, payment.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, payment.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            payment.SetId(newId);
            return newId;
        });
    }

    public void Update(SupplierDebtPayment payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.SupplierDebtPayment
                SET Status = @Status,
                    CancelReason = @CancelReason,
                    CancelledByUserId = @CancelledByUserId,
                    CancelledAt = @CancelledAt,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE SupplierDebtPaymentId = @SupplierDebtPaymentId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierDebtPaymentId", SqlDbType.Int, payment.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)payment.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CancelReason", SqlDbType.NVarChar, payment.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, payment.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, payment.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, payment.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static SupplierDebtPayment MapPayment(SqlDataReader reader)
    {
        int referenceNumberOrdinal = reader.GetOrdinal("ReferenceNumber");
        int cancelReasonOrdinal = reader.GetOrdinal("CancelReason");
        int cancelledByUserIdOrdinal = reader.GetOrdinal("CancelledByUserId");
        int cancelledAtOrdinal = reader.GetOrdinal("CancelledAt");
        int notesOrdinal = reader.GetOrdinal("Notes");
        int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");

        return new SupplierDebtPayment(
            paymentCode: reader.GetString(reader.GetOrdinal("PaymentCode")),
            paymentDate: reader.GetDateTime(reader.GetOrdinal("PaymentDate")),
            supplierId: reader.GetInt32(reader.GetOrdinal("SupplierId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("CreatedByUserId")),
            paymentAmount: reader.GetDecimal(reader.GetOrdinal("PaymentAmount")),
            paymentMethod: (PaymentMethod)reader.GetByte(reader.GetOrdinal("PaymentMethod")),
            referenceNumber: reader.IsDBNull(referenceNumberOrdinal) ? null : reader.GetString(referenceNumberOrdinal),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("Status")),
            cancelReason: reader.IsDBNull(cancelReasonOrdinal) ? null : reader.GetString(cancelReasonOrdinal),
            cancelledByUserId: reader.IsDBNull(cancelledByUserIdOrdinal) ? null : reader.GetInt32(cancelledByUserIdOrdinal),
            cancelledAt: reader.IsDBNull(cancelledAtOrdinal) ? null : reader.GetDateTime(cancelledAtOrdinal),
            notes: reader.IsDBNull(notesOrdinal) ? null : reader.GetString(notesOrdinal),
            id: reader.GetInt32(reader.GetOrdinal("SupplierDebtPaymentId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal));
    }
}
