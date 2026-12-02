using System.Collections.Concurrent;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Config;

/// <summary>
/// Dịch vụ Nhật ký &amp; Giám sát (Audit Log) + Cảnh báo bất thường tức thì cho chủ nhà thuốc.
/// Hỗ trợ lưu trữ lịch sử thao tác, dọn dẹp theo chính sách Log Retention (ngày) và phát hiện bất thường.
/// </summary>
public sealed class AuditLogService : IAuditLogService
{
    private readonly ISystemConfigProvider _configProvider;
    private readonly ConcurrentQueue<AuditLogEntryDto> _logs = new();
    private readonly ConcurrentQueue<AnomalyAlertDto> _alerts = new();
    private long _nextLogId;
    private long _nextAlertId;

    public AuditLogService(ISystemConfigProvider configProvider)
    {
        ArgumentNullException.ThrowIfNull(configProvider);
        _configProvider = configProvider;
    }

    public void Record(
        string eventType,
        string severity,
        string actionSummary,
        int? actorUserId = null,
        string? actorUsername = null,
        string? ipAddress = null,
        string? deviceId = null,
        string? details = null,
        bool isAnomaly = false)
    {
        long id = Interlocked.Increment(ref _nextLogId);
        var entry = new AuditLogEntryDto(
            Id: id,
            EventType: eventType,
            Severity: severity,
            ActorUserId: actorUserId,
            ActorUsername: actorUsername,
            IpAddress: ipAddress,
            DeviceId: deviceId,
            ActionSummary: actionSummary,
            Details: details,
            IsAnomaly: isAnomaly,
            CreatedAt: DateTime.Now);

        _logs.Enqueue(entry);
        TrimQueue(_logs, 5000);
    }

    public void RecordAnomaly(
        string alertType,
        string message,
        int? actorUserId = null,
        string? actorUsername = null,
        string? ipAddress = null,
        string? deviceId = null)
    {
        SystemBusinessConfig config = _configProvider.Current;

        Record(
            eventType: alertType,
            severity: "CRITICAL",
            actionSummary: message,
            actorUserId: actorUserId,
            actorUsername: actorUsername,
            ipAddress: ipAddress,
            deviceId: deviceId,
            isAnomaly: true);

        if (!config.EnableAnomalyAlerts)
        {
            return;
        }

        long alertId = Interlocked.Increment(ref _nextAlertId);
        string recipient = string.IsNullOrWhiteSpace(config.AnomalyAlertRecipient)
            ? "(Chưa cấu hình người nhận)"
            : config.AnomalyAlertRecipient;

        var alert = new AnomalyAlertDto(
            Id: alertId,
            AlertType: alertType,
            Channel: config.AnomalyAlertChannel,
            Recipient: recipient,
            Message: message,
            ActorUsername: actorUsername,
            IpAddress: ipAddress,
            TriggeredAt: DateTime.Now);

        _alerts.Enqueue(alert);
        TrimQueue(_alerts, 500);
    }

    public bool IsOutsideWorkingHours(DateTime localTime)
    {
        SystemBusinessConfig config = _configProvider.Current;
        if (!TimeOnly.TryParse(config.WorkingHoursStart, out TimeOnly start) ||
            !TimeOnly.TryParse(config.WorkingHoursEnd, out TimeOnly end))
        {
            return false;
        }

        TimeOnly current = TimeOnly.FromDateTime(localTime);
        if (start <= end)
        {
            return current < start || current > end;
        }

        return current < start && current > end;
    }

    public AuditLogSnapshotDto GetSnapshot(int limit = 50)
    {
        int clamped = Math.Clamp(limit, 1, 500);
        var logs = _logs.Reverse().Take(clamped).ToList();
        var alerts = _alerts.Reverse().Take(clamped).ToList();

        return new AuditLogSnapshotDto(
            Logs: logs,
            AnomalyAlerts: alerts,
            TotalLogCount: _logs.Count,
            RetentionDays: _configProvider.Current.AuditLogRetentionDays);
    }

    public AuditLogCleanupResultDto PurgeExpiredLogs(DateTime? now = null)
    {
        DateTime currentTime = now ?? DateTime.Now;
        int retentionDays = _configProvider.Current.AuditLogRetentionDays;
        DateTime cutoff = currentTime.AddDays(-retentionDays);

        var kept = new List<AuditLogEntryDto>();
        int removed = 0;

        while (_logs.TryDequeue(out AuditLogEntryDto? item))
        {
            if (item.CreatedAt < cutoff)
            {
                removed++;
            }
            else
            {
                kept.Add(item);
            }
        }

        foreach (AuditLogEntryDto item in kept)
        {
            _logs.Enqueue(item);
        }

        return new AuditLogCleanupResultDto(
            RemovedCount: removed,
            RemainingCount: _logs.Count,
            RetentionDays: retentionDays,
            ExecutedAt: currentTime);
    }

    private static void TrimQueue<T>(ConcurrentQueue<T> queue, int maxItems)
    {
        while (queue.Count > maxItems && queue.TryDequeue(out _))
        {
        }
    }
}
