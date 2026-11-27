using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Data;

/// <summary>
/// Tiện ích dùng chung cho các SQL Repository để mở kết nối an toàn hoặc dùng chung SqlUnitOfWork.
/// </summary>
internal static class SqlRepositoryHelper
{
    public static TResult ExecuteWithConnection<TResult>(
        SqlConnectionFactory connectionFactory,
        IUnitOfWork? uow,
        Func<SqlConnection, SqlTransaction?, TResult> action)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(action);

        if (uow is not null)
        {
            if (uow is not SqlUnitOfWork sqlUow)
            {
                throw new ArgumentException("IUnitOfWork phải là thực thể SqlUnitOfWork.", nameof(uow));
            }

            try
            {
                var conn = sqlUow.EnsureOpenConnection();
                return action(conn, sqlUow.CurrentTransaction);
            }
            catch (SqlException ex)
            {
                throw new DataAccessException($"Lỗi truy vấn cơ sở dữ liệu: {ex.Message}", ex);
            }
        }

        using var standaloneConn = connectionFactory.CreateConnection();
        try
        {
            standaloneConn.Open();
            return action(standaloneConn, null);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi truy vấn cơ sở dữ liệu: {ex.Message}", ex);
        }
    }

    public static void ExecuteWithConnection(
        SqlConnectionFactory connectionFactory,
        IUnitOfWork? uow,
        Action<SqlConnection, SqlTransaction?> action)
    {
        ExecuteWithConnection(connectionFactory, uow, (conn, tx) =>
        {
            action(conn, tx);
            return true;
        });
    }

    public static SqlCommand CreateCommand(
        SqlConnection connection,
        SqlTransaction? transaction,
        string sql,
        int commandTimeoutSeconds)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        command.CommandTimeout = commandTimeoutSeconds > 0 ? commandTimeoutSeconds : 30;
        return command;
    }

    public static void AddParam(SqlCommand command, string name, SqlDbType dbType, object? value)
    {
        var param = command.Parameters.Add(name, dbType);
        param.Value = value ?? DBNull.Value;
    }

    public static void AddDecimalParam(SqlCommand command, string name, decimal value)
    {
        var param = command.Parameters.Add(name, SqlDbType.Decimal);
        param.Precision = 18;
        param.Scale = 2;
        param.Value = value;
    }

    public static void AddDecimalParam(SqlCommand command, string name, decimal? value)
    {
        var param = command.Parameters.Add(name, SqlDbType.Decimal);
        param.Precision = 18;
        param.Scale = 2;
        param.Value = value.HasValue ? value.Value : DBNull.Value;
    }
}
