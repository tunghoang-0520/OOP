using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho bảng dbo.PhieuDoiTra &amp; dbo.ChiTietDoiTra (BFD 4.3, BR15).
/// </summary>
public sealed class SqlPhieuDoiTraRepository : IPhieuDoiTraRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPhieuDoiTraRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PhieuDoiTra? GetById(int phieuDoiTraId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuDoiTraId, MaPhieuDoiTra, HoaDonGocId, KhachHangId, NguoiLapId, NgayLap,
                       LoaiGiaoDich, LyDo, TongTienHoan, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuDoiTra
                WHERE PhieuDoiTraId = @PhieuDoiTraId;
                """;

            PhieuDoiTra? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuDoiTraId", SqlDbType.Int, phieuDoiTraId);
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

    public PhieuDoiTra? GetByCode(string maPhieuDoiTra, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuDoiTraId, MaPhieuDoiTra, HoaDonGocId, KhachHangId, NguoiLapId, NgayLap,
                       LoaiGiaoDich, LyDo, TongTienHoan, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuDoiTra
                WHERE MaPhieuDoiTra = @MaPhieuDoiTra;
                """;

            PhieuDoiTra? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuDoiTra", SqlDbType.NVarChar, maPhieuDoiTra.Trim());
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

    public IReadOnlyList<PhieuDoiTra> GetByOriginalInvoiceId(int hoaDonGocId, IUnitOfWork? uow = null)
    {
        return Search(hoaDonGocId: hoaDonGocId, uow: uow);
    }

    public IReadOnlyDictionary<int, int> GetReturnedQuantitiesByInvoiceId(int hoaDonGocId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT ct.LoThuocId, SUM(ct.SoLuongTra) AS TongSoLuongTra
                FROM dbo.ChiTietDoiTra ct
                INNER JOIN dbo.PhieuDoiTra pdt ON pdt.PhieuDoiTraId = ct.PhieuDoiTraId
                WHERE pdt.HoaDonGocId = @HoaDonGocId
                  AND pdt.TrangThai = 2
                GROUP BY ct.LoThuocId;
                """;

            var result = new Dictionary<int, int>();
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, hoaDonGocId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result[reader.GetInt32(0)] = reader.GetInt32(1);
            }

            return (IReadOnlyDictionary<int, int>)result;
        });
    }

    public IReadOnlyList<PhieuDoiTra> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? hoaDonGocId = null,
        ReturnExchangeType? loaiGiaoDich = null,
        DocumentStatus? trangThai = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT pdt.PhieuDoiTraId, pdt.MaPhieuDoiTra, pdt.HoaDonGocId, pdt.KhachHangId, pdt.NguoiLapId,
                       pdt.NgayLap, pdt.LoaiGiaoDich, pdt.LyDo, pdt.TongTienHoan, pdt.TrangThai,
                       pdt.GhiChu, pdt.CreatedAt, pdt.UpdatedAt
                FROM dbo.PhieuDoiTra pdt
                INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = pdt.HoaDonGocId
                LEFT JOIN dbo.KhachHang kh ON kh.KhachHangId = pdt.KhachHangId
                WHERE (@FromDate IS NULL OR pdt.NgayLap >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR pdt.NgayLap < @ToDateExclusive)
                  AND (@HoaDonGocId IS NULL OR pdt.HoaDonGocId = @HoaDonGocId)
                  AND (@LoaiGiaoDich IS NULL OR pdt.LoaiGiaoDich = @LoaiGiaoDich)
                  AND (@TrangThai IS NULL OR pdt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR pdt.MaPhieuDoiTra LIKE @KeywordPattern
                       OR hd.MaHoaDon LIKE @KeywordPattern
                       OR pdt.LyDo LIKE @KeywordPattern
                       OR ISNULL(kh.HoTen, N'') LIKE @KeywordPattern)
                ORDER BY pdt.NgayLap DESC, pdt.PhieuDoiTraId DESC;
                """;

            var docsById = new Dictionary<int, PhieuDoiTra>();
            var ordered = new List<PhieuDoiTra>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, hoaDonGocId, loaiGiaoDich, trangThai, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    PhieuDoiTra doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<PhieuDoiTra>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT ct.ChiTietDoiTraId, ct.PhieuDoiTraId, ct.ThuocId, ct.LoThuocId,
                       ct.SoLuongTra, ct.DonGiaHoanLichSu, ct.CoHoanKho
                FROM dbo.ChiTietDoiTra ct
                INNER JOIN dbo.PhieuDoiTra pdt ON pdt.PhieuDoiTraId = ct.PhieuDoiTraId
                INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = pdt.HoaDonGocId
                LEFT JOIN dbo.KhachHang kh ON kh.KhachHangId = pdt.KhachHangId
                WHERE (@FromDate IS NULL OR pdt.NgayLap >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR pdt.NgayLap < @ToDateExclusive)
                  AND (@HoaDonGocId IS NULL OR pdt.HoaDonGocId = @HoaDonGocId)
                  AND (@LoaiGiaoDich IS NULL OR pdt.LoaiGiaoDich = @LoaiGiaoDich)
                  AND (@TrangThai IS NULL OR pdt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR pdt.MaPhieuDoiTra LIKE @KeywordPattern
                       OR hd.MaHoaDon LIKE @KeywordPattern
                       OR pdt.LyDo LIKE @KeywordPattern
                       OR ISNULL(kh.HoTen, N'') LIKE @KeywordPattern)
                ORDER BY ct.ChiTietDoiTraId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, hoaDonGocId, loaiGiaoDich, trangThai, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    ChiTietDoiTra line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.PhieuDoiTraId, out PhieuDoiTra? owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<PhieuDoiTra>)ordered.AsReadOnly();
        });
    }

    public int Insert(PhieuDoiTra returnDoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(returnDoc);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.PhieuDoiTra
                    (MaPhieuDoiTra, HoaDonGocId, KhachHangId, NguoiLapId, NgayLap,
                     LoaiGiaoDich, LyDo, TongTienHoan, TrangThai, GhiChu, CreatedAt, UpdatedAt)
                VALUES
                    (@MaPhieuDoiTra, @HoaDonGocId, @KhachHangId, @NguoiLapId, @NgayLap,
                     @LoaiGiaoDich, @LyDo, @TongTienHoan, @TrangThai, @GhiChu, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuDoiTra", SqlDbType.NVarChar, returnDoc.MaPhieuDoiTra);
                SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, returnDoc.HoaDonGocId);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, returnDoc.KhachHangId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, returnDoc.NguoiLapId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, returnDoc.NgayLap);
                SqlRepositoryHelper.AddParam(cmd, "@LoaiGiaoDich", SqlDbType.TinyInt, (byte)returnDoc.LoaiGiaoDich);
                SqlRepositoryHelper.AddParam(cmd, "@LyDo", SqlDbType.NVarChar, returnDoc.LyDo);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienHoan", returnDoc.TongTienHoan);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)returnDoc.TrangThai);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, returnDoc.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, returnDoc.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, returnDoc.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            returnDoc.SetId(newId);

            const string lineSql = """
                INSERT INTO dbo.ChiTietDoiTra
                    (PhieuDoiTraId, ThuocId, LoThuocId, SoLuongTra, DonGiaHoanLichSu, CoHoanKho)
                VALUES
                    (@PhieuDoiTraId, @ThuocId, @LoThuocId, @SoLuongTra, @DonGiaHoanLichSu, @CoHoanKho);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (ChiTietDoiTra line in returnDoc.ChiTiet)
            {
                line.AttachToReturn(newId);
                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuDoiTraId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.ThuocId);
                SqlRepositoryHelper.AddParam(lineCmd, "@LoThuocId", SqlDbType.Int, line.LoThuocId);
                SqlRepositoryHelper.AddParam(lineCmd, "@SoLuongTra", SqlDbType.Int, line.SoLuongTra);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaHoanLichSu", line.DonGiaHoanLichSu);
                SqlRepositoryHelper.AddParam(lineCmd, "@CoHoanKho", SqlDbType.Bit, line.CoHoanKho);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                line.SetId(lineId);
            }

            return newId;
        });
    }

    public void UpdateStatus(PhieuDoiTra returnDoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(returnDoc);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.PhieuDoiTra
                SET TrangThai = @TrangThai,
                    GhiChu    = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE PhieuDoiTraId = @PhieuDoiTraId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuDoiTraId", SqlDbType.Int, returnDoc.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)returnDoc.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, returnDoc.GhiChu);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, returnDoc.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, PhieuDoiTra doc)
    {
        const string sql = """
            SELECT ChiTietDoiTraId, PhieuDoiTraId, ThuocId, LoThuocId, SoLuongTra, DonGiaHoanLichSu, CoHoanKho
            FROM dbo.ChiTietDoiTra
            WHERE PhieuDoiTraId = @PhieuDoiTraId
            ORDER BY ChiTietDoiTraId ASC;
            """;

        using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(cmd, "@PhieuDoiTraId", SqlDbType.Int, doc.Id);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            doc.LoadExistingLineItem(MapLine(reader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? hoaDonGocId,
        ReturnExchangeType? loaiGiaoDich,
        DocumentStatus? trangThai,
        string? keyword)
    {
        DateTime? toExclusive = toDate?.Date.AddDays(1);
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toExclusive);
        SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, hoaDonGocId);
        SqlRepositoryHelper.AddParam(cmd, "@LoaiGiaoDich", SqlDbType.TinyInt, loaiGiaoDich.HasValue ? (byte)loaiGiaoDich.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static PhieuDoiTra MapHeader(SqlDataReader reader)
    {
        return new PhieuDoiTra(
            maPhieuDoiTra: reader.GetString(1),
            hoaDonGocId: reader.GetInt32(2),
            ngayLap: reader.GetDateTime(5),
            nguoiLapId: reader.GetInt32(4),
            loaiGiaoDich: (ReturnExchangeType)reader.GetByte(6),
            lyDo: reader.GetString(7),
            khachHangId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            tongTienHoan: reader.GetDecimal(8),
            trangThai: (DocumentStatus)reader.GetByte(9),
            ghiChu: reader.IsDBNull(10) ? null : reader.GetString(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }

    private static ChiTietDoiTra MapLine(SqlDataReader reader)
    {
        return new ChiTietDoiTra(
            thuocId: reader.GetInt32(2),
            loThuocId: reader.GetInt32(3),
            soLuongTra: reader.GetInt32(4),
            donGiaHoanLichSu: reader.GetDecimal(5),
            coHoanKho: reader.GetBoolean(6),
            phieuDoiTraId: reader.GetInt32(1),
            id: reader.GetInt32(0));
    }
}
