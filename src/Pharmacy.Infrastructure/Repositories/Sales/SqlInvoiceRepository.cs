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
public sealed class SqlInvoiceRepository : IInvoiceRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlInvoiceRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Invoice? GetById(int invoiceId, IUnitOfWork? uow = null)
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

            Invoice? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@HoaDonId", SqlDbType.Int, invoiceId);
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

    public Invoice? GetByCode(string invoiceCode, IUnitOfWork? uow = null)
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

            Invoice? invoice;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaHoaDon", SqlDbType.NVarChar, invoiceCode.Trim());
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

    public IReadOnlyList<Invoice> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        int? createdByUserId = null,
        DocumentStatus? status = null,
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

            var invoicesById = new Dictionary<int, Invoice>();
            var ordered = new List<Invoice>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, customerId, createdByUserId, status, isPrescriptionSale, keyword);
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
                return (IReadOnlyList<Invoice>)ordered.AsReadOnly();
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
                AddSearchParams(lineCmd, fromDate, toDate, customerId, createdByUserId, status, isPrescriptionSale, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (invoicesById.TryGetValue(line.InvoiceId, out var owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<Invoice>)ordered.AsReadOnly();
        });
    }

    public int Insert(Invoice invoice, IUnitOfWork? uow = null)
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
                SqlRepositoryHelper.AddParam(cmd, "@MaHoaDon", SqlDbType.NVarChar, invoice.InvoiceCode);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, invoice.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, invoice.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, invoice.PrescriptionId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, invoice.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)invoice.PaymentMethod);
                SqlRepositoryHelper.AddParam(cmd, "@MaChienLuocGiamGia", SqlDbType.NVarChar, invoice.DiscountStrategyCode);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TamTinh", invoice.Subtotal);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TienGiamGia", invoice.DiscountAmount);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongThanhToan", invoice.TotalAmount);
                SqlRepositoryHelper.AddParam(cmd, "@DiemTichLuyCong", SqlDbType.Int, invoice.EarnedPoints);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)invoice.Status);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, invoice.CancelReason);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, invoice.CancelledByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, invoice.CancelledAt);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, invoice.Notes);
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

            foreach (InvoiceItem line in invoice.Items)
            {
                line.AttachToInvoice(newId);

                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@HoaDonId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.DrugId);
                SqlRepositoryHelper.AddParam(lineCmd, "@LoThuocId", SqlDbType.Int, line.BatchId);
                SqlRepositoryHelper.AddParam(lineCmd, "@SoLuong", SqlDbType.Int, line.Quantity);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaBanLichSu", line.HistoricalUnitPrice);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaVonLichSu", line.HistoricalCostPrice);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                if (line.Id == 0)
                {
                    line.SetId(lineId);
                }
            }

            return newId;
        });
    }

    public void UpdateStatusAndCancellation(Invoice invoice, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)invoice.Status);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, invoice.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, invoice.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, invoice.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, invoice.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, invoice.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, Invoice invoice)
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
        int? customerId,
        int? createdByUserId,
        DocumentStatus? status,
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
        SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, customerId);
        SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, createdByUserId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionSale", SqlDbType.Bit, isPrescriptionSale);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static Invoice MapHeader(SqlDataReader reader)
    {
        return new Invoice(
            invoiceCode: reader.GetString(1),
            documentDate: reader.GetDateTime(2),
            createdByUserId: reader.GetInt32(5),
            customerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            prescriptionId: reader.IsDBNull(4) ? null : reader.GetInt32(4),
            paymentMethod: (PaymentMethod)reader.GetByte(6),
            discountStrategyCode: reader.GetString(7),
            status: (DocumentStatus)reader.GetByte(12),
            subtotal: reader.GetDecimal(8),
            discountAmount: reader.GetDecimal(9),
            totalAmount: reader.GetDecimal(10),
            earnedPoints: reader.GetInt32(11),
            cancelReason: reader.IsDBNull(13) ? null : reader.GetString(13),
            cancelledByUserId: reader.IsDBNull(14) ? null : reader.GetInt32(14),
            cancelledAt: reader.IsDBNull(15) ? null : reader.GetDateTime(15),
            notes: reader.IsDBNull(16) ? null : reader.GetString(16),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(17),
            updatedAt: reader.IsDBNull(18) ? null : reader.GetDateTime(18));
    }

    private static InvoiceItem MapLine(SqlDataReader reader)
    {
        return new InvoiceItem(
            invoiceId: reader.GetInt32(1),
            drugId: reader.GetInt32(2),
            batchId: reader.GetInt32(3),
            quantity: reader.GetInt32(4),
            historicalUnitPrice: reader.GetDecimal(5),
            historicalCostPrice: reader.GetDecimal(6),
            id: reader.GetInt32(0));
    }
}
