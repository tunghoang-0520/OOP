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

    public IReadOnlyList<SupplierGroup> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.SupplierGroup
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                ORDER BY GroupName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);

            var results = new List<SupplierGroup>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapSupplierGroup(reader));
            }

            return (IReadOnlyList<SupplierGroup>)results;
        });
    }

    public SupplierGroup? GetGroupById(int supplierGroupId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.SupplierGroup
                WHERE SupplierGroupId = @SupplierGroupId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierGroupId", SqlDbType.Int, supplierGroupId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSupplierGroup(reader) : null;
        });
    }

    public int AddGroup(SupplierGroup supplierGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplierGroup);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.SupplierGroup (GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.SupplierGroupId
                VALUES (@GroupCode, @GroupName, @Description, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@GroupCode", SqlDbType.NVarChar, supplierGroup.GroupCode);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, supplierGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, supplierGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplierGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, supplierGroup.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplierGroup.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            supplierGroup.SetId(newId);
            return newId;
        });
    }

    public void UpdateGroup(SupplierGroup supplierGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplierGroup);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.SupplierGroup
                SET GroupName = @GroupName,
                    Description = @Description,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE SupplierGroupId = @SupplierGroupId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierGroupId", SqlDbType.Int, supplierGroup.Id);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, supplierGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, supplierGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplierGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplierGroup.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public Supplier? GetById(int supplierId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, SupplierGroupId, SupplierCode, SupplierName, TaxCode, ContactPerson,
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
                SELECT SupplierId, SupplierGroupId, SupplierCode, SupplierName, TaxCode, ContactPerson,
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

    public IReadOnlyList<Supplier> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null, int? supplierGroupId = null)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT SupplierId, SupplierGroupId, SupplierCode, SupplierName, TaxCode, ContactPerson,
                       PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Supplier
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                  AND (@SupplierGroupId IS NULL OR SupplierGroupId = @SupplierGroupId)
                  AND (@Keyword IS NULL OR SupplierCode LIKE @Keyword OR SupplierName LIKE @Keyword OR PhoneNumber LIKE @Keyword)
                ORDER BY SupplierName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierGroupId", SqlDbType.Int, supplierGroupId);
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
                    (SupplierGroupId, SupplierCode, SupplierName, TaxCode, ContactPerson, PhoneNumber, Email, Address, PaymentTermDays, CurrentDebt, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.SupplierId
                VALUES
                    (@SupplierGroupId, @SupplierCode, @SupplierName, @TaxCode, @ContactPerson, @PhoneNumber, @Email, @Address, @PaymentTermDays, @CurrentDebt, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SupplierGroupId", SqlDbType.Int, supplier.SupplierGroupId);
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
                SET SupplierGroupId = @SupplierGroupId,
                    SupplierName = @SupplierName,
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
            SqlRepositoryHelper.AddParam(cmd, "@SupplierGroupId", SqlDbType.Int, supplier.SupplierGroupId);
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

    private static SupplierGroup MapSupplierGroup(SqlDataReader reader)
    {
        return new SupplierGroup(
            groupCode: reader.GetString(reader.GetOrdinal("GroupCode")),
            groupName: reader.GetString(reader.GetOrdinal("GroupName")),
            description: reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("SupplierGroupId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static Supplier MapSupplier(SqlDataReader reader)
    {
        int groupOrd = reader.GetOrdinal("SupplierGroupId");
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
            supplierGroupId: reader.IsDBNull(groupOrd) ? null : reader.GetInt32(groupOrd),
            contactPerson: reader.IsDBNull(contactOrd) ? null : reader.GetString(contactOrd),
            paymentTermDays: reader.GetInt32(reader.GetOrdinal("PaymentTermDays")));
    }
}
