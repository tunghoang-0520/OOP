using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho Prescription &amp; PrescriptionItem.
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
                SELECT PrescriptionId, PrescriptionCode, CustomerId, CreatedByUserId, PrescribingDoctor, MedicalFacility,
                       Diagnosis, PrescriptionDate, ExpiryDate, DocumentDate, Status, Notes, CreatedAt, UpdatedAt
                FROM dbo.Prescription
                WHERE PrescriptionId = @PrescriptionId;
                """;

            Prescription? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionId", SqlDbType.Int, prescriptionId);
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
                SELECT PrescriptionId, PrescriptionCode, CustomerId, CreatedByUserId, PrescribingDoctor, MedicalFacility,
                       Diagnosis, PrescriptionDate, ExpiryDate, DocumentDate, Status, Notes, CreatedAt, UpdatedAt
                FROM dbo.Prescription
                WHERE PrescriptionCode = @PrescriptionCode;
                """;

            Prescription? doc;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionCode", SqlDbType.NVarChar, prescriptionCode.Trim());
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
                SELECT p.PrescriptionId, p.PrescriptionCode, p.CustomerId, p.CreatedByUserId, p.PrescribingDoctor, p.MedicalFacility,
                       p.Diagnosis, p.PrescriptionDate, p.ExpiryDate, p.DocumentDate, p.Status, p.Notes,
                       p.CreatedAt, p.UpdatedAt
                FROM dbo.Prescription p
                WHERE (@FromDate IS NULL OR p.PrescriptionDate >= @FromDate)
                  AND (@ToDate IS NULL OR p.PrescriptionDate <= @ToDate)
                  AND (@CustomerId IS NULL OR p.CustomerId = @CustomerId)
                  AND (@Status IS NULL OR p.Status = @Status)
                  AND (@Keyword IS NULL
                       OR p.PrescriptionCode LIKE @KeywordPattern
                       OR p.PrescribingDoctor LIKE @KeywordPattern
                       OR p.MedicalFacility LIKE @KeywordPattern
                       OR p.Diagnosis LIKE @KeywordPattern)
                ORDER BY p.PrescriptionDate DESC, p.PrescriptionId DESC;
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
                SELECT item.PrescriptionItemId, item.PrescriptionId, item.DrugId, item.PrescribedQuantity, item.Dosage, item.UsageInstructions
                FROM dbo.PrescriptionItem item
                INNER JOIN dbo.Prescription p ON p.PrescriptionId = item.PrescriptionId
                WHERE (@FromDate IS NULL OR p.PrescriptionDate >= @FromDate)
                  AND (@ToDate IS NULL OR p.PrescriptionDate <= @ToDate)
                  AND (@CustomerId IS NULL OR p.CustomerId = @CustomerId)
                  AND (@Status IS NULL OR p.Status = @Status)
                  AND (@Keyword IS NULL
                       OR p.PrescriptionCode LIKE @KeywordPattern
                       OR p.PrescribingDoctor LIKE @KeywordPattern
                       OR p.MedicalFacility LIKE @KeywordPattern
                       OR p.Diagnosis LIKE @KeywordPattern)
                ORDER BY item.PrescriptionItemId ASC;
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
                INSERT INTO dbo.Prescription
                    (PrescriptionCode, CustomerId, CreatedByUserId, PrescribingDoctor, MedicalFacility, Diagnosis,
                     PrescriptionDate, ExpiryDate, DocumentDate, Status, Notes, CreatedAt, UpdatedAt)
                VALUES
                    (@PrescriptionCode, @CustomerId, @CreatedByUserId, @PrescribingDoctor, @MedicalFacility, @Diagnosis,
                     @PrescriptionDate, @ExpiryDate, @DocumentDate, @Status, @Notes, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionCode", SqlDbType.NVarChar, prescription.PrescriptionCode);
                SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, prescription.CustomerId);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, prescription.CreatedByUserId);
                SqlRepositoryHelper.AddParam(cmd, "@PrescribingDoctor", SqlDbType.NVarChar, prescription.PrescribingDoctor);
                SqlRepositoryHelper.AddParam(cmd, "@MedicalFacility", SqlDbType.NVarChar, prescription.MedicalFacility);
                SqlRepositoryHelper.AddParam(cmd, "@Diagnosis", SqlDbType.NVarChar, prescription.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionDate", SqlDbType.Date, prescription.PrescriptionDate);
                SqlRepositoryHelper.AddParam(cmd, "@ExpiryDate", SqlDbType.Date, prescription.ExpiryDate);
                SqlRepositoryHelper.AddParam(cmd, "@DocumentDate", SqlDbType.DateTime2, prescription.DocumentDate);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)prescription.PrescriptionStatus);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, prescription.Notes);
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
                UPDATE dbo.Prescription
                SET PrescribingDoctor = @PrescribingDoctor,
                    MedicalFacility = @MedicalFacility,
                    Diagnosis = @Diagnosis,
                    PrescriptionDate = @PrescriptionDate,
                    ExpiryDate = @ExpiryDate,
                    Status = @Status,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE PrescriptionId = @PrescriptionId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionId", SqlDbType.Int, prescription.Id);
                SqlRepositoryHelper.AddParam(cmd, "@PrescribingDoctor", SqlDbType.NVarChar, prescription.PrescribingDoctor);
                SqlRepositoryHelper.AddParam(cmd, "@MedicalFacility", SqlDbType.NVarChar, prescription.MedicalFacility);
                SqlRepositoryHelper.AddParam(cmd, "@Diagnosis", SqlDbType.NVarChar, prescription.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionDate", SqlDbType.Date, prescription.PrescriptionDate);
                SqlRepositoryHelper.AddParam(cmd, "@ExpiryDate", SqlDbType.Date, prescription.ExpiryDate);
                SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)prescription.PrescriptionStatus);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, prescription.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, prescription.UpdatedAt ?? DateTime.Now);

                cmd.ExecuteNonQuery();
            }

            const string deleteLinesSql = """
                DELETE FROM dbo.PrescriptionItem
                WHERE PrescriptionId = @PrescriptionId;
                """;

            using (var delCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteLinesSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(delCmd, "@PrescriptionId", SqlDbType.Int, prescription.Id);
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
                UPDATE dbo.Prescription
                SET Status = @Status,
                    Notes = @Notes,
                    UpdatedAt = @UpdatedAt
                WHERE PrescriptionId = @PrescriptionId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PrescriptionId", SqlDbType.Int, prescriptionId);
            SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, (byte)status);
            SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, notes);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            cmd.ExecuteNonQuery();
        });
    }

    private void InsertLines(SqlConnection conn, SqlTransaction? tx, Prescription prescription)
    {
        const string lineSql = """
            INSERT INTO dbo.PrescriptionItem
                (PrescriptionId, DrugId, PrescribedQuantity, Dosage, UsageInstructions)
            VALUES
                (@PrescriptionId, @DrugId, @PrescribedQuantity, @Dosage, @UsageInstructions);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;

        foreach (PrescriptionItem line in prescription.Items)
        {
            line.AttachToPrescription(prescription.Id);

            using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, lineSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(lineCmd, "@PrescriptionId", SqlDbType.Int, prescription.Id);
            SqlRepositoryHelper.AddParam(lineCmd, "@DrugId", SqlDbType.Int, line.DrugId);
            SqlRepositoryHelper.AddParam(lineCmd, "@PrescribedQuantity", SqlDbType.Int, line.PrescribedQuantity);
            SqlRepositoryHelper.AddParam(lineCmd, "@Dosage", SqlDbType.NVarChar, line.Dosage);
            SqlRepositoryHelper.AddParam(lineCmd, "@UsageInstructions", SqlDbType.NVarChar, line.UsageInstructions);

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
            SELECT PrescriptionItemId, PrescriptionId, DrugId, PrescribedQuantity, Dosage, UsageInstructions
            FROM dbo.PrescriptionItem
            WHERE PrescriptionId = @PrescriptionId
            ORDER BY PrescriptionItemId ASC;
            """;

        using var lineCmd = SqlRepositoryHelper.CreateCommand(conn, tx, linesSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(lineCmd, "@PrescriptionId", SqlDbType.Int, doc.Id);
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
        SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customerId);
        SqlRepositoryHelper.AddParam(cmd, "@Status", SqlDbType.TinyInt, status.HasValue ? (byte)status.Value : null);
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
