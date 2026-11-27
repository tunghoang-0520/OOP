using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho Lô thuốc (tối ưu truy vấn FEFO &amp; báo cáo BC01).
/// </summary>
public sealed class SqlLoThuocRepo : ILoThuocRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlLoThuocRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public LoThuoc? GetById(int loThuocId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt
                FROM dbo.LoThuoc
                WHERE LoThuocId = @LoThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, loThuocId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapLoThuoc(reader) : null;
        });
    }

    public IReadOnlyList<LoThuoc> GetSellableBatchesByDrugId(int thuocId, DateTime saleDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt
                FROM dbo.LoThuoc
                WHERE ThuocId = @ThuocId
                  AND TrangThai = 1
                  AND HanSuDung > @SaleDate
                  AND SoLuongTon > 0
                ORDER BY HanSuDung ASC, LoThuocId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);
            SqlRepositoryHelper.AddParam(cmd, "@SaleDate", SqlDbType.Date, saleDate.Date);

            var results = new List<LoThuoc>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapLoThuoc(reader));
            }

            return (IReadOnlyList<LoThuoc>)results;
        });
    }

    public IReadOnlyList<LoThuoc> GetByPhieuNhapId(int phieuNhapId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt
                FROM dbo.LoThuoc
                WHERE PhieuNhapId = @PhieuNhapId
                ORDER BY LoThuocId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, phieuNhapId);

            var results = new List<LoThuoc>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapLoThuoc(reader));
            }

            return (IReadOnlyList<LoThuoc>)results;
        });
    }

    public IReadOnlyList<LoThuoc> GetBatchesWithStock(IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt
                FROM dbo.LoThuoc
                WHERE SoLuongTon > 0 AND TrangThai <> 4
                ORDER BY HanSuDung ASC, LoThuocId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);

            var results = new List<LoThuoc>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapLoThuoc(reader));
            }

            return (IReadOnlyList<LoThuoc>)results;
        });
    }

    public IReadOnlyList<StockBatchReportRow> GetStockReportRows(
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT lt.LoThuocId, lt.ThuocId, t.MaThuoc, t.TenThuoc, nt.TenNhom, t.HoatChat, t.DonViTinh,
                       lt.SoLo, lt.NgaySanXuat, lt.HanSuDung, lt.SoLuongNhapBanDau, lt.SoLuongTon,
                       lt.GiaNhapLichSu, t.GiaBanNiemYet, lt.TrangThai, t.DinhMucTonToiThieu
                FROM dbo.LoThuoc lt
                INNER JOIN dbo.Thuoc t ON t.ThuocId = lt.ThuocId
                INNER JOIN dbo.NhomThuoc nt ON nt.NhomThuocId = t.NhomThuocId
                WHERE (@ThuocId IS NULL OR lt.ThuocId = @ThuocId)
                  AND (@NhomThuocId IS NULL OR t.NhomThuocId = @NhomThuocId)
                  AND (@TrangThai IS NULL OR lt.TrangThai = @TrangThai)
                ORDER BY lt.HanSuDung ASC, t.TenThuoc ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, nhomThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);

            var results = new List<StockBatchReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new StockBatchReportRow(
                    LoThuocId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
                    ThuocId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
                    MaThuoc: reader.GetString(reader.GetOrdinal("MaThuoc")),
                    TenThuoc: reader.GetString(reader.GetOrdinal("TenThuoc")),
                    TenNhom: reader.GetString(reader.GetOrdinal("TenNhom")),
                    HoatChat: reader.GetString(reader.GetOrdinal("HoatChat")),
                    DonViTinh: reader.GetString(reader.GetOrdinal("DonViTinh")),
                    SoLo: reader.GetString(reader.GetOrdinal("SoLo")),
                    NgaySanXuat: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
                    HanSuDung: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
                    SoLuongNhapBanDau: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
                    SoLuongTon: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
                    GiaNhapLichSu: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
                    GiaBanNiemYet: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
                    TrangThai: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    DinhMucTonToiThieu: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<StockBatchReportRow>)results;
        });
    }

    public IReadOnlyList<BatchManagementRow> GetBatchManagementRows(
        string? keyword = null,
        int? thuocId = null,
        int? nhomThuocId = null,
        BatchStatus? trangThai = null,
        bool onlyInStock = false,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT lt.LoThuocId, lt.ThuocId, t.MaThuoc, t.TenThuoc, t.NhomThuocId, nt.TenNhom,
                       t.HoatChat, t.DonViTinh, lt.PhieuNhapId, pn.MaPhieuNhap, pn.NgayLap AS NgayNhap,
                       ncc.MaNCC, ncc.TenNCC, lt.SoLo, lt.NgaySanXuat, lt.HanSuDung,
                       lt.SoLuongNhapBanDau, lt.SoLuongTon, lt.GiaNhapLichSu, t.GiaBanNiemYet,
                       lt.TrangThai, t.DinhMucTonToiThieu
                FROM dbo.LoThuoc lt
                INNER JOIN dbo.Thuoc t ON t.ThuocId = lt.ThuocId
                INNER JOIN dbo.NhomThuoc nt ON nt.NhomThuocId = t.NhomThuocId
                INNER JOIN dbo.PhieuNhap pn ON pn.PhieuNhapId = lt.PhieuNhapId
                INNER JOIN dbo.NhaCungCap ncc ON ncc.NhaCungCapId = pn.NhaCungCapId
                WHERE (@Keyword IS NULL
                       OR lt.SoLo LIKE N'%' + @Keyword + N'%'
                       OR t.MaThuoc LIKE N'%' + @Keyword + N'%'
                       OR t.TenThuoc LIKE N'%' + @Keyword + N'%'
                       OR t.HoatChat LIKE N'%' + @Keyword + N'%'
                       OR pn.MaPhieuNhap LIKE N'%' + @Keyword + N'%')
                  AND (@ThuocId IS NULL OR lt.ThuocId = @ThuocId)
                  AND (@NhomThuocId IS NULL OR t.NhomThuocId = @NhomThuocId)
                  AND (@TrangThai IS NULL OR lt.TrangThai = @TrangThai)
                  AND (@OnlyInStock = 0 OR lt.SoLuongTon > 0)
                ORDER BY lt.HanSuDung ASC, t.TenThuoc ASC, lt.LoThuocId ASC;
                """;

            string? trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, trimmedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, nhomThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyInStock", SqlDbType.Bit, onlyInStock ? 1 : 0);

            var results = new List<BatchManagementRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new BatchManagementRow(
                    LoThuocId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
                    ThuocId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
                    MaThuoc: reader.GetString(reader.GetOrdinal("MaThuoc")),
                    TenThuoc: reader.GetString(reader.GetOrdinal("TenThuoc")),
                    NhomThuocId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
                    TenNhom: reader.GetString(reader.GetOrdinal("TenNhom")),
                    HoatChat: reader.GetString(reader.GetOrdinal("HoatChat")),
                    DonViTinh: reader.GetString(reader.GetOrdinal("DonViTinh")),
                    PhieuNhapId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
                    MaPhieuNhap: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
                    NgayNhap: reader.GetDateTime(reader.GetOrdinal("NgayNhap")),
                    MaNCC: reader.GetString(reader.GetOrdinal("MaNCC")),
                    TenNCC: reader.GetString(reader.GetOrdinal("TenNCC")),
                    SoLo: reader.GetString(reader.GetOrdinal("SoLo")),
                    NgaySanXuat: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
                    HanSuDung: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
                    SoLuongNhapBanDau: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
                    SoLuongTon: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
                    GiaNhapLichSu: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
                    GiaBanNiemYet: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
                    TrangThai: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    DinhMucTonToiThieu: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<BatchManagementRow>)results;
        });
    }

    public IReadOnlyList<LoThuoc> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT LoThuocId, ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung,
                       SoLuongNhapBanDau, SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt
                FROM dbo.LoThuoc
                WHERE TrangThai = 1
                  AND HanSuDung <= @ReferenceDate
                ORDER BY HanSuDung ASC, LoThuocId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ReferenceDate", SqlDbType.Date, referenceDate.Date);

            var results = new List<LoThuoc>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapLoThuoc(reader));
            }

            return (IReadOnlyList<LoThuoc>)results;
        });
    }

    public int GetTotalAvailableStock(int thuocId, DateTime asOfDate, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT COALESCE(SUM(SoLuongTon), 0)
                FROM dbo.LoThuoc
                WHERE ThuocId = @ThuocId
                  AND TrangThai = 1
                  AND HanSuDung > @AsOfDate
                  AND SoLuongTon > 0;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, thuocId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, asOfDate.Date);
            return (int)cmd.ExecuteScalar()!;
        });
    }

    public int Add(LoThuoc loThuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(loThuoc);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.LoThuoc
                    (ThuocId, PhieuNhapId, SoLo, NgaySanXuat, HanSuDung, SoLuongNhapBanDau,
                     SoLuongTon, GiaNhapLichSu, TrangThai, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.LoThuocId
                VALUES
                    (@ThuocId, @PhieuNhapId, @SoLo, @NgaySanXuat, @HanSuDung, @SoLuongNhapBanDau,
                     @SoLuongTon, @GiaNhapLichSu, @TrangThai, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, loThuoc.ThuocId);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, loThuoc.PhieuNhapId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLo", SqlDbType.NVarChar, loThuoc.SoLo);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySanXuat", SqlDbType.Date, loThuoc.NgaySanXuat.Date);
            SqlRepositoryHelper.AddParam(cmd, "@HanSuDung", SqlDbType.Date, loThuoc.HanSuDung.Date);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongNhapBanDau", SqlDbType.Int, loThuoc.SoLuongNhapBanDau);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongTon", SqlDbType.Int, loThuoc.SoLuongTon);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaNhapLichSu", loThuoc.GiaNhapLichSu);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)loThuoc.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, loThuoc.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, loThuoc.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            loThuoc.SetId(newId);
            return newId;
        });
    }

    public void Update(LoThuoc loThuoc, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(loThuoc);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.LoThuoc
                SET SoLuongTon = @SoLuongTon,
                    TrangThai = @TrangThai,
                    UpdatedAt = @UpdatedAt
                WHERE LoThuocId = @LoThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, loThuoc.Id);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongTon", SqlDbType.Int, loThuoc.SoLuongTon);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)loThuoc.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, loThuoc.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public void DeleteByPhieuNhapId(int phieuNhapId, IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = "DELETE FROM dbo.LoThuoc WHERE PhieuNhapId = @PhieuNhapId;";
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, phieuNhapId);
            cmd.ExecuteNonQuery();
        });
    }

    private static LoThuoc MapLoThuoc(SqlDataReader reader)
    {
        return new LoThuoc(
            thuocId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            phieuNhapId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            soLo: reader.GetString(reader.GetOrdinal("SoLo")),
            ngaySanXuat: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
            hanSuDung: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
            soLuongNhapBanDau: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
            soLuongTon: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
            giaNhapLichSu: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
            trangThai: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            id: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
