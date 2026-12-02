SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SystemSetting', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SystemSetting
    (
        SettingKey        VARCHAR(100)  NOT NULL,
        SettingValue      NVARCHAR(200) NOT NULL,
        Description       NVARCHAR(300) NULL,
        UpdatedByUserId   INT           NULL,
        UpdatedAt         DATETIME2(0)  NOT NULL CONSTRAINT DF_SystemSetting_UpdatedAt DEFAULT (SYSDATETIME()),

        CONSTRAINT PK_SystemSetting PRIMARY KEY CLUSTERED (SettingKey),
        CONSTRAINT FK_SystemSetting_UpdatedByUser FOREIGN KEY (UpdatedByUserId)
            REFERENCES dbo.[User](UserId) ON DELETE NO ACTION
    );
END;
GO

DECLARE @AdminUserId INT = (SELECT TOP 1 UserId FROM dbo.[User] WHERE Role = 1 ORDER BY UserId);

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('NearExpiryWarningDays',     N'30',                   N'Số ngày cảnh báo thuốc cận hạn sử dụng trước ngày hết hạn'),
    ('PrescriptionValidityDays',  N'5',                    N'Số ngày hiệu lực tối đa của đơn thuốc kể từ ngày kê đơn'),
    ('InvoiceCancelWindowHours',  N'24',                   N'Thời hạn tối đa (giờ) cho phép Admin hủy chứng từ đã hoàn tất'),
    ('ReturnWindowDays',          N'7',                    N'Số ngày tối đa cho phép đổi/trả thuốc kể từ ngày lập hóa đơn gốc'),
    ('BulkOrderMinimumSubtotal',  N'1000000',              N'Giá trị đơn tối thiểu áp dụng ưu đãi đơn hàng lớn (VNĐ)'),
    ('BulkOrderDiscountPercent',  N'5',                    N'Tỷ lệ giảm giá (%) đơn hàng lớn'),
    ('BulkOrderMaxDiscountCap',   N'200000',               N'Mức giảm giá tối đa đơn hàng lớn (VNĐ)'),
    ('CommandTimeoutSeconds',     N'30',                   N'Thời gian chờ thực thi câu lệnh SQL (giây)'),
    ('LogDirectory',              N'logs',                 N'Thư mục lưu nhật ký vận hành của máy chủ'),
    ('GeminiApiKey',              N'',                     N'API Key Google Gemini Vision OCR'),
    ('GeminiModel',               N'gemini-3.5-flash-lite',N'Tên model Gemini Vision OCR'),
    ('GeminiTimeoutSeconds',      N'20',                   N'Thời gian chờ phản hồi Gemini AI (giây)'),
    ('GeminiEnableDemoFallback',  N'true',                 N'Bật chế độ Demo Fallback khi chưa có Gemini API Key'),
    ('SmtpHost',                  N'smtp.gmail.com',       N'Máy chủ SMTP gửi Email OTP thật'),
    ('SmtpPort',                  N'587',                  N'Cổng SMTP'),
    ('SmtpUser',                  N'',                     N'Tài khoản đăng nhập SMTP'),
    ('SmtpPassword',              N'',                     N'Mật khẩu ứng dụng SMTP'),
    ('FromEmail',                 N'',                     N'Email hiển thị người gửi'),
    ('SmtpUseSsl',                N'true',                 N'Bật SSL/TLS cho SMTP'),
    ('OtpEnableDemoFallback',     N'true',                 N'Bật Demo Fallback cho Email khi chưa cấu hình SMTP (SMS luôn Demo)')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedByUserId)
    VALUES (source.SettingKey, source.SettingValue, source.Description, @AdminUserId);
GO
