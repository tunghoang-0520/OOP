using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.KhuyenMai (BFD 2.4, BR14).
/// </summary>
public sealed class SqlKhuyenMaiRepository : IKhuyenMaiRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlKhuyenMaiRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public KhuyenMai? GetById(int khuyenMaiId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhuyenMaiId, MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam,
                       GiamToiDa, DonToiThieu, NgayBatDau, NgayKetThuc, IsActive, MoTa, CreatedAt, UpdatedAt
                FROM dbo.KhuyenMai
                WHERE KhuyenMaiId = @KhuyenMaiId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@KhuyenMaiId", SqlDbType.Int, khuyenMaiId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public KhuyenMai? GetByCode(string maKhuyenMai, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhuyenMaiId, MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam,
                       GiamToiDa, DonToiThieu, NgayBatDau, NgayKetThuc, IsActive, MoTa, CreatedAt, UpdatedAt
                FROM dbo.KhuyenMai
                WHERE MaKhuyenMai = @MaKhuyenMai;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaKhuyenMai", SqlDbType.NVarChar, maKhuyenMai.Trim().ToUpperInvariant());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<KhuyenMai> Search(
        string? keyword = null,
        PromotionDiscountType? loaiGiamGia = null,
        bool? isActive = null,
        DateTime? effectiveDate = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT KhuyenMaiId, MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam,
                       GiamToiDa, DonToiThieu, NgayBatDau, NgayKetThuc, IsActive, MoTa, CreatedAt, UpdatedAt
                FROM dbo.KhuyenMai
                WHERE (@LoaiGiamGia IS NULL OR LoaiGiamGia = @LoaiGiamGia)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@EffectiveDate IS NULL OR (NgayBatDau <= @EffectiveDate AND NgayKetThuc >= @EffectiveDate))
                  AND (@Keyword IS NULL
                       OR MaKhuyenMai LIKE @KeywordPattern
                       OR TenChuongTrinh LIKE @KeywordPattern
                       OR ISNULL(MoTa, N'') LIKE @KeywordPattern)
                ORDER BY IsActive DESC, NgayKetThuc DESC, MaKhuyenMai ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, loaiGiamGia.HasValue ? (byte)loaiGiamGia.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@EffectiveDate", SqlDbType.Date, effectiveDate?.Date);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<KhuyenMai>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<KhuyenMai>)list.AsReadOnly();
        });
    }

    public int Insert(KhuyenMai promotion, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(promotion);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.KhuyenMai
                    (MaKhuyenMai, TenChuongTrinh, LoaiGiamGia, GiaTriGiam, GiamToiDa,
                     DonToiThieu, NgayBatDau, NgayKetThuc, IsActive, MoTa, CreatedAt, UpdatedAt)
                VALUES
                    (@MaKhuyenMai, @TenChuongTrinh, @LoaiGiamGia, @GiaTriGiam, @GiamToiDa,
                     @DonToiThieu, @NgayBatDau, @NgayKetThuc, @IsActive, @MoTa, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaKhuyenMai", SqlDbType.NVarChar, promotion.MaKhuyenMai);
            SqlRepositoryHelper.AddParam(cmd, "@TenChuongTrinh", SqlDbType.NVarChar, promotion.TenChuongTrinh);
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)promotion.LoaiGiamGia);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaTriGiam", promotion.GiaTriGiam);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiamToiDa", promotion.GiamToiDa);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonToiThieu", promotion.DonToiThieu);
            SqlRepositoryHelper.AddParam(cmd, "@NgayBatDau", SqlDbType.Date, promotion.NgayBatDau.Date);
            SqlRepositoryHelper.AddParam(cmd, "@NgayKetThuc", SqlDbType.Date, promotion.NgayKetThuc.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, promotion.MoTa);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, promotion.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, promotion.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            promotion.SetId(newId);
            return newId;
        });
    }

    public void Update(KhuyenMai promotion, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(promotion);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.KhuyenMai
                SET TenChuongTrinh = @TenChuongTrinh,
                    LoaiGiamGia    = @LoaiGiamGia,
                    GiaTriGiam     = @GiaTriGiam,
                    GiamToiDa      = @GiamToiDa,
                    DonToiThieu    = @DonToiThieu,
                    NgayBatDau     = @NgayBatDau,
                    NgayKetThuc    = @NgayKetThuc,
                    IsActive       = @IsActive,
                    MoTa           = @MoTa,
                    UpdatedAt      = @UpdatedAt
                WHERE KhuyenMaiId = @KhuyenMaiId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@KhuyenMaiId", SqlDbType.Int, promotion.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenChuongTrinh", SqlDbType.NVarChar, promotion.TenChuongTrinh);
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)promotion.LoaiGiamGia);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaTriGiam", promotion.GiaTriGiam);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiamToiDa", promotion.GiamToiDa);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonToiThieu", promotion.DonToiThieu);
            SqlRepositoryHelper.AddParam(cmd, "@NgayBatDau", SqlDbType.Date, promotion.NgayBatDau.Date);
            SqlRepositoryHelper.AddParam(cmd, "@NgayKetThuc", SqlDbType.Date, promotion.NgayKetThuc.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, promotion.MoTa);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, promotion.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private static KhuyenMai Map(SqlDataReader reader)
    {
        return new KhuyenMai(
            maKhuyenMai: reader.GetString(1),
            tenChuongTrinh: reader.GetString(2),
            loaiGiamGia: (PromotionDiscountType)reader.GetByte(3),
            giaTriGiam: reader.GetDecimal(4),
            giamToiDa: reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            donToiThieu: reader.GetDecimal(6),
            ngayBatDau: reader.GetDateTime(7),
            ngayKetThuc: reader.GetDateTime(8),
            isActive: reader.GetBoolean(9),
            moTa: reader.IsDBNull(10) ? null : reader.GetString(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }
}
