using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho dbo.PrescriptionTemplate &amp; dbo.PrescriptionTemplateItem.
/// </summary>
public sealed class SqlPrescriptionTemplateRepository : IPrescriptionTemplateRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    private const string HeaderColumns = """
        PrescriptionTemplateId, TemplateCode, TemplateName, Diagnosis, Notes, IsActive, CreatedAt, UpdatedAt
        """;

    public SqlPrescriptionTemplateRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PrescriptionTemplate? GetById(int templateId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PrescriptionTemplate
                WHERE PrescriptionTemplateId = @PrescriptionTemplateId;
                """;

            PrescriptionTemplate? template;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionTemplateId", SqlDbType.Int, templateId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                template = MapHeader(reader);
            }

            LoadItemsForSingle(conn, tx, template);
            return template;
        });
    }

    public PrescriptionTemplate? GetByCode(string templateCode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(templateCode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PrescriptionTemplate
                WHERE TemplateCode = @TemplateCode;
                """;

            PrescriptionTemplate? template;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@TemplateCode", SqlDbType.NVarChar, templateCode.Trim().ToUpperInvariant());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                template = MapHeader(reader);
            }

            LoadItemsForSingle(conn, tx, template);
            return template;
        });
    }

    public IReadOnlyList<PrescriptionTemplate> Search(
        string? keyword = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PrescriptionTemplate
                WHERE (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR TemplateCode LIKE @KeywordPattern
                       OR TemplateName LIKE @KeywordPattern
                       OR ISNULL(Diagnosis, N'') LIKE @KeywordPattern)
                ORDER BY IsActive DESC, TemplateName ASC, PrescriptionTemplateId ASC;
                """;

            var templatesById = new Dictionary<int, PrescriptionTemplate>();
            var ordered = new List<PrescriptionTemplate>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, keyword, isActive);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var template = MapHeader(reader);
                    templatesById[template.Id] = template;
                    ordered.Add(template);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<PrescriptionTemplate>)ordered.AsReadOnly();
            }

            const string itemsSql = """
                SELECT item.PrescriptionTemplateItemId, item.PrescriptionTemplateId, item.DrugId,
                       item.Quantity, item.DosageInstruction,
                       d.DrugCode, d.DrugName, d.Unit, d.ListPrice
                FROM dbo.PrescriptionTemplateItem item
                INNER JOIN dbo.PrescriptionTemplate pt ON pt.PrescriptionTemplateId = item.PrescriptionTemplateId
                INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
                WHERE (@IsActive IS NULL OR pt.IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR pt.TemplateCode LIKE @KeywordPattern
                       OR pt.TemplateName LIKE @KeywordPattern
                       OR ISNULL(pt.Diagnosis, N'') LIKE @KeywordPattern)
                ORDER BY item.PrescriptionTemplateItemId ASC;
                """;

            using (var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemsSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(itemCmd, keyword, isActive);
                using var itemReader = itemCmd.ExecuteReader();
                while (itemReader.Read())
                {
                    var item = MapItem(itemReader);
                    if (templatesById.TryGetValue(item.PrescriptionTemplateId, out var owner))
                    {
                        owner.LoadExistingItem(item);
                    }
                }
            }

            return (IReadOnlyList<PrescriptionTemplate>)ordered.AsReadOnly();
        });
    }

    public int Insert(PrescriptionTemplate template, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(template);

        return ExecuteInTransaction(uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.PrescriptionTemplate
                    (TemplateCode, TemplateName, Diagnosis, Notes, IsActive, CreatedAt, UpdatedAt)
                VALUES
                    (@TemplateCode, @TemplateName, @Diagnosis, @Notes, @IsActive, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@TemplateCode", SqlDbType.NVarChar, template.TemplateCode);
                SqlRepositoryHelper.AddParam(cmd, "@TemplateName", SqlDbType.NVarChar, template.TemplateName);
                SqlRepositoryHelper.AddParam(cmd, "@Diagnosis", SqlDbType.NVarChar, template.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, template.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, template.IsActive);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, template.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, template.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            template.SetId(newId);
            InsertItems(conn, tx, newId, template.Items);
            return newId;
        });
    }

    public void Update(PrescriptionTemplate template, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(template);

        ExecuteInTransaction(uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PrescriptionTemplate
                SET TemplateName = @TemplateName,
                    Diagnosis = @Diagnosis,
                    Notes = @Notes,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE PrescriptionTemplateId = @PrescriptionTemplateId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PrescriptionTemplateId", SqlDbType.Int, template.Id);
                SqlRepositoryHelper.AddParam(cmd, "@TemplateName", SqlDbType.NVarChar, template.TemplateName);
                SqlRepositoryHelper.AddParam(cmd, "@Diagnosis", SqlDbType.NVarChar, template.Diagnosis);
                SqlRepositoryHelper.AddParam(cmd, "@Notes", SqlDbType.NVarChar, template.Notes);
                SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, template.IsActive);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, template.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            const string deleteItemsSql = """
                DELETE FROM dbo.PrescriptionTemplateItem
                WHERE PrescriptionTemplateId = @PrescriptionTemplateId;
                """;

            using (var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteItemsSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(deleteCmd, "@PrescriptionTemplateId", SqlDbType.Int, template.Id);
                deleteCmd.ExecuteNonQuery();
            }

            InsertItems(conn, tx, template.Id, template.Items);
            return true;
        });
    }

    private TResult ExecuteInTransaction<TResult>(
        IUnitOfWork? uow,
        Func<SqlConnection, SqlTransaction?, TResult> action)
    {
        if (uow is not null)
        {
            return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, action);
        }

        using var conn = _connectionFactory.CreateConnection();
        try
        {
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                TResult result = action(conn, tx);
                tx.Commit();
                return result;
            }
            catch
            {
                try
                {
                    tx.Rollback();
                }
                catch
                {
                    // Giữ ngoại lệ gốc
                }

                throw;
            }
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi truy vấn cơ sở dữ liệu: {ex.Message}", ex);
        }
    }

    private void InsertItems(
        SqlConnection conn,
        SqlTransaction? tx,
        int templateId,
        IReadOnlyList<PrescriptionTemplateItem> items)
    {
        const string itemSql = """
            INSERT INTO dbo.PrescriptionTemplateItem
                (PrescriptionTemplateId, DrugId, Quantity, DosageInstruction)
            VALUES
                (@PrescriptionTemplateId, @DrugId, @Quantity, @DosageInstruction);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;

        foreach (PrescriptionTemplateItem item in items)
        {
            item.AttachToTemplate(templateId);

            using var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(itemCmd, "@PrescriptionTemplateId", SqlDbType.Int, templateId);
            SqlRepositoryHelper.AddParam(itemCmd, "@DrugId", SqlDbType.Int, item.DrugId);
            SqlRepositoryHelper.AddParam(itemCmd, "@Quantity", SqlDbType.Int, item.Quantity);
            SqlRepositoryHelper.AddParam(itemCmd, "@DosageInstruction", SqlDbType.NVarChar, item.DosageInstruction);

            int itemId = Convert.ToInt32(itemCmd.ExecuteScalar());
            if (item.Id == 0)
            {
                item.SetId(itemId);
            }
        }
    }

    private void LoadItemsForSingle(SqlConnection conn, SqlTransaction? tx, PrescriptionTemplate template)
    {
        const string itemsSql = """
            SELECT item.PrescriptionTemplateItemId, item.PrescriptionTemplateId, item.DrugId,
                   item.Quantity, item.DosageInstruction,
                   d.DrugCode, d.DrugName, d.Unit, d.ListPrice
            FROM dbo.PrescriptionTemplateItem item
            INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
            WHERE item.PrescriptionTemplateId = @PrescriptionTemplateId
            ORDER BY item.PrescriptionTemplateItemId ASC;
            """;

        using var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemsSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(itemCmd, "@PrescriptionTemplateId", SqlDbType.Int, template.Id);
        using var reader = itemCmd.ExecuteReader();
        while (reader.Read())
        {
            template.LoadExistingItem(MapItem(reader));
        }
    }

    private static void AddSearchParams(SqlCommand cmd, string? keyword, bool? isActive)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static PrescriptionTemplate MapHeader(SqlDataReader reader)
    {
        return new PrescriptionTemplate(
            templateCode: reader.GetString(1),
            templateName: reader.GetString(2),
            diagnosis: reader.IsDBNull(3) ? null : reader.GetString(3),
            notes: reader.IsDBNull(4) ? null : reader.GetString(4),
            isActive: reader.GetBoolean(5),
            items: null,
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(6),
            updatedAt: reader.IsDBNull(7) ? null : reader.GetDateTime(7));
    }

    private static PrescriptionTemplateItem MapItem(SqlDataReader reader)
    {
        return new PrescriptionTemplateItem(
            drugId: reader.GetInt32(2),
            quantity: reader.GetInt32(3),
            dosageInstruction: reader.GetString(4),
            prescriptionTemplateId: reader.GetInt32(1),
            id: reader.GetInt32(0),
            drugCode: reader.IsDBNull(5) ? null : reader.GetString(5),
            drugName: reader.IsDBNull(6) ? null : reader.GetString(6),
            unit: reader.IsDBNull(7) ? null : reader.GetString(7),
            listPrice: reader.IsDBNull(8) ? null : reader.GetDecimal(8));
    }
}
