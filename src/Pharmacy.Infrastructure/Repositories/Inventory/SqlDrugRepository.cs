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
/// Repository ADO.NET Parameterized cho Drug (0 N+1 query).
/// </summary>
public sealed class SqlDrugRepository : IDrugRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Drug? GetById(int drugId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugId, DrugCode, Barcode, DrugName, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive,
                       NationalDrugCode, RegistrationNumber, DosageForm, Concentration,
                       Manufacturer, CountryOfOrigin, IsPrescriptionDrug, ShortName, StorageLocation,
                       CreatedAt, UpdatedAt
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
                SELECT DrugId, DrugCode, Barcode, DrugName, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive,
                       NationalDrugCode, RegistrationNumber, DosageForm, Concentration,
                       Manufacturer, CountryOfOrigin, IsPrescriptionDrug, ShortName, StorageLocation,
                       CreatedAt, UpdatedAt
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
                SELECT DrugId, DrugCode, Barcode, DrugName, ActiveIngredient, Unit,
                       ListPrice, MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive,
                       NationalDrugCode, RegistrationNumber, DosageForm, Concentration,
                       Manufacturer, CountryOfOrigin, IsPrescriptionDrug, ShortName, StorageLocation,
                       CreatedAt, UpdatedAt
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
                SELECT d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.ActiveIngredient, d.Unit,
                       d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                       d.NationalDrugCode, d.RegistrationNumber, d.DosageForm, d.Concentration,
                       d.Manufacturer, d.CountryOfOrigin, d.IsPrescriptionDrug, d.ShortName, d.StorageLocation,
                       COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Drug d
                LEFT JOIN dbo.DrugBatch db ON db.DrugId = d.DrugId
                WHERE d.DrugId = @DrugId
                GROUP BY d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.ActiveIngredient, d.Unit,
                         d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                         d.NationalDrugCode, d.RegistrationNumber, d.DosageForm, d.Concentration,
                         d.Manufacturer, d.CountryOfOrigin, d.IsPrescriptionDrug, d.ShortName, d.StorageLocation;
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
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null,
        bool? isPrescriptionDrug = null)
    {
        DateTime effectiveDate = (asOfDate ?? DateTime.Today).Date;
        string? trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? normalizedKeyword = trimmedKeyword is null ? null : $"%{trimmedKeyword}%";
        string? prefixKeyword = trimmedKeyword is null ? null : $"{trimmedKeyword}%";
        string? wordPrefixKeyword = trimmedKeyword is null ? null : $"% {trimmedKeyword}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.ActiveIngredient, d.Unit,
                       d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                       d.NationalDrugCode, d.RegistrationNumber, d.DosageForm, d.Concentration,
                       d.Manufacturer, d.CountryOfOrigin, d.IsPrescriptionDrug, d.ShortName, d.StorageLocation,
                       COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) AS TotalAvailableStock
                FROM dbo.Drug d
                LEFT JOIN dbo.DrugBatch db ON db.DrugId = d.DrugId
                WHERE (@IncludeInactive = 1 OR d.IsActive = 1)
                  AND (@IsPrescriptionDrug IS NULL OR d.IsPrescriptionDrug = @IsPrescriptionDrug)
                  AND (@Keyword IS NULL OR d.DrugCode LIKE @Keyword OR d.Barcode LIKE @Keyword OR d.DrugName LIKE @Keyword OR d.ActiveIngredient LIKE @Keyword OR d.ShortName LIKE @Keyword OR d.RegistrationNumber LIKE @Keyword)
                GROUP BY d.DrugId, d.DrugCode, d.Barcode, d.DrugName, d.ActiveIngredient, d.Unit,
                         d.ListPrice, d.MinimumStockLevel, d.MaximumStockLevel, d.StorageCondition, d.IsReturnable, d.IsActive,
                         d.NationalDrugCode, d.RegistrationNumber, d.DosageForm, d.Concentration,
                         d.Manufacturer, d.CountryOfOrigin, d.IsPrescriptionDrug, d.ShortName, d.StorageLocation
                HAVING (@OnlyBelowMinimum = 0 OR COALESCE(SUM(CASE
                           WHEN db.Status = 1 AND db.ExpiryDate > @AsOfDate AND db.QuantityOnHand > 0
                           THEN db.QuantityOnHand ELSE 0 END), 0) <= d.MinimumStockLevel)
                ORDER BY
                    CASE
                        WHEN @PrefixKeyword IS NULL THEN 0
                        WHEN d.DrugName LIKE @PrefixKeyword OR d.DrugCode LIKE @PrefixKeyword OR d.Barcode LIKE @PrefixKeyword OR d.ShortName LIKE @PrefixKeyword THEN 0
                        WHEN d.DrugName LIKE @WordPrefixKeyword OR d.ActiveIngredient LIKE @PrefixKeyword OR d.ActiveIngredient LIKE @WordPrefixKeyword THEN 1
                        ELSE 2
                    END ASC,
                    d.DrugName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@AsOfDate", SqlDbType.Date, effectiveDate);
            SqlRepositoryHelper.AddParam(cmd, "@IncludeInactive", SqlDbType.Bit, includeInactive);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionDrug", SqlDbType.Bit, isPrescriptionDrug);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@PrefixKeyword", SqlDbType.NVarChar, prefixKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@WordPrefixKeyword", SqlDbType.NVarChar, wordPrefixKeyword);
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
                    (DrugCode, Barcode, DrugName, ActiveIngredient, Unit, ListPrice,
                     MinimumStockLevel, MaximumStockLevel, StorageCondition, IsReturnable, IsActive,
                     NationalDrugCode, RegistrationNumber, DosageForm, Concentration,
                     Manufacturer, CountryOfOrigin, IsPrescriptionDrug, ShortName, StorageLocation,
                     CreatedAt, UpdatedAt)
                OUTPUT INSERTED.DrugId
                VALUES
                    (@DrugCode, @Barcode, @DrugName, @ActiveIngredient, @Unit, @ListPrice,
                     @MinimumStockLevel, @MaximumStockLevel, @StorageCondition, @IsReturnable, @IsActive,
                     @NationalDrugCode, @RegistrationNumber, @DosageForm, @Concentration,
                     @Manufacturer, @CountryOfOrigin, @IsPrescriptionDrug, @ShortName, @StorageLocation,
                     @CreatedAt, @UpdatedAt);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugCode", SqlDbType.NVarChar, drug.DrugCode);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.NVarChar, drug.Barcode);
            SqlRepositoryHelper.AddParam(cmd, "@DrugName", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@ActiveIngredient", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@Unit", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ListPrice", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@MinimumStockLevel", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@MaximumStockLevel", SqlDbType.Int, drug.MaximumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@StorageCondition", SqlDbType.NVarChar, drug.StorageCondition);
            SqlRepositoryHelper.AddParam(cmd, "@IsReturnable", SqlDbType.Bit, drug.IsReturnable);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@NationalDrugCode", SqlDbType.NVarChar, drug.NationalDrugCode);
            SqlRepositoryHelper.AddParam(cmd, "@RegistrationNumber", SqlDbType.NVarChar, drug.RegistrationNumber);
            SqlRepositoryHelper.AddParam(cmd, "@DosageForm", SqlDbType.NVarChar, drug.DosageForm);
            SqlRepositoryHelper.AddParam(cmd, "@Concentration", SqlDbType.NVarChar, drug.Concentration);
            SqlRepositoryHelper.AddParam(cmd, "@Manufacturer", SqlDbType.NVarChar, drug.Manufacturer);
            SqlRepositoryHelper.AddParam(cmd, "@CountryOfOrigin", SqlDbType.NVarChar, drug.CountryOfOrigin);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionDrug", SqlDbType.Bit, drug.IsPrescriptionDrug);
            SqlRepositoryHelper.AddParam(cmd, "@ShortName", SqlDbType.NVarChar, drug.ShortName);
            SqlRepositoryHelper.AddParam(cmd, "@StorageLocation", SqlDbType.NVarChar, drug.StorageLocation);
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
                    ActiveIngredient = @ActiveIngredient,
                    Unit = @Unit,
                    ListPrice = @ListPrice,
                    MinimumStockLevel = @MinimumStockLevel,
                    MaximumStockLevel = @MaximumStockLevel,
                    StorageCondition = @StorageCondition,
                    IsReturnable = @IsReturnable,
                    IsActive = @IsActive,
                    NationalDrugCode = @NationalDrugCode,
                    RegistrationNumber = @RegistrationNumber,
                    DosageForm = @DosageForm,
                    Concentration = @Concentration,
                    Manufacturer = @Manufacturer,
                    CountryOfOrigin = @CountryOfOrigin,
                    IsPrescriptionDrug = @IsPrescriptionDrug,
                    ShortName = @ShortName,
                    StorageLocation = @StorageLocation,
                    UpdatedAt = @UpdatedAt
                WHERE DrugId = @DrugId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drug.Id);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.NVarChar, drug.Barcode);
            SqlRepositoryHelper.AddParam(cmd, "@DrugName", SqlDbType.NVarChar, drug.DrugName);
            SqlRepositoryHelper.AddParam(cmd, "@ActiveIngredient", SqlDbType.NVarChar, drug.ActiveIngredient);
            SqlRepositoryHelper.AddParam(cmd, "@Unit", SqlDbType.NVarChar, drug.Unit);
            SqlRepositoryHelper.AddDecimalParam(cmd, "@ListPrice", drug.ListPrice);
            SqlRepositoryHelper.AddParam(cmd, "@MinimumStockLevel", SqlDbType.Int, drug.MinimumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@MaximumStockLevel", SqlDbType.Int, drug.MaximumStockLevel);
            SqlRepositoryHelper.AddParam(cmd, "@StorageCondition", SqlDbType.NVarChar, drug.StorageCondition);
            SqlRepositoryHelper.AddParam(cmd, "@IsReturnable", SqlDbType.Bit, drug.IsReturnable);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, drug.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@NationalDrugCode", SqlDbType.NVarChar, drug.NationalDrugCode);
            SqlRepositoryHelper.AddParam(cmd, "@RegistrationNumber", SqlDbType.NVarChar, drug.RegistrationNumber);
            SqlRepositoryHelper.AddParam(cmd, "@DosageForm", SqlDbType.NVarChar, drug.DosageForm);
            SqlRepositoryHelper.AddParam(cmd, "@Concentration", SqlDbType.NVarChar, drug.Concentration);
            SqlRepositoryHelper.AddParam(cmd, "@Manufacturer", SqlDbType.NVarChar, drug.Manufacturer);
            SqlRepositoryHelper.AddParam(cmd, "@CountryOfOrigin", SqlDbType.NVarChar, drug.CountryOfOrigin);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionDrug", SqlDbType.Bit, drug.IsPrescriptionDrug);
            SqlRepositoryHelper.AddParam(cmd, "@ShortName", SqlDbType.NVarChar, drug.ShortName);
            SqlRepositoryHelper.AddParam(cmd, "@StorageLocation", SqlDbType.NVarChar, drug.StorageLocation);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, drug.UpdatedAt ?? DateTime.Now);
            cmd.ExecuteNonQuery();
        });
    }

    private static Drug MapDrug(SqlDataReader reader)
    {
        return new Drug(
            drugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
            drugName: reader.GetString(reader.GetOrdinal("DrugName")),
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
            maximumStockLevel: reader.IsDBNull(reader.GetOrdinal("MaximumStockLevel")) ? null : reader.GetInt32(reader.GetOrdinal("MaximumStockLevel")),
            nationalDrugCode: reader.IsDBNull(reader.GetOrdinal("NationalDrugCode")) ? null : reader.GetString(reader.GetOrdinal("NationalDrugCode")),
            registrationNumber: reader.IsDBNull(reader.GetOrdinal("RegistrationNumber")) ? null : reader.GetString(reader.GetOrdinal("RegistrationNumber")),
            dosageForm: reader.IsDBNull(reader.GetOrdinal("DosageForm")) ? null : reader.GetString(reader.GetOrdinal("DosageForm")),
            concentration: reader.IsDBNull(reader.GetOrdinal("Concentration")) ? null : reader.GetString(reader.GetOrdinal("Concentration")),
            manufacturer: reader.IsDBNull(reader.GetOrdinal("Manufacturer")) ? null : reader.GetString(reader.GetOrdinal("Manufacturer")),
            countryOfOrigin: reader.IsDBNull(reader.GetOrdinal("CountryOfOrigin")) ? null : reader.GetString(reader.GetOrdinal("CountryOfOrigin")),
            isPrescriptionDrug: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionDrug")),
            shortName: reader.IsDBNull(reader.GetOrdinal("ShortName")) ? null : reader.GetString(reader.GetOrdinal("ShortName")),
            storageLocation: reader.IsDBNull(reader.GetOrdinal("StorageLocation")) ? null : reader.GetString(reader.GetOrdinal("StorageLocation")));
    }

    private static DrugSummaryDto MapDrugSummary(SqlDataReader reader)
    {
        return new DrugSummaryDto(
            DrugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            DrugCode: reader.GetString(reader.GetOrdinal("DrugCode")),
            DrugName: reader.GetString(reader.GetOrdinal("DrugName")),
            ActiveIngredient: reader.GetString(reader.GetOrdinal("ActiveIngredient")),
            Unit: reader.GetString(reader.GetOrdinal("Unit")),
            ListPrice: reader.GetDecimal(reader.GetOrdinal("ListPrice")),
            MinimumStockLevel: reader.GetInt32(reader.GetOrdinal("MinimumStockLevel")),
            TotalAvailableStock: reader.GetInt32(reader.GetOrdinal("TotalAvailableStock")),
            IsActive: reader.GetBoolean(reader.GetOrdinal("IsActive")),
            StorageCondition: reader.GetString(reader.GetOrdinal("StorageCondition")),
            IsReturnable: reader.GetBoolean(reader.GetOrdinal("IsReturnable")),
            Barcode: reader.IsDBNull(reader.GetOrdinal("Barcode")) ? null : reader.GetString(reader.GetOrdinal("Barcode")),
            MaximumStockLevel: reader.IsDBNull(reader.GetOrdinal("MaximumStockLevel")) ? null : reader.GetInt32(reader.GetOrdinal("MaximumStockLevel")),
            NationalDrugCode: reader.IsDBNull(reader.GetOrdinal("NationalDrugCode")) ? null : reader.GetString(reader.GetOrdinal("NationalDrugCode")),
            RegistrationNumber: reader.IsDBNull(reader.GetOrdinal("RegistrationNumber")) ? null : reader.GetString(reader.GetOrdinal("RegistrationNumber")),
            DosageForm: reader.IsDBNull(reader.GetOrdinal("DosageForm")) ? null : reader.GetString(reader.GetOrdinal("DosageForm")),
            Concentration: reader.IsDBNull(reader.GetOrdinal("Concentration")) ? null : reader.GetString(reader.GetOrdinal("Concentration")),
            Manufacturer: reader.IsDBNull(reader.GetOrdinal("Manufacturer")) ? null : reader.GetString(reader.GetOrdinal("Manufacturer")),
            CountryOfOrigin: reader.IsDBNull(reader.GetOrdinal("CountryOfOrigin")) ? null : reader.GetString(reader.GetOrdinal("CountryOfOrigin")),
            IsPrescriptionDrug: reader.GetBoolean(reader.GetOrdinal("IsPrescriptionDrug")),
            ShortName: reader.IsDBNull(reader.GetOrdinal("ShortName")) ? null : reader.GetString(reader.GetOrdinal("ShortName")),
            StorageLocation: reader.IsDBNull(reader.GetOrdinal("StorageLocation")) ? null : reader.GetString(reader.GetOrdinal("StorageLocation")));
    }
}
