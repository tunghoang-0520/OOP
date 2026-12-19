using Moq;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Đổi mật khẩu cá nhân &amp; Đăng xuất qua AuthUserService (BFD 1.1, 1.3).
/// </summary>
public sealed class AuthUserServiceTests
{
    private sealed class DeterministicTestPasswordHasher : IPasswordHasher
    {
        public string HashPassword(string plainPassword) => $"TEST_HASH::{plainPassword}";

        public bool VerifyPassword(string plainPassword, string storedHash) =>
            string.Equals(storedHash, $"TEST_HASH::{plainPassword}", StringComparison.Ordinal);
    }

    [Fact]
    public void UT35_AuthUserService_ChangeOwnPasswordAndLogout_ValidatesCredentialsAndClearsSession()
    {
        // Arrange
        var hasher = new DeterministicTestPasswordHasher();
        var pharmacist = User.CreateWithPlainPassword(
            userCode: "NV003",
            username: "banhang01",
            plainPassword: "OldPassword@123",
            fullName: "Lê Dược Sĩ",
            role: UserRole.Pharmacist,
            passwordHasher: hasher);
        pharmacist.SetId(3);

        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        userRepoMock.Setup(r => r.GetById(3, null)).Returns(pharmacist);
        userRepoMock.Setup(r => r.Update(pharmacist, null));

        var userContext = new CurrentUserContext();
        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);

        // Act & Assert 1 — Chưa đăng nhập bị chặn bằng UnauthorizedAccessDomainException
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.ChangeOwnPassword("OldPassword@123", "NewPassword@456"));

        // Đăng nhập bối cảnh Pharmacist (mọi vai trò đều được đổi mật khẩu cá nhân)
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);

        // Act & Assert 2 — Nhập sai mật khẩu hiện tại bị chặn, không gọi Update
        Assert.Throws<BusinessRuleException>(() =>
            service.ChangeOwnPassword("WrongCurrent@999", "NewPassword@456"));
        userRepoMock.Verify(r => r.Update(It.IsAny<User>(), null), Times.Never);

        // Act & Assert 3 — Mật khẩu mới < 6 ký tự bị chặn bằng ValidationDomainException
        Assert.Throws<ValidationDomainException>(() =>
            service.ChangeOwnPassword("OldPassword@123", "12345"));

        // Act & Assert 4 — Đổi mật khẩu cá nhân thành công
        service.ChangeOwnPassword("OldPassword@123", "NewPassword@456");

        Assert.True(pharmacist.VerifyPassword("NewPassword@456", hasher));
        Assert.False(pharmacist.VerifyPassword("OldPassword@123", hasher));
        userRepoMock.Verify(r => r.Update(pharmacist, null), Times.Once);

        // Act & Assert 5 — Logout xóa sạch phiên đăng nhập trong ICurrentUserContext
        service.Logout();
        Assert.False(userContext.IsAuthenticated);
        Assert.Null(userContext.UserId);
        Assert.Null(userContext.Role);
    }

    [Fact]
    public void UT36_AuthUserService_EmployeeManagement_ExcludesAndBlocksAdminAccounts()
    {
        // Arrange
        var hasher = new DeterministicTestPasswordHasher();
        var adminUser = User.CreateWithPlainPassword("NV001", "admin", "Admin@123", "Quản Trị", UserRole.Admin, hasher);
        adminUser.SetId(1);
        var otherAdmin = User.CreateWithPlainPassword("NV002", "admin2", "Admin@123", "Quản Trị 2", UserRole.Admin, hasher);
        otherAdmin.SetId(2);
        var staffUser = User.CreateWithPlainPassword("NV003", "kho01", "Kho@123", "Thủ Kho", UserRole.WarehouseManager, hasher);
        staffUser.SetId(3);

        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        userRepoMock.Setup(r => r.Search(null, null, null, null))
            .Returns(new List<User> { adminUser, otherAdmin, staffUser });
        userRepoMock.Setup(r => r.GetById(2, null)).Returns(otherAdmin);
        userRepoMock.Setup(r => r.GetById(3, null)).Returns(staffUser);
        userRepoMock.Setup(r => r.GetByCode("NV004", null)).Returns((User?)null);
        userRepoMock.Setup(r => r.GetByUsername("banhang02", null)).Returns((User?)null);
        userRepoMock.Setup(r => r.Insert(It.IsAny<User>(), null)).Returns(4);

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(1, "admin", "Quản Trị", UserRole.Admin);
        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);

        // SearchUsers: loại bỏ tài khoản Admin và chặn lọc role = Admin
        IReadOnlyList<User> employees = service.SearchUsers();
        Assert.Single(employees);
        Assert.Equal(UserRole.WarehouseManager, employees[0].Role);
        Assert.Throws<BusinessRuleException>(() => service.SearchUsers(role: UserRole.Admin));

        // CreateUser: chặn tạo Admin, cho phép tạo nhân viên
        Assert.Throws<BusinessRuleException>(() =>
            service.CreateUser("NV099", "admin99", "Pass@123", "Fake Admin", UserRole.Admin));
        User created = service.CreateUser("NV004", "banhang02", "Pass@123", "Dược Sĩ 2", UserRole.Pharmacist);
        Assert.Equal(UserRole.Pharmacist, created.Role);

        // Update / ResetPassword / Lock / Unlock: chặn thao tác lên Admin
        Assert.Throws<BusinessRuleException>(() =>
            service.UpdateUser(2, "Quản Trị 2", UserRole.WarehouseManager));
        Assert.Throws<BusinessRuleException>(() =>
            service.UpdateUser(3, "Thủ Kho", UserRole.Admin));
        Assert.Throws<BusinessRuleException>(() =>
            service.ResetUserPassword(2, "NewPass@123"));
        Assert.Throws<BusinessRuleException>(() =>
            service.LockUser(2));
        Assert.Throws<BusinessRuleException>(() =>
            service.UnlockUser(2));
    }

    [Theory]
    [InlineData(UserRole.Pharmacist)]
    [InlineData(UserRole.WarehouseManager)]
    public void UserManagement_ByNonAdmin_ThrowsUnauthorizedForAllAdminOperations(UserRole role)
    {
        var hasher = new DeterministicTestPasswordHasher();
        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(5, "staff", "Nhân Viên", role);

        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);

        Assert.Throws<UnauthorizedAccessDomainException>(() => service.SearchUsers());
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.CreateUser("NV099", "newuser", "Pass@123", "User Mới", UserRole.Pharmacist));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.UpdateUser(10, "Tên Mới"));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.ResetUserPassword(10, "NewPass@123"));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.LockUser(10));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.UnlockUser(10));
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.DeleteUser(10));
    }

    [Fact]
    public void CreateAndUpdateUser_WithDegreeDetailsAndImage_PersistsAndValidates()
    {
        var hasher = new DeterministicTestPasswordHasher();
        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(1, "admin", "Admin", UserRole.Admin);

        User? storedUser = null;
        userRepoMock.Setup(r => r.GetByCode("NV099", null)).Returns((User?)null);
        userRepoMock.Setup(r => r.GetByUsername("duocsi99", null)).Returns((User?)null);
        userRepoMock
            .Setup(r => r.Insert(It.IsAny<User>(), null))
            .Callback<User, Pharmacy.Shared.Contracts.IUnitOfWork?>((u, _) =>
            {
                u.SetId(99);
                storedUser = u;
            })
            .Returns(99);
        userRepoMock.Setup(r => r.GetById(99, null)).Returns(() => storedUser);
        userRepoMock.Setup(r => r.Update(It.IsAny<User>(), null));

        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);
        DateTime issuedDate = new(2022, 6, 15);

        User created = service.CreateUser(
            userCode: "NV099",
            username: "duocsi99",
            plainPassword: "Password@123",
            fullName: "Nguyễn Văn A",
            role: UserRole.Pharmacist,
            degree: "Dược sĩ Đại học",
            degreeNumber: "CCHN-00123",
            degreeIssuedBy: "Sở Y tế Hà Nội",
            degreeIssuedDate: issuedDate,
            degreeImageUrl: "/uploads/degrees/sample.png");

        Assert.Equal("Dược sĩ Đại học", created.Degree);
        Assert.Equal("CCHN-00123", created.DegreeNumber);
        Assert.Equal("Sở Y tế Hà Nội", created.DegreeIssuedBy);
        Assert.Equal(issuedDate, created.DegreeIssuedDate);
        Assert.Equal("/uploads/degrees/sample.png", created.DegreeImageUrl);

        User updated = service.UpdateUser(
            userId: 99,
            fullName: "Nguyễn Văn A",
            role: UserRole.Pharmacist,
            degree: "Thạc sĩ Dược",
            degreeNumber: "TSD-999",
            degreeIssuedBy: "ĐH Dược Hà Nội",
            degreeIssuedDate: new DateTime(2024, 1, 10),
            degreeImageUrl: "/uploads/degrees/updated.jpg");

        Assert.Equal("Thạc sĩ Dược", updated.Degree);
        Assert.Equal("TSD-999", updated.DegreeNumber);
        Assert.Equal("ĐH Dược Hà Nội", updated.DegreeIssuedBy);
        Assert.Equal(new DateTime(2024, 1, 10), updated.DegreeIssuedDate);
        Assert.Equal("/uploads/degrees/updated.jpg", updated.DegreeImageUrl);

        Assert.Throws<ValidationDomainException>(() =>
            service.UpdateUser(
                userId: 99,
                fullName: "Nguyễn Văn A",
                role: UserRole.Pharmacist,
                degree: "Thạc sĩ Dược",
                degreeIssuedDate: DateTime.Today.AddDays(1)));
    }

    [Fact]
    public void ChangeUserRole_AdminCanSwitchEmployeeRoles_AndUpdateWithoutRoleKeepsRole()
    {
        var hasher = new DeterministicTestPasswordHasher();
        var admin = User.CreateWithPlainPassword("NV001", "admin", "Admin@123", "Quản Trị", UserRole.Admin, hasher);
        admin.SetId(1);
        var staff = User.CreateWithPlainPassword("NV010", "nv010", "Staff@123", "Nhân Viên 10", UserRole.Pharmacist, hasher);
        staff.SetId(10);

        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        userRepoMock.Setup(r => r.GetById(1, null)).Returns(admin);
        userRepoMock.Setup(r => r.GetById(10, null)).Returns(staff);
        userRepoMock.Setup(r => r.Update(staff, null));

        var userContext = new CurrentUserContext();
        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);

        // Non-admin bị chặn
        userContext.SetCurrentUser(10, "nv010", "Nhân Viên 10", UserRole.Pharmacist);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.ChangeUserRole(10, UserRole.WarehouseManager));

        // Admin đổi vai trò nhân viên Pharmacist -> WarehouseManager
        userContext.SetCurrentUser(1, "admin", "Quản Trị", UserRole.Admin);
        User promoted = service.ChangeUserRole(10, UserRole.WarehouseManager);
        Assert.Equal(UserRole.WarehouseManager, promoted.Role);

        // UpdateUser không truyền role (null) phải giữ nguyên vai trò hiện tại (WarehouseManager)
        User afterProfileUpdate = service.UpdateUser(10, "Nhân Viên 10 Updated");
        Assert.Equal(UserRole.WarehouseManager, afterProfileUpdate.Role);

        // Chặn gán Admin hoặc đổi vai trò tài khoản Admin
        Assert.Throws<BusinessRuleException>(() => service.ChangeUserRole(10, UserRole.Admin));
        Assert.Throws<BusinessRuleException>(() => service.ChangeUserRole(1, UserRole.Pharmacist));
    }
}
