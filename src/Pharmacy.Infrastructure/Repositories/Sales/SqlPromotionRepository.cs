using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.Promotion (BFD 2.4, BR14).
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
                SELECT PromotionId, PromotionCode, ProgramName, DiscountType, DiscountValue,
                       MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, IsActive, Description, CreatedAt, UpdatedAt
                FROM dbo.Promotion
                WHERE PromotionId = @PromotionId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PromotionId", SqlDbType.Int, promotionId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public Promotion? GetByCode(string promotionCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT PromotionId, PromotionCode, ProgramName, DiscountType, DiscountValue,
                       MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, IsActive, Description, CreatedAt, UpdatedAt
                FROM dbo.Promotion
                WHERE PromotionCode = @PromotionCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PromotionCode", SqlDbType.NVarChar, promotionCode.Trim().ToUpperInvariant());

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
                SELECT PromotionId, PromotionCode, ProgramName, DiscountType, DiscountValue,
                       MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, IsActive, Description, CreatedAt, UpdatedAt
                FROM dbo.Promotion
                WHERE (@DiscountType IS NULL OR DiscountType = @DiscountType)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@EffectiveDate IS NULL OR (StartDate <= @EffectiveDate AND EndDate >= @EffectiveDate))
                  AND (@Keyword IS NULL
                       OR PromotionCode LIKE @KeywordPattern
                       OR ProgramName LIKE @KeywordPattern
                       OR ISNULL(Description, N'') LIKE @KeywordPattern)
                ORDER BY IsActive DESC, EndDate DESC, PromotionCode ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DiscountType", SqlDbType.TinyInt, discountType.HasValue ? (byte)discountType.Value : null);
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
                INSERT INTO dbo.Promotion
                    (PromotionCode, ProgramName, DiscountType, DiscountValue, MaxDiscountAmount,
                     MinOrderAmount, StartDate, EndDate, IsActive, Description, CreatedAt, UpdatedAt)
                VALUES
                    (@PromotionCode, @ProgramName, @DiscountType, @DiscountValue, @MaxDiscountAmount,
                     @MinOrderAmount, @StartDate, @EndDate, @IsActive, @Description, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PromotionCode", SqlDbType.NVarChar, promotion.PromotionCode);
            SqlRepositoryHelper.AddParam(cmd, "@ProgramName", SqlDbType.NVarChar, promotion.ProgramName);
            SqlRepositoryHelper.AddParam(cmd, "@DiscountType", SqlDbType.TinyInt, (byte)promotion.DiscountType);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DiscountValue", promotion.DiscountValue);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@MaxDiscountAmount", promotion.MaxDiscountAmount);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@MinOrderAmount", promotion.MinOrderAmount);
            SqlRepositoryHelper.AddParam(cmd, "@StartDate", SqlDbType.Date, promotion.StartDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@EndDate", SqlDbType.Date, promotion.EndDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, promotion.Description);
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
                UPDATE dbo.Promotion
                SET ProgramName       = @ProgramName,
                    DiscountType      = @DiscountType,
                    DiscountValue     = @DiscountValue,
                    MaxDiscountAmount = @MaxDiscountAmount,
                    MinOrderAmount    = @MinOrderAmount,
                    StartDate         = @StartDate,
                    EndDate           = @EndDate,
                    IsActive          = @IsActive,
                    Description       = @Description,
                    UpdatedAt         = @UpdatedAt
                WHERE PromotionId = @PromotionId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PromotionId", SqlDbType.Int, promotion.Id);
            SqlRepositoryHelper.AddParam(cmd, "@ProgramName", SqlDbType.NVarChar, promotion.ProgramName);
            SqlRepositoryHelper.AddParam(cmd, "@DiscountType", SqlDbType.TinyInt, (byte)promotion.DiscountType);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DiscountValue", promotion.DiscountValue);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@MaxDiscountAmount", promotion.MaxDiscountAmount);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@MinOrderAmount", promotion.MinOrderAmount);
            SqlRepositoryHelper.AddParam(cmd, "@StartDate", SqlDbType.Date, promotion.StartDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@EndDate", SqlDbType.Date, promotion.EndDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, promotion.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, promotion.Description);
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
