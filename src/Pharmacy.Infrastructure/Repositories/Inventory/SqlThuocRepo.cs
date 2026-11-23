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
public sealed class SqlThuocRepo : IThuocRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlThuocRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<NhomThuoc> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null)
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

            var results = new List<NhomThuoc>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapNhomThuoc(reader));
            }

            return (IReadOnlyList<NhomThuoc>)results;
        });
    }

    public NhomThuoc? GetGroupById(int nhomThuocId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhomThuocId, MaNhom, TenNhom, MoTa, IsActive, CreatedAt, UpdatedAt
                FROM dbo.NhomThuoc
                WHERE NhomThuocId = @NhomThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, nhomThuocId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapNhomThuoc(reader) : null;
        });
    }

    public int AddGroup(NhomThuoc nhomThuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(nhomThuoc);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.NhomThuoc (MaNhom, TenNhom, MoTa, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.NhomThuocId
                VALUES (@MaNhom, @TenNhom, @MoTa, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaNhom", SqlDbType.NVarChar, nhomThuoc.MaNhom);
            SqlRepositoryHelper.AddParam(cmd, "@TenNhom", SqlDbType.NVarChar, nhomThuoc.TenNhom);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, nhomThuoc.MoTa);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, nhomThuoc.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, nhomThuoc.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, nhomThuoc.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            nhomThuoc.SetId(newId);
            return newId;
        });
    }

    public void UpdateGroup(NhomThuoc nhomThuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(nhomThuoc);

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
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, nhomThuoc.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenNhom", SqlDbType.NVarChar, nhomThuoc.TenNhom);
            SqlRepositoryHelper.AddParam(cmd, "@MoTa", SqlDbType.NVarChar, nhomThuoc.MoTa);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, nhomThuoc.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, nhomThuoc.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public Thuoc? GetById(int thuocId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapThuoc(reader) : null;
        });
    }

    public Thuoc? GetByCode(string maThuoc, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@MaThuoc", SqlDbType.NVarChar, maThuoc.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapThuoc(reader) : null;
        });
    }

    public ThuocSummaryDto? GetSummaryById(int thuocId, DateTime? asOfDate = null, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapThuocSummary(reader) : null;
        });
    }

    public IReadOnlyList<ThuocSummaryDto> Search(
        string? keyword = null,
        int? nhomThuocId = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, nhomThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, isPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyBelowMinimum", SqlDbType.Bit, onlyBelowMinimum);

            var results = new List<ThuocSummaryDto>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapThuocSummary(reader));
            }

            return (IReadOnlyList<ThuocSummaryDto>)results;
        });
    }

    public int Add(Thuoc thuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(thuoc);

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
            SqlRepositoryHelper.AddParam(cmd, "@MaThuoc", SqlDbType.NVarChar, thuoc.MaThuoc);
            SqlRepositoryHelper.AddParam(cmd, "@TenThuoc", SqlDbType.NVarChar, thuoc.TenThuoc);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, thuoc.NhomThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@HoatChat", SqlDbType.NVarChar, thuoc.HoatChat);
            SqlRepositoryHelper.AddParam(cmd, "@DonViTinh", SqlDbType.NVarChar, thuoc.DonViTinh);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaBanNiemYet", thuoc.GiaBanNiemYet);
            SqlRepositoryHelper.AddParam(cmd, "@DinhMucTonToiThieu", SqlDbType.Int, thuoc.DinhMucTonToiThieu);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, thuoc.IsPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, thuoc.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, thuoc.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, thuoc.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            thuoc.SetId(newId);
            return newId;
        });
    }

    public void Update(Thuoc thuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(thuoc);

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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuoc.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TenThuoc", SqlDbType.NVarChar, thuoc.TenThuoc);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, thuoc.NhomThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@HoatChat", SqlDbType.NVarChar, thuoc.HoatChat);
            SqlRepositoryHelper.AddParam(cmd, "@DonViTinh", SqlDbType.NVarChar, thuoc.DonViTinh);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaBanNiemYet", thuoc.GiaBanNiemYet);
            SqlRepositoryHelper.AddParam(cmd, "@DinhMucTonToiThieu", SqlDbType.Int, thuoc.DinhMucTonToiThieu);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, thuoc.IsPrescriptionOnly);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, thuoc.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, thuoc.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static NhomThuoc MapNhomThuoc(SqlDataReader reader)
    {
        return new NhomThuoc(
            maNhom: reader.GetString(reader.GetOrdinal("MaNhom")),
            tenNhom: reader.GetString(reader.GetOrdinal("TenNhom")),
            moTa: reader.IsDBNull(reader.GetOrdinal("MoTa")) ? null : reader.GetString(reader.GetOrdinal("MoTa")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static Thuoc MapThuoc(SqlDataReader reader)
    {
        return new Thuoc(
            maThuoc: reader.GetString(reader.GetOrdinal("MaThuoc")),
            tenThuoc: reader.GetString(reader.GetOrdinal("TenThuoc")),
            nhomThuocId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            hoatChat: reader.GetString(reader.GetOrdinal("HoatChat")),
            donViTinh: reader.GetString(reader.GetOrdinal("DonViTinh")),
            giaBanNiemYet: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
            dinhMucTonToiThieu: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu")),
            isPrescriptionOnly: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionOnly")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static ThuocSummaryDto MapThuocSummary(SqlDataReader reader)
    {
        return new ThuocSummaryDto(
            ThuocId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            MaThuoc: reader.GetString(reader.GetOrdinal("MaThuoc")),
            TenThuoc: reader.GetString(reader.GetOrdinal("TenThuoc")),
            NhomThuocId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
            HoatChat: reader.GetString(reader.GetOrdinal("HoatChat")),
            DonViTinh: reader.GetString(reader.GetOrdinal("DonViTinh")),
            GiaBanNiemYet: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
            DinhMucTonToiThieu: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu")),
            IsPrescriptionOnly: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionOnly")),
            TongTonKhaDung: reader.GetInt32(reader.GetOrdinal("TongTonKhaDung")),
            IsActive: reader.GetBoolean(reader.GetOrdinal("IsActive")));
    }
}
