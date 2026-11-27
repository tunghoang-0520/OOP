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
public sealed class SqlReturnReceiptRepository : IReturnReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlReturnReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public ReturnReceipt? GetById(int returnDocumentId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuDoiTraId, MaPhieuDoiTra, HoaDonGocId, KhachHangId, NguoiLapId, NgayLap,
                       LoaiGiaoDich, LyDo, TongTienHoan, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuDoiTra
                WHERE PhieuDoiTraId = @PhieuDoiTraId;
                """;

            ReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuDoiTraId", SqlDbType.Int, returnDocumentId);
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

    public ReturnReceipt? GetByCode(string returnDocumentCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuDoiTraId, MaPhieuDoiTra, HoaDonGocId, KhachHangId, NguoiLapId, NgayLap,
                       LoaiGiaoDich, LyDo, TongTienHoan, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuDoiTra
                WHERE MaPhieuDoiTra = @MaPhieuDoiTra;
                """;

            ReturnReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuDoiTra", SqlDbType.NVarChar, returnDocumentCode.Trim());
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

    public IReadOnlyList<ReturnReceipt> GetByOriginalInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null)
    {
        return Search(originalInvoiceId: originalInvoiceId, uow: uow);
    }

    public IReadOnlyDictionary<int, int> GetReturnedQuantitiesByInvoiceId(int originalInvoiceId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, originalInvoiceId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result[reader.GetInt32(0)] = reader.GetInt32(1);
            }

            return (IReadOnlyDictionary<int, int>)result;
        });
    }

    public IReadOnlyList<ReturnReceipt> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? originalInvoiceId = null,
        ReturnExchangeType? transactionType = null,
        DocumentStatus? status = null,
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

            var docsById = new Dictionary<int, ReturnReceipt>();
            var ordered = new List<ReturnReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, originalInvoiceId, transactionType, status, keyword);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    ReturnReceipt doc = MapHeader(reader);
                    docsById[doc.Id] = doc;
                    ordered.Add(doc);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<ReturnReceipt>)ordered.AsReadOnly();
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
                AddSearchParams(lineCmd, fromDate, toDate, originalInvoiceId, transactionType, status, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    ReturnReceiptItem line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.ReturnDocumentId, out ReturnReceipt? owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<ReturnReceipt>)ordered.AsReadOnly();
        });
    }

    public int Insert(ReturnReceipt returnDoc, IUnitOfWork? uow = null)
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
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuDoiTra", SqlDbType.NVarChar, returnDoc.ReturnDocumentCode);
                SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, returnDoc.OriginalInvoiceId);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, returnDoc.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, returnDoc.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, returnDoc.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@LoaiGiaoDich", SqlDbType.TinyInt, (byte)returnDoc.TransactionType);
                SqlRepositoryHelper.AddParam(cmd, "@LyDo", SqlDbType.NVarChar, returnDoc.Reason);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienHoan", returnDoc.TotalRefundAmount);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)returnDoc.Status);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, returnDoc.Notes);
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

            foreach (ReturnReceiptItem line in returnDoc.Items)
            {
                line.AttachToReturn(newId);
                using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuDoiTraId", SqlDbType.Int, newId);
                SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.DrugId);
                SqlRepositoryHelper.AddParam(lineCmd, "@LoThuocId", SqlDbType.Int, line.BatchId);
                SqlRepositoryHelper.AddParam(lineCmd, "@SoLuongTra", SqlDbType.Int, line.ReturnedQuantity);
                SqlRepositoryHelper.AddDecimalParam(lineCmd, "@DonGiaHoanLichSu", line.HistoricalRefundUnitPrice);
                SqlRepositoryHelper.AddParam(lineCmd, "@CoHoanKho", SqlDbType.Bit, line.RestockToInventory);

                int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
                line.SetId(lineId);
            }

            return newId;
        });
    }

    public void UpdateStatus(ReturnReceipt returnDoc, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)returnDoc.Status);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, returnDoc.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, returnDoc.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, ReturnReceipt doc)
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
        int? originalInvoiceId,
        ReturnExchangeType? transactionType,
        DocumentStatus? status,
        string? keyword)
    {
        DateTime? toExclusive = toDate?.Date.AddDays(1);
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toExclusive);
        SqlRepositoryHelper.AddParam(cmd, "@HoaDonGocId", SqlDbType.Int, originalInvoiceId);
        SqlRepositoryHelper.AddParam(cmd, "@LoaiGiaoDich", SqlDbType.TinyInt, transactionType.HasValue ? (byte)transactionType.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static ReturnReceipt MapHeader(SqlDataReader reader)
    {
        return new ReturnReceipt(
            returnDocumentCode: reader.GetString(1),
            originalInvoiceId: reader.GetInt32(2),
            documentDate: reader.GetDateTime(5),
            createdByUserId: reader.GetInt32(4),
            transactionType: (ReturnExchangeType)reader.GetByte(6),
            reason: reader.GetString(7),
            customerId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            totalRefundAmount: reader.GetDecimal(8),
            status: (DocumentStatus)reader.GetByte(9),
            notes: reader.IsDBNull(10) ? null : reader.GetString(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }

    private static ReturnReceiptItem MapLine(SqlDataReader reader)
    {
        return new ReturnReceiptItem(
            drugId: reader.GetInt32(2),
            batchId: reader.GetInt32(3),
            returnedQuantity: reader.GetInt32(4),
            historicalRefundUnitPrice: reader.GetDecimal(5),
            restockToInventory: reader.GetBoolean(6),
            returnDocumentId: reader.GetInt32(1),
            id: reader.GetInt32(0));
    }
}
