using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Phiếu nhập kho &amp; Chi tiết (0 N+1 query).
/// </summary>
public sealed class SqlPhieuNhapRepo : IPhieuNhapRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPhieuNhapRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PhieuNhap? GetById(int phieuNhapId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuNhapId, MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId,
                       TrangThai, TongTienNhap, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuNhap
                WHERE PhieuNhapId = @PhieuNhapId;
                """;

            PhieuNhap? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, phieuNhapId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                doc = MapHeader(reader);
            }

            const string linesSql = """
                SELECT ChiTietPhieuNhapId, PhieuNhapId, ThuocId, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap
                FROM dbo.ChiTietPhieuNhap
                WHERE PhieuNhapId = @PhieuNhapId
                ORDER BY ChiTietPhieuNhapId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuNhapId", SqlDbType.Int, phieuNhapId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<PhieuNhap> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuNhapId, MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId,
                       TrangThai, TongTienNhap, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuNhap
                WHERE (@FromDate IS NULL OR NgayLap >= @FromDate)
                  AND (@ToDate IS NULL OR NgayLap <= @ToDate)
                  AND (@NhaCungCapId IS NULL OR NhaCungCapId = @NhaCungCapId)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayLap DESC, PhieuNhapId DESC;
                """;

            var docsById = new Dictionary<int, PhieuNhap>();
            var ordered = new List<PhieuNhap>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, nhaCungCapId, trangThai);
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
                return (IReadOnlyList<PhieuNhap>)ordered;
            }

            const string linesSql = """
                SELECT ct.ChiTietPhieuNhapId, ct.PhieuNhapId, ct.ThuocId, ct.SoLo,
                       ct.NgaySanXuat, ct.HanSuDung, ct.SoLuong, ct.DonGiaNhap
                FROM dbo.ChiTietPhieuNhap ct
                INNER JOIN dbo.PhieuNhap pn ON pn.PhieuNhapId = ct.PhieuNhapId
                WHERE (@FromDate IS NULL OR pn.NgayLap >= @FromDate)
                  AND (@ToDate IS NULL OR pn.NgayLap <= @ToDate)
                  AND (@NhaCungCapId IS NULL OR pn.NhaCungCapId = @NhaCungCapId)
                  AND (@TrangThai IS NULL OR pn.TrangThai = @TrangThai)
                ORDER BY ct.ChiTietPhieuNhapId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(lineCmd, fromDate, toDate, nhaCungCapId, trangThai);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.PhieuNhapId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<PhieuNhap>)ordered;
        });
    }

    public int Add(PhieuNhap phieuNhap, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(phieuNhap);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string insertHeaderSql = """
                INSERT INTO dbo.PhieuNhap
                    (MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId, TrangThai, TongTienNhap, GhiChu, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.PhieuNhapId
                VALUES
                    (@MaPhieuNhap, @NgayLap, @NhaCungCapId, @NguoiLapId, @TrangThai, @TongTienNhap, @GhiChu, @CreatedAt, @UpdatedAt);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuNhap", SqlDbType.NVarChar, phieuNhap.MaPhieuNhap);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, phieuNhap.NgayLap);
                SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, phieuNhap.NhaCungCapId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, phieuNhap.NguoiLapId);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)phieuNhap.TrangThai);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienNhap", phieuNhap.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, phieuNhap.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, phieuNhap.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, phieuNhap.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                phieuNhap.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, phieuNhap.ChiTiet);
            return newId;
        });
    }

    public void Update(PhieuNhap phieuNhap, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(phieuNhap);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PhieuNhap
                SET NhaCungCapId = @NhaCungCapId,
                    TrangThai = @TrangThai,
                    TongTienNhap = @TongTienNhap,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE PhieuNhapId = @PhieuNhapId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, phieuNhap.Id);
                SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, phieuNhap.NhaCungCapId);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)phieuNhap.TrangThai);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienNhap", phieuNhap.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, phieuNhap.GhiChu);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, phieuNhap.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (phieuNhap.TrangThai == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietPhieuNhap WHERE PhieuNhapId = @PhieuNhapId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@PhieuNhapId", SqlDbType.Int, phieuNhap.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, phieuNhap.Id, phieuNhap.ChiTiet);
            }
        });
    }

    public IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? nhaCungCapId = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT pn.PhieuNhapId, pn.MaPhieuNhap, pn.NgayLap,
                       ncc.NhaCungCapId, ncc.MaNCC, ncc.TenNCC, ncc.CongNoHienTai,
                       pn.TrangThai, pn.TongTienNhap,
                       COUNT(ct.ChiTietPhieuNhapId) AS SoDongThuoc
                FROM dbo.PhieuNhap pn
                INNER JOIN dbo.NhaCungCap ncc ON ncc.NhaCungCapId = pn.NhaCungCapId
                LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.PhieuNhapId = pn.PhieuNhapId
                WHERE pn.NgayLap >= @FromDate
                  AND pn.NgayLap <= @ToDate
                  AND (@NhaCungCapId IS NULL OR pn.NhaCungCapId = @NhaCungCapId)
                GROUP BY pn.PhieuNhapId, pn.MaPhieuNhap, pn.NgayLap,
                         ncc.NhaCungCapId, ncc.MaNCC, ncc.TenNCC, ncc.CongNoHienTai,
                         pn.TrangThai, pn.TongTienNhap
                ORDER BY pn.NgayLap DESC, pn.PhieuNhapId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCapId);

            var results = new List<SupplierProcurementReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new SupplierProcurementReportRow(
                    PhieuNhapId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
                    MaPhieuNhap: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
                    NgayLap: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
                    NhaCungCapId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
                    MaNCC: reader.GetString(reader.GetOrdinal("MaNCC")),
                    TenNCC: reader.GetString(reader.GetOrdinal("TenNCC")),
                    CongNoHienTai: reader.GetDecimal(reader.GetOrdinal("CongNoHienTai")),
                    TrangThai: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    TongTienNhap: reader.GetDecimal(reader.GetOrdinal("TongTienNhap")),
                    SoDongThuoc: reader.GetInt32(reader.GetOrdinal("SoDongThuoc"))));
            }

            return (IReadOnlyList<SupplierProcurementReportRow>)results;
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int phieuNhapId,
        IReadOnlyList<ChiTietPhieuNhap> items)
    {
        const string insertLineSql = """
            INSERT INTO dbo.ChiTietPhieuNhap
                (PhieuNhapId, ThuocId, SoLo, NgaySanXuat, HanSuDung, SoLuong, DonGiaNhap)
            OUTPUT INSERTED.ChiTietPhieuNhapId
            VALUES
                (@PhieuNhapId, @ThuocId, @SoLo, @NgaySanXuat, @HanSuDung, @SoLuong, @DonGiaNhap);
            """;

        foreach (var line in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertLineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, phieuNhapId);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, line.ThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLo", SqlDbType.NVarChar, line.SoLo);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySanXuat", SqlDbType.Date, line.NgaySanXuat.Date);
            SqlRepositoryHelper.AddParam(cmd, "@HanSuDung", SqlDbType.Date, line.HanSuDung.Date);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuong", SqlDbType.Int, line.SoLuong);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonGiaNhap", line.DonGiaNhap);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignPhieuNhapId(phieuNhapId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? nhaCungCapId,
        DocumentStatus? trangThai)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCapId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
    }

    private static PhieuNhap MapHeader(SqlDataReader reader)
    {
        return new PhieuNhap(
            maPhieuNhap: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
            ngayLap: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
            nhaCungCapId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            nguoiLapId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            trangThai: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            ghiChu: reader.IsDBNull(reader.GetOrdinal("GhiChu")) ? null : reader.GetString(reader.GetOrdinal("GhiChu")),
            id: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static ChiTietPhieuNhap MapLine(SqlDataReader reader)
    {
        return new ChiTietPhieuNhap(
            thuocId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            soLo: reader.GetString(reader.GetOrdinal("SoLo")),
            ngaySanXuat: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
            hanSuDung: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
            soLuong: reader.GetInt32(reader.GetOrdinal("SoLuong")),
            donGiaNhap: reader.GetDecimal(reader.GetOrdinal("DonGiaNhap")),
            phieuNhapId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            id: reader.GetInt32(reader.GetOrdinal("ChiTietPhieuNhapId")));
    }
}
