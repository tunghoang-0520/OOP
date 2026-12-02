using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Repositories.System;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng ma trận phân quyền dbo.RbacPermissionMatrix.
/// </summary>
public sealed class SqlRbacMatrixRepository : IRbacMatrixRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlRbacMatrixRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public IReadOnlyList<RbacMatrixEntry> GetAll(out DateTime? lastUpdatedAt, out string? lastUpdatedByName)
    {
        DateTime? capturedUpdatedAt = null;
        string? capturedUpdatedByName = null;

        IReadOnlyList<RbacMatrixEntry> result = SqlRepositoryHelper.ExecuteWithConnection(
            _connectionFactory,
            null,
            (conn, tx) =>
            {
                const string sql = """
                    IF OBJECT_ID(N'dbo.RbacPermissionMatrix', N'U') IS NULL
                    BEGIN
                        SELECT CAST(NULL AS VARCHAR(100)) AS FeatureKey,
                               CAST(NULL AS NVARCHAR(120)) AS GroupName,
                               CAST(NULL AS NVARCHAR(200)) AS FeatureName,
                               CAST(NULL AS VARCHAR(120)) AS RoutePath,
                               CAST(NULL AS NVARCHAR(120)) AS AdminAccess,
                               CAST(NULL AS NVARCHAR(120)) AS WarehouseManagerAccess,
                               CAST(NULL AS NVARCHAR(120)) AS PharmacistAccess,
                               CAST(0 AS BIT) AS IsAdminLocked,
                               CAST(NULL AS DATETIME2(0)) AS UpdatedAt,
                               CAST(NULL AS NVARCHAR(120)) AS UpdatedByName
                        WHERE 1 = 0;
                        RETURN;
                    END;

                    SELECT m.FeatureKey,
                           m.GroupName,
                           m.FeatureName,
                           m.RoutePath,
                           m.AdminAccess,
                           m.WarehouseManagerAccess,
                           m.PharmacistAccess,
                           m.IsAdminLocked,
                           m.UpdatedAt,
                           u.FullName AS UpdatedByName
                    FROM dbo.RbacPermissionMatrix m
                    LEFT JOIN dbo.[User] u ON u.UserId = m.UpdatedByUserId
                    ORDER BY m.SortOrder, m.FeatureKey;
                    """;

                using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
                using var reader = cmd.ExecuteReader();

                var entries = new List<RbacMatrixEntry>();
                while (reader.Read())
                {
                    DateTime rowUpdatedAt = reader.GetDateTime(reader.GetOrdinal("UpdatedAt"));
                    string? rowUpdatedBy = reader.IsDBNull(reader.GetOrdinal("UpdatedByName"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("UpdatedByName"));

                    if (capturedUpdatedAt is null || rowUpdatedAt > capturedUpdatedAt.Value)
                    {
                        capturedUpdatedAt = rowUpdatedAt;
                        capturedUpdatedByName = rowUpdatedBy;
                    }

                    entries.Add(new RbacMatrixEntry(
                        FeatureKey: reader.GetString(reader.GetOrdinal("FeatureKey")),
                        Group: reader.GetString(reader.GetOrdinal("GroupName")),
                        FeatureName: reader.GetString(reader.GetOrdinal("FeatureName")),
                        RoutePath: reader.IsDBNull(reader.GetOrdinal("RoutePath"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("RoutePath")),
                        AdminAccess: reader.IsDBNull(reader.GetOrdinal("AdminAccess"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("AdminAccess")),
                        WarehouseManagerAccess: reader.IsDBNull(reader.GetOrdinal("WarehouseManagerAccess"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("WarehouseManagerAccess")),
                        PharmacistAccess: reader.IsDBNull(reader.GetOrdinal("PharmacistAccess"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("PharmacistAccess")),
                        IsAdminLocked: reader.GetBoolean(reader.GetOrdinal("IsAdminLocked"))));
                }

                return entries.AsReadOnly();
            });

        lastUpdatedAt = capturedUpdatedAt;
        lastUpdatedByName = capturedUpdatedByName;
        return result;
    }

    public void SaveAll(
        IReadOnlyList<RbacMatrixEntry> entries,
        int updatedByUserId,
        DateTime updatedAt)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            return;
        }

        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        const string ensureTableSql = """
            IF OBJECT_ID(N'dbo.RbacPermissionMatrix', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.RbacPermissionMatrix
                (
                    FeatureKey              VARCHAR(100)  NOT NULL,
                    SortOrder               INT           NOT NULL CONSTRAINT DF_RbacMatrix_SortOrder DEFAULT (0),
                    GroupName               NVARCHAR(120) NOT NULL,
                    FeatureName             NVARCHAR(200) NOT NULL,
                    RoutePath               VARCHAR(120)  NULL,
                    AdminAccess             NVARCHAR(120) NULL,
                    WarehouseManagerAccess  NVARCHAR(120) NULL,
                    PharmacistAccess        NVARCHAR(120) NULL,
                    IsAdminLocked           BIT           NOT NULL CONSTRAINT DF_RbacMatrix_IsAdminLocked DEFAULT (0),
                    UpdatedByUserId         INT           NULL,
                    UpdatedAt               DATETIME2(0)  NOT NULL CONSTRAINT DF_RbacMatrix_UpdatedAt DEFAULT (SYSDATETIME()),
                    CONSTRAINT PK_RbacPermissionMatrix PRIMARY KEY CLUSTERED (FeatureKey)
                );
            END;
            """;

        using (var ensureCmd = SqlRepositoryHelper.CreateCommand(conn, tx, ensureTableSql, _connectionFactory.CommandTimeoutSeconds))
        {
            ensureCmd.ExecuteNonQuery();
        }

        const string mergeSql = """
            MERGE dbo.RbacPermissionMatrix AS target
            USING (SELECT @FeatureKey AS FeatureKey) AS source
            ON target.FeatureKey = source.FeatureKey
            WHEN MATCHED THEN
                UPDATE SET
                    SortOrder = @SortOrder,
                    GroupName = @GroupName,
                    FeatureName = @FeatureName,
                    RoutePath = @RoutePath,
                    AdminAccess = @AdminAccess,
                    WarehouseManagerAccess = @WarehouseManagerAccess,
                    PharmacistAccess = @PharmacistAccess,
                    IsAdminLocked = @IsAdminLocked,
                    UpdatedByUserId = @UpdatedByUserId,
                    UpdatedAt = @UpdatedAt
            WHEN NOT MATCHED THEN
                INSERT (
                    FeatureKey, SortOrder, GroupName, FeatureName, RoutePath,
                    AdminAccess, WarehouseManagerAccess, PharmacistAccess,
                    IsAdminLocked, UpdatedByUserId, UpdatedAt)
                VALUES (
                    @FeatureKey, @SortOrder, @GroupName, @FeatureName, @RoutePath,
                    @AdminAccess, @WarehouseManagerAccess, @PharmacistAccess,
                    @IsAdminLocked, @UpdatedByUserId, @UpdatedAt);
            """;

        for (int i = 0; i < entries.Count; i++)
        {
            RbacMatrixEntry entry = entries[i];
            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, mergeSql, _connectionFactory.CommandTimeoutSeconds);
            cmd.Parameters.Add("@FeatureKey", SqlDbType.VarChar, 100).Value = entry.FeatureKey;
            cmd.Parameters.Add("@SortOrder", SqlDbType.Int).Value = i + 1;
            cmd.Parameters.Add("@GroupName", SqlDbType.NVarChar, 120).Value = entry.Group;
            cmd.Parameters.Add("@FeatureName", SqlDbType.NVarChar, 200).Value = entry.FeatureName;
            cmd.Parameters.Add("@RoutePath", SqlDbType.VarChar, 120).Value = (object?)entry.RoutePath ?? DBNull.Value;
            cmd.Parameters.Add("@AdminAccess", SqlDbType.NVarChar, 120).Value = (object?)entry.AdminAccess ?? DBNull.Value;
            cmd.Parameters.Add("@WarehouseManagerAccess", SqlDbType.NVarChar, 120).Value = (object?)entry.WarehouseManagerAccess ?? DBNull.Value;
            cmd.Parameters.Add("@PharmacistAccess", SqlDbType.NVarChar, 120).Value = (object?)entry.PharmacistAccess ?? DBNull.Value;
            cmd.Parameters.Add("@IsAdminLocked", SqlDbType.Bit).Value = entry.IsAdminLocked;
            cmd.Parameters.Add("@UpdatedByUserId", SqlDbType.Int).Value = updatedByUserId;
            cmd.Parameters.Add("@UpdatedAt", SqlDbType.DateTime2, 0).Value = updatedAt;
            cmd.ExecuteNonQuery();
        }

        tx.Commit();
    }
}
