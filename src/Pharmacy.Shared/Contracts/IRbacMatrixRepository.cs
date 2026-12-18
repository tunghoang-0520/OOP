using Pharmacy.Shared.Domain;

namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Một dòng trong ma trận phân quyền RBAC theo từng chức năng/màn hình.
/// Giá trị null nghĩa là vai trò không có quyền truy cập chức năng đó.
/// </summary>
public sealed record RbacMatrixEntry(
    string FeatureKey,
    string Group,
    string FeatureName,
    string? RoutePath,
    string? AdminAccess,
    string? WarehouseManagerAccess,
    string? PharmacistAccess,
    bool IsAdminLocked = false)
{
    public string? GetAccessForRole(UserRole role) => role switch
    {
        UserRole.Admin => AdminAccess,
        UserRole.WarehouseManager => WarehouseManagerAccess,
        UserRole.Pharmacist => PharmacistAccess,
        _ => null
    };

    public bool IsRoleAllowed(UserRole role) => !string.IsNullOrWhiteSpace(GetAccessForRole(role));

    public IReadOnlyList<UserRole> GetAllowedRoles()
    {
        var roles = new List<UserRole>(3);
        if (!string.IsNullOrWhiteSpace(AdminAccess)) roles.Add(UserRole.Admin);
        if (!string.IsNullOrWhiteSpace(WarehouseManagerAccess)) roles.Add(UserRole.WarehouseManager);
        if (!string.IsNullOrWhiteSpace(PharmacistAccess)) roles.Add(UserRole.Pharmacist);
        return roles;
    }
}

public sealed record RbacMatrixEntryUpdate(
    string FeatureKey,
    string? AdminAccess,
    string? WarehouseManagerAccess,
    string? PharmacistAccess);

public sealed record UpdateRbacMatrixRequest(
    IReadOnlyList<RbacMatrixEntryUpdate> Entries);

public sealed record RbacMatrixSnapshotDto(
    IReadOnlyList<RbacMatrixEntry> Entries,
    DateTime? LastUpdatedAt,
    string? LastUpdatedByName);

/// <summary>
/// Kho lưu trữ ma trận phân quyền RBAC trong cơ sở dữ liệu (dbo.RbacPermissionMatrix).
/// </summary>
public interface IRbacMatrixRepository
{
    IReadOnlyList<RbacMatrixEntry> GetAll(out DateTime? lastUpdatedAt, out string? lastUpdatedByName);

    void SaveAll(
        IReadOnlyList<RbacMatrixEntry> entries,
        int updatedByUserId,
        DateTime updatedAt);
}

/// <summary>
/// Cung cấp snapshot ma trận phân quyền RBAC đang hiệu lực trong bộ nhớ.
/// </summary>
public interface IRbacMatrixProvider
{
    IReadOnlyList<RbacMatrixEntry> Current { get; }

    DateTime? LastUpdatedAt { get; }

    string? LastUpdatedByName { get; }

    bool IsRoleAllowed(string featureKey, UserRole role);

    IReadOnlyList<UserRole> GetAllowedRoles(string featureKey);

    void Update(IReadOnlyList<RbacMatrixEntry> entries, DateTime? updatedAt, string? updatedByName);
}
