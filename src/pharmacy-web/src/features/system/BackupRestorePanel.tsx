import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Cloud,
  CloudOff,
  DatabaseBackup,
  Download,
  HardDrive,
  Lock,
  RotateCcw,
  ShieldAlert,
  Trash2,
  Upload,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiDelete, apiDownload, apiGet, apiPost, apiPostForm, ApiError } from '../../lib/apiClient';
import { Modal } from '../../components/ui/Modal';

interface GoogleDriveStatusDto {
  isAppConfigured: boolean;
  isConnected: boolean;
  connectedEmail: string;
  folderName: string;
  folderId: string;
  autoUpload: boolean;
}

interface BackupFileInfoDto {
  fileName: string;
  scope: 'FULL_DB' | 'CONFIG' | string;
  backupType: 'DAILY' | 'WEEKLY' | 'PRE_RESTORE' | string;
  storageLocation: 'LOCAL' | 'GOOGLE_DRIVE' | 'BOTH' | string;
  driveFileId: string | null;
  isEncrypted: boolean;
  sizeBytes: number;
  createdAt: string;
}

interface BackupSnapshotListDto {
  files: BackupFileInfoDto[];
  dailyRetentionCount: number;
  weeklyRetentionCount: number;
  encryptionEnabled: boolean;
  hasEncryptionPassword: boolean;
  restoreRequireSuperAdmin: boolean;
  restoreRequirePasswordReauth: boolean;
  googleDrive: GoogleDriveStatusDto;
}

interface BackupExecutionResultDto {
  createdFile: BackupFileInfoDto;
  prunedOldFilesCount: number;
  uploadedToGoogleDrive: boolean;
  googleDriveWarning: string | null;
  executedAt: string;
}

interface RestoreExecutionResultDto {
  restoredFileName: string;
  scope: string;
  restoredSettingsCount: number;
  preRestoreBackupFileName: string | null;
  restoredByUsername: string;
  executedAt: string;
}

interface DeleteBackupResultDto {
  fileName: string;
  deletedLocal: boolean;
  deletedGoogleDrive: boolean;
  executedAt: string;
}

function formatSize(bytes: number): string {
  if (bytes >= 1024 * 1024) {
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
  return `${(bytes / 1024).toFixed(1)} KB`;
}

export function BackupRestorePanel() {
  const qc = useQueryClient();
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  const [selectedScope, setSelectedScope] = useState<'FULL_DB' | 'CONFIG'>('FULL_DB');
  const [restoreTarget, setRestoreTarget] = useState<BackupFileInfoDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<BackupFileInfoDto | null>(null);
  const [currentPassword, setCurrentPassword] = useState('');
  const [decryptionPassword, setDecryptionPassword] = useState('');
  const [connectingDrive, setConnectingDrive] = useState(false);

  const { data, isLoading } = useQuery({
    queryKey: ['system-backups'],
    queryFn: () => apiGet<BackupSnapshotListDto>('/api/system-settings/backups'),
  });

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const gdriveStatus = params.get('gdrive');
    if (!gdriveStatus) return;

    if (gdriveStatus === 'connected') {
      toast.success('Đã kết nối tài khoản Google Drive thành công.');
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    } else if (gdriveStatus === 'error') {
      const reason = params.get('reason') || 'Không thể hoàn tất xác thực Google Drive.';
      toast.error(`Kết nối Google Drive thất bại: ${reason}`);
    }

    params.delete('gdrive');
    params.delete('reason');
    const cleanSearch = params.toString();
    const nextUrl = window.location.pathname + (cleanSearch ? `?${cleanSearch}` : '');
    window.history.replaceState({}, '', nextUrl);
  }, [qc]);

  const createBackupMutation = useMutation({
    mutationFn: (backupType: 'DAILY' | 'WEEKLY') =>
      apiPost<BackupExecutionResultDto>('/api/system-settings/backups', {
        scope: selectedScope,
        backupType,
      }),
    onSuccess: (res) => {
      const scopeLabel = res.createdFile.scope === 'FULL_DB' ? 'Toàn bộ CSDL' : 'Cấu hình';
      toast.success(
        `Đã tạo bản sao lưu ${scopeLabel} '${res.createdFile.fileName}'` +
          (res.uploadedToGoogleDrive ? ' và đồng bộ lên Google Drive' : '') +
          (res.prunedOldFilesCount > 0 ? ` (đã dọn ${res.prunedOldFilesCount} bản cũ).` : '.')
      );
      if (res.googleDriveWarning) {
        toast.warning(res.googleDriveWarning);
      }
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tạo bản sao lưu.');
    },
  });

  const restoreMutation = useMutation({
    mutationFn: () => {
      if (!restoreTarget) {
        throw new Error('Chưa chọn tệp sao lưu.');
      }
      return apiPost<RestoreExecutionResultDto>('/api/system-settings/backups/restore', {
        fileName: restoreTarget.fileName,
        driveFileId: restoreTarget.driveFileId,
        currentAccountPassword: currentPassword || null,
        backupDecryptionPassword: decryptionPassword || null,
      });
    },
    onSuccess: (res) => {
      toast.success(
        `Phục hồi ${res.scope === 'FULL_DB' ? 'toàn bộ CSDL' : 'cấu hình'} thành công từ '${res.restoredFileName}'.` +
          (res.preRestoreBackupFileName ? ` Đã tự động tạo bản dự phòng '${res.preRestoreBackupFileName}'.` : '')
      );
      setRestoreTarget(null);
      setCurrentPassword('');
      setDecryptionPassword('');
      qc.invalidateQueries({ queryKey: ['system-settings'] });
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Phục hồi thất bại.');
    },
  });

  const uploadMutation = useMutation({
    mutationFn: (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<BackupFileInfoDto>('/api/system-settings/backups/upload', formData);
    },
    onSuccess: (res) => {
      toast.success(`Đã tải lên tệp sao lưu '${res.fileName}'.`);
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Tải lên tệp sao lưu thất bại.');
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (file: BackupFileInfoDto) => {
      const qs = new URLSearchParams({ fileName: file.fileName });
      if (file.driveFileId) {
        qs.set('driveFileId', file.driveFileId);
      }
      return apiDelete<DeleteBackupResultDto>(`/api/system-settings/backups?${qs.toString()}`);
    },
    onSuccess: (res) => {
      toast.success(`Đã xóa bản sao lưu '${res.fileName}'.`);
      setDeleteTarget(null);
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể xóa bản sao lưu.');
    },
  });

  const disconnectDriveMutation = useMutation({
    mutationFn: () => apiPost<GoogleDriveStatusDto>('/api/system-settings/backups/google-drive/disconnect'),
    onSuccess: () => {
      toast.success('Đã ngắt kết nối Google Drive.');
      qc.invalidateQueries({ queryKey: ['system-backups'] });
      qc.invalidateQueries({ queryKey: ['system-audit-logs'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể ngắt kết nối Google Drive.');
    },
  });

  const handleConnectGoogleDrive = async () => {
    try {
      setConnectingDrive(true);
      const returnOrigin = window.location.origin;
      const res = await apiGet<{ authUrl: string }>(
        `/api/system-settings/backups/google-drive/auth-url?returnOrigin=${encodeURIComponent(returnOrigin)}`
      );
      window.location.href = res.authUrl;
    } catch (e) {
      setConnectingDrive(false);
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể khởi tạo kết nối Google Drive.');
    }
  };

  const handleDownload = async (file: BackupFileInfoDto) => {
    try {
      const qs = new URLSearchParams({ fileName: file.fileName });
      if (file.driveFileId) {
        qs.set('driveFileId', file.driveFileId);
      }
      await apiDownload(`/api/system-settings/backups/download?${qs.toString()}`, file.fileName);
    } catch (e) {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tải xuống tệp sao lưu.');
    }
  };

  const drive = data?.googleDrive;

  return (
    <div className="space-y-4">
      {/* Thẻ kết nối Google Drive (OAuth 2.0) */}
      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div className="flex items-start gap-3">
          <div className={`p-2 rounded-lg ${drive?.isConnected ? 'bg-emerald-50 text-emerald-700' : 'bg-surface-container text-outline'}`}>
            {drive?.isConnected ? <Cloud className="w-5 h-5" /> : <CloudOff className="w-5 h-5" />}
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h4 className="font-headline text-sm font-bold text-on-surface">
                Lưu trữ đám mây Google Drive (OAuth 2.0)
              </h4>
              {drive?.isConnected ? (
                <span className="px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700 border border-emerald-200 text-[10px] font-semibold">
                  Đã kết nối
                </span>
              ) : (
                <span className="px-2 py-0.5 rounded-full bg-surface-container text-outline text-[10px] font-semibold">
                  Chưa kết nối
                </span>
              )}
            </div>
            {drive?.isConnected ? (
              <p className="text-xs text-outline mt-0.5">
                Tài khoản: <strong className="text-on-surface">{drive.connectedEmail || 'Google Account'}</strong>
                {' • '}
                Thư mục: <strong className="font-mono text-on-surface">{drive.folderName}</strong>
                {' • '}
                {drive.autoUpload ? 'Tự động tải lên sau khi sao lưu' : 'Tải lên thủ công'}
              </p>
            ) : (
              <p className="text-xs text-outline mt-0.5">
                {drive?.isAppConfigured === false
                  ? 'Chưa cấu hình GoogleDrive:ClientId và ClientSecret trong appsettings.json.'
                  : 'Kết nối tài khoản Google cá nhân để tự động đồng bộ và phục hồi bản sao lưu từ Google Drive.'}
              </p>
            )}
          </div>
        </div>

        <div className="flex items-center gap-2 shrink-0">
          {drive?.isConnected ? (
            <button
              type="button"
              onClick={() => disconnectDriveMutation.mutate()}
              disabled={disconnectDriveMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-red-200 text-red-700 text-xs font-semibold hover:bg-red-50 disabled:opacity-50"
            >
              <CloudOff className="w-3.5 h-3.5" />
              Ngắt kết nối
            </button>
          ) : (
            <button
              type="button"
              onClick={handleConnectGoogleDrive}
              disabled={connectingDrive || drive?.isAppConfigured === false}
              className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50"
            >
              <Cloud className="w-3.5 h-3.5" />
              {connectingDrive ? 'Đang chuyển hướng...' : 'Kết nối Google Drive'}
            </button>
          )}
        </div>
      </div>

      {/* Bảng quản lý sao lưu và phục hồi */}
      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
        <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-3 border-b border-border-hairline pb-3">
          <div className="flex items-center gap-2">
            <DatabaseBackup className="w-4 h-4 text-primary" />
            <div>
              <h4 className="font-headline text-sm font-bold text-on-surface">
                Quản lý Bản sao lưu và Phục hồi (Backup và Restore)
              </h4>
              <p className="text-[11px] text-outline">
                Xoay vòng: giữ {data?.dailyRetentionCount ?? 7} bản ngày / {data?.weeklyRetentionCount ?? 4} bản tuần
                {' • '}
                {data?.encryptionEnabled ? 'Mã hóa AES-256' : 'Không mã hóa'}
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <div className="inline-flex rounded-lg border border-border-hairline p-0.5 bg-surface-base text-xs">
              <button
                type="button"
                onClick={() => setSelectedScope('FULL_DB')}
                className={`px-2.5 py-1 rounded-md font-semibold transition-colors ${
                  selectedScope === 'FULL_DB' ? 'bg-primary text-white' : 'text-outline hover:text-on-surface'
                }`}
              >
                Toàn bộ CSDL
              </button>
              <button
                type="button"
                onClick={() => setSelectedScope('CONFIG')}
                className={`px-2.5 py-1 rounded-md font-semibold transition-colors ${
                  selectedScope === 'CONFIG' ? 'bg-primary text-white' : 'text-outline hover:text-on-surface'
                }`}
              >
                Chỉ Cấu hình
              </button>
            </div>

            <button
              type="button"
              onClick={() => createBackupMutation.mutate('DAILY')}
              disabled={createBackupMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50"
            >
              <DatabaseBackup className="w-3.5 h-3.5" />
              {createBackupMutation.isPending ? 'Đang sao lưu...' : 'Sao lưu ngày (Daily)'}
            </button>

            <button
              type="button"
              onClick={() => createBackupMutation.mutate('WEEKLY')}
              disabled={createBackupMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container disabled:opacity-50"
            >
              Sao lưu tuần (Weekly)
            </button>

            <input
              ref={fileInputRef}
              type="file"
              accept=".zip,.enc,.json"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) {
                  uploadMutation.mutate(file);
                }
                e.target.value = '';
              }}
            />
            <button
              type="button"
              onClick={() => fileInputRef.current?.click()}
              disabled={uploadMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container disabled:opacity-50"
            >
              <Upload className="w-3.5 h-3.5" />
              {uploadMutation.isPending ? 'Đang tải lên...' : 'Tải lên file'}
            </button>
          </div>
        </div>

        <div className="overflow-x-auto border border-border-hairline rounded-lg">
          <table className="w-full text-xs">
            <thead className="bg-surface-base text-outline border-b border-border-hairline">
              <tr>
                <th className="text-left px-3 py-2 font-semibold">Tên tệp sao lưu</th>
                <th className="text-left px-3 py-2 font-semibold">Phạm vi</th>
                <th className="text-left px-3 py-2 font-semibold">Loại</th>
                <th className="text-left px-3 py-2 font-semibold">Nơi lưu</th>
                <th className="text-left px-3 py-2 font-semibold">Bảo mật</th>
                <th className="text-left px-3 py-2 font-semibold">Dung lượng</th>
                <th className="text-left px-3 py-2 font-semibold">Thời gian tạo</th>
                <th className="text-right px-3 py-2 font-semibold">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border-hairline">
              {isLoading ? (
                <tr>
                  <td colSpan={8} className="px-3 py-4 text-center text-outline">
                    Đang tải danh sách bản sao lưu...
                  </td>
                </tr>
              ) : !data || data.files.length === 0 ? (
                <tr>
                  <td colSpan={8} className="px-3 py-4 text-center text-outline">
                    Chưa có bản sao lưu nào. Nhấn "Sao lưu ngày (Daily)" để tạo bản sao lưu đầu tiên.
                  </td>
                </tr>
              ) : (
                data.files.map((file) => (
                  <tr key={`${file.fileName}-${file.driveFileId ?? 'local'}`}>
                    <td className="px-3 py-2 font-mono text-[11px] text-on-surface">{file.fileName}</td>
                    <td className="px-3 py-2">
                      <span
                        className={`px-2 py-0.5 rounded text-[10px] font-semibold ${
                          file.scope === 'FULL_DB'
                            ? 'bg-blue-50 text-blue-700 border border-blue-200'
                            : 'bg-surface-container text-on-surface'
                        }`}
                      >
                        {file.scope === 'FULL_DB' ? 'Toàn bộ CSDL' : 'Cấu hình'}
                      </span>
                    </td>
                    <td className="px-3 py-2">
                      <span className="px-2 py-0.5 rounded bg-surface-container text-[10px] font-semibold">
                        {file.backupType}
                      </span>
                    </td>
                    <td className="px-3 py-2">
                      {file.storageLocation === 'BOTH' ? (
                        <span className="inline-flex items-center gap-1 text-emerald-700 font-semibold text-[11px]">
                          <Cloud className="w-3 h-3" /> Local + Drive
                        </span>
                      ) : file.storageLocation === 'GOOGLE_DRIVE' ? (
                        <span className="inline-flex items-center gap-1 text-blue-700 font-semibold text-[11px]">
                          <Cloud className="w-3 h-3" /> Google Drive
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 text-outline text-[11px]">
                          <HardDrive className="w-3 h-3" /> Local
                        </span>
                      )}
                    </td>
                    <td className="px-3 py-2">
                      {file.isEncrypted ? (
                        <span className="inline-flex items-center gap-1 text-primary font-semibold text-[11px]">
                          <Lock className="w-3 h-3" /> AES-256
                        </span>
                      ) : (
                        <span className="text-outline text-[11px]">Thường</span>
                      )}
                    </td>
                    <td className="px-3 py-2 font-mono text-[11px]">{formatSize(file.sizeBytes)}</td>
                    <td className="px-3 py-2 font-mono text-[11px] text-outline">
                      {new Date(file.createdAt).toLocaleString('vi-VN')}
                    </td>
                    <td className="px-3 py-2 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => handleDownload(file)}
                          title="Tải xuống"
                          className="inline-flex items-center gap-1 px-2 py-1 rounded-md border border-border-hairline text-on-surface hover:bg-surface-container text-[11px] font-semibold"
                        >
                          <Download className="w-3 h-3" />
                          Tải về
                        </button>
                        <button
                          type="button"
                          onClick={() => setRestoreTarget(file)}
                          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md border border-red-200 text-red-700 hover:bg-red-50 text-[11px] font-semibold"
                        >
                          <RotateCcw className="w-3 h-3" />
                          Phục hồi
                        </button>
                        <button
                          type="button"
                          onClick={() => setDeleteTarget(file)}
                          title="Xóa bản sao lưu"
                          className="inline-flex items-center p-1 rounded-md border border-border-hairline text-outline hover:text-red-700 hover:border-red-200 hover:bg-red-50"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Modal xác nhận Phục hồi */}
        <Modal
          open={Boolean(restoreTarget)}
          onClose={() => setRestoreTarget(null)}
          title="Xác nhận Phục hồi dữ liệu (Restore)"
        >
          <div className="space-y-4">
            <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs text-amber-900 flex items-start gap-2">
              <ShieldAlert className="w-4 h-4 text-amber-700 shrink-0 mt-0.5" />
              <div className="space-y-1">
                <div>
                  Thao tác Restore từ tệp <strong className="font-mono">{restoreTarget?.fileName}</strong> sẽ{' '}
                  <strong>
                    {restoreTarget?.scope === 'FULL_DB'
                      ? 'ghi đè toàn bộ cơ sở dữ liệu (thuốc, lô, hóa đơn, khách hàng, cấu hình)'
                      : 'ghi đè dữ liệu cấu hình hệ thống'}
                  </strong>{' '}
                  hiện tại.
                </div>
                <div>
                  Hệ thống sẽ tự động tạo một bản sao lưu dự phòng (pre-restore) trước khi thực thi.
                  {data?.restoreRequireSuperAdmin && ' Chỉ tài khoản Super Admin mới được phép thực hiện.'}
                </div>
              </div>
            </div>

            {data?.restoreRequirePasswordReauth && (
              <div className="space-y-1">
                <label className="block text-xs font-semibold text-on-surface">
                  Mật khẩu tài khoản Super Admin hiện tại (bắt buộc xác thực lại)
                </label>
                <input
                  type="password"
                  value={currentPassword}
                  onChange={(e) => setCurrentPassword(e.target.value)}
                  placeholder="Nhập mật khẩu đăng nhập hiện tại..."
                  className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono"
                />
              </div>
            )}

            {restoreTarget?.isEncrypted && (
              <div className="space-y-1">
                <label className="block text-xs font-semibold text-on-surface">
                  Mật khẩu giải mã tệp backup (nếu khác mật khẩu đang lưu)
                </label>
                <input
                  type="password"
                  value={decryptionPassword}
                  onChange={(e) => setDecryptionPassword(e.target.value)}
                  placeholder="Để trống để dùng mật khẩu mã hóa trong cấu hình..."
                  className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono"
                />
              </div>
            )}

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setRestoreTarget(null)}
                className="px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
              >
                Hủy
              </button>
              <button
                type="button"
                onClick={() => restoreMutation.mutate()}
                disabled={restoreMutation.isPending}
                className="px-4 py-2 rounded-lg bg-red-600 text-white text-xs font-semibold hover:bg-red-700 disabled:opacity-50"
              >
                {restoreMutation.isPending ? 'Đang phục hồi...' : 'Xác nhận Restore'}
              </button>
            </div>
          </div>
        </Modal>

        {/* Modal xác nhận Xóa bản sao lưu */}
        <Modal
          open={Boolean(deleteTarget)}
          onClose={() => setDeleteTarget(null)}
          title="Xác nhận xóa bản sao lưu"
        >
          <div className="space-y-4">
            <p className="text-xs text-on-surface">
              Bạn có chắc chắn muốn xóa vĩnh viễn bản sao lưu{' '}
              <strong className="font-mono">{deleteTarget?.fileName}</strong>
              {deleteTarget?.storageLocation === 'BOTH'
                ? ' trên cả máy chủ Local và Google Drive?'
                : deleteTarget?.storageLocation === 'GOOGLE_DRIVE'
                  ? ' trên Google Drive?'
                  : ' trên máy chủ Local?'}
            </p>
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setDeleteTarget(null)}
                className="px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
              >
                Hủy
              </button>
              <button
                type="button"
                onClick={() => deleteTarget && deleteMutation.mutate(deleteTarget)}
                disabled={deleteMutation.isPending}
                className="px-4 py-2 rounded-lg bg-red-600 text-white text-xs font-semibold hover:bg-red-700 disabled:opacity-50"
              >
                {deleteMutation.isPending ? 'Đang xóa...' : 'Xóa bản sao lưu'}
              </button>
            </div>
          </div>
        </Modal>
      </div>
    </div>
  );
}
