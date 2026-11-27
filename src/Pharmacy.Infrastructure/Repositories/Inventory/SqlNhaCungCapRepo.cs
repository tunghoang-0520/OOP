using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Nhà cung cấp (theo dõi công nợ &amp; thông tin liên hệ).
/// </summary>
public sealed class SqlNhaCungCapRepo : INhaCungCapRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlNhaCungCapRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public NhaCungCap? GetById(int supplierId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhaCungCapId, MaNCC, TenNCC, MaSoThue, SoDienThoai, Email, DiaChi,
                       CongNoHienTai, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhaCungCap
                WHERE NhaCungCapId = @NhaCungCapId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplierId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSupplier(reader) : null;
        });
    }

    public NhaCungCap? GetByCode(string supplierCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhaCungCapId, MaNCC, TenNCC, MaSoThue, SoDienThoai, Email, DiaChi,
                       CongNoHienTai, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhaCungCap
                WHERE MaNCC = @MaNCC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNCC", SqlDbType.NVarChar, supplierCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapSupplier(reader) : null;
        });
    }

    public IReadOnlyList<NhaCungCap> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhaCungCapId, MaNCC, TenNCC, MaSoThue, SoDienThoai, Email, DiaChi,
                       CongNoHienTai, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhaCungCap
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                  AND (@Keyword IS NULL OR MaNCC LIKE @Keyword OR TenNCC LIKE @Keyword OR SoDienThoai LIKE @Keyword)
                ORDER BY TenNCC ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);

            var results = new List<NhaCungCap>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapSupplier(reader));
            }

            return (IReadOnlyList<NhaCungCap>)results;
        });
    }

    public int Add(NhaCungCap supplier, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplier);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.NhaCungCap
                    (MaNCC, TenNCC, MaSoThue, SoDienThoai, Email, DiaChi, CongNoHienTai, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.NhaCungCapId
                VALUES
                    (@MaNCC, @TenNCC, @MaSoThue, @SoDienThoai, @Email, @DiaChi, @CongNoHienTai, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNCC", SqlDbType.NVarChar, supplier.SupplierCode);
            SqlRepositoryHelper.AddParam(cmd, "@TenNCC", SqlDbType.NVarChar, supplier.SupplierName);
            SqlRepositoryHelper.AddParam(cmd, "@MaSoThue", SqlDbType.NVarChar, supplier.TaxCode);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, supplier.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, supplier.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, supplier.Address);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CongNoHienTai", supplier.CurrentDebt);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplier.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, supplier.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplier.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            supplier.SetId(newId);
            return newId;
        });
    }

    public void Update(NhaCungCap supplier, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(supplier);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.NhaCungCap
                SET TenNCC = @TenNCC,
                    MaSoThue = @MaSoThue,
                    SoDienThoai = @SoDienThoai,
                    Email = @Email,
                    DiaChi = @DiaChi,
                    CongNoHienTai = @CongNoHienTai,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE NhaCungCapId = @NhaCungCapId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplier.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenNCC", SqlDbType.NVarChar, supplier.SupplierName);
            SqlRepositoryHelper.AddParam(cmd, "@MaSoThue", SqlDbType.NVarChar, supplier.TaxCode);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, supplier.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, supplier.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, supplier.Address);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CongNoHienTai", supplier.CurrentDebt);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, supplier.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, supplier.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static NhaCungCap MapSupplier(SqlDataReader reader)
    {
        return new NhaCungCap(
            supplierCode: reader.GetString(reader.GetOrdinal("MaNCC")),
            supplierName: reader.GetString(reader.GetOrdinal("TenNCC")),
            taxCode: reader.IsDBNull(reader.GetOrdinal("MaSoThue")) ? null : reader.GetString(reader.GetOrdinal("MaSoThue")),
            phoneNumber: reader.IsDBNull(reader.GetOrdinal("SoDienThoai")) ? null : reader.GetString(reader.GetOrdinal("SoDienThoai")),
            email: reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
            address: reader.IsDBNull(reader.GetOrdinal("DiaChi")) ? null : reader.GetString(reader.GetOrdinal("DiaChi")),
            currentDebt: reader.GetDecimal(reader.GetOrdinal("CongNoHienTai")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
