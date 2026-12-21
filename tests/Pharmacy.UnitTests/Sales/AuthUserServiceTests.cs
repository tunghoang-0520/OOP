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

    [Theory]
    [InlineData(UserRole.Pharmacist)]
    [InlineData(UserRole.WarehouseManager)]
    public void UserManagement_ByNonAdmin_ThrowsUnauthorizedForAllAdminOperations(UserRole role)
    {
        // Arrange
        var hasher = new DeterministicTestPasswordHasher();
        var userRepoMock = new Mock<IUserRepository>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(5, "staff", "Nhân Viên", role);

        var service = new AuthUserService(userRepoMock.Object, hasher, userContext);

        // Act & Assert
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
}
