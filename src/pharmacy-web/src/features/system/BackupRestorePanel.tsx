import { useRef } from 'react';
import { DatabaseBackup, Upload } from 'lucide-react';
import { BackupFilesTable } from './backup/BackupFilesTable';
import { BackupModals } from './backup/BackupModals';
import { GoogleDriveCard } from './backup/GoogleDriveCard';
import { useBackupRestore } from './backup/useBackupRestore';

export function BackupRestorePanel() {
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const backup = useBackupRestore();

  return (
    <div className="space-y-4">
      <GoogleDriveCard
        drive={backup.data?.googleDrive}
        connectingDrive={backup.connectingDrive}
        isDisconnecting={backup.disconnectDriveMutation.isPending}
        onConnect={backup.handleConnectGoogleDrive}
        onDisconnect={() => backup.disconnectDriveMutation.mutate()}
      />

      {/* Backup and restore management card */}
      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
        <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-3 border-b border-border-hairline pb-3">
          <div className="flex items-center gap-2">
            <DatabaseBackup className="w-4 h-4 text-primary" />
            <div>
              <h4 className="font-headline text-sm font-bold text-on-surface">
                Quản lý Bản sao lưu và Phục hồi (Backup và Restore)
              </h4>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <div className="inline-flex rounded-lg border border-border-hairline p-0.5 bg-surface-base text-xs">
              <button
                type="button"
                onClick={() => backup.setSelectedScope('FULL_DB')}
                className={`px-2.5 py-1 rounded-md font-semibold transition-colors ${
                  backup.selectedScope === 'FULL_DB' ? 'bg-primary text-white' : 'text-outline hover:text-on-surface'
                }`}
              >
                Toàn bộ CSDL
              </button>
              <button
                type="button"
                onClick={() => backup.setSelectedScope('CONFIG')}
                className={`px-2.5 py-1 rounded-md font-semibold transition-colors ${
                  backup.selectedScope === 'CONFIG' ? 'bg-primary text-white' : 'text-outline hover:text-on-surface'
                }`}
              >
                Chỉ Cấu hình
              </button>
            </div>

            <button
              type="button"
              onClick={() => backup.createBackupMutation.mutate('DAILY')}
              disabled={backup.createBackupMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50"
            >
              <DatabaseBackup className="w-3.5 h-3.5" />
              {backup.createBackupMutation.isPending ? 'Đang sao lưu...' : 'Sao lưu ngày (Daily)'}
            </button>

            <button
              type="button"
              onClick={() => backup.createBackupMutation.mutate('WEEKLY')}
              disabled={backup.createBackupMutation.isPending}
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
                  backup.uploadMutation.mutate(file);
                }
                e.target.value = '';
              }}
            />
            <button
              type="button"
              onClick={() => fileInputRef.current?.click()}
              disabled={backup.uploadMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container disabled:opacity-50"
            >
              <Upload className="w-3.5 h-3.5" />
              {backup.uploadMutation.isPending ? 'Đang tải lên...' : 'Tải lên file'}
            </button>
          </div>
        </div>

        <BackupFilesTable
          files={backup.data?.files}
          isLoading={backup.isLoading}
          onDownload={backup.handleDownload}
          onRestore={backup.setRestoreTarget}
          onDelete={backup.setDeleteTarget}
        />

        <BackupModals
          restoreTarget={backup.restoreTarget}
          deleteTarget={backup.deleteTarget}
          restoreRequireSuperAdmin={backup.data?.restoreRequireSuperAdmin}
          restoreRequirePasswordReauth={backup.data?.restoreRequirePasswordReauth}
          currentPassword={backup.currentPassword}
          decryptionPassword={backup.decryptionPassword}
          isRestoring={backup.restoreMutation.isPending}
          isDeleting={backup.deleteMutation.isPending}
          onCurrentPasswordChange={backup.setCurrentPassword}
          onDecryptionPasswordChange={backup.setDecryptionPassword}
          onCloseRestore={() => backup.setRestoreTarget(null)}
          onConfirmRestore={() => backup.restoreMutation.mutate()}
          onCloseDelete={() => backup.setDeleteTarget(null)}
          onConfirmDelete={(file) => backup.deleteMutation.mutate(file)}
        />
      </div>
    </div>
  );
}
