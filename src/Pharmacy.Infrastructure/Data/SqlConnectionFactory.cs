using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Data;

/// <summary>
/// Nhà máy tạo kết nối SQL Server từ cấu hình ngoài appsettings.json (0 hard-code).
/// </summary>
public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public int CommandTimeoutSeconds { get; }

    public SqlConnectionFactory(PharmacyAppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (string.IsNullOrWhiteSpace(config.ConnectionString))
        {
            throw new DataAccessException("Chuỗi kết nối CSDL không được để trống.");
        }

        _connectionString = config.ConnectionString;
        CommandTimeoutSeconds = config.CommandTimeoutSeconds > 0 ? config.CommandTimeoutSeconds : 30;
    }

    public SqlConnectionFactory(string connectionString, int commandTimeoutSeconds = 30)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new DataAccessException("Chuỗi kết nối CSDL không được để trống.");
        }

        if (commandTimeoutSeconds <= 0)
        {
            throw new ValidationDomainException("Thời gian chờ lệnh SQL phải lớn hơn 0.");
        }

        _connectionString = connectionString.Trim();
        CommandTimeoutSeconds = commandTimeoutSeconds;
    }

    public static SqlConnectionFactory FromAppConfig(string? configFilePath = null)
    {
        return new SqlConnectionFactory(AppConfigLoader.Load(configFilePath));
    }

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
