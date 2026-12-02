-- ============================================================================
-- 10_AddGoogleDriveBackupSettings.sql
-- Bổ sung 5 khóa cấu hình lưu trữ Google Drive (OAuth 2.0) cho Nhóm 11 (BACKUP_RESTORE)
-- ============================================================================

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('GoogleDriveAutoUpload',            N'true',              N'Tự động tải bản sao lưu lên Google Drive sau khi tạo'),
    ('GoogleDriveFolderName',            N'PharmCare_Backups', N'Tên thư mục lưu trữ bản sao lưu trên Google Drive'),
    ('GoogleDriveFolderId',              N'',                  N'ID thư mục lưu trữ trên Google Drive'),
    ('GoogleDriveConnectedEmail',        N'',                  N'Email tài khoản Google đã liên kết'),
    ('GoogleDriveEncryptedRefreshToken', N'',                  N'Refresh Token OAuth 2.0 đã mã hóa của Google Drive')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO
