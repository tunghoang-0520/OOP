using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

/// <summary>
/// Repository ADO.NET Parameterized cho DrugCategory và Drug (0 N+1 query).
/// </summary>
public sealed class SqlDrugRepository : IDrugRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<DrugCategory> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugCategoryId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.DrugCategory
                WHERE (@IncludeInactive = 1 OR IsActive = 1)
                ORDER BY GroupName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);

            var results = new List<DrugCategory>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapDrugGroup(reader));
            }

            return (IReadOnlyList<DrugCategory>)results;
        });
    }

    public DrugCategory? GetGroupById(int drugGroupId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugCategoryId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.DrugCategory
                WHERE DrugCategoryId = @DrugCategoryId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drugGroupId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrugGroup(reader) : null;
        });
    }

    public int AddGroup(DrugCategory drugGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drugGroup);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.DrugCategory (GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.DrugCategoryId
                VALUES (@GroupCode, @GroupName, @Description, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@GroupCode", SqlDbType.NVarChar, drugGroup.GroupCode);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, drugGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, drugGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drugGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, drugGroup.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drugGroup.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            drugGroup.SetId(newId);
            return newId;
        });
    }

    public void UpdateGroup(DrugCategory drugGroup, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drugGroup);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.DrugCategory
                SET GroupName = @GroupName,
                    Description = @Description,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE DrugCategoryId = @DrugCategoryId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drugGroup.Id);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, drugGroup.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, drugGroup.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drugGroup.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drugGroup.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    public Drug? GetById(int drugId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugId, DrugCode, Barcode, DrugName, DrugCategoryId, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Drug
                WHERE DrugId = @DrugId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrug(reader) : null;
        });
    }

    public Drug? GetByCode(string drugCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugId, DrugCode, Barcode, DrugName, DrugCategoryId, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Drug
                WHERE DrugCode = @DrugCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCode", SqlDbType.NVarChar, drugCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrug(reader) : null;
        });
    }

    public Drug? GetByBarcode(string barcode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugId, DrugCode, Barcode, DrugName, DrugCategoryId, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Drug
                WHERE Barcode = @Barcode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.NVarChar, barcode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrug(reader) : null;
        });
    }

    public DrugSummaryDto? GetSummaryById(int drugId, DateTime? asOfDate = null, IUnitOfWork? uow = null)
    {
        DateTime effectiveDate = (asOfDate ?? DateTime.Today).Date;

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.DrugCategoryId, d.ActiveIngredient, d.Unit,
                       d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                       COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Drug d
                LEFT JOIN dbo.DrugBatch db ON db.DrugId = d.DrugId
                WHERE d.DrugId = @DrugId
                GROUP BY d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.DrugCategoryId, d.ActiveIngredient, d.Unit,
                         d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapDrugSummary(reader) : null;
        });
    }

    public IReadOnlyList<DrugSummaryDto> Search(
        string? keyword = null,
        int? drugGroupId = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null)
    {
        DateTime effectiveDate = (asOfDate ?? DateTime.Today).Date;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.DrugCategoryId, d.ActiveIngredient, d.Unit,
                       d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                       COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Drug d
                LEFT JOIN dbo.DrugBatch db ON db.DrugId = d.DrugId
                WHERE (@IncludeInactive = 1 OR d.IsActive = 1)
                  AND (@DrugCategoryId IS NULL OR d.DrugCategoryId = @DrugCategoryId)
                  AND (@Keyword IS NULL OR d.DrugCode LIKE @Keyword OR d.Barcode LIKE @Keyword OR d.DrugName LIKE @Keyword OR d.ActiveIngredient LIKE @Keyword)
                GROUP BY d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.DrugCategoryId, d.ActiveIngredient, d.Unit,
                         d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive
                HAVING (@OnlyBelowMinimum = 0 OR COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) <= d.MinimumStockLevel)
                ORDER BY d.DrugName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@OnlyBelowMinimum", SqlDbType.Bit, onlyBelowMinimum);

            var results = new List<DrugSummaryDto>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapDrugSummary(reader));
            }

            return (IReadOnlyList<DrugSummaryDto>)results;
        });
    }

    public int Add(Drug drug, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drug);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.Drug
                    (DrugCode, Barcode, DrugName, DrugCategoryId, ActiveIngredient, Unit, ListPrice,
                     MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive, CreatedAt, UpdatedAt)
                OUTPUT INSERTED.DrugId
                VALUES
                    (@DrugCode, @Barcode, @DrugName, @DrugCategoryId, @ActiveIngredient, @Unit, @ListPrice,
                     @MinimumStockLevel, @MaximumStockLevel, @StorageCondition, @IsReturnable, @IsActive, @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCode", SqlDbType.NVarChar, drug.DrugCode);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.NVarChar, drug.Barcode);
            SqlRepositoryHelper.AddParam(cmd, "@DrugName", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drug.DrugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@ActiveIngredient", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@Unit", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ListPrice", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@MinimumStockLevel", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@MaximumStockLevel", SqlDbType.Int, drug.MaximumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@StorageCondition", SqlDbType.NVarChar, drug.StorageCondition);
            SqlRepositoryHelper.AddParam(cmd, "@IsReturnable", SqlDbType.Bit, drug.IsReturnable);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, drug.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drug.UpdatedAt);

            int newId = (int)cmd.ExecuteScalar()!;
            drug.SetId(newId);
            return newId;
        });
    }

    public void Update(Drug drug, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(drug);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Drug
                SET Barcode = @Barcode,
                    DrugName = @DrugName,
                    DrugCategoryId = @DrugCategoryId,
                    ActiveIngredient = @ActiveIngredient,
                    Unit = @Unit,
                    ListPrice = @ListPrice,
                    MinimumStockLevel = @MinimumStockLevel,
                    MaximumStockLevel = @MaximumStockLevel,
                    StorageCondition = @StorageCondition,
                    IsReturnable = @IsReturnable,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE DrugId = @DrugId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drug.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.NVarChar, drug.Barcode);
            SqlRepositoryHelper.AddParam(cmd, "@DrugName", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCategoryId", SqlDbType.Int, drug.DrugGroupId);
            SqlRepositoryHelper.AddParam(cmd, "@ActiveIngredient", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@Unit", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ListPrice", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@MinimumStockLevel", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@MaximumStockLevel", SqlDbType.Int, drug.MaximumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@StorageCondition", SqlDbType.NVarChar, drug.StorageCondition);
            SqlRepositoryHelper.AddParam(cmd, "@IsReturnable", SqlDbType.Bit, drug.IsReturnable);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drug.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static DrugCategory MapDrugGroup(SqlDataReader reader)
    {
        return new DrugCategory(
            groupCode: reader.GetString(reader.GetOrdinal("GroupCode")),
            groupName: reader.GetString(reader.GetOrdinal("GroupName")),
            description: reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("DrugCategoryId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }

    private static Drug MapDrug(SqlDataReader reader)
    {
        return new Drug(
            drugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
            drugName: reader.GetString(reader.GetOrdinal("DrugName")),
            drugGroupId: reader.GetInt32(reader.GetOrdinal("DrugCategoryId")),
            activeIngredient: reader.GetString(reader.GetOrdinal("ActiveIngredient")),
            unit: reader.GetString(reader.GetOrdinal("Unit")),
            listPrice: reader.GetDecimal(reader.GetOrdinal("ListPrice")),
            minimumStockLevel: reader.GetInt32(reader.GetOrdinal("MinimumStockLevel")),
            isActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            id: reader.GetInt32(reader.GetOrdinal("DrugId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
            storageCondition: reader.GetString(reader.GetOrdinal("StorageCondition")),
            isReturnable: reader.GetBoolean(reader.GetOrdinal("IsReturnable")),
            barcode: reader.IsDBNull(reader.GetOrdinal("Barcode")) ? null : reader.GetString(reader.GetOrdinal("Barcode")),
            maximumStockLevel: reader.IsDBNull(reader.GetOrdinal("MaximumStockLevel")) ? null : reader.GetInt32(reader.GetOrdinal("MaximumStockLevel")));
    }

    private static DrugSummaryDto MapDrugSummary(SqlDataReader reader)
    {
        return new DrugSummaryDto(
            DrugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            DrugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
            DrugName: reader.GetString(reader.GetOrdinal("DrugName")),
            DrugGroupId: reader.GetInt32(reader.GetOrdinal("DrugCategoryId")),
            ActiveIngredient: reader.GetString(reader.GetOrdinal("ActiveIngredient")),
            Unit: reader.GetString(reader.GetOrdinal("Unit")),
            ListPrice: reader.GetDecimal(reader.GetOrdinal("ListPrice")),
            MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("MinimumStockLevel")),
            TotalAvailableStock: reader.GetInt32(reader.GetOrdinal("TotalAvailableStock")),
            IsActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            StorageCondition: reader.GetString(reader.GetOrdinal("StorageCondition")),
            IsReturnable: reader.GetBoolean(reader.GetOrdinal("IsReturnable")),
            Barcode: reader.IsDBNull(reader.GetOrdinal("Barcode")) ? null : reader.GetString(reader.GetOrdinal("Barcode")),
            MaximumStockLevel: reader.IsDBNull(reader.GetOrdinal("MaximumStockLevel")) ? null : reader.GetInt32(reader.GetOrdinal("MaximumStockLevel")));
    }
}
