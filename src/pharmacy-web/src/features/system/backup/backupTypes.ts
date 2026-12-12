export type BackupScope = 'FULL_DB' | 'CONFIG';

export type BackupType = 'DAILY' | 'WEEKLY';

export interface GoogleDriveStatusDto {
  isAppConfigured: boolean;
  isConnected: boolean;
  connectedEmail: string;
  folderName: string;
  folderId: string;
  autoUpload: boolean;
}

export interface BackupFileInfoDto {
  fileName: string;
  scope: 'FULL_DB' | 'CONFIG' | string;
  backupType: 'DAILY' | 'WEEKLY' | 'PRE_RESTORE' | string;
  storageLocation: 'LOCAL' | 'GOOGLE_DRIVE' | 'BOTH' | string;
  driveFileId: string | null;
  isEncrypted: boolean;
  sizeBytes: number;
  createdAt: string;
}

export interface BackupSnapshotListDto {
  files: BackupFileInfoDto[];
  dailyRetentionCount: number;
  weeklyRetentionCount: number;
  encryptionEnabled: boolean;
  hasEncryptionPassword: boolean;
  restoreRequireSuperAdmin: boolean;
  restoreRequirePasswordReauth: boolean;
  googleDrive: GoogleDriveStatusDto;
}

export interface BackupExecutionResultDto {
  createdFile: BackupFileInfoDto;
  prunedOldFilesCount: number;
  uploadedToGoogleDrive: boolean;
  googleDriveWarning: string | null;
  executedAt: string;
}

export interface RestoreExecutionResultDto {
  restoredFileName: string;
  scope: string;
  restoredSettingsCount: number;
  preRestoreBackupFileName: string | null;
  restoredByUsername: string;
  executedAt: string;
}

export interface DeleteBackupResultDto {
  fileName: string;
  deletedLocal: boolean;
  deletedGoogleDrive: boolean;
  executedAt: string;
}

/** Formats a byte count into KB or MB for display in the backup list. */
export function formatSize(bytes: number): string {
  if (bytes >= 1024 * 1024) {
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
  return `${(bytes / 1024).toFixed(1)} KB`;
}
