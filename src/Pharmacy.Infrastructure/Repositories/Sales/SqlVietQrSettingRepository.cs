using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng cấu hình singleton dbo.VietQrSetting.
/// </summary>
public sealed class SqlVietQrSettingRepository : IVietQrSettingRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlVietQrSettingRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public VietQrSetting? GetCurrent(IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT TOP 1 VietQrSettingId, BankBin, BankShortName, AccountNumber, AccountName,
                       TransferPrefix, UpdatedByUserId, CreatedAt, UpdatedAt
                FROM dbo.VietQrSetting
                WHERE SingletonKey = 1;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public VietQrSetting Upsert(VietQrSetting setting, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(setting);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string checkSql = "SELECT TOP 1 VietQrSettingId FROM dbo.VietQrSetting WHERE SingletonKey = 1;";
            using var checkCmd = SqlRepositoryHelper.CreateCommand(conn, tx, checkSql, _connectionFactory.CommandTimeoutSeconds);
            object? existingObj = checkCmd.ExecuteScalar();

            if (existingObj is not null && existingObj != DBNull.Value)
            {
                int existingId = Convert.ToInt32(existingObj);
                const string updateSql = """
                    UPDATE dbo.VietQrSetting
                    SET BankBin         = @BankBin,
                        BankShortName   = @BankShortName,
                        AccountNumber   = @AccountNumber,
                        AccountName     = @AccountName,
                        TransferPrefix  = @TransferPrefix,
                        UpdatedByUserId = @UpdatedByUserId,
                        UpdatedAt       = @UpdatedAt
                    WHERE SingletonKey = 1;
                    """;

                using var updateCmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateSql, _connectionFactory.CommandTimeoutSeconds);
                AddCommonParams(updateCmd, setting);
                SqlRepositoryHelper.AddParam(updateCmd, "@UpdatedAt", SqlDbType.DateTime2, setting.UpdatedAt ?? DateTime.Now);
                updateCmd.ExecuteNonQuery();

                if (setting.Id == 0)
                {
                    setting.SetId(existingId);
                }

                return setting;
            }

            const string insertSql = """
                INSERT INTO dbo.VietQrSetting
                    (SingletonKey, BankBin, BankShortName, AccountNumber, AccountName,
                     TransferPrefix, UpdatedByUserId, CreatedAt, UpdatedAt)
                VALUES
                    (1, @BankBin, @BankShortName, @AccountNumber, @AccountName,
                     @TransferPrefix, @UpdatedByUserId, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var insertCmd = SqlRepositoryHelper.CreateCommand(conn, tx, insertSql, _connectionFactory.CommandTimeoutSeconds);
            AddCommonParams(insertCmd, setting);
            SqlRepositoryHelper.AddParam(insertCmd, "@CreatedAt", SqlDbType.DateTime2, setting.CreatedAt);
            SqlRepositoryHelper.AddParam(insertCmd, "@UpdatedAt", SqlDbType.DateTime2, setting.UpdatedAt);

            int newId = Convert.ToInt32(insertCmd.ExecuteScalar());
            if (setting.Id == 0)
            {
                setting.SetId(newId);
            }

            return setting;
        });
    }

    private static void AddCommonParams(SqlCommand cmd, VietQrSetting setting)
    {
        SqlRepositoryHelper.AddParam(cmd, "@BankBin", SqlDbType.VarChar, setting.BankBin);
        SqlRepositoryHelper.AddParam(cmd, "@BankShortName", SqlDbType.NVarChar, setting.BankShortName);
        SqlRepositoryHelper.AddParam(cmd, "@AccountNumber", SqlDbType.VarChar, setting.AccountNumber);
        SqlRepositoryHelper.AddParam(cmd, "@AccountName", SqlDbType.NVarChar, setting.AccountName);
        SqlRepositoryHelper.AddParam(cmd, "@TransferPrefix", SqlDbType.NVarChar, setting.TransferPrefix);
        SqlRepositoryHelper.AddParam(cmd, "@UpdatedByUserId", SqlDbType.Int, setting.UpdatedByUserId);
    }

    private static VietQrSetting Map(SqlDataReader reader)
    {
        return new VietQrSetting(
            bankBin: reader.GetString(1),
            bankShortName: reader.GetString(2),
            accountNumber: reader.GetString(3),
            accountName: reader.GetString(4),
            transferPrefix: reader.IsDBNull(5) ? null : reader.GetString(5),
            updatedByUserId: reader.IsDBNull(6) ? null : reader.GetInt32(6),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(7),
            updatedAt: reader.IsDBNull(8) ? null : reader.GetDateTime(8));
    }
}
