using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Cung cấp snapshot ma trận phân quyền RBAC đang hiệu lực (thread-safe).
/// </summary>
public sealed class RbacMatrixProvider : IRbacMatrixProvider
{
    private readonly object _sync = new();
    private IReadOnlyList<RbacMatrixEntry> _entries;
    private Dictionary<string, RbacMatrixEntry> _byKey;
    private DateTime? _lastUpdatedAt;
    private string? _lastUpdatedByName;

    public RbacMatrixProvider(
        IReadOnlyList<RbacMatrixEntry> initialEntries,
        DateTime? lastUpdatedAt = null,
        string? lastUpdatedByName = null)
    {
        ArgumentNullException.ThrowIfNull(initialEntries);
        _entries = initialEntries;
        _byKey = initialEntries.ToDictionary(e => e.FeatureKey, StringComparer.OrdinalIgnoreCase);
        _lastUpdatedAt = lastUpdatedAt;
        _lastUpdatedByName = lastUpdatedByName;
    }

    public IReadOnlyList<RbacMatrixEntry> Current
    {
        get
        {
            lock (_sync)
            {
                return _entries;
            }
        }
    }

    public DateTime? LastUpdatedAt
    {
        get
        {
            lock (_sync)
            {
                return _lastUpdatedAt;
            }
        }
    }

    public string? LastUpdatedByName
    {
        get
        {
            lock (_sync)
            {
                return _lastUpdatedByName;
            }
        }
    }

    public bool IsRoleAllowed(string featureKey, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(featureKey))
        {
            return false;
        }

        lock (_sync)
        {
            return _byKey.TryGetValue(featureKey, out RbacMatrixEntry? entry) && entry.IsRoleAllowed(role);
        }
    }

    public IReadOnlyList<UserRole> GetAllowedRoles(string featureKey)
    {
        if (string.IsNullOrWhiteSpace(featureKey))
        {
            return Array.Empty<UserRole>();
        }

        lock (_sync)
        {
            return _byKey.TryGetValue(featureKey, out RbacMatrixEntry? entry)
                ? entry.GetAllowedRoles()
                : Array.Empty<UserRole>();
        }
    }

    public void Update(IReadOnlyList<RbacMatrixEntry> entries, DateTime? updatedAt, string? updatedByName)
    {
        ArgumentNullException.ThrowIfNull(entries);
        Dictionary<string, RbacMatrixEntry> nextMap = entries.ToDictionary(e => e.FeatureKey, StringComparer.OrdinalIgnoreCase);

        lock (_sync)
        {
            _entries = entries;
            _byKey = nextMap;
            _lastUpdatedAt = updatedAt;
            _lastUpdatedByName = updatedByName;
        }
    }

    public static IReadOnlyList<RbacMatrixEntry> BuildInitialEntries(
        IReadOnlyList<RbacMatrixEntry> defaultEntries,
        IReadOnlyList<RbacMatrixEntry> dbEntries)
    {
        if (dbEntries is null || dbEntries.Count == 0)
        {
            return defaultEntries;
        }

        Dictionary<string, RbacMatrixEntry> dbMap = dbEntries.ToDictionary(e => e.FeatureKey, StringComparer.OrdinalIgnoreCase);
        var merged = new List<RbacMatrixEntry>(defaultEntries.Count);

        foreach (RbacMatrixEntry def in defaultEntries)
        {
            if (dbMap.TryGetValue(def.FeatureKey, out RbacMatrixEntry? saved))
            {
                string? adminAccess = def.IsAdminLocked && string.IsNullOrWhiteSpace(saved.AdminAccess)
                    ? def.AdminAccess
                    : saved.AdminAccess;

                merged.Add(def with
                {
                    AdminAccess = adminAccess,
                    WarehouseManagerAccess = saved.WarehouseManagerAccess,
                    PharmacistAccess = saved.PharmacistAccess
                });
            }
            else
            {
                merged.Add(def);
            }
        }

        return merged.AsReadOnly();
    }
}
