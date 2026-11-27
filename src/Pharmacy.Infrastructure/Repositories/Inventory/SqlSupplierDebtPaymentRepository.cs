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
public sealed class SqlSupplierDebtPaymentRepository : ISupplierDebtPaymentRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlSupplierDebtPaymentRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public SupplierDebtPayment? GetById(int paymentId, IUnitOfWork? uow = null)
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

    public SupplierDebtPayment? GetByCode(string paymentCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(paymentCode))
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
            SqlRepositoryHelper.AddParam(cmd, "@MaPhieuChi", SqlDbType.NVarChar, paymentCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPayment(reader) : null;
        });
    }

    public IReadOnlyList<SupplierDebtPayment> GetAll(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? supplierId = null,
        DocumentStatus? status = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplierId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);

            var results = new List<SupplierDebtPayment>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapPayment(reader));
            }

            return (IReadOnlyList<SupplierDebtPayment>)results;
        });
    }

    public IReadOnlyDictionary<int, decimal> GetCompletedPaidTotalsBySupplier(
        DateTime fromDate,
        DateTime toDate,
        int? supplierId = null,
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
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, supplierId);

            var totals = new Dictionary<int, decimal>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                totals[reader.GetInt32(0)] = reader.GetDecimal(1);
            }

            return (IReadOnlyDictionary<int, decimal>)totals;
        });
    }

    public int Add(SupplierDebtPayment payment, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@MaPhieuChi", SqlDbType.NVarChar, payment.PaymentCode);
            SqlRepositoryHelper.AddParam(cmd, "@NhaCungCapId", SqlDbType.Int, payment.SupplierId);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, payment.CreatedByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayThanhToan", SqlDbType.DateTime2, payment.PaymentDate);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@SoTienThanhToan", payment.PaymentAmount);
            SqlRepositoryHelper.AddParam(cmd, "@PhuongThucThanhToan", SqlDbType.TinyInt, (byte)payment.PaymentMethod);
            SqlRepositoryHelper.AddParam(cmd, "@SoThamChieu", SqlDbType.NVarChar, payment.ReferenceNumber);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)payment.Status);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, payment.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, payment.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, payment.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, payment.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, payment.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            payment.SetId(newId);
            return newId;
        });
    }

    public void Update(SupplierDebtPayment payment, IUnitOfWork? uow = null)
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
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)payment.Status);
            SqlRepositoryHelper.AddParam(cmd, "@LyDoHuy", SqlDbType.NVarChar, payment.CancelReason);
            SqlRepositoryHelper.AddParam(cmd, "@NguoiHuyId", SqlDbType.Int, payment.CancelledByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@NgayHuy", SqlDbType.DateTime2, payment.CancelledAt);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, payment.Notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, payment.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static SupplierDebtPayment MapPayment(SqlDataReader reader)
    {
        int referenceNumberOrdinal = reader.GetOrdinal("SoThamChieu");
        int cancelReasonOrdinal = reader.GetOrdinal("LyDoHuy");
        int cancelledByUserIdOrdinal = reader.GetOrdinal("NguoiHuyId");
        int cancelledAtOrdinal = reader.GetOrdinal("NgayHuy");
        int notesOrdinal = reader.GetOrdinal("GhiChu");
        int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");

        return new SupplierDebtPayment(
            paymentCode: reader.GetString(reader.GetOrdinal("MaPhieuChi")),
            paymentDate: reader.GetDateTime(reader.GetOrdinal("NgayThanhToan")),
            supplierId: reader.GetInt32(reader.GetOrdinal("NhaCungCapId")),
            createdByUserId: reader.GetInt32(reader.GetOrdinal("NguoiLapId")),
            paymentAmount: reader.GetDecimal(reader.GetOrdinal("SoTienThanhToan")),
            paymentMethod: (PaymentMethod)reader.GetByte(reader.GetOrdinal("PhuongThucThanhToan")),
            referenceNumber: reader.IsDBNull(referenceNumberOrdinal) ? null : reader.GetString(referenceNumberOrdinal),
            status: (DocumentStatus)reader.GetByte(reader.GetOrdinal("TrangThai")),
            cancelReason: reader.IsDBNull(cancelReasonOrdinal) ? null : reader.GetString(cancelReasonOrdinal),
            cancelledByUserId: reader.IsDBNull(cancelledByUserIdOrdinal) ? null : reader.GetInt32(cancelledByUserIdOrdinal),
            cancelledAt: reader.IsDBNull(cancelledAtOrdinal) ? null : reader.GetDateTime(cancelledAtOrdinal),
            notes: reader.IsDBNull(notesOrdinal) ? null : reader.GetString(notesOrdinal),
            id: reader.GetInt32(reader.GetOrdinal("PhieuThanhToanId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal));
    }
}
