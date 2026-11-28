using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter) cho bảng dbo.Customer.
/// Hỗ trợ tham gia IUnitOfWork ACID Transaction xuyên phân hệ khi tích/trừ điểm (BR10).
/// </summary>
public sealed class SqlCustomerRepository : ICustomerRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlCustomerRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public Customer? GetById(int customerId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerId, CustomerCode, FullName, PhoneNumber, Email, Address,
                       DateOfBirth, AllergyHistory, LoyaltyPoints, MemberTier, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Customer
                WHERE CustomerId = @CustomerId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customerId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public Customer? GetByCode(string customerCode, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerId, CustomerCode, FullName, PhoneNumber, Email, Address,
                       DateOfBirth, AllergyHistory, LoyaltyPoints, MemberTier, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Customer
                WHERE CustomerCode = @CustomerCode;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerCode", SqlDbType.NVarChar, customerCode.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public Customer? GetByPhone(string phoneNumber, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT TOP (1) CustomerId, CustomerCode, FullName, PhoneNumber, Email, Address,
                       DateOfBirth, AllergyHistory, LoyaltyPoints, MemberTier, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Customer
                WHERE PhoneNumber = @PhoneNumber
                ORDER BY CustomerId ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, phoneNumber.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public IReadOnlyList<Customer> Search(
        string? keyword = null,
        CustomerTier? memberTier = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerId, CustomerCode, FullName, PhoneNumber, Email, Address,
                       DateOfBirth, AllergyHistory, LoyaltyPoints, MemberTier, IsActive, CreatedAt, UpdatedAt
                FROM dbo.Customer
                WHERE (@MemberTier IS NULL OR MemberTier = @MemberTier)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR CustomerCode LIKE @KeywordPattern
                       OR FullName LIKE @KeywordPattern
                       OR ISNULL(PhoneNumber, N'') LIKE @KeywordPattern
                       OR ISNULL(AllergyHistory, N'') LIKE @KeywordPattern)
                ORDER BY LoyaltyPoints DESC, CustomerCode ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, memberTier.HasValue ? (byte)memberTier.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var list = new List<Customer>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(Map(reader));
            }

            return (IReadOnlyList<Customer>)list.AsReadOnly();
        });
    }

    public int Insert(Customer customer, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.Customer
                    (CustomerCode, FullName, PhoneNumber, Email, Address, DateOfBirth, AllergyHistory,
                     LoyaltyPoints, MemberTier, IsActive, CreatedAt, UpdatedAt)
                VALUES
                    (@CustomerCode, @FullName, @PhoneNumber, @Email, @Address, @DateOfBirth, @AllergyHistory,
                     @LoyaltyPoints, @MemberTier, @IsActive, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerCode", SqlDbType.NVarChar, customer.CustomerCode);
            SqlRepositoryHelper.AddParam(cmd, "@FullName", SqlDbType.NVarChar, customer.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, customer.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, customer.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, customer.Address);
            SqlRepositoryHelper.AddParam(cmd, "@DateOfBirth", SqlDbType.Date, customer.DateOfBirth);
            SqlRepositoryHelper.AddParam(cmd, "@AllergyHistory", SqlDbType.NVarChar, customer.AllergyHistory);
            SqlRepositoryHelper.AddParam(cmd, "@LoyaltyPoints", SqlDbType.Int, customer.LoyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, (byte)customer.MemberTier);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, customer.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, customer.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, customer.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            customer.SetId(newId);
            return newId;
        });
    }

    public void Update(Customer customer, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(customer);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Customer
                SET FullName = @FullName,
                    PhoneNumber = @PhoneNumber,
                    Email = @Email,
                    Address = @Address,
                    DateOfBirth = @DateOfBirth,
                    AllergyHistory = @AllergyHistory,
                    LoyaltyPoints = @LoyaltyPoints,
                    MemberTier = @MemberTier,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE CustomerId = @CustomerId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customer.Id);
            SqlRepositoryHelper.AddParam(cmd, "@FullName", SqlDbType.NVarChar, customer.FullName);
            SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, customer.PhoneNumber);
            SqlRepositoryHelper.AddParam(cmd, "@Email", SqlDbType.NVarChar, customer.Email);
            SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, customer.Address);
            SqlRepositoryHelper.AddParam(cmd, "@DateOfBirth", SqlDbType.Date, customer.DateOfBirth);
            SqlRepositoryHelper.AddParam(cmd, "@AllergyHistory", SqlDbType.NVarChar, customer.AllergyHistory);
            SqlRepositoryHelper.AddParam(cmd, "@LoyaltyPoints", SqlDbType.Int, customer.LoyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, (byte)customer.MemberTier);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, customer.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, customer.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    public void UpdateLoyalty(
        int customerId,
        int loyaltyPoints,
        CustomerTier memberTier,
        DateTime updatedAt,
        IUnitOfWork? uow = null)
    {
        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Customer
                SET LoyaltyPoints = @LoyaltyPoints,
                    MemberTier = @MemberTier,
                    UpdatedAt = @UpdatedAt
                WHERE CustomerId = @CustomerId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customerId);
            SqlRepositoryHelper.AddParam(cmd, "@LoyaltyPoints", SqlDbType.Int, loyaltyPoints);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, (byte)memberTier);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            cmd.ExecuteNonQuery();
        });
    }

    private static Customer Map(SqlDataReader reader)
    {
        return new Customer(
            customerCode: reader.GetString(1),
            fullName: reader.GetString(2),
            phoneNumber: reader.IsDBNull(3) ? null : reader.GetString(3),
            email: reader.IsDBNull(4) ? null : reader.GetString(4),
            address: reader.IsDBNull(5) ? null : reader.GetString(5),
            dateOfBirth: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            allergyHistory: reader.IsDBNull(7) ? null : reader.GetString(7),
            loyaltyPoints: reader.GetInt32(8),
            memberTier: (CustomerTier)reader.GetByte(9),
            isActive: reader.GetBoolean(10),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(11),
            updatedAt: reader.IsDBNull(12) ? null : reader.GetDateTime(12));
    }
}
