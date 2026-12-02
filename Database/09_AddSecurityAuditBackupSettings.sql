-- ============================================================================
-- 09_AddSecurityAuditBackupSettings.sql
-- Bổ sung 26 khóa cấu hình thuộc 3 nhóm:
--   - Nhóm 9: Bảo mật & Kiểm soát truy cập (SECURITY_ACCESS)
--   - Nhóm 10: Nhật ký & Giám sát (AUDIT_LOG)
--   - Nhóm 11: Sao lưu & Phục hồi (BACKUP_RESTORE)
-- Đồng thời mở rộng SettingValue lên NVARCHAR(1000) và tạo bảng dbo.SystemAuditLog.
-- ============================================================================

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.SystemSetting')
      AND name = 'SettingValue'
      AND max_length < 2000
)
BEGIN
    ALTER TABLE dbo.SystemSetting
    ALTER COLUMN SettingValue NVARCHAR(1000) NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.SystemAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SystemAuditLog
    (
        AuditLogId      BIGINT IDENTITY(1,1) NOT NULL,
        EventType       VARCHAR(50)          NOT NULL,
        Severity        VARCHAR(20)          NOT NULL, -- INFO, WARNING, CRITICAL
        ActorUserId     INT                  NULL,
        ActorUsername   NVARCHAR(50)         NULL,
        IpAddress       VARCHAR(64)          NULL,
        DeviceId        NVARCHAR(120)        NULL,
        ActionSummary   NVARCHAR(300)        NOT NULL,
        Details         NVARCHAR(1000)       NULL,
        IsAnomaly       BIT                  NOT NULL CONSTRAINT DF_SystemAuditLog_IsAnomaly DEFAULT (0),
        CreatedAt       DATETIME2(0)         NOT NULL CONSTRAINT DF_SystemAuditLog_CreatedAt DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_SystemAuditLog PRIMARY KEY CLUSTERED (AuditLogId)
    );

    CREATE NONCLUSTERED INDEX IX_SystemAuditLog_CreatedAt
        ON dbo.SystemAuditLog (CreatedAt DESC);
END
GO

MERGE dbo.SystemSetting AS target
USING (VALUES
    -- Nhóm 9: Bảo mật & Kiểm soát truy cập
    ('MaxFailedLoginAttempts',             N'5',            N'Số lần nhập sai mật khẩu tối đa trước khi khóa tài khoản'),
    ('AccountLockoutDurationMinutes',      N'15',           N'Thời gian khóa tài khoản tự động (phút, 0 = chờ Admin mở khóa)'),
    ('PasswordMinLength',                  N'8',            N'Độ dài mật khẩu tối thiểu'),
    ('PasswordRequireUppercase',           N'true',         N'Bắt buộc mật khẩu có chữ hoa'),
    ('PasswordRequireDigit',               N'true',         N'Bắt buộc mật khẩu có chữ số'),
    ('PasswordRequireSpecialChar',         N'true',         N'Bắt buộc mật khẩu có ký tự đặc biệt'),
    ('PasswordExpirationDays',             N'90',           N'Chu kỳ hết hạn mật khẩu (ngày, 0 = không hết hạn)'),
    ('PasswordHistoryCount',               N'3',            N'Số mật khẩu cũ gần nhất không được phép trùng lặp'),
    ('RestrictCashierByIpOrDevice',        N'false',        N'Giới hạn đăng nhập nhân viên theo IP / thiết bị quầy'),
    ('AllowedCounterIpsOrDevices',         N'127.0.0.1,::1',N'Danh sách IP tĩnh / mã thiết bị quầy được phép đăng nhập'),
    ('RequireAdmin2FaLogin',               N'false',        N'Bắt buộc 2FA/OTP khi Admin đăng nhập'),
    ('RequireOtpForHighRiskActions',       N'true',         N'Yêu cầu OTP khi thực hiện thao tác rủi ro cao'),
    ('TwoFactorDeliveryChannel',           N'EMAIL',        N'Kênh gửi mã OTP 2FA (EMAIL, SMS, APP)'),
    -- Nhóm 10: Nhật ký & Giám sát (Audit Log)
    ('AuditLogRetentionDays',              N'180',          N'Số ngày lưu giữ nhật ký hệ thống trước khi tự động dọn dẹp'),
    ('EnableAnomalyAlerts',                N'true',         N'Bật cảnh báo bất thường tức thì cho chủ nhà thuốc'),
    ('AnomalyAlertChannel',                N'EMAIL',        N'Kênh gửi cảnh báo bất thường (EMAIL, TELEGRAM, ZALO)'),
    ('AnomalyAlertRecipient',              N'',             N'Địa chỉ / ID nhận cảnh báo bất thường'),
    ('AnomalyAlertHighValueCancelThreshold', N'2000000',    N'Ngưỡng giá trị hủy hóa đơn kích hoạt cảnh báo bất thường (VNĐ)'),
    ('WorkingHoursStart',                  N'07:00',        N'Giờ bắt đầu ca làm việc chuẩn (HH:mm)'),
    ('WorkingHoursEnd',                    N'22:00',        N'Giờ kết thúc ca làm việc chuẩn (HH:mm)'),
    -- Nhóm 11: Sao lưu & Phục hồi (Backup & Restore)
    ('BackupDailyRetentionCount',          N'7',            N'Số bản sao lưu theo ngày giữ lại tối đa'),
    ('BackupWeeklyRetentionCount',         N'4',            N'Số bản sao lưu theo tuần giữ lại tối đa'),
    ('BackupEncryptionEnabled',            N'true',         N'Bật mã hóa mật khẩu file sao lưu'),
    ('BackupEncryptionPassword',           N'',             N'Mật khẩu mã hóa tệp sao lưu'),
    ('RestoreRequireSuperAdmin',           N'true',         N'Chỉ cho phép Super Admin chạy Restore'),
    ('RestoreRequirePasswordReauth',       N'true',         N'Bắt buộc xác thực lại mật khẩu khi chạy Restore')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO
