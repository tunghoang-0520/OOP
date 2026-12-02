using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Quản lý và cập nhật ma trận phân quyền RBAC theo vai trò.
/// Chỉ Admin mới có quyền sửa đổi hoặc khôi phục mặc định ma trận phân quyền.
/// </summary>
public sealed class RbacMatrixService
{
    public static readonly IReadOnlyList<RbacMatrixEntry> DefaultEntries =
    [
        // 1. Quản trị Hệ thống
        new("users", "Quản trị Hệ thống", "Quản lý Tài khoản (/users)", "/users", "Toàn quyền", null, null, IsAdminLocked: true),
        new("permissions", "Quản trị Hệ thống", "Phân quyền (/permissions)", "/permissions", "Toàn quyền", null, null, IsAdminLocked: true),
        new("system-settings", "Quản trị Hệ thống", "Quản lý Cấu hình (/system-settings)", "/system-settings", "Toàn quyền", null, null),
        new("backup-restore", "Quản trị Hệ thống", "Sao lưu và Phục hồi (/backup-restore)", "/backup-restore", "Toàn quyền", null, null),
        new("profile", "Quản trị Hệ thống", "Hồ sơ cá nhân & Đổi mật khẩu", null, "Toàn quyền", "Toàn quyền", "Toàn quyền"),

        // 2. Quản lý Danh mục
        new("drugs", "Quản lý Danh mục", "Quản lý Danh mục Thuốc (/drugs)", "/drugs", "Toàn quyền", "Toàn quyền", "Xem"),
        new("suppliers", "Quản lý Danh mục", "Quản lý Nhà cung cấp (/suppliers)", "/suppliers", "Toàn quyền", "Toàn quyền", null),
        new("customers", "Quản lý Danh mục", "Quản lý Khách hàng (/customers)", "/customers", "Toàn quyền", "Xem", "Toàn quyền"),
        new("promotions", "Quản lý Danh mục", "Quản lý Khuyến mãi (/promotions)", "/promotions", "Toàn quyền", "Xem", "Xem"),

        // 3. Quản lý Kho thuốc
        new("purchase-orders", "Quản lý Kho thuốc", "Đặt hàng NCC (/purchase-orders)", "/purchase-orders", "Toàn quyền", "Toàn quyền", null),
        new("imports", "Quản lý Kho thuốc", "Quản lý Nhập kho (/imports)", "/imports", "Toàn quyền", "Toàn quyền", null),
        new("batches", "Quản lý Kho thuốc", "Quản lý Lô thuốc (/batches)", "/batches", "Toàn quyền", "Toàn quyền", "Xem"),
        new("disposals", "Quản lý Kho thuốc", "Kiểm kê & Xuất hủy (/disposals)", "/disposals", "Toàn quyền", "Toàn quyền", null),
        new("debt-payments", "Quản lý Kho thuốc", "Thanh toán Công nợ NCC (/debt-payments)", "/debt-payments", "Toàn quyền", "Toàn quyền", null),
        new("supplier-returns", "Quản lý Kho thuốc", "Trả hàng NCC (/supplier-returns)", "/supplier-returns", "Toàn quyền", "Toàn quyền", null),

        // 4. Quản lý Bán thuốc
        new("pos", "Quản lý Bán thuốc", "Bán thuốc (/pos)", "/pos", "Toàn quyền", null, "Toàn quyền"),
        new("invoices", "Quản lý Bán thuốc", "Quản lý Hóa đơn (/invoices)", "/invoices", "Toàn quyền", null, "Toàn quyền"),
        new("returns", "Quản lý Bán thuốc", "Đổi trả (/returns)", "/returns", "Toàn quyền", null, "Toàn quyền"),
        new("shifts", "Quản lý Bán thuốc", "Quản lý Ca (/shifts)", "/shifts", "Toàn quyền", null, "Toàn quyền"),

        // 5. Báo cáo & Thống kê
        new("reports-revenue", "Báo cáo & Thống kê", "BC Doanh thu & Lợi nhuận (/reports/revenue)", "/reports/revenue", "Toàn quyền", null, "Xem"),
        new("reports-inventory", "Báo cáo & Thống kê", "BC Tồn kho & Cận date (/reports/inventory)", "/reports/inventory", "Toàn quyền", "Toàn quyền", null),
        new("reports-procurement", "Báo cáo & Thống kê", "BC Nhập hàng & Công nợ (/reports/procurement)", "/reports/procurement", "Toàn quyền", "Toàn quyền", null),
        new("reports-forecast", "Báo cáo & Thống kê", "Dự báo nhập hàng, xả kho (/reports/forecast)", "/reports/forecast", "Toàn quyền", "Toàn quyền", null),
    ];

    private readonly IRbacMatrixRepository _repository;
    private readonly IRbacMatrixProvider _provider;
    private readonly ICurrentUserContext _userContext;
    private readonly IAuditLogService? _auditLogService;

    public RbacMatrixService(
        IRbacMatrixRepository repository,
        IRbacMatrixProvider provider,
        ICurrentUserContext userContext,
        IAuditLogService? auditLogService = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(userContext);

        _repository = repository;
        _provider = provider;
        _userContext = userContext;
        _auditLogService = auditLogService;
    }

    public RbacMatrixSnapshotDto GetMatrix()
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return new RbacMatrixSnapshotDto(
            Entries: _provider.Current,
            LastUpdatedAt: _provider.LastUpdatedAt,
            LastUpdatedByName: _provider.LastUpdatedByName);
    }

    public RbacMatrixSnapshotDto UpdateMatrix(UpdateRbacMatrixRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (request is null || request.Entries is null || request.Entries.Count == 0)
        {
            throw new ValidationDomainException("Danh sách cập nhật ma trận phân quyền không được để trống.");
        }

        Dictionary<string, RbacMatrixEntry> currentMap = _provider.Current
            .ToDictionary(e => e.FeatureKey, StringComparer.OrdinalIgnoreCase);

        Dictionary<string, RbacMatrixEntryUpdate> updateMap = new(StringComparer.OrdinalIgnoreCase);
        foreach (RbacMatrixEntryUpdate item in request.Entries)
        {
            if (string.IsNullOrWhiteSpace(item.FeatureKey))
            {
                throw new ValidationDomainException("FeatureKey trong ma trận phân quyền không được để trống.");
            }

            if (!currentMap.ContainsKey(item.FeatureKey.Trim()))
            {
                throw new ValidationDomainException($"Chức năng phân quyền '{item.FeatureKey}' không tồn tại.");
            }

            updateMap[item.FeatureKey.Trim()] = item;
        }

        var nextEntries = new List<RbacMatrixEntry>(DefaultEntries.Count);
        foreach (RbacMatrixEntry def in DefaultEntries)
        {
            RbacMatrixEntry current = currentMap.TryGetValue(def.FeatureKey, out RbacMatrixEntry? found) ? found : def;

            if (updateMap.TryGetValue(def.FeatureKey, out RbacMatrixEntryUpdate? update))
            {
                string? adminAccess = NormalizeAccess(update.AdminAccess);
                string? warehouseAccess = NormalizeAccess(update.WarehouseManagerAccess);
                string? pharmacistAccess = NormalizeAccess(update.PharmacistAccess);

                if (def.IsAdminLocked && string.IsNullOrWhiteSpace(adminAccess))
                {
                    throw new ValidationDomainException(
                        $"Không thể thu hồi quyền Quản trị viên (Admin) đối với chức năng '{def.FeatureName}'.");
                }

                nextEntries.Add(def with
                {
                    AdminAccess = adminAccess,
                    WarehouseManagerAccess = warehouseAccess,
                    PharmacistAccess = pharmacistAccess
                });
            }
            else
            {
                nextEntries.Add(current);
            }
        }

        DateTime now = DateTime.Now;
        IReadOnlyList<RbacMatrixEntry> readonlyNext = nextEntries.AsReadOnly();
        _repository.SaveAll(readonlyNext, actorUserId, now);
        _provider.Update(readonlyNext, now, _userContext.FullName ?? _userContext.Username);

        _auditLogService?.Record(
            eventType: "RBAC_MATRIX_UPDATED",
            severity: "INFO",
            actionSummary: $"Admin cập nhật ma trận phân quyền ({updateMap.Count} dòng).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return new RbacMatrixSnapshotDto(
            Entries: _provider.Current,
            LastUpdatedAt: _provider.LastUpdatedAt,
            LastUpdatedByName: _provider.LastUpdatedByName);
    }

    public RbacMatrixSnapshotDto ResetToDefaults()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        DateTime now = DateTime.Now;
        _repository.SaveAll(DefaultEntries, actorUserId, now);
        _provider.Update(DefaultEntries, now, _userContext.FullName ?? _userContext.Username);

        _auditLogService?.Record(
            eventType: "RBAC_MATRIX_RESET",
            severity: "WARNING",
            actionSummary: "Admin khôi phục ma trận phân quyền RBAC về mặc định.",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return new RbacMatrixSnapshotDto(
            Entries: _provider.Current,
            LastUpdatedAt: _provider.LastUpdatedAt,
            LastUpdatedByName: _provider.LastUpdatedByName);
    }

    private static string? NormalizeAccess(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > 120)
        {
            throw new ValidationDomainException("Mô tả quyền truy cập không được vượt quá 120 ký tự.");
        }

        return trimmed;
    }
}
