using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Nhóm thuốc và Thuốc (0 N+1 query).
/// </summary>
public sealed class SqlDrugRepository : IDrugRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<DrugCategory> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhomThuocId, MaNhom, TenNhom, MoTa, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhomThuoc
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                ORDER BY TenNhom ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);

            var results = new List<DrugCategory>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapDrugGroup(reader));
            }

            return (IReadOnlyList<DrugCategory>)results;
        });
    }

    public DrugCategory? GetGroupById(int drugGroupId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhomThuocId, MaNhom, TenNhom, MoTa, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhomThuoc
                WHERE NhomThuocId = @NhomThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drugGroupId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrugGroup(reader) : null;
        });
    }

    public int AddGroup(DrugCategory drugGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drugGroup);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.NhomThuoc (MaNhom, TenNhom, MoTa, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.NhomThuocId
                VALUES (@MaNhom, @TenNhom, @MoTa, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNhom", SqlDbType.NVarChar, drugGroup.GroupCode);
            SqlRepositoryHelper.AddParam(cmd, "@TenNhom", SqlDbType.NVarChar, drugGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, drugGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drugGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, drugGroup.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drugGroup.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            drugGroup.SetId(newId);
            return newId;
        });
    }

    public void UpdateGroup(DrugCategory drugGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drugGroup);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.NhomThuoc
                SET TenNhom = @TenNhom,
                    MoTa = @MoTa,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE NhomThuocId = @NhomThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drugGroup.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenNhom", SqlDbType.NVarChar, drugGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, drugGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drugGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drugGroup.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public Drug? GetById(int drugId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT ThuocId, MaThuoc, TenThuoc, NhomThuocId, HoatChat, DonViTinh,
                       GiaBanNiemYet, DinhMucTonToiThieu, IsPrescriptionOnly, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Thuoc
                WHERE ThuocId = @ThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrug(reader) : null;
        });
    }

    public Drug? GetByCode(string drugCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT ThuocId, MaThuoc, TenThuoc, NhomThuocId, HoatChat, DonViTinh,
                       GiaBanNiemYet, DinhMucTonToiThieu, IsPrescriptionOnly, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Thuoc
                WHERE MaThuoc = @MaThuoc;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaThuoc", SqlDbType.NVarChar, drugCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrug(reader) : null;
        });
    }

    public DrugSummaryDto? GetSummaryById(int drugId, DateTime? asOfDate = null, IUnitOfWork? uow = null)
    {
        DateTime effectiveDate = (asOfDate ?? DateTime.Today).Date;

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT t.ThuocId, t.MaThuoc, t.TenThuoc, t.NhomThuocId, t.HoatChat, t.DonViTinh,
                       t.GiaBanNiemYet, t.DinhMucTonToiThieu, t.IsPrescriptionOnly, t.IsActive,
                       COALESCE(SUM(CASE
                           WHEN lt.TrangThai = 1 AND lt.HanSuDung > @AsOfDate AND lt.SoLuongTon > 0
                           THEN lt.SoLuongTon ELSE 0 END), 0) AS TongTonKhaDung
                FROM dbo.Thuoc t
                LEFT JOIN dbo.LoThuoc lt ON lt.ThuocId = t.ThuocId
                WHERE t.ThuocId = @ThuocId
                GROUP BY t.ThuocId, t.MaThuoc, t.TenThuoc, t.NhomThuocId, t.HoatChat, t.DonViTinh,
                         t.GiaBanNiemYet, t.DinhMucTonToiThieu, t.IsPrescriptionOnly, t.IsActive;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrugSummary(reader) : null;
        });
    }

    public IReadOnlyList<DrugSummaryDto> Search(
        string? keyword = null,
        int? drugGroupId = null,
        bool? isPrescriptionOnly = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null)
    {
        DateTime effectiveDate = (asOfDate ?? DateTime.Today).Date;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT t.ThuocId, t.MaThuoc, t.TenThuoc, t.NhomThuocId, t.HoatChat, t.DonViTinh,
                       t.GiaBanNiemYet, t.DinhMucTonToiThieu, t.IsPrescriptionOnly, t.IsActive,
                       COALESCE(SUM(CASE
                           WHEN lt.TrangThai = 1 AND lt.HanSuDung > @AsOfDate AND lt.SoLuongTon > 0
                           THEN lt.SoLuongTon ELSE 0 END), 0) AS TongTonKhaDung
                FROM dbo.Thuoc t
                LEFT JOIN dbo.LoThuoc lt ON lt.ThuocId = t.ThuocId
                WHERE (@IncludeInactive = 1 OR t.IsActive = 1)
                  AND (@NhomThuocId IS NULL OR t.NhomThuocId = @NhomThuocId)
                  AND (@IsPrescriptionOnly IS NULL OR t.IsPrescriptionOnly = @IsPrescriptionOnly)
                  AND (@Keyword IS NULL OR t.MaThuoc LIKE @Keyword OR t.TenThuoc LIKE @Keyword OR t.HoatChat LIKE @Keyword)
                GROUP BY t.ThuocId, t.MaThuoc, t.TenThuoc, t.NhomThuocId, t.HoatChat, t.DonViTinh,
                         t.GiaBanNiemYet, t.DinhMucTonToiThieu, t.IsPrescriptionOnly, t.IsActive
                HAVING (@OnlyBelowMinimum = 0 OR COALESCE(SUM(CASE
                           WHEN lt.TrangThai = 1 AND lt.HanSuDung > @AsOfDate AND lt.SoLuongTon > 0
                           THEN lt.SoLuongTon ELSE 0 END), 0) <= t.DinhMucTonToiThieu)
                ORDER BY t.TenThuoc ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, isPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyBelowMinimum", SqlDbType.Bit, onlyBelowMinimum);

            var results = new List<DrugSummaryDto>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapDrugSummary(reader));
            }

            return (IReadOnlyList<DrugSummaryDto>)results;
        });
    }

    public int Add(Drug drug, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drug);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.Thuoc
                    (MaThuoc, TenThuoc, NhomThuocId, HoatChat, DonViTinh, GiaBanNiemYet,
                     DinhMucTonToiThieu, IsPrescriptionOnly, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.ThuocId
                VALUES
                    (@MaThuoc, @TenThuoc, @NhomThuocId, @HoatChat, @DonViTinh, @GiaBanNiemYet,
                     @DinhMucTonToiThieu, @IsPrescriptionOnly, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaThuoc", SqlDbType.NVarChar, drug.DrugCode);
            SqlRepositoryHelper.AddParam(cmd, "@TenThuoc", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drug.DrugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@HoatChat", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@DonViTinh", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaBanNiemYet", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@DinhMucTonToiThieu", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, drug.IsPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, drug.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drug.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            drug.SetId(newId);
            return newId;
        });
    }

    public void Update(Drug drug, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drug);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Thuoc
                SET TenThuoc = @TenThuoc,
                    NhomThuocId = @NhomThuocId,
                    HoatChat = @HoatChat,
                    DonViTinh = @DonViTinh,
                    GiaBanNiemYet = @GiaBanNiemYet,
                    DinhMucTonToiThieu = @DinhMucTonToiThieu,
                    IsPrescriptionOnly = @IsPrescriptionOnly,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE ThuocId = @ThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drug.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenThuoc", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drug.DrugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@HoatChat", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@DonViTinh", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaBanNiemYet", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@DinhMucTonToiThieu", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, drug.IsPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drug.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static DrugCategory MapDrugGroup(SqlDataReader reader)
    {
        return new DrugCategory(
            groupCode: reader.GetString(reader.GetOrdinal("MaNhom")),
            groupName: reader.GetString(reader.GetOrdinal("TenNhom")),
            description: reader.IsDBNull(reader.GetOrdinal("MoTa")) ? null : reader.GetString(reader.GetOrdinal("MoTa")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static Drug MapDrug(SqlDataReader reader)
    {
        return new Drug(
            drugCode: reader.GetString(reader.GetOrdinal("MaThuoc")),
            drugName: reader.GetString(reader.GetOrdinal("TenThuoc")),
            drugGroupId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            activeIngredient: reader.GetString(reader.GetOrdinal("HoatChat")),
            unit: reader.GetString(reader.GetOrdinal("DonViTinh")),
            listPrice: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
            minimumStockLevel: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu")),
            isPrescriptionOnly: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionOnly")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static DrugSummaryDto MapDrugSummary(SqlDataReader reader)
    {
        return new DrugSummaryDto(
            DrugId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            DrugCode: reader.GetString(reader.GetOrdinal("MaThuoc")),
            DrugName: reader.GetString(reader.GetOrdinal("TenThuoc")),
            DrugGroupId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            ActiveIngredient: reader.GetString(reader.GetOrdinal("HoatChat")),
            Unit: reader.GetString(reader.GetOrdinal("DonViTinh")),
            ListPrice: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
            MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu")),
            IsPrescriptionOnly: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionOnly")),
            TotalAvailableStock: reader.GetInt32(reader.GetOrdinal("TongTonKhaDung")),
            IsActive: reader.GetBoolean(reader.GetOrdinal("IsActive")));
    }
}
