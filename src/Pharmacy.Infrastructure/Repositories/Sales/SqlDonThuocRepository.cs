using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho Đơn thuốc Rx &amp; Chi tiết đơn thuốc.
/// </summary>
public sealed class SqlDonThuocRepository : IDonThuocRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDonThuocRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public DonThuoc? GetById(int donThuocId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DonThuocId, MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe,
                       ChanDoan, NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.DonThuoc
                WHERE DonThuocId = @DonThuocId;
                """;

            DonThuoc? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, donThuocId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, doc);
            return doc;
        });
    }

    public DonThuoc? GetByCode(string maDonThuoc, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DonThuocId, MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe,
                       ChanDoan, NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.DonThuoc
                WHERE MaDonThuoc = @MaDonThuoc;
                """;

            DonThuoc? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaDonThuoc", SqlDbType.NVarChar, maDonThuoc.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, doc);
            return doc;
        });
    }

    public IReadOnlyList<DonThuoc> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        PrescriptionStatus? trangThai = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT dt.DonThuocId, dt.MaDonThuoc, dt.KhachHangId, dt.NguoiLapId, dt.BacSiKeDon, dt.CoSoYTe,
                       dt.ChanDoan, dt.NgayKeDon, dt.NgayHetHanDon, dt.NgayLap, dt.TrangThai, dt.GhiChu,
                       dt.CreatedAt, dt.UpdatedAt
                FROM dbo.DonThuoc dt
                WHERE (@FromDate IS NULL OR dt.NgayKeDon >= @FromDate)
                  AND (@ToDate IS NULL OR dt.NgayKeDon <= @ToDate)
                  AND (@KhachHangId IS NULL OR dt.KhachHangId = @KhachHangId)
                  AND (@TrangThai IS NULL OR dt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR dt.MaDonThuoc LIKE @KeywordPattern
                       OR dt.BacSiKeDon LIKE @KeywordPattern
                       OR dt.CoSoYTe LIKE @KeywordPattern
                       OR dt.ChanDoan LIKE @KeywordPattern)
                ORDER BY dt.NgayKeDon DESC, dt.DonThuocId DESC;
                """;

            var docsById = new Dictionary<int, DonThuoc>();
            var ordered = new List<DonThuoc>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, khachHangId, trangThai, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<DonThuoc>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT ct.ChiTietDonThuocId, ct.DonThuocId, ct.ThuocId, ct.SoLuongKe, ct.LieuDung, ct.GhiChuCachDung
                FROM dbo.ChiTietDonThuoc ct
                INNER JOIN dbo.DonThuoc dt ON dt.DonThuocId = ct.DonThuocId
                WHERE (@FromDate IS NULL OR dt.NgayKeDon >= @FromDate)
                  AND (@ToDate IS NULL OR dt.NgayKeDon <= @ToDate)
                  AND (@KhachHangId IS NULL OR dt.KhachHangId = @KhachHangId)
                  AND (@TrangThai IS NULL OR dt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR dt.MaDonThuoc LIKE @KeywordPattern
                       OR dt.BacSiKeDon LIKE @KeywordPattern
                       OR dt.CoSoYTe LIKE @KeywordPattern
                       OR dt.ChanDoan LIKE @KeywordPattern)
                ORDER BY ct.ChiTietDonThuocId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, khachHangId, trangThai, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.DonThuocId, out var owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<DonThuoc>)ordered.AsReadOnly();
        });
    }

    public int Insert(DonThuoc prescription, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.DonThuoc
                    (MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe, ChanDoan,
                     NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt)
                VALUES
                    (@MaDonThuoc, @KhachHangId, @NguoiLapId, @BacSiKeDon, @CoSoYTe, @ChanDoan,
                     @NgayKeDon, @NgayHetHanDon, @NgayLap, @TrangThai, @GhiChu, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaDonThuoc", SqlDbType.NVarChar, prescription.MaDonThuoc);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, prescription.KhachHangId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, prescription.NguoiLapId);
                SqlRepositoryHelper.AddParam(cmd, "@BacSiKeDon", SqlDbType.NVarChar, prescription.BacSiKeDon);
                SqlRepositoryHelper.AddParam(cmd, "@CoSoYTe", SqlDbType.NVarChar, prescription.CoSoYTe);
                SqlRepositoryHelper.AddParam(cmd, "@ChanDoan", SqlDbType.NVarChar, prescription.ChanDoan);
                SqlRepositoryHelper.AddParam(cmd, "@NgayKeDon", SqlDbType.Date, prescription.NgayKeDon);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHetHanDon", SqlDbType.Date, prescription.NgayHetHanDon);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, prescription.NgayLap);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)prescription.TrangThaiDon);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, prescription.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, prescription.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, prescription.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            prescription.SetId(newId);
            InsertLines(conn, tx, prescription);
            return newId;
        });
    }

    public void Update(DonThuoc prescription, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.DonThuoc
                SET BacSiKeDon = @BacSiKeDon,
                    CoSoYTe = @CoSoYTe,
                    ChanDoan = @ChanDoan,
                    NgayKeDon = @NgayKeDon,
                    NgayHetHanDon = @NgayHetHanDon,
                    TrangThai = @TrangThai,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE DonThuocId = @DonThuocId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
                SqlRepositoryHelper.AddParam(cmd, "@BacSiKeDon", SqlDbType.NVarChar, prescription.BacSiKeDon);
                SqlRepositoryHelper.AddParam(cmd, "@CoSoYTe", SqlDbType.NVarChar, prescription.CoSoYTe);
                SqlRepositoryHelper.AddParam(cmd, "@ChanDoan", SqlDbType.NVarChar, prescription.ChanDoan);
                SqlRepositoryHelper.AddParam(cmd, "@NgayKeDon", SqlDbType.Date, prescription.NgayKeDon);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHetHanDon", SqlDbType.Date, prescription.NgayHetHanDon);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)prescription.TrangThaiDon);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, prescription.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, prescription.UpdatedAt ?? DateTime.Now);

                cmd.ExecuteNonQuery();
            }

            const string deleteLinesSql = """
                DELETE FROM dbo.ChiTietDonThuoc
                WHERE DonThuocId = @DonThuocId;
                """;

            using (var delCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(delCmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
                delCmd.ExecuteNonQuery();
            }

            InsertLines(conn, tx, prescription);
        });
    }

    public void UpdateStatus(
        int donThuocId,
        PrescriptionStatus trangThai,
        string? ghiChu,
        DateTime updatedAt,
        IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.DonThuoc
                SET TrangThai = @TrangThai,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE DonThuocId = @DonThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, donThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)trangThai);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, ghiChu);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            cmd.ExecuteNonQuery();
        });
    }

    private void InsertLines(SqlConnection conn, SqlTransaction? tx, DonThuoc prescription)
    {
        const string lineSql = """
            INSERT INTO dbo.ChiTietDonThuoc
                (DonThuocId, ThuocId, SoLuongKe, LieuDung, GhiChuCachDung)
            VALUES
                (@DonThuocId, @ThuocId, @SoLuongKe, @LieuDung, @GhiChuCachDung);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;

        foreach (ChiTietDonThuoc line in prescription.ChiTiet)
        {
            line.AttachToPrescription(prescription.Id);

            using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(lineCmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
            SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.ThuocId);
            SqlRepositoryHelper.AddParam(lineCmd, "@SoLuongKe", SqlDbType.Int, line.SoLuongKe);
            SqlRepositoryHelper.AddParam(lineCmd, "@LieuDung", SqlDbType.NVarChar, line.LieuDung);
            SqlRepositoryHelper.AddParam(lineCmd, "@GhiChuCachDung", SqlDbType.NVarChar, line.GhiChuCachDung);

            int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
            if (line.Id == 0)
            {
                line.SetId(lineId);
            }
        }
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, DonThuoc doc)
    {
        const string linesSql = """
            SELECT ChiTietDonThuocId, DonThuocId, ThuocId, SoLuongKe, LieuDung, GhiChuCachDung
            FROM dbo.ChiTietDonThuoc
            WHERE DonThuocId = @DonThuocId
            ORDER BY ChiTietDonThuocId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@DonThuocId", SqlDbType.Int, doc.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            doc.LoadExistingLineItem(MapLine(lineReader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? khachHangId,
        PrescriptionStatus? trangThai,
        string? keyword)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.Date, fromDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.Date, toDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, khachHangId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static DonThuoc MapHeader(SqlDataReader reader)
    {
        return new DonThuoc(
            maDonThuoc: reader.GetString(1),
            khachHangId: reader.GetInt32(2),
            nguoiLapId: reader.GetInt32(3),
            bacSiKeDon: reader.GetString(4),
            coSoYTe: reader.GetString(5),
            chanDoan: reader.GetString(6),
            ngayKeDon: reader.GetDateTime(7),
            ngayHetHanDon: reader.GetDateTime(8),
            ngayLap: reader.GetDateTime(9),
            trangThaiDon: (PrescriptionStatus)reader.GetByte(10),
            ghiChu: reader.IsDBNull(11) ? null : reader.GetString(11),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(12),
            updatedAt: reader.IsDBNull(13) ? null : reader.GetDateTime(13));
    }

    private static ChiTietDonThuoc MapLine(SqlDataReader reader)
    {
        return new ChiTietDonThuoc(
            donThuocId: reader.GetInt32(1),
            thuocId: reader.GetInt32(2),
            soLuongKe: reader.GetInt32(3),
            lieuDung: reader.GetString(4),
            ghiChuCachDung: reader.IsDBNull(5) ? null : reader.GetString(5),
            id: reader.GetInt32(0));
    }
}
