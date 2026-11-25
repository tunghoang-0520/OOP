using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dùng chung dbo.NguoiDung.
/// </summary>
public sealed class SqlNguoiDungRepository : INguoiDungRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlNguoiDungRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public NguoiDung? GetById(int nguoiDungId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NguoiDungId, MaNguoiDung, TenDangNhap, MatKhauHash, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NguoiDung
                WHERE NguoiDungId = @NguoiDungId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiDungId", SqlDbType.Int, nguoiDungId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public NguoiDung? GetByUsername(string tenDangNhap, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NguoiDungId, MaNguoiDung, TenDangNhap, MatKhauHash, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NguoiDung
                WHERE TenDangNhap = @TenDangNhap;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@TenDangNhap", SqlDbType.NVarChar, tenDangNhap.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public NguoiDung? GetByCode(string maNguoiDung, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NguoiDungId, MaNguoiDung, TenDangNhap, MatKhauHash, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NguoiDung
                WHERE MaNguoiDung = @MaNguoiDung;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNguoiDung", SqlDbType.NVarChar, maNguoiDung.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<NguoiDung> Search(
        string? keyword = null,
        UserRole? vaiTro = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NguoiDungId, MaNguoiDung, TenDangNhap, MatKhauHash, HoTen,
                       SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NguoiDung
                WHERE (@VaiTro IS NULL OR VaiTro = @VaiTro)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR MaNguoiDung LIKE @KeywordPattern
                       OR TenDangNhap LIKE @KeywordPattern
                       OR HoTen LIKE @KeywordPattern
                       OR ISNULL(SoDienThoai, N'') LIKE @KeywordPattern)
                ORDER BY VaiTro ASC, MaNguoiDung ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@VaiTro", SqlDbType.TinyInt, vaiTro.HasValue ? (byte)vaiTro.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<NguoiDung>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<NguoiDung>)list.AsReadOnly();
        });
    }

    public int Insert(NguoiDung user, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.NguoiDung
                    (MaNguoiDung, TenDangNhap, MatKhauHash, HoTen, SoDienThoai, Email, DiaChi, VaiTro, IsActive, CreatedAt, UpdatedAt)
                VALUES
                    (@MaNguoiDung, @TenDangNhap, @MatKhauHash, @HoTen, @SoDienThoai, @Email, @DiaChi, @VaiTro, @IsActive, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNguoiDung", SqlDbType.NVarChar, user.MaNguoiDung);
            SqlRepositoryHelper.AddParam(cmd, "@TenDangNhap", SqlDbType.NVarChar, user.TenDangNhap);
            SqlRepositoryHelper.AddParam(cmd, "@MatKhauHash", SqlDbType.NVarChar, user.MatKhauHash);
            SqlRepositoryHelper.AddParam(cmd, "@HoTen", SqlDbType.NVarChar, user.HoTen);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, user.SoDienThoai);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, user.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, user.DiaChi);
            SqlRepositoryHelper.AddParam(cmd, "@VaiTro", SqlDbType.TinyInt, (byte)user.VaiTro);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, user.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, user.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, user.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            user.SetId(newId);
            return newId;
        });
    }

    public void Update(NguoiDung user, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.NguoiDung
                SET MatKhauHash = @MatKhauHash,
                    HoTen = @HoTen,
                    SoDienThoai = @SoDienThoai,
                    Email = @Email,
                    DiaChi = @DiaChi,
                    VaiTro = @VaiTro,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE NguoiDungId = @NguoiDungId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiDungId", SqlDbType.Int, user.Id);
            SqlRepositoryHelper.AddParam(cmd, "@MatKhauHash", SqlDbType.NVarChar, user.MatKhauHash);
            SqlRepositoryHelper.AddParam(cmd, "@HoTen", SqlDbType.NVarChar, user.HoTen);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, user.SoDienThoai);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, user.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, user.DiaChi);
            SqlRepositoryHelper.AddParam(cmd, "@VaiTro", SqlDbType.TinyInt, (byte)user.VaiTro);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, user.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, user.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private static NguoiDung Map(SqlDataReader reader)
    {
        return new NguoiDung(
            maNguoiDung: reader.GetString(1),
            tenDangNhap: reader.GetString(2),
            matKhauHash: reader.GetString(3),
            hoTen: reader.GetString(4),
            vaiTro: (UserRole)reader.GetByte(8),
            soDienThoai: reader.IsDBNull(5) ? null : reader.GetString(5),
            email: reader.IsDBNull(6) ? null : reader.GetString(6),
            diaChi: reader.IsDBNull(7) ? null : reader.GetString(7),
            isActive: reader.GetBoolean(9),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(10),
            updatedAt: reader.IsDBNull(11) ? null : reader.GetDateTime(11));
    }
}
