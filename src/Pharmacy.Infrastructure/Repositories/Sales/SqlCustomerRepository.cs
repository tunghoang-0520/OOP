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
    private const string CustomerSelectColumns = """
        CustomerId, CustomerCode, FullName, CustomerGroupId, PhoneNumber,
        DateOfBirth, Gender, Address, CitizenId, HealthInsuranceNumber,
        AllergyNotes, CurrentDebt, LoyaltyPoints, MemberTier, IsActive,
        CreatedAt, UpdatedAt
        """;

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
            string sql = $"""
                SELECT {CustomerSelectColumns}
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
            string sql = $"""
                SELECT {CustomerSelectColumns}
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
            string sql = $"""
                SELECT TOP (1) {CustomerSelectColumns}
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
        IUnitOfWork? uow = null,
        int? customerGroupId = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            string sql = $"""
                SELECT {CustomerSelectColumns}
                FROM dbo.Customer
                WHERE (@MemberTier IS NULL OR MemberTier = @MemberTier)
                  AND (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@CustomerGroupId IS NULL OR CustomerGroupId = @CustomerGroupId)
                  AND (@Keyword IS NULL
                       OR CustomerCode LIKE @KeywordPattern
                       OR FullName LIKE @KeywordPattern
                       OR ISNULL(PhoneNumber, N'') LIKE @KeywordPattern
                       OR ISNULL(CitizenId, N'') LIKE @KeywordPattern
                       OR ISNULL(HealthInsuranceNumber, N'') LIKE @KeywordPattern)
                ORDER BY LoyaltyPoints DESC, CustomerCode ASC;
                """;

            string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
            string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, memberTier.HasValue ? (byte)memberTier.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerGroupId", SqlDbType.Int, customerGroupId);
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
                    (CustomerCode, FullName, CustomerGroupId, PhoneNumber,
                     DateOfBirth, Gender, Address, CitizenId, HealthInsuranceNumber,
                     AllergyNotes, CurrentDebt, LoyaltyPoints, MemberTier, IsActive,
                     CreatedAt, UpdatedAt)
                VALUES
                    (@CustomerCode, @FullName, @CustomerGroupId, @PhoneNumber,
                     @DateOfBirth, @Gender, @Address, @CitizenId, @HealthInsuranceNumber,
                     @AllergyNotes, @CurrentDebt, @LoyaltyPoints, @MemberTier, @IsActive,
                     @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerCode", SqlDbType.NVarChar, customer.CustomerCode);
            AddCustomerProfileParams(cmd, customer);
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
                    CustomerGroupId = @CustomerGroupId,
                    PhoneNumber = @PhoneNumber,
                    DateOfBirth = @DateOfBirth,
                    Gender = @Gender,
                    Address = @Address,
                    CitizenId = @CitizenId,
                    HealthInsuranceNumber = @HealthInsuranceNumber,
                    AllergyNotes = @AllergyNotes,
                    CurrentDebt = @CurrentDebt,
                    LoyaltyPoints = @LoyaltyPoints,
                    MemberTier = @MemberTier,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE CustomerId = @CustomerId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerId", SqlDbType.Int, customer.Id);
            AddCustomerProfileParams(cmd, customer);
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

    public IReadOnlyList<CustomerGroup> GetAllGroups(bool? isActive = null, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.CustomerGroup
                WHERE (@IsActive IS NULL OR IsActive = @IsActive)
                ORDER BY GroupCode ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);

            var list = new List<CustomerGroup>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapGroup(reader));
            }

            return (IReadOnlyList<CustomerGroup>)list.AsReadOnly();
        });
    }

    public CustomerGroup? GetGroupById(int customerGroupId, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                SELECT CustomerGroupId, GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt
                FROM dbo.CustomerGroup
                WHERE CustomerGroupId = @CustomerGroupId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerGroupId", SqlDbType.Int, customerGroupId);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapGroup(reader) : null;
        });
    }

    public int AddGroup(CustomerGroup group, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.CustomerGroup
                    (GroupCode, GroupName, Description, IsActive, CreatedAt, UpdatedAt)
                VALUES
                    (@GroupCode, @GroupName, @Description, @IsActive, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@GroupCode", SqlDbType.NVarChar, group.GroupCode);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, group.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, group.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, group.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, group.CreatedAt);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, group.UpdatedAt);

            int newId = Convert.ToInt32(cmd.ExecuteScalar());
            group.SetId(newId);
            return newId;
        });
    }

    public void UpdateGroup(CustomerGroup group, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.CustomerGroup
                SET GroupName = @GroupName,
                    Description = @Description,
                    IsActive = @IsActive,
                    UpdatedAt = @UpdatedAt
                WHERE CustomerGroupId = @CustomerGroupId;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@CustomerGroupId", SqlDbType.Int, group.Id);
            SqlRepositoryHelper.AddParam(cmd, "@GroupName", SqlDbType.NVarChar, group.GroupName);
            SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, group.Description);
            SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, group.IsActive);
            SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, group.UpdatedAt ?? DateTime.Now);

            cmd.ExecuteNonQuery();
        });
    }

    private static void AddCustomerProfileParams(SqlCommand cmd, Customer customer)
    {
        SqlRepositoryHelper.AddParam(cmd, "@FullName", SqlDbType.NVarChar, customer.FullName);
        SqlRepositoryHelper.AddParam(cmd, "@CustomerGroupId", SqlDbType.Int, customer.CustomerGroupId);
        SqlRepositoryHelper.AddParam(cmd, "@PhoneNumber", SqlDbType.NVarChar, customer.PhoneNumber);
        SqlRepositoryHelper.AddParam(cmd, "@DateOfBirth", SqlDbType.Date, customer.DateOfBirth?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@Gender", SqlDbType.TinyInt, customer.Gender);
        SqlRepositoryHelper.AddParam(cmd, "@Address", SqlDbType.NVarChar, customer.Address);
        SqlRepositoryHelper.AddParam(cmd, "@CitizenId", SqlDbType.NVarChar, customer.CitizenId);
        SqlRepositoryHelper.AddParam(cmd, "@HealthInsuranceNumber", SqlDbType.NVarChar, customer.HealthInsuranceNumber);
        SqlRepositoryHelper.AddParam(cmd, "@AllergyNotes", SqlDbType.NVarChar, customer.AllergyNotes);
        SqlRepositoryHelper.AddParam(cmd, "@CurrentDebt", SqlDbType.Decimal, customer.CurrentDebt);
    }

    private static Customer Map(SqlDataReader reader)
    {
        return new Customer(
            customerCode: reader.GetString(1),
            fullName: reader.GetString(2),
            phoneNumber: reader.IsDBNull(4) ? null : reader.GetString(4),
            loyaltyPoints: reader.GetInt32(12),
            memberTier: (CustomerTier)reader.GetByte(13),
            isActive: reader.GetBoolean(14),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(15),
            updatedAt: reader.IsDBNull(16) ? null : reader.GetDateTime(16),
            customerGroupId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            dateOfBirth: reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            gender: reader.IsDBNull(6) ? null : reader.GetByte(6),
            address: reader.IsDBNull(7) ? null : reader.GetString(7),
            citizenId: reader.IsDBNull(8) ? null : reader.GetString(8),
            healthInsuranceNumber: reader.IsDBNull(9) ? null : reader.GetString(9),
            allergyNotes: reader.IsDBNull(10) ? null : reader.GetString(10),
            currentDebt: reader.GetDecimal(11));
    }

    private static CustomerGroup MapGroup(SqlDataReader reader)
    {
        return new CustomerGroup(
            groupCode: reader.GetString(1),
            groupName: reader.GetString(2),
            description: reader.IsDBNull(3) ? null : reader.GetString(3),
            isActive: reader.GetBoolean(4),
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(5),
            updatedAt: reader.IsDBNull(6) ? null : reader.GetDateTime(6));
    }
}
