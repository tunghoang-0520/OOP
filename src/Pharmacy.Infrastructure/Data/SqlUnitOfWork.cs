using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Data;

/// <summary>
/// Thực thi Unit of Work quản lý 1 SqlConnection + 1 SqlTransaction xuyên bảng TV1 ↔ TV2 (ACID).
/// </summary>
public sealed class SqlUnitOfWork : IUnitOfWork
{
    private readonly SqlConnectionFactory _connectionFactory;
    private SqlConnection? _connection;
    private SqlTransaction? _transaction;
    private bool _disposed;

    public bool HasActiveTransaction => _transaction is not null;

    public SqlUnitOfWork(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    internal SqlConnection EnsureOpenConnection()
    {
        ThrowIfDisposed();

        try
        {
            if (_connection is null)
            {
                _connection = _connectionFactory.CreateConnection();
            }

            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }

            return _connection;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Không thể mở kết nối tới SQL Server: {ex.Message}", ex);
        }
    }

    internal SqlTransaction? CurrentTransaction
    {
        get
        {
            ThrowIfDisposed();
            return _transaction;
        }
    }

    internal SqlCommand CreateCommand(string sql)
    {
        var connection = EnsureOpenConnection();
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = _connectionFactory.CommandTimeoutSeconds;
        command.Transaction = _transaction;
        return command;
    }

    public void BeginTransaction()
    {
        ThrowIfDisposed();

        if (_transaction is not null)
        {
            throw new BusinessRuleException("Đã tồn tại một giao dịch CSDL đang mở trong UnitOfWork.");
        }

        try
        {
            var connection = EnsureOpenConnection();
            _transaction = connection.BeginTransaction();
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Không thể bắt đầu giao dịch CSDL: {ex.Message}", ex);
        }
    }

    public void Commit()
    {
        ThrowIfDisposed();

        if (_transaction is null)
        {
            throw new BusinessRuleException("Không có giao dịch CSDL nào đang mở để Commit.");
        }

        try
        {
            _transaction.Commit();
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi khi xác nhận (Commit) giao dịch CSDL: {ex.Message}", ex);
        }
        finally
        {
            _transaction.Dispose();
            _transaction = null;
        }
    }

    public void Rollback()
    {
        ThrowIfDisposed();

        if (_transaction is null)
        {
            return;
        }

        try
        {
            if (_transaction.Connection is not null)
            {
                _transaction.Rollback();
            }
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi khi hoàn tác (Rollback) giao dịch CSDL: {ex.Message}", ex);
        }
        finally
        {
            _transaction.Dispose();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _transaction?.Dispose();
        _transaction = null;

        _connection?.Dispose();
        _connection = null;

        _disposed = true;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
