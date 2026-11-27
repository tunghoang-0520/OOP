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
public sealed class SqlPromotionRepository : IPromotionRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPromotionRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Promotion? GetById(int promotionId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@KhuyenMaiId", SqlDbType.Int, promotionId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public Promotion? GetByCode(string promotionCode, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@MaKhuyenMai", SqlDbType.NVarChar, promotionCode.Trim().ToUpperInvariant());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<Promotion> Search(
        string? keyword = null,
        PromotionDiscountType? discountType = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, discountType.HasValue ? (byte)discountType.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@EffectiveDate", SqlDbType.Date, effectiveDate?.Date);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<Promotion>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<Promotion>)list.AsReadOnly();
        });
    }

    public int Insert(Promotion promotion, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@MaKhuyenMai", SqlDbType.NVarChar, promotion.PromotionCode);
            SqlRepositoryHelper.AddParam(cmd, "@TenChuongTrinh", SqlDbType.NVarChar, promotion.ProgramName);
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)promotion.DiscountType);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaTriGiam", promotion.DiscountValue);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiamToiDa", promotion.MaxDiscountAmount);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonToiThieu", promotion.MinOrderAmount);
            SqlRepositoryHelper.AddParam(cmd, "@NgayBatDau", SqlDbType.Date, promotion.StartDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@NgayKetThuc", SqlDbType.Date, promotion.EndDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, promotion.Description);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, promotion.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, promotion.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            promotion.SetId(newId);
            return newId;
        });
    }

    public void Update(Promotion promotion, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@TenChuongTrinh", SqlDbType.NVarChar, promotion.ProgramName);
            SqlRepositoryHelper.AddParam(cmd, "@LoaiGiamGia", SqlDbType.TinyInt, (byte)promotion.DiscountType);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaTriGiam", promotion.DiscountValue);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiamToiDa", promotion.MaxDiscountAmount);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonToiThieu", promotion.MinOrderAmount);
            SqlRepositoryHelper.AddParam(cmd, "@NgayBatDau", SqlDbType.Date, promotion.StartDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@NgayKetThuc", SqlDbType.Date, promotion.EndDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, promotion.Description);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, promotion.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private static Promotion Map(SqlDataReader reader)
    {
        return new Promotion(
            promotionCode: reader.GetString(1),
            programName: reader.GetString(2),
            discountType: (PromotionDiscountType)reader.GetByte(3),
            discountValue: reader.GetDecimal(4),
            maxDiscountAmount: reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            minOrderAmount: reader.GetDecimal(6),
            startDate: reader.GetDateTime(7),
            endDate: reader.GetDateTime(8),
            isActive: reader.GetBoolean(9),
            description: reader.IsDBNull(10) ? null : reader.GetString(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }
}
