using Moq;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Infrastructure.Security;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Configuration;

public sealed class SecurityAuditBackupTests
{
    private static ICurrentUserContext CreateUserContext(UserRole role, int userId = 1, string username = "admin")
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(x => x.IsAuthenticated).Returns(true);
        mock.SetupGet(x => x.UserId).Returns(userId);
        mock.SetupGet(x => x.Role).Returns(role);
        mock.SetupGet(x => x.Username).Returns(username);
        return mock.Object;
    }

    [Fact]
    public void LoginWithSecurity_LocksAccountAfterMaxFailedAttempts_AndRecordsAnomaly()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var user = new User("NV01", "cashier1", hasher.HashPassword("ValidPass!1"), "Thu Ngân 1", UserRole.Pharmacist, id: 2);
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.GetByUsername("cashier1", null)).Returns(user);

        var config = SystemBusinessConfig.Default with { MaxFailedLoginAttempts = 3, AccountLockoutDurationMinutes = 15 };
        var provider = new SystemConfigProvider(config);
        var audit = new AuditLogService(provider);
        var tracker = new AuthSecurityTracker();
        var service = new AuthUserService(
            userRepo.Object,
            hasher,
            new Mock<ICurrentUserContext>().Object,
            configProvider: provider,
            securityTracker: tracker,
            auditLogService: audit);

        Assert.Throws<BusinessRuleException>(() => service.LoginWithSecurity("cashier1", "wrong1"));
        Assert.Throws<BusinessRuleException>(() => service.LoginWithSecurity("cashier1", "wrong2"));
        Assert.Throws<BusinessRuleException>(() => service.LoginWithSecurity("cashier1", "wrong3"));
        // Lần thứ 4 dù đúng mật khẩu vẫn bị khóa
        Assert.Throws<BusinessRuleException>(() => service.LoginWithSecurity("cashier1", "ValidPass!1"));

        var snapshot = audit.GetSnapshot();
        Assert.Contains(snapshot.AnomalyAlerts, a => a.AlertType == "ACCOUNT_LOCKED");
    }

    [Fact]
    public void LoginWithSecurity_BlocksCashierFromUnauthorizedIpOrDevice()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var user = new User("NV01", "cashier1", hasher.HashPassword("ValidPass!1"), "Thu Ngân 1", UserRole.Pharmacist, id: 2);
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.GetByUsername("cashier1", null)).Returns(user);

        var config = SystemBusinessConfig.Default with
        {
            RestrictCashierByIpOrDevice = true,
            AllowedCounterIpsOrDevices = "192.168.1.50,POS-COUNTER-01"
        };
        var provider = new SystemConfigProvider(config);
        var audit = new AuditLogService(provider);
        var service = new AuthUserService(
            userRepo.Object,
            hasher,
            new Mock<ICurrentUserContext>().Object,
            configProvider: provider,
            securityTracker: new AuthSecurityTracker(),
            auditLogService: audit);

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            service.LoginWithSecurity("cashier1", "ValidPass!1", clientIp: "10.0.0.99", deviceId: "HOME-LAPTOP"));

        var result = service.LoginWithSecurity("cashier1", "ValidPass!1", clientIp: "10.0.0.99", deviceId: "POS-COUNTER-01");
        Assert.NotNull(result.User);
    }

    [Fact]
    public void ChangeOwnPassword_EnforcesComplexityAndHistory()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var user = new User("NV01", "cashier1", hasher.HashPassword("ValidPass!1"), "Thu Ngân 1", UserRole.Pharmacist, id: 2);
        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.GetById(2, null)).Returns(user);

        var config = SystemBusinessConfig.Default with
        {
            PasswordMinLength = 8,
            PasswordRequireUppercase = true,
            PasswordRequireDigit = true,
            PasswordRequireSpecialChar = true,
            PasswordHistoryCount = 3
        };
        var provider = new SystemConfigProvider(config);
        var service = new AuthUserService(
            userRepo.Object,
            hasher,
            CreateUserContext(UserRole.Pharmacist, 2, "cashier1"),
            configProvider: provider,
            securityTracker: new AuthSecurityTracker());

        // Thiếu chữ hoa/ký tự đặc biệt
        Assert.Throws<ValidationDomainException>(() => service.ChangeOwnPassword("ValidPass!1", "weakpass1"));
        // Trùng mật khẩu cũ gần nhất
        Assert.Throws<ValidationDomainException>(() => service.ChangeOwnPassword("ValidPass!1", "ValidPass!1"));
        // Hợp lệ
        service.ChangeOwnPassword("ValidPass!1", "NewValid!2");
        userRepo.Verify(r => r.Update(user, null), Times.Once);
    }
}
