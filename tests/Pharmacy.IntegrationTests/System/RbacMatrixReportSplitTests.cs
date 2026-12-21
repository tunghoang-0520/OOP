using Pharmacy.Infrastructure.Config;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.IntegrationTests.System;

public sealed class RbacMatrixReportSplitTests
{
    [Fact]
    public void IT16_DefaultEntries_SplitsReportsIntoInventoryAndRevenueGroups_WithoutChangingNamesOrRoutes()
    {
        // Arrange
        IReadOnlyList<RbacMatrixEntry> defaults = RbacMatrixService.DefaultEntries;

        // Act
        var inventoryReports = defaults
            .Where(e => string.Equals(e.Group, "Báo cáo Kho", StringComparison.Ordinal))
            .ToList();
        var revenueReports = defaults
            .Where(e => string.Equals(e.Group, "Báo cáo Doanh Thu", StringComparison.Ordinal))
            .ToList();
        var legacyGroup = defaults
            .Where(e => string.Equals(e.Group, "Báo cáo", StringComparison.Ordinal)
                || string.Equals(e.Group, "Báo cáo thống kê", StringComparison.Ordinal))
            .ToList();

        // Assert
        Assert.Empty(legacyGroup);

        Assert.Equal(
            new[] { "reports-inventory", "reports-procurement" },
            inventoryReports.Select(e => e.FeatureKey).ToArray());
        Assert.Equal(
            new[] { "/reports/inventory", "/reports/procurement" },
            inventoryReports.Select(e => e.RoutePath).ToArray());
        Assert.Equal(
            new[] { "Báo cáo Tồn kho (/reports/inventory)", "Báo cáo Nhập hàng (/reports/procurement)" },
            inventoryReports.Select(e => e.FeatureName).ToArray());

        Assert.Equal(
            new[] { "reports-revenue", "reports-prescriptions", "reports-profit" },
            revenueReports.Select(e => e.FeatureKey).ToArray());
        Assert.Equal(
            new[] { "/reports/revenue", "/reports/prescriptions", "/reports/profit" },
            revenueReports.Select(e => e.RoutePath).ToArray());
        Assert.Equal(
            new[]
            {
                "Báo cáo Doanh thu (/reports/revenue)",
                "Báo cáo Đơn thuốc (/reports/prescriptions)",
                "Báo cáo Lợi nhuận (/reports/profit)"
            },
            revenueReports.Select(e => e.FeatureName).ToArray());
    }

    [Fact]
    public void IT17_BuildInitialEntries_LegacySavedReportGroup_MigratesToNewSplitGroupsWhilePreservingPermissions()
    {
        // Arrange
        var legacyDbEntries = new List<RbacMatrixEntry>
        {
            new("reports-inventory", "Báo cáo", "Báo cáo Tồn kho (/reports/inventory)", "/reports/inventory", "Toàn quyền", "Xem", null),
            new("reports-revenue", "Báo cáo", "Báo cáo Doanh thu (/reports/revenue)", "/reports/revenue", "Toàn quyền", null, "Toàn quyền")
        };

        // Act
        IReadOnlyList<RbacMatrixEntry> merged = RbacMatrixProvider.BuildInitialEntries(
            RbacMatrixService.DefaultEntries,
            legacyDbEntries);

        // Assert
        RbacMatrixEntry inv = merged.Single(e => e.FeatureKey == "reports-inventory");
        RbacMatrixEntry rev = merged.Single(e => e.FeatureKey == "reports-revenue");

        Assert.Equal("Báo cáo Kho", inv.Group);
        Assert.Equal("Xem", inv.WarehouseManagerAccess);

        Assert.Equal("Báo cáo Doanh Thu", rev.Group);
        Assert.Equal("Toàn quyền", rev.PharmacistAccess);
    }
}
