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
        new("permissions", "Quản trị Hệ thống", "Phân quyền RBAC (/permissions)", "/permissions", "Toàn quyền", null, null, IsAdminLocked: true),
        new("system-settings", "Quản trị Hệ thống", "Cấu hình Hệ thống & VietQR (/system-settings)", "/system-settings", "Toàn quyền", null, null),
        new("backup-restore", "Quản trị Hệ thống", "Sao lưu & Phục hồi (/backup-restore)", "/backup-restore", "Toàn quyền", null, null),
        new("profile", "Quản trị Hệ thống", "Hồ sơ cá nhân & Đổi mật khẩu", null, "Có", "Có", "Có"),

        // 2. Danh mục
        new("drugs", "Danh mục", "Danh mục Thuốc (/drugs)", "/drugs", "Toàn quyền", "Toàn quyền", "Xem & Tra cứu"),
        new("suppliers", "Danh mục", "Nhà cung cấp (/suppliers)", "/suppliers", "Toàn quyền", "Toàn quyền", null),
        new("customers", "Danh mục", "Khách hàng (/customers)", "/customers", "Toàn quyền", "Xem & Tra cứu", "Toàn quyền"),
        new("promotions", "Danh mục", "Khuyến mãi (/promotions)", "/promotions", "Toàn quyền", "Xem", "Xem & Áp dụng POS"),

        // 3. Kho thuốc
        new("imports", "Kho thuốc", "Quản lý Nhập kho (/imports)", "/imports", "Toàn quyền", "Toàn quyền", null),
        new("batches", "Kho thuốc", "Quản lý Lô thuốc FEFO (/batches)", "/batches", "Toàn quyền", "Toàn quyền", "Xem tồn kho"),
        new("disposals", "Kho thuốc", "Kiểm kê & Xuất hủy (/disposals)", "/disposals", "Duyệt xuất hủy", "Kiểm kê & Lập phiếu", null),
        new("debt-payments", "Kho thuốc", "Thanh toán Công nợ NCC (/debt-payments)", "/debt-payments", "Toàn quyền & Hủy phiếu", "Lập & Hoàn tất", null),

        // 4. Bán thuốc
        new("pos", "Bán thuốc", "Bán thuốc POS (/pos)", "/pos", "Toàn quyền", null, "Toàn quyền"),
        new("invoices", "Bán thuốc", "Quản lý Hóa đơn (/invoices)", "/invoices", "Toàn quyền", null, "Toàn quyền"),
        new("returns", "Bán thuốc", "Đổi trả hàng (/returns)", "/returns", "Toàn quyền", null, "Toàn quyền"),
        new("shifts", "Bán thuốc", "Quản lý Ca làm việc (/shifts)", "/shifts", "Toàn quyền", null, "Toàn quyền"),

        // 5. Báo cáo & Thống kê
        new("reports-revenue", "Báo cáo & Thống kê", "BC Doanh thu & Lợi nhuận (/reports/revenue)", "/reports/revenue", "Toàn quyền & Đối soát", null, "Xem báo cáo"),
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
