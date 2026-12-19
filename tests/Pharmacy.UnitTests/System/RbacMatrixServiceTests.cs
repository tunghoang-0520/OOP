using Moq;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Xunit;

namespace Pharmacy.UnitTests.SystemConfig;

public sealed class RbacMatrixServiceTests
{
    private sealed class FakeUserContext : ICurrentUserContext
    {
        public int? UserId { get; set; }
        public string? Username { get; set; }
        public string? FullName { get; set; }
        public UserRole? Role { get; set; }
        public bool IsAuthenticated => UserId is > 0 && Role is not null;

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

    [Fact]
    public void GetMatrix_AuthenticatedUser_ReturnsDefaultEntries()
    {
        var repo = new Mock<IRbacMatrixRepository>();
        var provider = new RbacMatrixProvider(RbacMatrixService.DefaultEntries);
        var user = new FakeUserContext { UserId = 2, Username = "duocsi01", FullName = "Dược sĩ 1", Role = UserRole.Pharmacist };
        var service = new RbacMatrixService(repo.Object, provider, user);

        RbacMatrixSnapshotDto snapshot = service.GetMatrix();

        Assert.Equal(RbacMatrixService.DefaultEntries.Count, snapshot.Entries.Count);
        Assert.True(provider.IsRoleAllowed("pos", UserRole.Pharmacist));
        Assert.False(provider.IsRoleAllowed("pos", UserRole.WarehouseManager));
    }

    [Fact]
    public void UpdateMatrix_ByAdmin_UpdatesProviderAndPersistsToRepository()
    {
        var repo = new Mock<IRbacMatrixRepository>();
        var provider = new RbacMatrixProvider(RbacMatrixService.DefaultEntries);
        var admin = new FakeUserContext { UserId = 1, Username = "admin", FullName = "Quản trị viên", Role = UserRole.Admin };
        var service = new RbacMatrixService(repo.Object, provider, admin);

        // Grant WarehouseManager access to POS, revoke Pharmacist access from reports-revenue
        var request = new UpdateRbacMatrixRequest(
        [
            new RbacMatrixEntryUpdate("pos", "Toàn quyền", "Toàn quyền", "Toàn quyền"),
            new RbacMatrixEntryUpdate("reports-revenue", "Toàn quyền", null, null)
        ]);

        RbacMatrixSnapshotDto updated = service.UpdateMatrix(request);

        Assert.True(provider.IsRoleAllowed("pos", UserRole.WarehouseManager));
        Assert.False(provider.IsRoleAllowed("reports-revenue", UserRole.Pharmacist));
        Assert.Equal("Toàn quyền", updated.Entries.Single(e => e.FeatureKey == "pos").WarehouseManagerAccess);
        Assert.Null(updated.Entries.Single(e => e.FeatureKey == "reports-revenue").PharmacistAccess);
        repo.Verify(r => r.SaveAll(It.Is<IReadOnlyList<RbacMatrixEntry>>(list => list.Count == RbacMatrixService.DefaultEntries.Count), 1, It.IsAny<DateTime>()), Times.Once);

        // Reject arbitrary free-text access strings that could bypass read-only checks
        var invalidRequest = new UpdateRbacMatrixRequest(
        [
            new RbacMatrixEntryUpdate("pos", "Toàn quyền", "Chỉ xem", "Toàn quyền")
        ]);
        Assert.Throws<ValidationDomainException>(() => service.UpdateMatrix(invalidRequest));
    }

    [Theory]
    [InlineData(UserRole.Pharmacist)]
    [InlineData(UserRole.WarehouseManager)]
    public void UpdateMatrix_ByNonAdmin_ThrowsUnauthorized(UserRole role)
    {
        var repo = new Mock<IRbacMatrixRepository>();
        var provider = new RbacMatrixProvider(RbacMatrixService.DefaultEntries);
        var user = new FakeUserContext { UserId = 3, Username = "staff", FullName = "Nhân viên", Role = role };
        var service = new RbacMatrixService(repo.Object, provider, user);

        var request = new UpdateRbacMatrixRequest([new RbacMatrixEntryUpdate("drugs", "Toàn quyền", "Toàn quyền", null)]);

        Assert.Throws<UnauthorizedAccessDomainException>(() => service.UpdateMatrix(request));
        repo.Verify(r => r.SaveAll(It.IsAny<IReadOnlyList<RbacMatrixEntry>>(), It.IsAny<int>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Theory]
    [InlineData("users")]
    [InlineData("permissions")]
    public void UpdateMatrix_RevokingAdminFromLockedFeature_ThrowsValidationException(string lockedKey)
    {
        var repo = new Mock<IRbacMatrixRepository>();
        var provider = new RbacMatrixProvider(RbacMatrixService.DefaultEntries);
        var admin = new FakeUserContext { UserId = 1, Username = "admin", FullName = "Quản trị viên", Role = UserRole.Admin };
        var service = new RbacMatrixService(repo.Object, provider, admin);

        var request = new UpdateRbacMatrixRequest([new RbacMatrixEntryUpdate(lockedKey, null, null, null)]);

        Assert.Throws<ValidationDomainException>(() => service.UpdateMatrix(request));
        repo.Verify(r => r.SaveAll(It.IsAny<IReadOnlyList<RbacMatrixEntry>>(), It.IsAny<int>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public void ResetToDefaults_ByAdmin_RestoresDefaultMatrix()
    {
        var repo = new Mock<IRbacMatrixRepository>();
        var provider = new RbacMatrixProvider(RbacMatrixService.DefaultEntries);
        var admin = new FakeUserContext { UserId = 1, Username = "admin", FullName = "Quản trị viên", Role = UserRole.Admin };
        var service = new RbacMatrixService(repo.Object, provider, admin);

        service.UpdateMatrix(new UpdateRbacMatrixRequest(
        [
            new RbacMatrixEntryUpdate("pos", "Toàn quyền", "Toàn quyền", null)
        ]));
        Assert.True(provider.IsRoleAllowed("pos", UserRole.WarehouseManager));
        Assert.False(provider.IsRoleAllowed("pos", UserRole.Pharmacist));

        RbacMatrixSnapshotDto reset = service.ResetToDefaults();

        Assert.False(provider.IsRoleAllowed("pos", UserRole.WarehouseManager));
        Assert.True(provider.IsRoleAllowed("pos", UserRole.Pharmacist));
        Assert.Equal("Toàn quyền", reset.Entries.Single(e => e.FeatureKey == "pos").PharmacistAccess);
    }

    [Fact]
    public void RoleGuard_DynamicFeatureScope_OverridesAndRestoresOnDispose()
    {
        var warehouse = new FakeUserContext { UserId = 4, Username = "kho01", FullName = "Thủ kho", Role = UserRole.WarehouseManager };

        // Outside scope: static check rejects WarehouseManager for Pharmacist-only action
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist));

        // Inside dynamic scope where WarehouseManager is granted access: allowed
        using (RoleGuard.BeginDynamicFeatureScope([UserRole.Admin, UserRole.WarehouseManager]))
        {
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist);
            Assert.True(RoleGuard.HasAnyRole(warehouse, UserRole.Admin, UserRole.Pharmacist));
        }

        // After dispose: static check is restored
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist));
    }

    [Theory]
    [InlineData(UserRole.WarehouseManager)]
    [InlineData(UserRole.Pharmacist)]
    public void RoleGuard_DynamicFeatureScope_NeverEscalatesAdminOnlyGuard(UserRole nonAdminRole)
    {
        var nonAdmin = new FakeUserContext { UserId = 4, Username = "staff", FullName = "Staff", Role = nonAdminRole };
        var admin = new FakeUserContext { UserId = 1, Username = "admin", FullName = "Admin", Role = UserRole.Admin };

        using (RoleGuard.BeginDynamicFeatureScope([UserRole.Admin, UserRole.WarehouseManager, UserRole.Pharmacist]))
        {
            Assert.Throws<UnauthorizedAccessDomainException>(() =>
                RoleGuard.RequireRoles(nonAdmin, UserRole.Admin));
            Assert.False(RoleGuard.HasAnyRole(nonAdmin, UserRole.Admin));

            // Admin remains permitted inside the dynamic scope
            RoleGuard.RequireRoles(admin, UserRole.Admin);
            Assert.True(RoleGuard.HasAnyRole(admin, UserRole.Admin));
        }
    }
}
