namespace Pharmacy.Shared.Contracts;

public sealed record SystemSettingRecord(
    string SettingKey,
    string SettingValue,
    string? Description,
    int? UpdatedByUserId,
    string? UpdatedByName,
    DateTime UpdatedAt);

public sealed record SystemSettingWriteItem(
    string SettingKey,
    string SettingValue,
    string? Description);

/// <summary>
/// Kho lưu trữ cấu hình hệ thống trong cơ sở dữ liệu (dbo.SystemSetting).
/// </summary>
public interface ISystemSettingRepository
{
    IReadOnlyList<SystemSettingRecord> GetAll();

    void UpsertMany(
        IReadOnlyList<SystemSettingWriteItem> items,
        int updatedByUserId,
        DateTime updatedAt);
}
