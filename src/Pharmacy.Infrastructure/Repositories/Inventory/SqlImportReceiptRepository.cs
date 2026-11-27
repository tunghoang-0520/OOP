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
public sealed class SqlImportReceiptRepository : IImportReceiptRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlImportReceiptRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public ImportReceipt? GetById(int importReceiptId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT PhieuNhapId, MaPhieuNhap, NgayLap, NhaCungCapId, NguoiLapId,
                       TrangThai, TongTienNhap, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuNhap
                WHERE PhieuNhapId = @PhieuNhapId;
                """;

            ImportReceipt? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, importReceiptId);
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
                SqlRepositoryHelper.AddParam(lineCmd, "@PhieuNhapId", SqlDbType.Int, importReceiptId);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    doc.AddRehydratedLineItem(MapLine(lineReader));
                }
            }

            return doc;
        });
    }

    public IReadOnlyList<ImportReceipt> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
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

            var docsById = new Dictionary<int, ImportReceipt>();
            var ordered = new List<ImportReceipt>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddFilterParams(cmd, fromDate, toDate, supplierId, status);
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
                return (IReadOnlyList<ImportReceipt>)ordered;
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
                AddFilterParams(lineCmd, fromDate, toDate, supplierId, status);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.ImportReceiptId, out var parent))
                    {
                        parent.AddRehydratedLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<ImportReceipt>)ordered;
        });
    }

    public int Add(ImportReceipt importReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(importReceipt);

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
                SqlRepositoryHelper.AddParam(cmd, "@MaPhieuNhap", SqlDbType.NVarChar, importReceipt.ImportReceiptCode);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, importReceipt.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, importReceipt.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, importReceipt.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)importReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienNhap", importReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, importReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, importReceipt.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, importReceipt.UpdatedAt);

                newId = (int)cmd.ExecuteScalar()!;
                importReceipt.SetId(newId);
            }

            InsertLineItems(conn, tx, newId, importReceipt.Items);
            return newId;
        });
    }

    public void Update(ImportReceipt importReceipt, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(importReceipt);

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
                SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, importReceipt.Id);
                SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, importReceipt.SupplierId);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)importReceipt.Status);
                SqlRepositoryHelper.AddDecimalParam(cmd, "@TongTienNhap", importReceipt.CalculateTotalAmount());
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, importReceipt.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, importReceipt.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            if (importReceipt.Status == DocumentStatus.Draft)
            {
                const string deleteLinesSql = "DELETE FROM dbo.ChiTietPhieuNhap WHERE PhieuNhapId = @PhieuNhapId;";
                using var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(deleteCmd, "@PhieuNhapId", SqlDbType.Int, importReceipt.Id);
                deleteCmd.ExecuteNonQuery();

                InsertLineItems(conn, tx, importReceipt.Id, importReceipt.Items);
            }
        });
    }

    public IReadOnlyList<SupplierProcurementReportRow> GetProcurementReportRows(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplierId);

            var results = new List<SupplierProcurementReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new SupplierProcurementReportRow(
                    ImportReceiptId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
                    ImportReceiptCode: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
                    DocumentDate: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
                    SupplierId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
                    SupplierCode: reader.GetString(reader.GetOrdinal("MaNCC")),
                    SupplierName: reader.GetString(reader.GetOrdinal("TenNCC")),
                    CurrentDebt: reader.GetDecimal(reader.GetOrdinal("CongNoHienTai")),
                    Status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    TotalImportAmount: reader.GetDecimal(reader.GetOrdinal("TongTienNhap")),
                    LineCount: reader.GetInt32(reader.GetOrdinal("SoDongThuoc"))));
            }

            return (IReadOnlyList<SupplierProcurementReportRow>)results;
        });
    }

    private void InsertLineItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int importReceiptId,
        IReadOnlyList<ImportReceiptItem> items)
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
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, importReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLo", SqlDbType.NVarChar, line.BatchNumber);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySanXuat", SqlDbType.Date, line.ManufactureDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@HanSuDung", SqlDbType.Date, line.ExpiryDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuong", SqlDbType.Int, line.Quantity);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@DonGiaNhap", line.UnitImportPrice);

            int lineId = (int)cmd.ExecuteScalar()!;
            line.AssignImportReceiptId(importReceiptId);
            line.SetId(lineId);
        }
    }

    private static void AddFilterParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? supplierId,
        DocumentStatus? status)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
        SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplierId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
    }

    private static ImportReceipt MapHeader(SqlDataReader reader)
    {
        return new ImportReceipt(
            importReceiptCode: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
            documentDate: reader.GetDateTime(reader.GetOrdinal("NgayLap")),
            supplierId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            notes: reader.IsDBNull(reader.GetOrdinal("GhiChu")) ? null : reader.GetString(reader.GetOrdinal("GhiChu")),
            id: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static ImportReceiptItem MapLine(SqlDataReader reader)
    {
        return new ImportReceiptItem(
            drugId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            batchNumber: reader.GetString(reader.GetOrdinal("SoLo")),
            manufactureDate: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
            expiryDate: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
            quantity: reader.GetInt32(reader.GetOrdinal("SoLuong")),
            unitImportPrice: reader.GetDecimal(reader.GetOrdinal("DonGiaNhap")),
            importReceiptId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            id: reader.GetInt32(reader.GetOrdinal("ChiTietPhieuNhapId")));
    }
}
