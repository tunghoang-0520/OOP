namespace Pharmacy.Shared.Contracts;

public sealed record AuditLogEntryDto(
    long Id,
    string EventType,
    string Severity,
    int? ActorUserId,
    string? ActorUsername,
    string? IpAddress,
    string? DeviceId,
    string ActionSummary,
    string? Details,
    bool IsAnomaly,
    DateTime CreatedAt);

public sealed record AnomalyAlertDto(
    long Id,
    string AlertType,
    string Channel,
    string Recipient,
    string Message,
    string? ActorUsername,
    string? IpAddress,
    DateTime TriggeredAt);

public sealed record AuditLogSnapshotDto(
    IReadOnlyList<AuditLogEntryDto> Logs,
    IReadOnlyList<AnomalyAlertDto> AnomalyAlerts,
    int TotalLogCount,
    int RetentionDays);

public sealed record AuditLogCleanupResultDto(
    int RemovedCount,
    int RemainingCount,
    int RetentionDays,
    DateTime ExecutedAt);

public interface IAuditLogService
{
    void Record(
        string eventType,
        string severity,
        string actionSummary,
        int? actorUserId = null,
        string? actorUsername = null,
        string? ipAddress = null,
        string? deviceId = null,
        string? details = null,
        bool isAnomaly = false);

    void RecordAnomaly(
        string alertType,
        string message,
        int? actorUserId = null,
        string? actorUsername = null,
        string? ipAddress = null,
        string? deviceId = null);

    AuditLogSnapshotDto GetSnapshot(int limit = 50);

    AuditLogCleanupResultDto PurgeExpiredLogs(DateTime? now = null);
}
