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
public sealed class SqlPhieuXuatHuyRepo : IPhieuXuatHuyRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPhieuXuatHuyRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PhieuXuatHuy? GetById(int phieuXuatHuyId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuXuatHuyId, MaPhieuXuatHuy, NgayLap, NguoiLapId, NguoiDuyetId, NgayDuyet,
                       LyDoHuy, TrangThai, TongGiaTriThietHai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuXuatHuy
                WHERE PhieuXuatHuyId = @PhieuXuatHuyId;
                """;

            PhieuXuatHuy? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, phieuXuatHuyId);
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
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuXuatHuyId", SqlDbType.Int, phieuXuatHuyId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<PhieuXuatHuy> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? trangThai = null,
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

            var docsById = new Dictionary<int, PhieuXuatHuy>();
            var ordered = new List<PhieuXuatHuy>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, trangThai);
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
                return (IReadOnlyList<PhieuXuatHuy>)ordered;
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
                AddFilterParams(lineCmd, fromDate, toDate, trangThai);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.PhieuXuatHuyId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<PhieuXuatHuy>)ordered;
        });
    }

    public int Add(PhieuXuatHuy phieuXuatHuy, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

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
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuXuatHuy", SqlDbType.NVarChar, phieuXuatHuy.MaPhieuXuatHuy);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, phieuXuatHuy.NgayLap);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, phieuXuatHuy.NguoiLapId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiDuyetId", SqlDbType.Int, phieuXuatHuy.NguoiDuyetId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayDuyet", SqlDbType.DateTime2, phieuXuatHuy.NgayDuyet);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, phieuXuatHuy.LyDoHuy);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)phieuXuatHuy.TrangThai);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongGiaTriThietHai", phieuXuatHuy.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, phieuXuatHuy.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, phieuXuatHuy.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, phieuXuatHuy.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                phieuXuatHuy.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, phieuXuatHuy.ChiTiet);
            return newId;
        });
    }

    public void Update(PhieuXuatHuy phieuXuatHuy, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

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
                SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, phieuXuatHuy.Id);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiDuyetId", SqlDbType.Int, phieuXuatHuy.NguoiDuyetId);
                SqlRepositoryHelper.AddParam(cmd, "@NgayDuyet", SqlDbType.DateTime2, phieuXuatHuy.NgayDuyet);
                SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, phieuXuatHuy.LyDoHuy);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)phieuXuatHuy.TrangThai);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongGiaTriThietHai", phieuXuatHuy.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, phieuXuatHuy.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, phieuXuatHuy.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (phieuXuatHuy.TrangThai == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietXuatHuy WHERE PhieuXuatHuyId = @PhieuXuatHuyId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@PhieuXuatHuyId", SqlDbType.Int, phieuXuatHuy.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, phieuXuatHuy.Id, phieuXuatHuy.ChiTiet);
            }
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int phieuXuatHuyId,
        IReadOnlyList<ChiTietXuatHuy> items)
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
            SqlRepositoryHelper.AddParam(cmd, "@PhieuXuatHuyId", SqlDbType.Int, phieuXuatHuyId);
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, line.LoThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongHuy", SqlDbType.Int, line.SoLuongHuy);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonGiaVonLichSu", line.DonGiaVonLichSu);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignPhieuXuatHuyId(phieuXuatHuyId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentStatus? trangThai)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
    }

    private static PhieuXuatHuy MapHeader(SqlDataReader reader)
    {
        return new PhieuXuatHuy(
            maPhieuXuatHuy: reader.GetString(reader.GetOrdinal("MaPhieuXuatHuy")),
            ngayLap: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
            nguoiLapId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            lyDoHuy: reader.GetString(reader.GetOrdinal("LyDoHuy")),
            trangThai: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            nguoiDuyetId: reader.IsDBNull(reader.GetOrdinal("NguoiDuyetId")) ? null : reader.GetInt32(reader.GetOrdinal("NguoiDuyetId")),
            ngayDuyet: reader.IsDBNull(reader.GetOrdinal("NgayDuyet")) ? null : reader.GetDateTime(reader.GetOrdinal("NgayDuyet")),
            ghiChu: reader.IsDBNull(reader.GetOrdinal("GhiChu")) ? null : reader.GetString(reader.GetOrdinal("GhiChu")),
            id: reader.GetInt32(reader.GetOrdinal("PhieuXuatHuyId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static ChiTietXuatHuy MapLine(SqlDataReader reader)
    {
        return new ChiTietXuatHuy(
            loThuocId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
            soLuongHuy: reader.GetInt32(reader.GetOrdinal("SoLuongHuy")),
            donGiaVonLichSu: reader.GetDecimal(reader.GetOrdinal("DonGiaVonLichSu")),
            phieuXuatHuyId: reader.GetInt32(reader.GetOrdinal("PhieuXuatHuyId")),
            id: reader.GetInt32(reader.GetOrdinal("ChiTietXuatHuyId")));
    }
}
