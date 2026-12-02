import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, History, RefreshCw, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';

interface AuditLogEntryDto {
  id: number;
  eventType: string;
  severity: string;
  actorUserId: number | null;
  actorUsername: string | null;
  ipAddress: string | null;
  deviceId: string | null;
  actionSummary: string;
  details: string | null;
  isAnomaly: boolean;
  createdAt: string;
}

interface AnomalyAlertDto {
  id: number;
  alertType: string;
  channel: string;
  recipient: string;
  message: string;
  actorUsername: string | null;
  ipAddress: string | null;
  triggeredAt: string;
}

interface AuditLogSnapshotDto {
  logs: AuditLogEntryDto[];
  anomalyAlerts: AnomalyAlertDto[];
  totalLogCount: number;
  retentionDays: number;
}

interface AuditLogCleanupResultDto {
  removedCount: number;
  remainingCount: number;
  retentionDays: number;
  executedAt: string;
}

export function AuditLogPanel() {
  const qc = useQueryClient();

  const { data, isLoading, refetch } = useQuery({
    queryKey: ['system-audit-logs'],
    queryFn: () => apiGet<AuditLogSnapshotDto>('/api/system-settings/audit-logs?limit=30'),
  });

  const cleanupMutation = useMutation({
    mutationFn: () => apiPost<AuditLogCleanupResultDto>('/api/system-settings/audit-logs/cleanup', {}),
    onSuccess: (res) => {
      toast.success(
        `Đã dọn dẹp ${res.removedCount} bản ghi quá hạn (giữ lại ${res.remainingCount} bản ghi trong ${res.retentionDays} ngày).`
      );
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể dọn dẹp nhật ký.');
    },
  });

  return (
    <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border-hairline pb-3">
        <div className="flex items-center gap-2">
          <History className="w-4 h-4 text-primary" />
          <div>
            <h4 className="font-headline text-sm font-bold text-on-surface">
              Giám sát Nhật ký &amp; Cảnh báo bất thường gần đây
            </h4>
            <p className="text-[11px] text-outline">
              Đang lưu {data?.totalLogCount ?? 0} bản ghi (Chính sách lưu trữ: {data?.retentionDays ?? 180} ngày)
            </p>
          </div>
        </div>
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => refetch()}
            disabled={isLoading}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
          >
            <RefreshCw className="w-3.5 h-3.5" />
            Làm mới
          </button>
          <button
            type="button"
            onClick={() => cleanupMutation.mutate()}
            disabled={cleanupMutation.isPending}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-amber-600 text-white text-xs font-semibold hover:bg-amber-700 disabled:opacity-50"
          >
            <Trash2 className="w-3.5 h-3.5" />
            {cleanupMutation.isPending ? 'Đang dọn...' : 'Dọn nhật ký quá hạn'}
          </button>
        </div>
      </div>

      {data && data.anomalyAlerts.length > 0 && (
        <div className="space-y-2">
          <div className="flex items-center gap-1.5 text-xs font-bold text-red-700">
            <AlertTriangle className="w-4 h-4" />
            Cảnh báo bất thường đã kích hoạt ({data.anomalyAlerts.length})
          </div>
          <div className="space-y-1.5 max-h-40 overflow-y-auto">
            {data.anomalyAlerts.map((a) => (
              <div
                key={a.id}
                className="rounded-lg border border-red-200 bg-red-50/70 px-3 py-2 text-xs flex flex-col sm:flex-row sm:items-center sm:justify-between gap-1"
              >
                <div>
                  <span className="font-bold text-red-800">[{a.channel} → {a.recipient}]</span>{' '}
                  <span className="text-red-900">{a.message}</span>
                </div>
                <span className="text-[11px] font-mono text-red-700 shrink-0">
                  {new Date(a.triggeredAt).toLocaleString('vi-VN')}
                </span>
              </div>
            ))}
          </div>
        </div>
      )}

      <div className="overflow-x-auto border border-border-hairline rounded-lg">
        <table className="w-full text-xs">
          <thead className="bg-surface-base text-outline border-b border-border-hairline">
            <tr>
              <th className="text-left px-3 py-2 font-semibold">Thời gian</th>
              <th className="text-left px-3 py-2 font-semibold">Sự kiện</th>
              <th className="text-left px-3 py-2 font-semibold">Tài khoản</th>
              <th className="text-left px-3 py-2 font-semibold">Nội dung</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border-hairline">
            {!data || data.logs.length === 0 ? (
              <tr>
                <td colSpan={4} className="px-3 py-4 text-center text-outline">
                  Chưa có bản ghi nhật ký nào trong phiên hiện tại.
                </td>
              </tr>
            ) : (
              data.logs.map((log) => (
                <tr key={log.id} className={log.isAnomaly ? 'bg-red-50/40' : ''}>
                  <td className="px-3 py-2 font-mono text-[11px] text-outline whitespace-nowrap">
                    {new Date(log.createdAt).toLocaleString('vi-VN')}
                  </td>
                  <td className="px-3 py-2 whitespace-nowrap">
                    <span
                      className={`inline-flex px-2 py-0.5 rounded text-[10px] font-bold ${
                        log.severity === 'CRITICAL'
                          ? 'bg-red-100 text-red-700'
                          : log.severity === 'WARNING'
                            ? 'bg-amber-100 text-amber-800'
                            : 'bg-primary/10 text-primary'
                      }`}
                    >
                      {log.eventType}
                    </span>
                  </td>
                  <td className="px-3 py-2 font-mono text-[11px]">{log.actorUsername ?? 'Hệ thống'}</td>
                  <td className="px-3 py-2 text-on-surface">{log.actionSummary}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
