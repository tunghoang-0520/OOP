using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Inventory;

public sealed class SqlDrugUnitConversionRepository : IDrugUnitConversionRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlDrugUnitConversionRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<DrugUnitConversion> GetByDrugId(int drugId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugUnitConversionId, DrugId, UnitName, ConversionFactor, SellingPrice,
                       Barcode, IsBaseUnit, SortOrder, CreatedAt, UpdatedAt
                FROM dbo.DrugUnitConversion
                WHERE DrugId = @DrugId
                ORDER BY SortOrder ASC, ConversionFactor ASC, DrugUnitConversionId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@DrugId", SqlDbType.Int, drugId);

            var list = new List<DrugUnitConversion>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }
            return (IReadOnlyList<DrugUnitConversion>)list;
        });
    }

    public IReadOnlyDictionary<int, IReadOnlyList<DrugUnitConversion>> GetAllGroupedByDrugId(IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT DrugUnitConversionId, DrugId, UnitName, ConversionFactor, SellingPrice,
                       Barcode, IsBaseUnit, SortOrder, CreatedAt, UpdatedAt
                FROM dbo.DrugUnitConversion
                ORDER BY DrugId ASC, SortOrder ASC, ConversionFactor ASC, DrugUnitConversionId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            var map = new Dictionary<int, List<DrugUnitConversion>>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                DrugUnitConversion item = Map(reader);
                if (!map.TryGetValue(item.DrugId, out List<DrugUnitConversion>? list))
                {
                    list = [];
                    map[item.DrugId] = list;
                }
                list.Add(item);
            }

            return (IReadOnlyDictionary<int, IReadOnlyList<DrugUnitConversion>>)
                map.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<DrugUnitConversion>)kv.Value.AsReadOnly());
        });
    }

    public DrugUnitConversion? GetByBarcode(string barcode, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT TOP 1 DrugUnitConversionId, DrugId, UnitName, ConversionFactor, SellingPrice,
                       Barcode, IsBaseUnit, SortOrder, CreatedAt, UpdatedAt
                FROM dbo.DrugUnitConversion
                WHERE Barcode = @Barcode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Barcode", SqlDbType.VarChar, barcode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public void ReplaceForDrug(int drugId, IReadOnlyList<DrugUnitConversion> conversions, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(conversions);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string deleteSql = "DELETE FROM dbo.DrugUnitConversion WHERE DrugId = @DrugId;";
            using (var delCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(delCmd, "@DrugId", SqlDbType.Int, drugId);
                delCmd.ExecuteNonQuery();
            }

            const string insertSql = """
                INSERT INTO dbo.DrugUnitConversion
                    (DrugId, UnitName, ConversionFactor, SellingPrice, Barcode, IsBaseUnit, SortOrder, CreatedAt, UpdatedAt)
                VALUES
                    (@DrugId, @UnitName, @ConversionFactor, @SellingPrice, @Barcode, @IsBaseUnit, @SortOrder, @CreatedAt, @UpdatedAt);
                """;

            foreach (DrugUnitConversion item in conversions)
            {
                using var insCmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertSql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(insCmd, "@DrugId", SqlDbType.Int, drugId);
                SqlRepositoryHelper.AddParam(insCmd, "@UnitName", SqlDbType.NVarChar, item.UnitName);
                SqlRepositoryHelper.AddParam(insCmd, "@ConversionFactor", SqlDbType.Int, item.ConversionFactor);
                SqlRepositoryHelper.AddDecimalParam(insCmd, "@SellingPrice", item.SellingPrice);
                SqlRepositoryHelper.AddParam(insCmd, "@Barcode", SqlDbType.VarChar, item.Barcode);
                SqlRepositoryHelper.AddParam(insCmd, "@IsBaseUnit", SqlDbType.Bit, item.IsBaseUnit);
                SqlRepositoryHelper.AddParam(insCmd, "@SortOrder", SqlDbType.Int, item.SortOrder);
                SqlRepositoryHelper.AddParam(insCmd, "@CreatedAt", SqlDbType.DateTime2, item.CreatedAt);
                SqlRepositoryHelper.AddParam(insCmd, "@UpdatedAt", SqlDbType.DateTime2, item.UpdatedAt);
                insCmd.ExecuteNonQuery();
            }
        });
    }

    private static DrugUnitConversion Map(SqlDataReader reader)
    {
        return new DrugUnitConversion(
            drugId: reader.GetInt32(reader.GetOrdinal("DrugId")),
            unitName: reader.GetString(reader.GetOrdinal("UnitName")),
            conversionFactor: reader.GetInt32(reader.GetOrdinal("ConversionFactor")),
            sellingPrice: reader.GetDecimal(reader.GetOrdinal("SellingPrice")),
            barcode: reader.IsDBNull(reader.GetOrdinal("Barcode")) ? null : reader.GetString(reader.GetOrdinal("Barcode")),
            isBaseUnit: reader.GetBoolean(reader.GetOrdinal("IsBaseUnit")),
            sortOrder: reader.GetInt32(reader.GetOrdinal("SortOrder")),
            id: reader.GetInt32(reader.GetOrdinal("DrugUnitConversionId")),
            createdAt: reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            updatedAt: reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")));
    }
}
