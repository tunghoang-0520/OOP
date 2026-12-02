using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET 100% Parameterized SQL cho CustomerDebtPayment.
/// </summary>
public sealed class SqlCustomerDebtPaymentRepository : ICustomerDebtPaymentRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlCustomerDebtPaymentRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public CustomerDebtPayment? GetById(int paymentId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerDebtPaymentId, PaymentCode, CustomerId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.CustomerDebtPayment
                WHERE CustomerDebtPaymentId = @CustomerDebtPaymentId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerDebtPaymentId", SqlDbType.Int, paymentId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public CustomerDebtPayment? GetByCode(string paymentCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(paymentCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerDebtPaymentId, PaymentCode, CustomerId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.CustomerDebtPayment
                WHERE PaymentCode = @PaymentCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentCode", SqlDbType.NVarChar, paymentCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public IReadOnlyList<CustomerDebtPayment> Search(
        int? customerId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerDebtPaymentId, PaymentCode, CustomerId, CreatedByUserId, PaymentDate,
                       PaymentAmount, PaymentMethod, ReferenceNumber, Status,
                       CancelReason, CancelledByUserId, CancelledAt, Notes, CreatedAt, UpdatedAt
                FROM dbo.CustomerDebtPayment
                WHERE (@CustomerId IS NULL OR CustomerId = @CustomerId)
                  AND (@FromDate IS NULL OR PaymentDate >= @FromDate)
                  AND (@ToDate IS NULL OR PaymentDate <= @ToDate)
                  AND (@Status IS NULL OR Status = @Status)
                ORDER BY PaymentDate DESC, CustomerDebtPaymentId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customerId);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);

            var results = new List<CustomerDebtPayment>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapPayment(reader));
            }

            return (IReadOnlyList<CustomerDebtPayment>)results;
        });
    }

    public int Insert(CustomerDebtPayment payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.CustomerDebtPayment
                    (PaymentCode, CustomerId, CreatedByUserId, PaymentDate, PaymentAmount,
                     PaymentMethod, ReferenceNumber, Status, CancelReason, CancelledByUserId, CancelledAt,
                     Notes, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.CustomerDebtPaymentId
                VALUES
                    (@PaymentCode, @CustomerId, @CreatedByUserId, @PaymentDate, @PaymentAmount,
                     @PaymentMethod, @ReferenceNumber, @Status, @CancelReason, @CancelledByUserId, @CancelledAt,
                     @Notes, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentCode", SqlDbType.NVarChar, payment.PaymentCode);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, payment.CustomerId);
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

    public void Update(CustomerDebtPayment payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.CustomerDebtPayment
                SET Status = @Status,
                    CancelReason = @CancelReason,
                    CancelledByUserId = @CancelledByUserId,
                    CancelledAt = @CancelledAt,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE CustomerDebtPaymentId = @CustomerDebtPaymentId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerDebtPaymentId", SqlDbType.Int, payment.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)payment.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CancelReason", SqlDbType.NVarChar, payment.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledByUserId", SqlDbType.Int, payment.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@CancelledAt", SqlDbType.DateTime2, payment.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, payment.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static CustomerDebtPayment MapPayment(SqlDataReader reader)
    {
        int referenceNumberOrdinal = reader.GetOrdinal("ReferenceNumber");
        int cancelReasonOrdinal = reader.GetOrdinal("CancelReason");
        int cancelledByUserIdOrdinal = reader.GetOrdinal("CancelledByUserId");
        int cancelledAtOrdinal = reader.GetOrdinal("CancelledAt");
        int notesOrdinal = reader.GetOrdinal("Notes");
        int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");

        return new CustomerDebtPayment(
            paymentCode: reader.GetString(reader.GetOrdinal("PaymentCode")),
            paymentDate: reader.GetDateTime(reader.GetOrdinal("PaymentDate")),
            customerId: reader.GetInt32(reader.GetOrdinal("CustomerId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("CreatedByUserId")),
            paymentAmount: reader.GetDecimal(reader.GetOrdinal("PaymentAmount")),
            paymentMethod: (PaymentMethod)reader.GetByte(reader.GetOrdinal("PaymentMethod")),
            referenceNumber: reader.IsDBNull(referenceNumberOrdinal) ? null : reader.GetString(referenceNumberOrdinal),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("Status")),
            cancelReason: reader.IsDBNull(cancelReasonOrdinal) ? null : reader.GetString(cancelReasonOrdinal),
            cancelledByUserId: reader.IsDBNull(cancelledByUserIdOrdinal) ? null : reader.GetInt32(cancelledByUserIdOrdinal),
            cancelledAt: reader.IsDBNull(cancelledAtOrdinal) ? null : reader.GetDateTime(cancelledAtOrdinal),
            notes: reader.IsDBNull(notesOrdinal) ? null : reader.GetString(notesOrdinal),
            id: reader.GetInt32(reader.GetOrdinal("CustomerDebtPaymentId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal));
    }
}
