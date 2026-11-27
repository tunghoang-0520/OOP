using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.KhachHang.
/// Hỗ trợ tham gia IUnitOfWork ACID Transaction xuyên phân hệ khi tích/trừ điểm (BR10).
/// </summary>
public sealed class SqlKhachHangRepository : IKhachHangRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlKhachHangRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public KhachHang? GetById(int customerId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhachHangId, MaKhachHang, HoTen, SoDienThoai, Email, DiaChi,
                       NgaySinh, TienSuDiUng, DiemTichLuy, HangThanhVien, IsActive, CreatedAt, UpdatedAt
                FROM dbo.KhachHang
                WHERE KhachHangId = @KhachHangId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, customerId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public KhachHang? GetByCode(string customerCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhachHangId, MaKhachHang, HoTen, SoDienThoai, Email, DiaChi,
                       NgaySinh, TienSuDiUng, DiemTichLuy, HangThanhVien, IsActive, CreatedAt, UpdatedAt
                FROM dbo.KhachHang
                WHERE MaKhachHang = @MaKhachHang;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaKhachHang", SqlDbType.NVarChar, customerCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public KhachHang? GetByPhone(string phoneNumber, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT TOP (1) KhachHangId, MaKhachHang, HoTen, SoDienThoai, Email, DiaChi,
                       NgaySinh, TienSuDiUng, DiemTichLuy, HangThanhVien, IsActive, CreatedAt, UpdatedAt
                FROM dbo.KhachHang
                WHERE SoDienThoai = @SoDienThoai
                ORDER BY KhachHangId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, phoneNumber.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<KhachHang> Search(
        string? keyword = null,
        CustomerTier? memberTier = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhachHangId, MaKhachHang, HoTen, SoDienThoai, Email, DiaChi,
                       NgaySinh, TienSuDiUng, DiemTichLuy, HangThanhVien, IsActive, CreatedAt, UpdatedAt
                FROM dbo.KhachHang
                WHERE (@HangThanhVien IS NULL OR HangThanhVien = @HangThanhVien)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR MaKhachHang LIKE @KeywordPattern
                       OR HoTen LIKE @KeywordPattern
                       OR ISNULL(SoDienThoai, N'') LIKE @KeywordPattern
                       OR ISNULL(TienSuDiUng, N'') LIKE @KeywordPattern)
                ORDER BY DiemTichLuy DESC, MaKhachHang ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@HangThanhVien", SqlDbType.TinyInt, memberTier.HasValue ? (byte)memberTier.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<KhachHang>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<KhachHang>)list.AsReadOnly();
        });
    }

    public int Insert(KhachHang customer, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.KhachHang
                    (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi, NgaySinh, TienSuDiUng,
                     DiemTichLuy, HangThanhVien, IsActive, CreatedAt, UpdatedAt)
                VALUES
                    (@MaKhachHang, @HoTen, @SoDienThoai, @Email, @DiaChi, @NgaySinh, @TienSuDiUng,
                     @DiemTichLuy, @HangThanhVien, @IsActive, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaKhachHang", SqlDbType.NVarChar, customer.CustomerCode);
            SqlRepositoryHelper.AddParam(cmd, "@HoTen", SqlDbType.NVarChar, customer.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, customer.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, customer.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, customer.Address);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySinh", SqlDbType.Date, customer.DateOfBirth);
            SqlRepositoryHelper.AddParam(cmd, "@TienSuDiUng", SqlDbType.NVarChar, customer.AllergyHistory);
            SqlRepositoryHelper.AddParam(cmd, "@DiemTichLuy", SqlDbType.Int, customer.LoyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@HangThanhVien", SqlDbType.TinyInt, (byte)customer.MemberTier);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, customer.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, customer.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, customer.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            customer.SetId(newId);
            return newId;
        });
    }

    public void Update(KhachHang customer, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(customer);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.KhachHang
                SET HoTen = @HoTen,
                    SoDienThoai = @SoDienThoai,
                    Email = @Email,
                    DiaChi = @DiaChi,
                    NgaySinh = @NgaySinh,
                    TienSuDiUng = @TienSuDiUng,
                    DiemTichLuy = @DiemTichLuy,
                    HangThanhVien = @HangThanhVien,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE KhachHangId = @KhachHangId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, customer.Id);
            SqlRepositoryHelper.AddParam(cmd, "@HoTen", SqlDbType.NVarChar, customer.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@SoDienThoai", SqlDbType.NVarChar, customer.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, customer.Email);
            SqlRepositoryHelper.AddParam(cmd, "@DiaChi", SqlDbType.NVarChar, customer.Address);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySinh", SqlDbType.Date, customer.DateOfBirth);
            SqlRepositoryHelper.AddParam(cmd, "@TienSuDiUng", SqlDbType.NVarChar, customer.AllergyHistory);
            SqlRepositoryHelper.AddParam(cmd, "@DiemTichLuy", SqlDbType.Int, customer.LoyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@HangThanhVien", SqlDbType.TinyInt, (byte)customer.MemberTier);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, customer.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, customer.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    public void UpdateLoyalty(
        int customerId,
        int loyaltyPoints,
        CustomerTier memberTier,
        DateTime updatedAt,
        IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.KhachHang
                SET DiemTichLuy = @DiemTichLuy,
                    HangThanhVien = @HangThanhVien,
                    UpdatedAt = @UpdatedAt
                WHERE KhachHangId = @KhachHangId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, customerId);
            SqlRepositoryHelper.AddParam(cmd, "@DiemTichLuy", SqlDbType.Int, loyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@HangThanhVien", SqlDbType.TinyInt, (byte)memberTier);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            cmd.ExecuteNonQuery();
        });
    }

    private static KhachHang Map(SqlDataReader reader)
    {
        return new KhachHang(
            customerCode: reader.GetString(1),
            fullName: reader.GetString(2),
            phoneNumber: reader.IsDBNull(3) ? null : reader.GetString(3),
            email: reader.IsDBNull(4) ? null : reader.GetString(4),
            address: reader.IsDBNull(5) ? null : reader.GetString(5),
            dateOfBirth: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            allergyHistory: reader.IsDBNull(7) ? null : reader.GetString(7),
            loyaltyPoints: reader.GetInt32(8),
            memberTier: (CustomerTier)reader.GetByte(9),
            isActive: reader.GetBoolean(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }
}
