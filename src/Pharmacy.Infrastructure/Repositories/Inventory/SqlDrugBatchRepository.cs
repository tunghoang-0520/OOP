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
public sealed class SqlDrugBatchRepository : IDrugBatchRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugBatchRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public DrugBatch? GetById(int batchId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, batchId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapBatch(reader) : null;
        });
    }

    public IReadOnlyList<DrugBatch> GetSellableBatchesByDrugId(int drugId, DateTime saleDate, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@SaleDate", SqlDbType.Date, saleDate.Date);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, importReceiptId);

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetBatchesWithStock(IUnitOfWork? uow = null)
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

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public IReadOnlyList<StockBatchReportRow> GetStockReportRows(
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);

            var results = new List<StockBatchReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new StockBatchReportRow(
                    BatchId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
                    DrugId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
                    DrugCode: reader.GetString(reader.GetOrdinal("MaThuoc")),
                    DrugName: reader.GetString(reader.GetOrdinal("TenThuoc")),
                    GroupName: reader.GetString(reader.GetOrdinal("TenNhom")),
                    ActiveIngredient: reader.GetString(reader.GetOrdinal("HoatChat")),
                    Unit: reader.GetString(reader.GetOrdinal("DonViTinh")),
                    BatchNumber: reader.GetString(reader.GetOrdinal("SoLo")),
                    ManufactureDate: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
                    ExpiryDate: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
                    InitialQuantity: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
                    QuantityOnHand: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
                    HistoricalCostPrice: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
                    ListPrice: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
                    Status: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<StockBatchReportRow>)results;
        });
    }

    public IReadOnlyList<BatchManagementRow> GetBatchManagementRows(
        string? keyword = null,
        int? drugId = null,
        int? drugGroupId = null,
        BatchStatus? status = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@NhomThuocId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyInStock", SqlDbType.Bit, onlyInStock ? 1 : 0);

            var results = new List<BatchManagementRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new BatchManagementRow(
                    BatchId: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
                    DrugId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
                    DrugCode: reader.GetString(reader.GetOrdinal("MaThuoc")),
                    DrugName: reader.GetString(reader.GetOrdinal("TenThuoc")),
                    DrugGroupId: reader.GetInt32(reader.GetOrdinal("NhomThuocId")),
                    GroupName: reader.GetString(reader.GetOrdinal("TenNhom")),
                    ActiveIngredient: reader.GetString(reader.GetOrdinal("HoatChat")),
                    Unit: reader.GetString(reader.GetOrdinal("DonViTinh")),
                    ImportReceiptId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
                    ImportReceiptCode: reader.GetString(reader.GetOrdinal("MaPhieuNhap")),
                    ImportDate: reader.GetDateTime(reader.GetOrdinal("NgayNhap")),
                    SupplierCode: reader.GetString(reader.GetOrdinal("MaNCC")),
                    SupplierName: reader.GetString(reader.GetOrdinal("TenNCC")),
                    BatchNumber: reader.GetString(reader.GetOrdinal("SoLo")),
                    ManufactureDate: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
                    ExpiryDate: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
                    InitialQuantity: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
                    QuantityOnHand: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
                    HistoricalCostPrice: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
                    ListPrice: reader.GetDecimal(reader.GetOrdinal("GiaBanNiemYet")),
                    Status: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
                    MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("DinhMucTonToiThieu"))));
            }

            return (IReadOnlyList<BatchManagementRow>)results;
        });
    }

    public IReadOnlyList<DrugBatch> GetActiveExpiredBatches(DateTime referenceDate, IUnitOfWork? uow = null)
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

            var results = new List<DrugBatch>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapBatch(reader));
            }

            return (IReadOnlyList<DrugBatch>)results;
        });
    }

    public int GetTotalAvailableStock(int drugId, DateTime asOfDate, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, asOfDate.Date);
            return (int)cmd.ExecuteScalar()!;
        });
    }

    public int Add(DrugBatch batch, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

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
            SqlRepositoryHelper.AddParam(cmd, "@ThuocId", SqlDbType.Int, batch.DrugId);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, batch.ImportReceiptId);
            SqlRepositoryHelper.AddParam(cmd, "@SoLo", SqlDbType.NVarChar, batch.BatchNumber);
            SqlRepositoryHelper.AddParam(cmd, "@NgaySanXuat", SqlDbType.Date, batch.ManufactureDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@HanSuDung", SqlDbType.Date, batch.ExpiryDate.Date);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongNhapBanDau", SqlDbType.Int, batch.InitialQuantity);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongTon", SqlDbType.Int, batch.QuantityOnHand);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@GiaNhapLichSu", batch.HistoricalCostPrice);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)batch.Status);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, batch.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, batch.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            batch.SetId(newId);
            return newId;
        });
    }

    public void Update(DrugBatch batch, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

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
            SqlRepositoryHelper.AddParam(cmd, "@LoThuocId", SqlDbType.Int, batch.Id);
            SqlRepositoryHelper.AddParam(cmd, "@SoLuongTon", SqlDbType.Int, batch.QuantityOnHand);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)batch.Status);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, batch.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public void DeleteByImportReceiptId(int importReceiptId, IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = "DELETE FROM dbo.LoThuoc WHERE PhieuNhapId = @PhieuNhapId;";
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuNhapId", SqlDbType.Int, importReceiptId);
            cmd.ExecuteNonQuery();
        });
    }

    private static DrugBatch MapBatch(SqlDataReader reader)
    {
        return new DrugBatch(
            drugId: reader.GetInt32(reader.GetOrdinal("ThuocId")),
            importReceiptId: reader.GetInt32(reader.GetOrdinal("PhieuNhapId")),
            batchNumber: reader.GetString(reader.GetOrdinal("SoLo")),
            manufactureDate: reader.GetDateTime(reader.GetOrdinal("NgaySanXuat")),
            expiryDate: reader.GetDateTime(reader.GetOrdinal("HanSuDung")),
            initialQuantity: reader.GetInt32(reader.GetOrdinal("SoLuongNhapBanDau")),
            quantityOnHand: reader.GetInt32(reader.GetOrdinal("SoLuongTon")),
            historicalCostPrice: reader.GetDecimal(reader.GetOrdinal("GiaNhapLichSu")),
            status: (BatchStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            id: reader.GetInt32(reader.GetOrdinal("LoThuocId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
