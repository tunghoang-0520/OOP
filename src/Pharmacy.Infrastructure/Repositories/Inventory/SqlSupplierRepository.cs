using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Supplier (theo dõi công nợ &amp; thông tin liên hệ).
/// </summary>
public sealed class SqlSupplierRepository : ISupplierRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlSupplierRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Supplier? GetById(int supplierId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, SupplierCode, SupplierName, TaxCode, ContactPerson,
                       PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Supplier
                WHERE SupplierId = @SupplierId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplierId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSupplier(reader) : null;
        });
    }

    public Supplier? GetByCode(string supplierCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, SupplierCode, SupplierName, TaxCode, ContactPerson,
                       PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Supplier
                WHERE SupplierCode = @SupplierCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierCode", SqlDbType.NVarChar, supplierCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSupplier(reader) : null;
        });
    }

    public IReadOnlyList<Supplier> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, SupplierCode, SupplierName, TaxCode, ContactPerson,
                       PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Supplier
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                  AND (@Keyword IS NULL OR SupplierCode LIKE @Keyword OR SupplierName LIKE @Keyword OR PhoneNumber LIKE @Keyword)
                ORDER BY SupplierName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);

            var results = new List<Supplier>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapSupplier(reader));
            }

            return (IReadOnlyList<Supplier>)results;
        });
    }

    public int Add(Supplier supplier, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplier);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.Supplier
                    (SupplierCode, SupplierName, TaxCode, ContactPerson, PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.SupplierId
                VALUES
                    (@SupplierCode, @SupplierName, @TaxCode, @ContactPerson, @PhoneNumber, @Email, @Address, @PaymentTermDays, @CurrentDebt, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierCode", SqlDbType.NVarChar, supplier.SupplierCode);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierName", SqlDbType.NVarChar, supplier.SupplierName);
            SqlRepositoryHelper.AddParam(cmd, "@TaxCode", SqlDbType.NVarChar, supplier.TaxCode);
            SqlRepositoryHelper.AddParam(cmd, "@ContactPerson", SqlDbType.NVarChar, supplier.ContactPerson);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, supplier.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, supplier.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, supplier.Address);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentTermDays", SqlDbType.Int, supplier.PaymentTermDays);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CurrentDebt", supplier.CurrentDebt);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplier.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, supplier.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplier.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            supplier.SetId(newId);
            return newId;
        });
    }

    public void Update(Supplier supplier, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplier);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Supplier
                SET SupplierName = @SupplierName,
                    TaxCode = @TaxCode,
                    ContactPerson = @ContactPerson,
                    PhoneNumber = @PhoneNumber,
                    Email = @Email,
                    Address = @Address,
                    PaymentTermDays = @PaymentTermDays,
                    CurrentDebt = @CurrentDebt,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE SupplierId = @SupplierId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierId", SqlDbType.Int, supplier.Id);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierName", SqlDbType.NVarChar, supplier.SupplierName);
            SqlRepositoryHelper.AddParam(cmd, "@TaxCode", SqlDbType.NVarChar, supplier.TaxCode);
            SqlRepositoryHelper.AddParam(cmd, "@ContactPerson", SqlDbType.NVarChar, supplier.ContactPerson);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, supplier.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, supplier.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, supplier.Address);
            SqlRepositoryHelper.AddParam(cmd, "@PaymentTermDays", SqlDbType.Int, supplier.PaymentTermDays);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CurrentDebt", supplier.CurrentDebt);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplier.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplier.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static Supplier MapSupplier(SqlDataReader reader)
    {
        int contactOrd = reader.GetOrdinal("ContactPerson");

        return new Supplier(
            supplierCode: reader.GetString(reader.GetOrdinal("SupplierCode")),
            supplierName: reader.GetString(reader.GetOrdinal("SupplierName")),
            taxCode: reader.IsDBNull(reader.GetOrdinal("TaxCode")) ? null : reader.GetString(reader.GetOrdinal("TaxCode")),
            phoneNumber: reader.IsDBNull(reader.GetOrdinal("PhoneNumber")) ? null : reader.GetString(reader.GetOrdinal("PhoneNumber")),
            email: reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
            address: reader.IsDBNull(reader.GetOrdinal("Address")) ? null : reader.GetString(reader.GetOrdinal("Address")),
            currentDebt: reader.GetDecimal(reader.GetOrdinal("CurrentDebt")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("SupplierId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
            contactPerson: reader.IsDBNull(contactOrd) ? null : reader.GetString(contactOrd),
            paymentTermDays: reader.GetInt32(reader.GetOrdinal("PaymentTermDays")));
    }
}
