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

    public NhaCungCap? GetById(int nhaCungCapId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCapId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapNhaCungCap(reader) : null;
        });
    }

    public NhaCungCap? GetByCode(string maNCC, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@MaNCC", SqlDbType.NVarChar, maNCC.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapNhaCungCap(reader) : null;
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
                results.Add(MapNhaCungCap(reader));
            }

            return (IReadOnlyList<NhaCungCap>)results;
        });
    }

    public int Add(NhaCungCap nhaCungCap, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(nhaCungCap);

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
            SqlRepositoryHelper.AddParam(cmd, "@MaNCC", SqlDbType.NVarChar, nhaCungCap.MaNCC);
            SqlRepositoryHelper.AddParam(cmd, "@TenNCC", SqlDbType.NVarChar, nhaCungCap.TenNCC);
            SqlRepositoryHelper.AddParam(cmd, "@MaSoThue", SqlDbType.NVarChar, nhaCungCap.MaSoThue);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, nhaCungCap.SoDienThoai);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, nhaCungCap.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, nhaCungCap.DiaChi);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CongNoHienTai", nhaCungCap.CongNoHienTai);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, nhaCungCap.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, nhaCungCap.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, nhaCungCap.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            nhaCungCap.SetId(newId);
            return newId;
        });
    }

    public void Update(NhaCungCap nhaCungCap, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(nhaCungCap);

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
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCap.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenNCC", SqlDbType.NVarChar, nhaCungCap.TenNCC);
            SqlRepositoryHelper.AddParam(cmd, "@MaSoThue", SqlDbType.NVarChar, nhaCungCap.MaSoThue);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, nhaCungCap.SoDienThoai);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, nhaCungCap.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, nhaCungCap.DiaChi);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@CongNoHienTai", nhaCungCap.CongNoHienTai);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, nhaCungCap.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, nhaCungCap.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static NhaCungCap MapNhaCungCap(SqlDataReader reader)
    {
        return new NhaCungCap(
            maNCC: reader.GetString(reader.GetOrdinal("MaNCC")),
            tenNCC: reader.GetString(reader.GetOrdinal("TenNCC")),
            maSoThue: reader.IsDBNull(reader.GetOrdinal("MaSoThue")) ? null : reader.GetString(reader.GetOrdinal("MaSoThue")),
            soDienThoai: reader.IsDBNull(reader.GetOrdinal("SoDienThoai")) ? null : reader.GetString(reader.GetOrdinal("SoDienThoai")),
            email: reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
            diaChi: reader.IsDBNull(reader.GetOrdinal("DiaChi")) ? null : reader.GetString(reader.GetOrdinal("DiaChi")),
            congNoHienTai: reader.GetDecimal(reader.GetOrdinal("CongNoHienTai")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
