using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET 100% Parameterized SQL cho Phiếu thanh toán công nợ Nhà cung cấp.
/// </summary>
public sealed class SqlPhieuThanhToanCongNoRepo : IPhieuThanhToanCongNoRepo
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPhieuThanhToanCongNoRepo(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PhieuThanhToanCongNo? GetById(int paymentId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT PhieuThanhToanId, MaPhieuChi, NhaCungCapId, NguoiLapId, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoThamChieu, TrangThai,
                       LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuThanhToanCongNo
                WHERE PhieuThanhToanId = @PhieuThanhToanId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuThanhToanId", SqlDbType.Int, paymentId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public PhieuThanhToanCongNo? GetByCode(string maPhieuChi, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(maPhieuChi))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT PhieuThanhToanId, MaPhieuChi, NhaCungCapId, NguoiLapId, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoThamChieu, TrangThai,
                       LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuThanhToanCongNo
                WHERE MaPhieuChi = @MaPhieuChi;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaPhieuChi", SqlDbType.NVarChar, maPhieuChi.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public IReadOnlyList<PhieuThanhToanCongNo> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT PhieuThanhToanId, MaPhieuChi, NhaCungCapId, NguoiLapId, NgayThanhToan,
                       SoTienThanhToan, PhuongThucThanhToan, SoThamChieu, TrangThai,
                       LyDoHuy, NguoiHuyId, NgayHuy, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.PhieuThanhToanCongNo
                WHERE (@FromDate IS NULL OR NgayThanhToan >= @FromDate)
                  AND (@ToDate IS NULL OR NgayThanhToan <= @ToDate)
                  AND (@NhaCungCapId IS NULL OR NhaCungCapId = @NhaCungCapId)
                  AND (@TrangThai IS NULL OR TrangThai = @TrangThai)
                ORDER BY NgayThanhToan DESC, PhieuThanhToanId DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCapId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, trangThai.HasValue ? (byte)trangThai.Value : null);

            var results = new List<PhieuThanhToanCongNo>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapPayment(reader));
            }

            return (IReadOnlyList<PhieuThanhToanCongNo>)results;
        });
    }

    public IReadOnlyDictionary<int, decimal> GetCompletedPaidTotalsBySupplier(
        DateTime fromDate,
        DateTime toDate,
        int? nhaCungCapId = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT NhaCungCapId, COALESCE(SUM(SoTienThanhToan), 0) AS TongDaTra
                FROM dbo.PhieuThanhToanCongNo
                WHERE TrangThai = 2
                  AND NgayThanhToan >= @FromDate
                  AND NgayThanhToan <= @ToDate
                  AND (@NhaCungCapId IS NULL OR NhaCungCapId = @NhaCungCapId)
                GROUP BY NhaCungCapId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.DateTime2, toDate);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, nhaCungCapId);

            var totals = new Dictionary<int, decimal>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                totals[reader.GetInt32(0)] = reader.GetDecimal(1);
            }

            return (IReadOnlyDictionary<int, decimal>)totals;
        });
    }

    public int Add(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.PhieuThanhToanCongNo
                    (MaPhieuChi, NhaCungCapId, NguoiLapId, NgayThanhToan, SoTienThanhToan,
                     PhuongThucThanhToan, SoThamChieu, TrangThai, LyDoHuy, NguoiHuyId, NgayHuy,
                     GhiChu, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.PhieuThanhToanId
                VALUES
                    (@MaPhieuChi, @NhaCungCapId, @NguoiLapId, @NgayThanhToan, @SoTienThanhToan,
                     @PhuongThucThanhToan, @SoThamChieu, @TrangThai, @LyDoHuy, @NguoiHuyId, @NgayHuy,
                     @GhiChu, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MaPhieuChi", SqlDbType.NVarChar, payment.MaPhieuChi);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, payment.NhaCungCapId);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, payment.NguoiLapId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayThanhToan", SqlDbType.DateTime2, payment.NgayThanhToan);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@SoTienThanhToan", payment.SoTienThanhToan);
            SqlRepositoryHelper.AddParam(cmd, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)payment.PhuongThucThanhToan);
            SqlRepositoryHelper.AddParam(cmd, "@SoThamChieu", SqlDbType.NVarChar, payment.SoThamChieu);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)payment.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, payment.LyDoHuy);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, payment.NguoiHuyId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, payment.NgayHuy);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, payment.GhiChu);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, payment.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            payment.SetId(newId);
            return newId;
        });
    }

    public void Update(PhieuThanhToanCongNo payment, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(payment);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.PhieuThanhToanCongNo
                SET TrangThai = @TrangThai,
                    LyDoHuy = @LyDoHuy,
                    NguoiHuyId = @NguoiHuyId,
                    NgayHuy = @NgayHuy,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE PhieuThanhToanId = @PhieuThanhToanId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhieuThanhToanId", SqlDbType.Int, payment.Id);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)payment.TrangThai);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, payment.LyDoHuy);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, payment.NguoiHuyId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, payment.NgayHuy);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, payment.GhiChu);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static PhieuThanhToanCongNo MapPayment(SqlDataReader reader)
    {
        int idxSoThamChieu = reader.GetOrdinal("SoThamChieu");
        int idxLyDoHuy = reader.GetOrdinal("LyDoHuy");
        int idxNguoiHuy = reader.GetOrdinal("NguoiHuyId");
        int idxNgayHuy = reader.GetOrdinal("NgayHuy");
        int idxGhiChu = reader.GetOrdinal("GhiChu");
        int idxUpdatedAt = reader.GetOrdinal("UpdatedAt");

        return new PhieuThanhToanCongNo(
            maPhieuChi: reader.GetString(reader.GetOrdinal("MaPhieuChi")),
            ngayThanhToan: reader.GetDateTime(reader.GetOrdinal("NgayThanhToan")),
            nhaCungCapId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            nguoiLapId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            soTienThanhToan: reader.GetDecimal(reader.GetOrdinal("SoTienThanhToan")),
            phuongThucThanhToan: (PaymentMethod)reader.GetByte(reader.GetOrdinal("PhuongThucThanhToan")),
            soThamChieu: reader.IsDBNull(idxSoThamChieu) ? null : reader.GetString(idxSoThamChieu),
            trangThai: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            lyDoHuy: reader.IsDBNull(idxLyDoHuy) ? null : reader.GetString(idxLyDoHuy),
            nguoiHuyId: reader.IsDBNull(idxNguoiHuy) ? null : reader.GetInt32(idxNguoiHuy),
            ngayHuy: reader.IsDBNull(idxNgayHuy) ? null : reader.GetDateTime(idxNgayHuy),
            ghiChu: reader.IsDBNull(idxGhiChu) ? null : reader.GetString(idxGhiChu),
            id: reader.GetInt32(reader.GetOrdinal("PhieuThanhToanId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(idxUpdatedAt) ? null : reader.GetDateTime(idxUpdatedAt));
    }
}
