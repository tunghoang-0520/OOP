-- ============================================================================
-- 06_AddPharmacyProfileSettings.sql
-- Mở rộng độ dài SettingValue và bổ sung các khóa cấu hình Thông tin định danh
-- & Pháp lý chuẩn GPP của nhà thuốc vào dbo.SystemSetting.
-- ============================================================================

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.SystemSetting')
      AND name = 'SettingValue'
      AND max_length < 1000
)
BEGIN
    ALTER TABLE dbo.SystemSetting
    ALTER COLUMN SettingValue NVARCHAR(500) NOT NULL;
END
GO

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('PharmacyName',          N'PharmCare Pro — Nhà thuốc GPP', N'Tên hiển thị chính thức của nhà thuốc trên giao diện và chứng từ'),
    ('PharmacyAddress',       N'Chi nhánh Trung tâm - Hà Nội',  N'Địa chỉ trụ sở / quầy thuốc in trên hóa đơn và chứng từ'),
    ('PharmacyHotline',       N'1900 1234',                     N'Số điện thoại hotline hỗ trợ khách hàng'),
    ('PharmacyEmail',         N'',                              N'Email liên hệ chính thức của nhà thuốc'),
    ('PharmacyLogoUrl',       N'',                              N'Đường dẫn tệp logo hiển thị trên giao diện và hóa đơn'),
    ('PharmacyTaxCode',       N'',                              N'Mã số thuế doanh nghiệp / hộ kinh doanh'),
    ('BusinessLicenseNumber', N'',                              N'Số Giấy chứng nhận đăng ký kinh doanh'),
    ('GppCertificateNumber',  N'',                              N'Số Giấy chứng nhận đạt chuẩn Thực hành tốt cơ sở bán lẻ thuốc (GPP)'),
    ('ChiefPharmacistName',   N'',                              N'Họ và tên Dược sĩ phụ trách chuyên môn')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO

