using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository ADO.NET thuần (100% SqlParameter, 0 N+1 query) cho dbo.PriceBook &amp; dbo.PriceBookItem.
/// </summary>
public sealed class SqlPriceBookRepository : IPriceBookRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    private const string HeaderColumns = """
        PriceBookId, PriceBookCode, PriceBookName, CustomerGroupId, MinMemberTier,
        StartDate, EndDate, IsDefault, IsActive, Description, CreatedAt, UpdatedAt
        """;

    public SqlPriceBookRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public PriceBook? GetById(int id, IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PriceBook
                WHERE PriceBookId = @PriceBookId;
                """;

            PriceBook? priceBook;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PriceBookId", SqlDbType.Int, id);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                priceBook = MapHeader(reader);
            }

            LoadItemsForSingle(conn, tx, priceBook);
            return priceBook;
        });
    }

    public PriceBook? GetByCode(string code, IUnitOfWork? uow = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PriceBook
                WHERE PriceBookCode = @PriceBookCode;
                """;

            PriceBook? priceBook;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PriceBookCode", SqlDbType.NVarChar, code.Trim().ToUpperInvariant());
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return null;
                }

                priceBook = MapHeader(reader);
            }

            LoadItemsForSingle(conn, tx, priceBook);
            return priceBook;
        });
    }

    public IReadOnlyList<PriceBook> Search(
        string? keyword = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
    {
        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string headerSql = $"""
                SELECT {HeaderColumns}
                FROM dbo.PriceBook
                WHERE (@IsActive IS NULL OR IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR PriceBookCode LIKE @KeywordPattern
                       OR PriceBookName LIKE @KeywordPattern
                       OR ISNULL(Description, N'') LIKE @KeywordPattern)
                ORDER BY IsActive DESC, IsDefault DESC, PriceBookName ASC, PriceBookId ASC;
                """;

            var booksById = new Dictionary<int, PriceBook>();
            var ordered = new List<PriceBook>();

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(cmd, keyword, isActive);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var book = MapHeader(reader);
                    booksById[book.Id] = book;
                    ordered.Add(book);
                }
            }

            if (ordered.Count == 0)
            {
                return (IReadOnlyList<PriceBook>)ordered.AsReadOnly();
            }

            const string itemsSql = """
                SELECT item.PriceBookItemId, item.PriceBookId, item.DrugId, item.CustomPrice,
                       d.DrugCode, d.DrugName, d.Unit, d.ListPrice
                FROM dbo.PriceBookItem item
                INNER JOIN dbo.PriceBook pb ON pb.PriceBookId = item.PriceBookId
                INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
                WHERE (@IsActive IS NULL OR pb.IsActive = @IsActive)
                  AND (@Keyword IS NULL
                       OR pb.PriceBookCode LIKE @KeywordPattern
                       OR pb.PriceBookName LIKE @KeywordPattern
                       OR ISNULL(pb.Description, N'') LIKE @KeywordPattern)
                ORDER BY item.PriceBookItemId ASC;
                """;

            using (var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemsSql, _connectionFactory.CommandTimeoutSeconds))
            {
                AddSearchParams(itemCmd, keyword, isActive);
                using var itemReader = itemCmd.ExecuteReader();
                while (itemReader.Read())
                {
                    var item = MapItem(itemReader);
                    if (booksById.TryGetValue(item.PriceBookId, out var owner))
                    {
                        owner.LoadExistingItem(item);
                    }
                }
            }

            return (IReadOnlyList<PriceBook>)ordered.AsReadOnly();
        });
    }

    public int Insert(PriceBook priceBook, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(priceBook);

        return ExecuteInTransaction(uow, (conn, tx) =>
        {
            const string headerSql = """
                INSERT INTO dbo.PriceBook
                    (PriceBookCode, PriceBookName, CustomerGroupId, MinMemberTier,
                     StartDate, EndDate, IsDefault, IsActive, Description, CreatedAt, UpdatedAt)
                VALUES
                    (@PriceBookCode, @PriceBookName, @CustomerGroupId, @MinMemberTier,
                     @StartDate, @EndDate, @IsDefault, @IsActive, @Description, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
                """;

            int newId;
            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, headerSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PriceBookCode", SqlDbType.NVarChar, priceBook.PriceBookCode);
                AddMutableHeaderParams(cmd, priceBook);
                SqlRepositoryHelper.AddParam(cmd, "@CreatedAt", SqlDbType.DateTime2, priceBook.CreatedAt);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, priceBook.UpdatedAt);

                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            priceBook.SetId(newId);
            InsertItems(conn, tx, newId, priceBook.Items);
            return newId;
        });
    }

    public void Update(PriceBook priceBook, IUnitOfWork? uow = null)
    {
        ArgumentNullException.ThrowIfNull(priceBook);

        ExecuteInTransaction(uow, (conn, tx) =>
        {
            const string updateHeaderSql = """
                UPDATE dbo.PriceBook
                SET PriceBookName = @PriceBookName,
                    CustomerGroupId = @CustomerGroupId,
                    MinMemberTier = @MinMemberTier,
                    StartDate = @StartDate,
                    EndDate = @EndDate,
                    IsDefault = @IsDefault,
                    IsActive = @IsActive,
                    Description = @Description,
                    UpdatedAt = @UpdatedAt
                WHERE PriceBookId = @PriceBookId;
                """;

            using (var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, updateHeaderSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(cmd, "@PriceBookId", SqlDbType.Int, priceBook.Id);
                AddMutableHeaderParams(cmd, priceBook);
                SqlRepositoryHelper.AddParam(cmd, "@UpdatedAt", SqlDbType.DateTime2, priceBook.UpdatedAt ?? DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            const string deleteItemsSql = """
                DELETE FROM dbo.PriceBookItem
                WHERE PriceBookId = @PriceBookId;
                """;

            using (var deleteCmd = SqlRepositoryHelper.CreateCommand(conn, tx, deleteItemsSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(deleteCmd, "@PriceBookId", SqlDbType.Int, priceBook.Id);
                deleteCmd.ExecuteNonQuery();
            }

            InsertItems(conn, tx, priceBook.Id, priceBook.Items);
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
        int priceBookId,
        IReadOnlyList<PriceBookItem> items)
    {
        const string itemSql = """
            INSERT INTO dbo.PriceBookItem
                (PriceBookId, DrugId, CustomPrice, UpdatedAt)
            VALUES
                (@PriceBookId, @DrugId, @CustomPrice, @UpdatedAt);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;

        DateTime updatedAt = DateTime.Now;
        foreach (PriceBookItem item in items)
        {
            item.AttachToPriceBook(priceBookId);

            using var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemSql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(itemCmd, "@PriceBookId", SqlDbType.Int, priceBookId);
            SqlRepositoryHelper.AddParam(itemCmd, "@DrugId", SqlDbType.Int, item.DrugId);
            SqlRepositoryHelper.AddParam(itemCmd, "@CustomPrice", SqlDbType.Decimal, item.CustomPrice);
            SqlRepositoryHelper.AddParam(itemCmd, "@UpdatedAt", SqlDbType.DateTime2, updatedAt);

            int itemId = Convert.ToInt32(itemCmd.ExecuteScalar());
            if (item.Id == 0)
            {
                item.SetId(itemId);
            }
        }
    }

    private void LoadItemsForSingle(SqlConnection conn, SqlTransaction? tx, PriceBook priceBook)
    {
        const string itemsSql = """
            SELECT item.PriceBookItemId, item.PriceBookId, item.DrugId, item.CustomPrice,
                   d.DrugCode, d.DrugName, d.Unit, d.ListPrice
            FROM dbo.PriceBookItem item
            INNER JOIN dbo.Drug d ON d.DrugId = item.DrugId
            WHERE item.PriceBookId = @PriceBookId
            ORDER BY item.PriceBookItemId ASC;
            """;

        using var itemCmd = SqlRepositoryHelper.CreateCommand(conn, tx, itemsSql, _connectionFactory.CommandTimeoutSeconds);
        SqlRepositoryHelper.AddParam(itemCmd, "@PriceBookId", SqlDbType.Int, priceBook.Id);
        using var reader = itemCmd.ExecuteReader();
        while (reader.Read())
        {
            priceBook.LoadExistingItem(MapItem(reader));
        }
    }

    private static void AddMutableHeaderParams(SqlCommand cmd, PriceBook priceBook)
    {
        SqlRepositoryHelper.AddParam(cmd, "@PriceBookName", SqlDbType.NVarChar, priceBook.PriceBookName);
        SqlRepositoryHelper.AddParam(cmd, "@CustomerGroupId", SqlDbType.Int, priceBook.CustomerGroupId);
        SqlRepositoryHelper.AddParam(
            cmd,
            "@MinMemberTier",
            SqlDbType.TinyInt,
            priceBook.MinMemberTier.HasValue ? (byte)priceBook.MinMemberTier.Value : null);
        SqlRepositoryHelper.AddParam(cmd, "@StartDate", SqlDbType.Date, priceBook.StartDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@EndDate", SqlDbType.Date, priceBook.EndDate?.Date);
        SqlRepositoryHelper.AddParam(cmd, "@IsDefault", SqlDbType.Bit, priceBook.IsDefault);
        SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, priceBook.IsActive);
        SqlRepositoryHelper.AddParam(cmd, "@Description", SqlDbType.NVarChar, priceBook.Description);
    }

    private static void AddSearchParams(SqlCommand cmd, string? keyword, bool? isActive)
    {
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        SqlRepositoryHelper.AddParam(cmd, "@IsActive", SqlDbType.Bit, isActive);
        SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
        SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);
    }

    private static PriceBook MapHeader(SqlDataReader reader)
    {
        return new PriceBook(
            priceBookCode: reader.GetString(1),
            priceBookName: reader.GetString(2),
            customerGroupId: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            minMemberTier: reader.IsDBNull(4) ? null : (CustomerTier)reader.GetByte(4),
            startDate: reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            endDate: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            isDefault: reader.GetBoolean(7),
            isActive: reader.GetBoolean(8),
            description: reader.IsDBNull(9) ? null : reader.GetString(9),
            items: null,
            id: reader.GetInt32(0),
            createdAt: reader.GetDateTime(10),
            updatedAt: reader.IsDBNull(11) ? null : reader.GetDateTime(11));
    }

    private static PriceBookItem MapItem(SqlDataReader reader)
    {
        return new PriceBookItem(
            drugId: reader.GetInt32(2),
            customPrice: reader.GetDecimal(3),
            priceBookId: reader.GetInt32(1),
            id: reader.GetInt32(0),
            drugCode: reader.IsDBNull(4) ? null : reader.GetString(4),
            drugName: reader.IsDBNull(5) ? null : reader.GetString(5),
            unit: reader.IsDBNull(6) ? null : reader.GetString(6),
            listPrice: reader.IsDBNull(7) ? null : reader.GetDecimal(7));
    }
}
