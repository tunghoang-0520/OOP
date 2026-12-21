using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Xunit;

namespace Pharmacy.UnitTests.SystemConfig;

public sealed class RoleGuardTests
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
    public void RoleGuard_DynamicFeatureScope_OverridesAndRestoresOnDispose()
    {
        // Arrange
        var warehouse = new FakeUserContext { UserId = 4, Username = "kho01", FullName = "Thủ kho", Role = UserRole.WarehouseManager };

        // Act & Assert — Outside scope: static check rejects WarehouseManager for Pharmacist-only action
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist));

        // Act & Assert — Inside dynamic scope where WarehouseManager is granted access: allowed
        using (RoleGuard.BeginDynamicFeatureScope([UserRole.Admin, UserRole.WarehouseManager]))
        {
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist);
            Assert.True(RoleGuard.HasAnyRole(warehouse, UserRole.Admin, UserRole.Pharmacist));
        }

        // Assert — After dispose: static check is restored
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            RoleGuard.RequireRoles(warehouse, UserRole.Admin, UserRole.Pharmacist));
    }

    [Theory]
    [InlineData(UserRole.WarehouseManager)]
    [InlineData(UserRole.Pharmacist)]
    public void RoleGuard_DynamicFeatureScope_NeverEscalatesAdminOnlyGuard(UserRole nonAdminRole)
    {
        // Arrange
        var nonAdmin = new FakeUserContext { UserId = 4, Username = "staff", FullName = "Staff", Role = nonAdminRole };
        var admin = new FakeUserContext { UserId = 1, Username = "admin", FullName = "Admin", Role = UserRole.Admin };

        // Act & Assert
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
