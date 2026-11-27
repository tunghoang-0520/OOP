using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Phiếu xuất hủy &amp; Chi tiết (0 N+1 query).
/// </summary>
public sealed class SqlDisposalReceiptRepository : IDisposalReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDisposalReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public DisposalReceipt? GetById(int disposalReceiptId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuXuatHuyId, MaPhieuXuatHuy, NgayLap, NguoiLapId, NguoiDuyetId, NgayDuyet,
                       LyDoHuy, TrangThai, TongGiaTriThietHai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuXuatHuy
                WHERE PhieuXuatHuyId = @PhieuXuatHuyId;
                """;

            DisposalReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, disposalReceiptId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            const string linesSql = """
                SELECT ChiTietXuatHuyId, PhieuXuatHuyId, LoThuocId, SoLuongHuy, DonGiaVonLichSu
                FROM dbo.ChiTietXuatHuy
                WHERE PhieuXuatHuyId = @PhieuXuatHuyId
                ORDER BY ChiTietXuatHuyId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuXuatHuyId", SqlDbType.Int, disposalReceiptId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<DisposalReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuXuatHuyId, MaPhieuXuatHuy, NgayLap, NguoiLapId, NguoiDuyetId, NgayDuyet,
                       LyDoHuy, TrangThai, TongGiaTriThietHai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuXuatHuy
                WHERE (@FromDate IS NULL OR NgayLap >= @FromDate)
                  AND (@ToDate IS NULL OR NgayLap <= @ToDate)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayLap DESC, PhieuXuatHuyId DESC;
                """;

            var docsById = new Dictionary<int, DisposalReceipt>();
            var ordered = new List<DisposalReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, status);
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
                return (IReadOnlyList<DisposalReceipt>)ordered;
            }

            const string linesSql = """
                SELECT ct.ChiTietXuatHuyId, ct.PhieuXuatHuyId, ct.LoThuocId, ct.SoLuongHuy, ct.DonGiaVonLichSu
                FROM dbo.ChiTietXuatHuy ct
                INNER JOIN dbo.PhieuXuatHuy pxh ON pxh.PhieuXuatHuyId = ct.PhieuXuatHuyId
                WHERE (@FromDate IS NULL OR pxh.NgayLap >= @FromDate)
                  AND (@ToDate IS NULL OR pxh.NgayLap <= @ToDate)
                  AND (@TrangThai IS NULL OR pxh.TrangThai = @TrangThai)
                ORDER BY ct.ChiTietXuatHuyId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.DisposalReceiptId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<DisposalReceipt>)ordered;
        });
    }

    public int Add(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.PhieuXuatHuy
                    (MaPhieuXuatHuy, NgayLap, NguoiLapId, NguoiDuyetId, NgayDuyet, LyDoHuy,
                     TrangThai, TongGiaTriThietHai, GhiChu, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.PhieuXuatHuyId
                VALUES
                    (@MaPhieuXuatHuy, @NgayLap, @NguoiLapId, @NguoiDuyetId, @NgayDuyet, @LyDoHuy,
                     @TrangThai, @TongGiaTriThietHai, @GhiChu, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuXuatHuy", SqlDbType.NVarChar, disposalReceipt.DisposalReceiptCode);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, disposalReceipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, disposalReceipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiDuyetId", SqlDbType.Int, disposalReceipt.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayDuyet", SqlDbType.DateTime2, disposalReceipt.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, disposalReceipt.DisposalReason);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)disposalReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongGiaTriThietHai", disposalReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, disposalReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, disposalReceipt.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, disposalReceipt.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                disposalReceipt.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, disposalReceipt.Items);
            return newId;
        });
    }

    public void Update(DisposalReceipt disposalReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(disposalReceipt);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PhieuXuatHuy
                SET NguoiDuyetId = @NguoiDuyetId,
                    NgayDuyet = @NgayDuyet,
                    LyDoHuy = @LyDoHuy,
                    TrangThai = @TrangThai,
                    TongGiaTriThietHai = @TongGiaTriThietHai,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE PhieuXuatHuyId = @PhieuXuatHuyId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, disposalReceipt.Id);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiDuyetId", SqlDbType.Int, disposalReceipt.ApprovedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayDuyet", SqlDbType.DateTime2, disposalReceipt.ApprovedAt);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, disposalReceipt.DisposalReason);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)disposalReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongGiaTriThietHai", disposalReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, disposalReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, disposalReceipt.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (disposalReceipt.Status == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietXuatHuy WHERE PhieuXuatHuyId = @PhieuXuatHuyId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@PhieuXuatHuyId", SqlDbType.Int, disposalReceipt.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, disposalReceipt.Id, disposalReceipt.Items);
            }
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int disposalReceiptId,
        IReadOnlyList<DisposalReceiptItem> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.ChiTietXuatHuy
                (PhieuXuatHuyId, LoThuocId, SoLuongHuy, DonGiaVonLichSu)
            OUTPUT INSERTED.ChiTietXuatHuyId
            VALUES
                (@PhieuXuatHuyId, @LoThuocId, @SoLuongHuy, @DonGiaVonLichSu);
            """;

        foreach (var line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, disposalReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, line.BatchId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongHuy", SqlDbType.Int, line.DisposedQuantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonGiaVonLichSu", line.HistoricalCostPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignDisposalReceiptId(disposalReceiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static DisposalReceipt MapHeader(SqlDataReader reader)
    {
        return new DisposalReceipt(
            disposalReceiptCode: reader.GetString(reader.GetOrdinal("MaPhieuXuatHuy")),
            documentDate: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            disposalReason: reader.GetString(reader.GetOrdinal("LyDoHuy")),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            approvedByUserId: reader.IsDBNull(reader.GetOrdinal("NguoiDuyetId")) ? null : reader.GetInt32(reader.GetOrdinal("NguoiDuyetId")),
            approvedAt: reader.IsDBNull(reader.GetOrdinal("NgayDuyet")) ? null : reader.GetDateTime(reader.GetOrdinal("NgayDuyet")),
            notes: reader.IsDBNull(reader.GetOrdinal("GhiChu")) ? null : reader.GetString(reader.GetOrdinal("GhiChu")),
            id: reader.GetInt32(reader.GetOrdinal("PhieuXuatHuyId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static DisposalReceiptItem MapLine(SqlDataReader reader)
    {
        return new DisposalReceiptItem(
            batchId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
            disposedQuantity: reader.GetInt32(reader.GetOrdinal("SoLuongHuy")),
            historicalCostPrice: reader.GetDecimal(reader.GetOrdinal("DonGiaVonLichSu")),
            disposalReceiptId: reader.GetInt32(reader.GetOrdinal("PhieuXuatHuyId")),
            id: reader.GetInt32(reader.GetOrdinal("ChiTietXuatHuyId")));
    }
}
