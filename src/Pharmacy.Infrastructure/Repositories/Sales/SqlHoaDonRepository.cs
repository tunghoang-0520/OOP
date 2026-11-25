using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho Hóa đơn &amp; Chi tiết hóa đơn.
/// Tham gia chung SqlUnitOfWork ACID Transaction với phân hệ Kho (TV1) khi bán và hủy hóa đơn.
/// </summary>
public sealed class SqlHoaDonRepository : IHoaDonRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlHoaDonRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public HoaDon? GetById(int hoaDonId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT HoaDonId, MaHoaDon, NgayLap, KhachHangId, DonThuocId, NguoiLapId,
                       PhuongThucThanhToan, MaChienLuocGiamGia, TamTinh, TienGiamGia, TongThanhToan,
                       DiemTichLuyCong, TrangThai, LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.HoaDon
                WHERE HoaDonId = @HoaDonId;
                """;

            HoaDon? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@HoaDonId", SqlDbType.Int, hoaDonId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                invoice = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, invoice);
            return invoice;
        });
    }

    public HoaDon? GetByCode(string maHoaDon, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT HoaDonId, MaHoaDon, NgayLap, KhachHangId, DonThuocId, NguoiLapId,
                       PhuongThucThanhToan, MaChienLuocGiamGia, TamTinh, TienGiamGia, TongThanhToan,
                       DiemTichLuyCong, TrangThai, LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.HoaDon
                WHERE MaHoaDon = @MaHoaDon;
                """;

            HoaDon? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaHoaDon", SqlDbType.NVarChar, maHoaDon.Trim());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                invoice = MapHeader(reader);
            }

            LoadLinesForSingle(conn, tx, invoice);
            return invoice;
        });
    }

    public IReadOnlyList<HoaDon> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        int? nguoiLapId = null,
        DocumentStatus? trangThai = null,
        bool? isPrescriptionSale = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT hd.HoaDonId, hd.MaHoaDon, hd.NgayLap, hd.KhachHangId, hd.DonThuocId, hd.NguoiLapId,
                       hd.PhuongThucThanhToan, hd.MaChienLuocGiamGia, hd.TamTinh, hd.TienGiamGia, hd.TongThanhToan,
                       hd.DiemTichLuyCong, hd.TrangThai, hd.LyDoHuy, hd.NguoiHuyId, hd.NgayHuy, hd.GhiChu,
                       hd.CreatedAt, hd.UpdatedAt
                FROM dbo.HoaDon hd
                LEFT JOIN dbo.KhachHang kh ON kh.KhachHangId = hd.KhachHangId
                WHERE (@FromDate IS NULL OR hd.NgayLap >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR hd.NgayLap < @ToDateExclusive)
                  AND (@KhachHangId IS NULL OR hd.KhachHangId = @KhachHangId)
                  AND (@NguoiLapId IS NULL OR hd.NguoiLapId = @NguoiLapId)
                  AND (@TrangThai IS NULL OR hd.TrangThai = @TrangThai)
                  AND (@IsPrescriptionSale IS NULL
                       OR (@IsPrescriptionSale = 1 AND hd.DonThuocId IS NOT NULL)
                       OR (@IsPrescriptionSale = 0 AND hd.DonThuocId IS NULL))
                  AND (@Keyword IS NULL
                       OR hd.MaHoaDon LIKE @KeywordPattern
                       OR ISNULL(kh.HoTen, N'') LIKE @KeywordPattern
                       OR ISNULL(kh.SoDienThoai, N'') LIKE @KeywordPattern)
                ORDER BY hd.NgayLap DESC, hd.HoaDonId DESC;
                """;

            var invoicesById = new Dictionary<int, HoaDon>();
            var ordered = new List<HoaDon>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, khachHangId, nguoiLapId, trangThai, isPrescriptionSale, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var invoice = MapHeader(reader);
                    invoicesById[invoice.Id] = invoice;
                    ordered.Add(invoice);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<HoaDon>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT ct.ChiTietHoaDonId, ct.HoaDonId, ct.ThuocId, ct.LoThuocId,
                       ct.SoLuong, ct.DonGiaBanLichSu, ct.DonGiaVonLichSu
                FROM dbo.ChiTietHoaDon ct
                INNER JOIN dbo.HoaDon hd ON hd.HoaDonId = ct.HoaDonId
                LEFT JOIN dbo.KhachHang kh ON kh.KhachHangId = hd.KhachHangId
                WHERE (@FromDate IS NULL OR hd.NgayLap >= @FromDate)
                  AND (@ToDateExclusive IS NULL OR hd.NgayLap < @ToDateExclusive)
                  AND (@KhachHangId IS NULL OR hd.KhachHangId = @KhachHangId)
                  AND (@NguoiLapId IS NULL OR hd.NguoiLapId = @NguoiLapId)
                  AND (@TrangThai IS NULL OR hd.TrangThai = @TrangThai)
                  AND (@IsPrescriptionSale IS NULL
                       OR (@IsPrescriptionSale = 1 AND hd.DonThuocId IS NOT NULL)
                       OR (@IsPrescriptionSale = 0 AND hd.DonThuocId IS NULL))
                  AND (@Keyword IS NULL
                       OR hd.MaHoaDon LIKE @KeywordPattern
                       OR ISNULL(kh.HoTen, N'') LIKE @KeywordPattern
                       OR ISNULL(kh.SoDienThoai, N'') LIKE @KeywordPattern)
                ORDER BY ct.ChiTietHoaDonId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, khachHangId, nguoiLapId, trangThai, isPrescriptionSale, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (invoicesById.TryGetValue(line.HoaDonId, out var owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<HoaDon>)ordered.AsReadOnly();
        });
    }

    public int Insert(HoaDon invoice, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.HoaDon
                    (MaHoaDon, NgayLap, KhachHangId, DonThuocId, NguoiLapId, PhuongThucThanhToan,
                     MaChienLuocGiamGia, TamTinh, TienGiamGia, TongThanhToan, DiemTichLuyCong,
                     TrangThai, LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt)
                VALUES
                    (@MaHoaDon, @NgayLap, @KhachHangId, @DonThuocId, @NguoiLapId, @PhuongThucThanhToan,
                     @MaChienLuocGiamGia, @TamTinh, @TienGiamGia, @TongThanhToan, @DiemTichLuyCong,
                     @TrangThai, @LyDoHuy, @NguoiHuyId, @NgayHuy, @GhiChu, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaHoaDon", SqlDbType.NVarChar, invoice.MaHoaDon);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, invoice.NgayLap);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, invoice.KhachHangId);
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, invoice.DonThuocId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, invoice.NguoiLapId);
                SqlRepositoryHelper.AddParam(cmd, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)invoice.PhuongThucThanhToan);
                SqlRepositoryHelper.AddParam(cmd, "@MaChienLuocGiamGia", SqlDbType.NVarChar, invoice.MaChienLuocGiamGia);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TamTinh", invoice.TamTinh);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TienGiamGia", invoice.TienGiamGia);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongThanhToan", invoice.TongThanhToan);
                SqlRepositoryHelper.AddParam(cmd, "@DiemTichLuyCong", SqlDbType.Int, invoice.DiemTichLuyCong);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)invoice.TrangThai);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, invoice.LyDoHuy);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, invoice.NguoiHuyId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, invoice.NgayHuy);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, invoice.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, invoice.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, invoice.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            invoice.SetId(newId);

            const string lineSql = """
                INSERT INTO dbo.ChiTietHoaDon
                    (HoaDonId, ThuocId, LoThuocId, SoLuong, DonGiaBanLichSu, DonGiaVonLichSu)
                VALUES
                    (@HoaDonId, @ThuocId, @LoThuocId, @SoLuong, @DonGiaBanLichSu, @DonGiaVonLichSu);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            foreach (ChiTietHoaDon line in invoice.ChiTiet)
            {
                line.AttachToInvoice(newId);

                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@HoaDonId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.ThuocId);
                SqlRepositoryHelper.AddParam(lineCmd, "@LoThuocId", SqlDbType.Int, line.LoThuocId);
                SqlRepositoryHelper.AddParam(lineCmd, "@SoLuong", SqlDbType.Int, line.SoLuong);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaBanLichSu", line.DonGiaBanLichSu);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaVonLichSu", line.DonGiaVonLichSu);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                if (line.Id == 0)
                {
                    line.SetId(lineId);
                }
            }

            return newId;
        });
    }

    public void UpdateStatusAndCancellation(HoaDon invoice, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.HoaDon
                SET TrangThai = @TrangThai,
                    LyDoHuy = @LyDoHuy,
                    NguoiHuyId = @NguoiHuyId,
                    NgayHuy = @NgayHuy,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE HoaDonId = @HoaDonId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@HoaDonId", SqlDbType.Int, invoice.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)invoice.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, invoice.LyDoHuy);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, invoice.NguoiHuyId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, invoice.NgayHuy);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, invoice.GhiChu);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, invoice.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, HoaDon invoice)
    {
        const string linesSql = """
            SELECT ChiTietHoaDonId, HoaDonId, ThuocId, LoThuocId, SoLuong, DonGiaBanLichSu, DonGiaVonLichSu
            FROM dbo.ChiTietHoaDon
            WHERE HoaDonId = @HoaDonId
            ORDER BY ChiTietHoaDonId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@HoaDonId", SqlDbType.Int, invoice.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            invoice.LoadExistingLineItem(MapLine(lineReader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? khachHangId,
        int? nguoiLapId,
        DocumentStatus? trangThai,
        bool? isPrescriptionSale,
        string? keyword)
    {
        DateTime? toDateExclusive = toDate.HasValue
            ? (toDate.Value.TimeOfDay == TimeSpan.Zero ? toDate.Value.Date.AddDays(1) : toDate.Value.AddSeconds(1))
            : null;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
        SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, khachHangId);
        SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, nguoiLapId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionSale", SqlDbType.Bit, isPrescriptionSale);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static HoaDon MapHeader(SqlDataReader reader)
    {
        return new HoaDon(
            maHoaDon: reader.GetString(1),
            ngayLap: reader.GetDateTime(2),
            nguoiLapId: reader.GetInt32(5),
            khachHangId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            donThuocId: reader.IsDBNull(4) ? null : reader.GetInt32(4),
            phuongThucThanhToan: (PaymentMethod)reader.GetByte(6),
            maChienLuocGiamGia: reader.GetString(7),
            trangThai: (DocumentStatus)reader.GetByte(12),
            tamTinh: reader.GetDecimal(8),
            tienGiamGia: reader.GetDecimal(9),
            tongThanhToan: reader.GetDecimal(10),
            diemTichLuyCong: reader.GetInt32(11),
            lyDoHuy: reader.IsDBNull(13) ? null : reader.GetString(13),
            nguoiHuyId: reader.IsDBNull(14) ? null : reader.GetInt32(14),
            ngayHuy: reader.IsDBNull(15) ? null : reader.GetDateTime(15),
            ghiChu: reader.IsDBNull(16) ? null : reader.GetString(16),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(17),
            updatedAt: reader.IsDBNull(18) ? null : reader.GetDateTime(18));
    }

    private static ChiTietHoaDon MapLine(SqlDataReader reader)
    {
        return new ChiTietHoaDon(
            hoaDonId: reader.GetInt32(1),
            thuocId: reader.GetInt32(2),
            loThuocId: reader.GetInt32(3),
            soLuong: reader.GetInt32(4),
            donGiaBanLichSu: reader.GetDecimal(5),
            donGiaVonLichSu: reader.GetDecimal(6),
            id: reader.GetInt32(0));
    }
}
