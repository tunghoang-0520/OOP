using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.System;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng cấu hình hệ thống dbo.SystemSetting.
/// </summary>
public sealed class SqlSystemSettingRepository : ISystemSettingRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlSystemSettingRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<SystemSettingRecord> GetAll()
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, null, (conn, tx) =>
        {
            const string sql = """
                IF OBJECT_ID(N'dbo.SystemSetting', N'U') IS NULL
                BEGIN
                    SELECT CAST(NULL AS VARCHAR(100)) AS SettingKey,
                           CAST(NULL AS NVARCHAR(1000)) AS SettingValue,
                           CAST(NULL AS NVARCHAR(300)) AS Description,
                           CAST(NULL AS INT) AS UpdatedByUserId,
                           CAST(NULL AS NVARCHAR(120)) AS UpdatedByName,
                           CAST(NULL AS DATETIME2(0)) AS UpdatedAt
                    WHERE 1 = 0;
                    RETURN;
                END;

                SELECT s.SettingKey,
                       s.SettingValue,
                       s.Description,
                       s.UpdatedByUserId,
                       u.FullName AS UpdatedByName,
                       s.UpdatedAt
                FROM dbo.SystemSetting s
                LEFT JOIN dbo.[User] u ON u.UserId = s.UpdatedByUserId
                ORDER BY s.SettingKey;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            using var reader = cmd.ExecuteReader();

            var results = new List<SystemSettingRecord>();
            while (reader.Read())
            {
                results.Add(new SystemSettingRecord(
                    SettingKey: reader.GetString(reader.GetOrdinal("SettingKey")),
                    SettingValue: reader.GetString(reader.GetOrdinal("SettingValue")),
                    Description: reader.IsDBNull(reader.GetOrdinal("Description"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("Description")),
                    UpdatedByUserId: reader.IsDBNull(reader.GetOrdinal("UpdatedByUserId"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("UpdatedByUserId")),
                    UpdatedByName: reader.IsDBNull(reader.GetOrdinal("UpdatedByName"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("UpdatedByName")),
                    UpdatedAt: reader.GetDateTime(reader.GetOrdinal("UpdatedAt"))));
            }

            return results.AsReadOnly();
        });
    }

    public void UpsertMany(
        IReadOnlyList<SystemSettingWriteItem> items,
        int updatedByUserId,
        DateTime updatedAt)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return;
        }

        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        const string ensureTableSql = """
            IF OBJECT_ID(N'dbo.SystemSetting', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SystemSetting
                (
                    SettingKey        VARCHAR(100)   NOT NULL,
                    SettingValue      NVARCHAR(1000) NOT NULL,
                    Description       NVARCHAR(300)  NULL,
                    UpdatedByUserId   INT            NULL,
                    UpdatedAt         DATETIME2(0)   NOT NULL CONSTRAINT DF_SystemSetting_UpdatedAt DEFAULT (SYSDATETIME()),
                    CONSTRAINT PK_SystemSetting PRIMARY KEY CLUSTERED (SettingKey)
                );
            END
            ELSE IF EXISTS (
                SELECT 1
                FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.SystemSetting')
                  AND name = 'SettingValue'
                  AND max_length < 2000
            )
            BEGIN
                ALTER TABLE dbo.SystemSetting
                ALTER COLUMN SettingValue NVARCHAR(1000) NOT NULL;
            END;
            """;

        using (var ensureCmd = SqlRepositoryHelper.CreateCommand(conn, tx, ensureTableSql, _connectionFactory.CommandTimeoutSeconds))
        {
            ensureCmd.ExecuteNonQuery();
        }

        const string mergeSql = """
            MERGE dbo.SystemSetting AS target
            USING (SELECT @SettingKey AS SettingKey) AS source
            ON target.SettingKey = source.SettingKey
            WHEN MATCHED THEN
                UPDATE SET
                    SettingValue = @SettingValue,
                    Description = COALESCE(@Description, target.Description),
                    UpdatedByUserId = @UpdatedByUserId,
                    UpdatedAt = @UpdatedAt
            WHEN NOT MATCHED THEN
                INSERT (SettingKey, SettingValue, Description, UpdatedByUserId, UpdatedAt)
                VALUES (@SettingKey, @SettingValue, @Description, @UpdatedByUserId, @UpdatedAt);
            """;

        foreach (SystemSettingWriteItem item in items)
        {
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, mergeSql, _connectionFactory.CommandTimeoutSeconds);
            cmd.Parameters.Add("@SettingKey", SqlDbType.VarChar, 100).Value = item.SettingKey;
            cmd.Parameters.Add("@SettingValue", SqlDbType.NVarChar, 1000).Value = item.SettingValue;
            cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 300).Value = (object?)item.Description ?? DBNull.Value;
            cmd.Parameters.Add("@UpdatedByUserId", SqlDbType.Int).Value = updatedByUserId;
            cmd.Parameters.Add("@UpdatedAt", SqlDbType.DateTime2, 0).Value = updatedAt;
            cmd.ExecuteNonQuery();
        }

        tx.Commit();
    }
}
