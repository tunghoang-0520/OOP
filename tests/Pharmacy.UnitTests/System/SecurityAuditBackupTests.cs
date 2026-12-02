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
    private static PharmacyAppConfig CreateBaseConfig() => new(
        ConnectionString: "Server=.;Database=Test;Trusted_Connection=True;",
        NearExpiryWarningDays: 30,
        PrescriptionValidityDays: 5,
        InvoiceCancelWindowHours: 24,
        CommandTimeoutSeconds: 30,
        LogDirectory: "logs",
        SourceFilePath: "appsettings.json");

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

    [Fact]
    public async Task BackupRestoreService_CreatesEncryptedBackup_AppliesRetention_AndRequiresReauthOnRestore()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PharmacyBackupTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var hasher = new Pbkdf2PasswordHasher();
            var superAdmin = new User("AD01", "admin", hasher.HashPassword("AdminPass!1"), "Super Admin", UserRole.Admin, id: 1);
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetById(1, null)).Returns(superAdmin);

            var stored = new List<SystemSettingRecord>
            {
                new("NearExpiryWarningDays", "45", "Test", 1, "Admin", DateTime.Now)
            };
            var settingRepo = new Mock<ISystemSettingRepository>();
            settingRepo.Setup(r => r.GetAll()).Returns(() => stored.AsReadOnly());

            var config = SystemBusinessConfig.Default with
            {
                BackupDailyRetentionCount = 2,
                BackupEncryptionEnabled = true,
                BackupEncryptionPassword = "BackupPassword!99",
                RestoreRequireSuperAdmin = true,
                RestoreRequirePasswordReauth = true
            };
            var provider = new SystemConfigProvider(config);

            var service = new BackupRestoreService(
                settingRepo.Object,
                provider,
                userRepo.Object,
                hasher,
                CreateUserContext(UserRole.Admin, 1, "admin"),
                CreateBaseConfig(),
                new AuditLogService(provider),
                backupDirectoryOverride: tempDir);

            var b1 = await service.CreateBackupAsync("CONFIG", "DAILY");
            await Task.Delay(20);
            var b2 = await service.CreateBackupAsync("CONFIG", "DAILY");
            await Task.Delay(20);
            var b3 = await service.CreateBackupAsync("CONFIG", "DAILY");

            Assert.True(b3.CreatedFile.IsEncrypted);
            Assert.Equal("CONFIG", b3.CreatedFile.Scope);
            var list = await service.ListBackupsAsync();
            Assert.Equal(2, list.Files.Count);

            // Sai mật khẩu re-auth -> chặn
            await Assert.ThrowsAsync<UnauthorizedAccessDomainException>(() =>
                service.RestoreBackupAsync(b3.CreatedFile.FileName, currentAccountPassword: "WrongPassword"));

            // Đúng mật khẩu re-auth -> thành công và tạo pre-restore snapshot
            var restored = await service.RestoreBackupAsync(b3.CreatedFile.FileName, currentAccountPassword: "AdminPass!1");
            Assert.Equal(1, restored.RestoredSettingsCount);
            Assert.False(string.IsNullOrWhiteSpace(restored.PreRestoreBackupFileName));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task BackupRestoreService_BinaryEncryptionRoundTrip_SucceedsAndRejectsWrongPassword()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PharmacyBinEncTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            string plainPath = Path.Combine(tempDir, "sample.bak.zip");
            string encPath = Path.Combine(tempDir, "sample.bak.zip.enc");
            string decPath = Path.Combine(tempDir, "sample-out.bak.zip");

            byte[] original = new byte[4096];
            Random.Shared.NextBytes(original);
            await File.WriteAllBytesAsync(plainPath, original);

            await BackupRestoreService.EncryptFileAsync(plainPath, encPath, "StrongPass!123");
            await BackupRestoreService.DecryptFileAsync(encPath, decPath, "StrongPass!123");

            byte[] decrypted = await File.ReadAllBytesAsync(decPath);
            Assert.Equal(original, decrypted);

            await Assert.ThrowsAsync<ValidationDomainException>(() =>
                BackupRestoreService.DecryptFileAsync(encPath, decPath + ".bad", "WrongPass!"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task BackupRestoreService_MergesLocalAndGoogleDrive_AndDeletesBoth()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PharmacyDriveMergeTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var hasher = new Pbkdf2PasswordHasher();
            var superAdmin = new User("AD01", "admin", hasher.HashPassword("AdminPass!1"), "Super Admin", UserRole.Admin, id: 1);
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetById(1, null)).Returns(superAdmin);

            var settingRepo = new Mock<ISystemSettingRepository>();
            settingRepo.Setup(r => r.GetAll()).Returns(new List<SystemSettingRecord>
            {
                new("NearExpiryWarningDays", "30", "Test", 1, "Admin", DateTime.Now)
            });

            var config = SystemBusinessConfig.Default with
            {
                BackupEncryptionEnabled = false,
                GoogleDriveAutoUpload = true
            };
            var provider = new SystemConfigProvider(config);

            var driveMock = new Mock<IGoogleDriveBackupStorage>();
            driveMock.Setup(d => d.GetStatus()).Returns(new GoogleDriveStatusDto(true, true, "pharmacy@gmail.com", "PharmCare_Backups", "folder-1", true));
            driveMock.Setup(d => d.UploadFileAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string _, string name, CancellationToken _) => new GoogleDriveFileInfo("drive-id-1", name, 128, DateTime.Now));

            var service = new BackupRestoreService(
                settingRepo.Object,
                provider,
                userRepo.Object,
                hasher,
                CreateUserContext(UserRole.Admin, 1, "admin"),
                CreateBaseConfig(),
                new AuditLogService(provider),
                googleDriveStorage: driveMock.Object,
                backupDirectoryOverride: tempDir);

            var created = await service.CreateBackupAsync("CONFIG", "DAILY");
            Assert.True(created.UploadedToGoogleDrive);
            Assert.Equal("BOTH", created.CreatedFile.StorageLocation);

            driveMock.Setup(d => d.ListFilesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [
                new GoogleDriveFileInfo("drive-id-1", created.CreatedFile.FileName, created.CreatedFile.SizeBytes, DateTime.Now),
                new GoogleDriveFileInfo("drive-id-2", "backup-db-weekly-20261201-080000-abcdef.bak.zip.enc", 2048, DateTime.Now.AddDays(-1))
            ]);

            var list = await service.ListBackupsAsync();
            Assert.Equal(2, list.Files.Count);
            Assert.Contains(list.Files, f => f.FileName == created.CreatedFile.FileName && f.StorageLocation == "BOTH");
            Assert.Contains(list.Files, f => f.StorageLocation == "GOOGLE_DRIVE" && f.Scope == "FULL_DB" && f.BackupType == "WEEKLY");

            var delRes = await service.DeleteBackupAsync(created.CreatedFile.FileName, "drive-id-1");
            Assert.True(delRes.DeletedLocal);
            Assert.True(delRes.DeletedGoogleDrive);
            driveMock.Verify(d => d.DeleteFileAsync("drive-id-1", It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task BackupRestoreService_UploadBackupAsync_RejectsInvalidExtension()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PharmacyUploadTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var provider = new SystemConfigProvider(SystemBusinessConfig.Default);
            var service = new BackupRestoreService(
                new Mock<ISystemSettingRepository>().Object,
                provider,
                new Mock<IUserRepository>().Object,
                new Pbkdf2PasswordHasher(),
                CreateUserContext(UserRole.Admin, 1, "admin"),
                CreateBaseConfig(),
                backupDirectoryOverride: tempDir);

            using var ms = new MemoryStream(new byte[] { 1, 2, 3 });
            await Assert.ThrowsAsync<ValidationDomainException>(() =>
                service.UploadBackupAsync(ms, "malware.exe"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
