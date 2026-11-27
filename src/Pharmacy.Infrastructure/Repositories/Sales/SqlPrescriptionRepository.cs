using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho Đơn thuốc Rx &amp; Chi tiết đơn thuốc.
/// </summary>
public sealed class SqlPrescriptionRepository : IPrescriptionRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlPrescriptionRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Prescription? GetById(int prescriptionId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DonThuocId, MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe,
                       ChanDoan, NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.DonThuoc
                WHERE DonThuocId = @DonThuocId;
                """;

            Prescription? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, prescriptionId);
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

    public Prescription? GetByCode(string prescriptionCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT DonThuocId, MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe,
                       ChanDoan, NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt
                FROM dbo.DonThuoc
                WHERE MaDonThuoc = @MaDonThuoc;
                """;

            Prescription? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaDonThuoc", SqlDbType.NVarChar, prescriptionCode.Trim());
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

    public IReadOnlyList<Prescription> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? customerId = null,
        PrescriptionStatus? status = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                SELECT dt.DonThuocId, dt.MaDonThuoc, dt.KhachHangId, dt.NguoiLapId, dt.BacSiKeDon, dt.CoSoYTe,
                       dt.ChanDoan, dt.NgayKeDon, dt.NgayHetHanDon, dt.NgayLap, dt.TrangThai, dt.GhiChu,
                       dt.CreatedAt, dt.UpdatedAt
                FROM dbo.DonThuoc dt
                WHERE (@FromDate IS NULL OR dt.NgayKeDon >= @FromDate)
                  AND (@ToDate IS NULL OR dt.NgayKeDon <= @ToDate)
                  AND (@KhachHangId IS NULL OR dt.KhachHangId = @KhachHangId)
                  AND (@TrangThai IS NULL OR dt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR dt.MaDonThuoc LIKE @KeywordPattern
                       OR dt.BacSiKeDon LIKE @KeywordPattern
                       OR dt.CoSoYTe LIKE @KeywordPattern
                       OR dt.ChanDoan LIKE @KeywordPattern)
                ORDER BY dt.NgayKeDon DESC, dt.DonThuocId DESC;
                """;

            var docsById = new Dictionary<int, Prescription>();
            var ordered = new List<Prescription>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, fromDate, toDate, customerId, status, keyword);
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
                return (IReadOnlyList<Prescription>)ordered.AsReadOnly();
            }

            const string linesSql = """
                SELECT ct.ChiTietDonThuocId, ct.DonThuocId, ct.ThuocId, ct.SoLuongKe, ct.LieuDung, ct.GhiChuCachDung
                FROM dbo.ChiTietDonThuoc ct
                INNER JOIN dbo.DonThuoc dt ON dt.DonThuocId = ct.DonThuocId
                WHERE (@FromDate IS NULL OR dt.NgayKeDon >= @FromDate)
                  AND (@ToDate IS NULL OR dt.NgayKeDon <= @ToDate)
                  AND (@KhachHangId IS NULL OR dt.KhachHangId = @KhachHangId)
                  AND (@TrangThai IS NULL OR dt.TrangThai = @TrangThai)
                  AND (@Keyword IS NULL
                       OR dt.MaDonThuoc LIKE @KeywordPattern
                       OR dt.BacSiKeDon LIKE @KeywordPattern
                       OR dt.CoSoYTe LIKE @KeywordPattern
                       OR dt.ChanDoan LIKE @KeywordPattern)
                ORDER BY ct.ChiTietDonThuocId ASC;
                """;

            using (var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(lineCmd, fromDate, toDate, customerId, status, keyword);
                using var lineReader = lineCmd.ExecuteReader();
                while (lineReader.Read())
                {
                    var line = MapLine(lineReader);
                    if (docsById.TryGetValue(line.PrescriptionId, out var owner))
                    {
                        owner.LoadExistingLineItem(line);
                    }
                }
            }

            return (IReadOnlyList<Prescription>)ordered.AsReadOnly();
        });
    }

    public int Insert(Prescription prescription, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.DonThuoc
                    (MaDonThuoc, KhachHangId, NguoiLapId, BacSiKeDon, CoSoYTe, ChanDoan,
                     NgayKeDon, NgayHetHanDon, NgayLap, TrangThai, GhiChu, CreatedAt, UpdatedAt)
                VALUES
                    (@MaDonThuoc, @KhachHangId, @NguoiLapId, @BacSiKeDon, @CoSoYTe, @ChanDoan,
                     @NgayKeDon, @NgayHetHanDon, @NgayLap, @TrangThai, @GhiChu, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@MaDonThuoc", SqlDbType.NVarChar, prescription.PrescriptionCode);
                SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, prescription.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@NguoiLapId", SqlDbType.Int, prescription.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@BacSiKeDon", SqlDbType.NVarChar, prescription.PrescribingDoctor);
                SqlRepositoryHelper.AddParam(cmd, "@CoSoYTe", SqlDbType.NVarChar, prescription.MedicalFacility);
                SqlRepositoryHelper.AddParam(cmd, "@ChanDoan", SqlDbType.NVarChar, prescription.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@NgayKeDon", SqlDbType.Date, prescription.PrescriptionDate);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHetHanDon", SqlDbType.Date, prescription.ExpiryDate);
                SqlRepositoryHelper.AddParam(cmd, "@NgayLap", SqlDbType.DateTime2, prescription.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)prescription.PrescriptionStatus);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, prescription.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, prescription.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, prescription.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            prescription.SetId(newId);
            InsertLines(conn, tx, prescription);
            return newId;
        });
    }

    public void Update(Prescription prescription, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(prescription);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.DonThuoc
                SET BacSiKeDon = @BacSiKeDon,
                    CoSoYTe = @CoSoYTe,
                    ChanDoan = @ChanDoan,
                    NgayKeDon = @NgayKeDon,
                    NgayHetHanDon = @NgayHetHanDon,
                    TrangThai = @TrangThai,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE DonThuocId = @DonThuocId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
                SqlRepositoryHelper.AddParam(cmd, "@BacSiKeDon", SqlDbType.NVarChar, prescription.PrescribingDoctor);
                SqlRepositoryHelper.AddParam(cmd, "@CoSoYTe", SqlDbType.NVarChar, prescription.MedicalFacility);
                SqlRepositoryHelper.AddParam(cmd, "@ChanDoan", SqlDbType.NVarChar, prescription.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@NgayKeDon", SqlDbType.Date, prescription.PrescriptionDate);
                SqlRepositoryHelper.AddParam(cmd, "@NgayHetHanDon", SqlDbType.Date, prescription.ExpiryDate);
                SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)prescription.PrescriptionStatus);
                SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, prescription.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, prescription.UpdatedAt ?? DateTime.Now);

                cmd.ExecuteNonQuery();
            }

            const string deleteLinesSql = """
                DELETE FROM dbo.ChiTietDonThuoc
                WHERE DonThuocId = @DonThuocId;
                """;

            using (var delCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(delCmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
                delCmd.ExecuteNonQuery();
            }

            InsertLines(conn, tx, prescription);
        });
    }

    public void UpdateStatus(
        int prescriptionId,
        PrescriptionStatus status,
        string? notes,
        DateTime updatedAt,
        IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.DonThuoc
                SET TrangThai = @TrangThai,
                    GhiChu = @GhiChu,
                    UpdatedAt = @UpdatedAt
                WHERE DonThuocId = @DonThuocId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DonThuocId", SqlDbType.Int, prescriptionId);
            SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, (byte)status);
            SqlRepositoryHelper.AddParam(cmd, "@GhiChu", SqlDbType.NVarChar, notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            cmd.ExecuteNonQuery();
        });
    }

    private void InsertLines(SqlConnection conn, SqlTransaction? tx, Prescription prescription)
    {
        const string lineSql = """
            INSERT INTO dbo.ChiTietDonThuoc
                (DonThuocId, ThuocId, SoLuongKe, LieuDung, GhiChuCachDung)
            VALUES
                (@DonThuocId, @ThuocId, @SoLuongKe, @LieuDung, @GhiChuCachDung);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;

        foreach (PrescriptionItem line in prescription.Items)
        {
            line.AttachToPrescription(prescription.Id);

            using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(lineCmd, "@DonThuocId", SqlDbType.Int, prescription.Id);
            SqlRepositoryHelper.AddParam(lineCmd, "@ThuocId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(lineCmd, "@SoLuongKe", SqlDbType.Int, line.PrescribedQuantity);
            SqlRepositoryHelper.AddParam(lineCmd, "@LieuDung", SqlDbType.NVarChar, line.Dosage);
            SqlRepositoryHelper.AddParam(lineCmd, "@GhiChuCachDung", SqlDbType.NVarChar, line.UsageInstructions);

            int lineId = Convert.ToInt32(lineCmd.ExecuteScalar());
            if (line.Id == 0)
            {
                line.SetId(lineId);
            }
        }
    }

    private void LoadLinesForSingle(SqlConnection conn, SqlTransaction? tx, Prescription doc)
    {
        const string linesSql = """
            SELECT ChiTietDonThuocId, DonThuocId, ThuocId, SoLuongKe, LieuDung, GhiChuCachDung
            FROM dbo.ChiTietDonThuoc
            WHERE DonThuocId = @DonThuocId
            ORDER BY ChiTietDonThuocId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@DonThuocId", SqlDbType.Int, doc.Id);
        using var lineReader = lineCmd.ExecuteReader();
        while (lineReader.Read())
        {
            doc.LoadExistingLineItem(MapLine(lineReader));
        }
    }

    private static void AddSearchParams(
        SqlCommand cmd,
        DateTime? fromDate,
        DateTime? toDate,
        int? customerId,
        PrescriptionStatus? status,
        string? keyword)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.Date, fromDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@ToDate", SqlDbType.Date, toDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@KhachHangId", SqlDbType.Int, customerId);
        SqlRepositoryHelper.AddParam(cmd, "@TrangThai", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static Prescription MapHeader(SqlDataReader reader)
    {
        return new Prescription(
            prescriptionCode: reader.GetString(1),
            customerId: reader.GetInt32(2),
            createdByUserId: reader.GetInt32(3),
            prescribingDoctor: reader.GetString(4),
            medicalFacility: reader.GetString(5),
            diagnosis: reader.GetString(6),
            prescriptionDate: reader.GetDateTime(7),
            expiryDate: reader.GetDateTime(8),
            documentDate: reader.GetDateTime(9),
            prescriptionStatus: (PrescriptionStatus)reader.GetByte(10),
            notes: reader.IsDBNull(11) ? null : reader.GetString(11),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(12),
            updatedAt: reader.IsDBNull(13) ? null : reader.GetDateTime(13));
    }

    private static PrescriptionItem MapLine(SqlDataReader reader)
    {
        return new PrescriptionItem(
            prescriptionId: reader.GetInt32(1),
            drugId: reader.GetInt32(2),
            prescribedQuantity: reader.GetInt32(3),
            dosage: reader.GetString(4),
            usageInstructions: reader.IsDBNull(5) ? null : reader.GetString(5),
            id: reader.GetInt32(0));
    }
}
