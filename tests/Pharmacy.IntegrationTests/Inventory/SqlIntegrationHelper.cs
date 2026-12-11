using System.Diagnostics;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Infrastructure.Repositories.Inventory;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Pharmacy.IntegrationTests.Inventory;

internal static class SqlIntegrationHelper
{
    public static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "PharmacyManagement.sln");
            if (File.Exists(candidate))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc chứa PharmacyManagement.sln.");
    }

    public static void ResetSeedDatabase()
    {
        string root = FindRepositoryRoot();
        string scriptPath = Path.Combine(root, "Database", "ResetDatabase.ps1");
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException("Không tìm thấy script ResetDatabase.ps1.", scriptPath);
        }

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -SkipExtendedSeed",
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Không thể khởi chạy powershell.exe để nạp lại Seed DB.");

        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"ResetDatabase.ps1 thất bại (ExitCode={process.ExitCode}).\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        }
    }

    public static SqlConnectionFactory CreateConnectionFactory()
    {
        string root = FindRepositoryRoot();
        string localConfig = Path.Combine(root, "src", "Pharmacy.WebApi", "appsettings.json");
        string exampleConfig = Path.Combine(root, "src", "Pharmacy.WebApi", "appsettings.example.json");
        string configPath = File.Exists(localConfig) ? localConfig : exampleConfig;
        PharmacyAppConfig config = AppConfigLoader.Load(configPath);
        return new SqlConnectionFactory(config);
    }
}

internal sealed class TestUserContext : ICurrentUserContext
{
    public int? UserId { get; private set; }
    public string? Username { get; private set; }
    public string? FullName { get; private set; }
    public UserRole? Role { get; private set; }
    public bool IsAuthenticated => UserId.HasValue && Role.HasValue;

    public void SetCurrentUser(int userId, string username, string fullName, UserRole role)
    {
        UserId = userId;
        Username = username;
        FullName = fullName;
        Role = role;
    }

    public void Clear()
    {
        UserId = null;
        Username = null;
        FullName = null;
        Role = null;
    }
}

internal sealed class CapturingEventBus : IPharmacyEventBus
{
    private readonly List<object> _publishedEvents = [];

    public IReadOnlyList<StockChangedEvent> StockChangedEvents =>
        _publishedEvents.OfType<StockChangedEvent>().ToList().AsReadOnly();

    public void Subscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
    {
    }

    public void Unsubscribe<TEvent>(IPharmacyEventObserver<TEvent> observer)
    {
    }

    public void Publish<TEvent>(TEvent domainEvent)
    {
        if (domainEvent is not null)
        {
            _publishedEvents.Add(domainEvent);
        }
    }
}

internal sealed class FaultInjectingSupplierRepo : ISupplierRepository
{
    private readonly SqlSupplierRepository _inner;

    public FaultInjectingSupplierRepo(SqlSupplierRepository inner)
    {
        _inner = inner;
    }

    public Supplier? GetById(int supplierId, IUnitOfWork? uow = null) => _inner.GetById(supplierId, uow);

    public Supplier? GetByCode(string supplierCode, IUnitOfWork? uow = null) => _inner.GetByCode(supplierCode, uow);

    public IReadOnlyList<Supplier> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null, int? supplierGroupId = null)
        => _inner.GetAll(keyword, includeInactive, uow, supplierGroupId);

    public IReadOnlyList<SupplierGroup> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null)
        => _inner.GetAllGroups(includeInactive, uow);

    public SupplierGroup? GetGroupById(int supplierGroupId, IUnitOfWork? uow = null)
        => _inner.GetGroupById(supplierGroupId, uow);

    public int AddGroup(SupplierGroup group, IUnitOfWork? uow = null)
        => _inner.AddGroup(group, uow);

    public void UpdateGroup(SupplierGroup group, IUnitOfWork? uow = null)
        => _inner.UpdateGroup(group, uow);

    public int Add(Supplier supplier, IUnitOfWork? uow = null) => _inner.Add(supplier, uow);

    public void Update(Supplier supplier, IUnitOfWork? uow = null)
    {
        throw new DataAccessException("Injected fault during supplier debt update");
    }
}
