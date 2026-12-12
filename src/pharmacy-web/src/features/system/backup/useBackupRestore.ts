import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import {
  apiDelete,
  apiDownload,
  apiGet,
  apiPost,
  apiPostForm,
  ApiError,
} from '../../../lib/apiClient';
import type {
  BackupExecutionResultDto,
  BackupFileInfoDto,
  BackupScope,
  BackupSnapshotListDto,
  BackupType,
  DeleteBackupResultDto,
  GoogleDriveStatusDto,
  RestoreExecutionResultDto,
} from './backupTypes';

/** Encapsulates backup/restore queries, mutations, Google Drive OAuth, and file actions. */
export function useBackupRestore() {
  const qc = useQueryClient();

  const [selectedScope, setSelectedScope] = useState<BackupScope>('FULL_DB');
  const [restoreTarget, setRestoreTarget] = useState<BackupFileInfoDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<BackupFileInfoDto | null>(null);
  const [currentPassword, setCurrentPassword] = useState('');
  const [decryptionPassword, setDecryptionPassword] = useState('');
  const [connectingDrive, setConnectingDrive] = useState(false);

  const { data, isLoading } = useQuery({
    queryKey: ['system-backups'],
    queryFn: () => apiGet<BackupSnapshotListDto>('/api/system-settings/backups'),
  });

  // Handle Google Drive OAuth callback query parameters and strip them from the URL.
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
    mutationFn: (backupType: BackupType) =>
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

  return {
    data,
    isLoading,
    selectedScope,
    setSelectedScope,
    restoreTarget,
    setRestoreTarget,
    deleteTarget,
    setDeleteTarget,
    currentPassword,
    setCurrentPassword,
    decryptionPassword,
    setDecryptionPassword,
    connectingDrive,
    createBackupMutation,
    restoreMutation,
    uploadMutation,
    deleteMutation,
    disconnectDriveMutation,
    handleConnectGoogleDrive,
    handleDownload,
  };
}
