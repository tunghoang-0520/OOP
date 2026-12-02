using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dùng chung dbo.[User].
/// </summary>
public sealed class SqlUserRepository : IUserRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlUserRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public User? GetById(int userId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT UserId, UserCode, Username, PasswordHash, FullName,
                       PhoneNumber, Email, Address, Role, IsActive, CreatedAt, UpdatedAt,
                       Degree, DegreeNumber, DegreeIssuedBy, DegreeIssuedDate, DegreeImageUrl
                FROM dbo.[User]
                WHERE UserId = @UserId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@UserId", SqlDbType.Int, userId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public User? GetByUsername(string username, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT UserId, UserCode, Username, PasswordHash, FullName,
                       PhoneNumber, Email, Address, Role, IsActive, CreatedAt, UpdatedAt,
                       Degree, DegreeNumber, DegreeIssuedBy, DegreeIssuedDate, DegreeImageUrl
                FROM dbo.[User]
                WHERE Username = @Username;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Username", SqlDbType.NVarChar, username.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public User? GetByCode(string userCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT UserId, UserCode, Username, PasswordHash, FullName,
                       PhoneNumber, Email, Address, Role, IsActive, CreatedAt, UpdatedAt,
                       Degree, DegreeNumber, DegreeIssuedBy, DegreeIssuedDate, DegreeImageUrl
                FROM dbo.[User]
                WHERE UserCode = @UserCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@UserCode", SqlDbType.NVarChar, userCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<User> Search(
        string? keyword = null,
        UserRole? role = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT UserId, UserCode, Username, PasswordHash, FullName,
                       PhoneNumber, Email, Address, Role, IsActive, CreatedAt, UpdatedAt,
                       Degree, DegreeNumber, DegreeIssuedBy, DegreeIssuedDate, DegreeImageUrl
                FROM dbo.[User]
                WHERE (@Role IS NULL OR Role = @Role)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR UserCode LIKE @KeywordPattern
                       OR Username LIKE @KeywordPattern
                       OR FullName LIKE @KeywordPattern
                       OR ISNULL(PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY Role ASC, UserCode ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@Role", SqlDbType.TinyInt, role.HasValue ? (byte)role.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<User>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<User>)list.AsReadOnly();
        });
    }

    public int Insert(User user, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.[User]
                    (UserCode, Username, PasswordHash, FullName, PhoneNumber, Email, Address, Role, IsActive, CreatedAt, UpdatedAt,
                     Degree, DegreeNumber, DegreeIssuedBy, DegreeIssuedDate, DegreeImageUrl)
                VALUES
                    (@UserCode, @Username, @PasswordHash, @FullName, @PhoneNumber, @Email, @Address, @Role, @IsActive, @CreatedAt, @UpdatedAt,
                     @Degree, @DegreeNumber, @DegreeIssuedBy, @DegreeIssuedDate, @DegreeImageUrl);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@UserCode", SqlDbType.NVarChar, user.UserCode);
            SqlRepositoryHelper.AddParam(cmd, "@Username", SqlDbType.NVarChar, user.Username);
            SqlRepositoryHelper.AddParam(cmd, "@PasswordHash", SqlDbType.NVarChar, user.PasswordHash);
            SqlRepositoryHelper.AddParam(cmd, "@FullName", SqlDbType.NVarChar, user.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, user.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, user.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, user.Address);
            SqlRepositoryHelper.AddParam(cmd, "@Role", SqlDbType.TinyInt, (byte)user.Role);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, user.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, user.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, user.UpdatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@Degree", SqlDbType.NVarChar, user.Degree);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeNumber", SqlDbType.NVarChar, user.DegreeNumber);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeIssuedBy", SqlDbType.NVarChar, user.DegreeIssuedBy);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeIssuedDate", SqlDbType.Date, user.DegreeIssuedDate);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeImageUrl", SqlDbType.NVarChar, user.DegreeImageUrl);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            user.SetId(newId);
            return newId;
        });
    }

    public void Update(User user, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.[User]
                SET PasswordHash = @PasswordHash,
                    FullName = @FullName,
                    PhoneNumber = @PhoneNumber,
                    Email = @Email,
                    Address = @Address,
                    Role = @Role,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt,
                    Degree = @Degree,
                    DegreeNumber = @DegreeNumber,
                    DegreeIssuedBy = @DegreeIssuedBy,
                    DegreeIssuedDate = @DegreeIssuedDate,
                    DegreeImageUrl = @DegreeImageUrl
                WHERE UserId = @UserId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@UserId", SqlDbType.Int, user.Id);
            SqlRepositoryHelper.AddParam(cmd, "@PasswordHash", SqlDbType.NVarChar, user.PasswordHash);
            SqlRepositoryHelper.AddParam(cmd, "@FullName", SqlDbType.NVarChar, user.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, user.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, user.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, user.Address);
            SqlRepositoryHelper.AddParam(cmd, "@Role", SqlDbType.TinyInt, (byte)user.Role);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, user.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, user.UpdatedAt ?? DateTime.Now);
            SqlRepositoryHelper.AddParam(cmd, "@Degree", SqlDbType.NVarChar, user.Degree);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeNumber", SqlDbType.NVarChar, user.DegreeNumber);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeIssuedBy", SqlDbType.NVarChar, user.DegreeIssuedBy);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeIssuedDate", SqlDbType.Date, user.DegreeIssuedDate);
            SqlRepositoryHelper.AddParam(cmd, "@DegreeImageUrl", SqlDbType.NVarChar, user.DegreeImageUrl);

            cmd.ExecuteNonQuery();
        });
    }

    public void Delete(int userId, IUnitOfWork? uow = null)
    {
        try
        {
            SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
            {
                const string sql = """
                    DELETE FROM dbo.[User]
                    WHERE UserId = @UserId;
                    """;

                using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
                SqlRepositoryHelper.AddParam(cmd, "@UserId", SqlDbType.Int, userId);
                cmd.ExecuteNonQuery();
            });
        }
        catch (DataAccessException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number == 547)
        {
            throw new BusinessRuleException(
                "Tài khoản này đã phát sinh dữ liệu nghiệp vụ trong hệ thống nên không thể xóa. Vui lòng sử dụng chức năng Khóa tài khoản.");
        }
    }

    private static User Map(SqlDataReader reader)
    {
        return new User(
            userCode: reader.GetString(1),
            username: reader.GetString(2),
            passwordHash: reader.GetString(3),
            fullName: reader.GetString(4),
            role: (UserRole)reader.GetByte(8),
            phoneNumber: reader.IsDBNull(5) ? null : reader.GetString(5),
            email: reader.IsDBNull(6) ? null : reader.GetString(6),
            address: reader.IsDBNull(7) ? null : reader.GetString(7),
            isActive: reader.GetBoolean(9),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(10),
            updatedAt: reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            degree: reader.IsDBNull(12) ? null : reader.GetString(12),
            degreeNumber: reader.IsDBNull(13) ? null : reader.GetString(13),
            degreeIssuedBy: reader.IsDBNull(14) ? null : reader.GetString(14),
            degreeIssuedDate: reader.IsDBNull(15) ? null : reader.GetDateTime(15),
            degreeImageUrl: reader.IsDBNull(16) ? null : reader.GetString(16));
    }
}
