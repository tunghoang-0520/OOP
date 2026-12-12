import { ShieldAlert } from 'lucide-react';
import { Modal } from '../../../components/ui/Modal';
import type { BackupFileInfoDto } from './backupTypes';

interface BackupModalsProps {
  restoreTarget: BackupFileInfoDto | null;
  deleteTarget: BackupFileInfoDto | null;
  restoreRequireSuperAdmin?: boolean;
  restoreRequirePasswordReauth?: boolean;
  currentPassword: string;
  decryptionPassword: string;
  isRestoring: boolean;
  isDeleting: boolean;
  onCurrentPasswordChange: (value: string) => void;
  onDecryptionPasswordChange: (value: string) => void;
  onCloseRestore: () => void;
  onConfirmRestore: () => void;
  onCloseDelete: () => void;
  onConfirmDelete: (file: BackupFileInfoDto) => void;
}

/** Confirmation modals for restoring from or permanently deleting a backup file. */
export function BackupModals({
  restoreTarget,
  deleteTarget,
  restoreRequireSuperAdmin,
  restoreRequirePasswordReauth,
  currentPassword,
  decryptionPassword,
  isRestoring,
  isDeleting,
  onCurrentPasswordChange,
  onDecryptionPasswordChange,
  onCloseRestore,
  onConfirmRestore,
  onCloseDelete,
  onConfirmDelete,
}: BackupModalsProps) {
  return (
    <>
      {/* Restore confirmation modal */}
      <Modal
        open={Boolean(restoreTarget)}
        onClose={onCloseRestore}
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
                {restoreRequireSuperAdmin && ' Chỉ tài khoản Super Admin mới được phép thực hiện.'}
              </div>
            </div>
          </div>

          {restoreRequirePasswordReauth && (
            <div className="space-y-1">
              <label className="block text-xs font-semibold text-on-surface">
                Mật khẩu tài khoản Super Admin hiện tại (bắt buộc xác thực lại)
              </label>
              <input
                type="password"
                value={currentPassword}
                onChange={(e) => onCurrentPasswordChange(e.target.value)}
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
                onChange={(e) => onDecryptionPasswordChange(e.target.value)}
                placeholder="Để trống để dùng mật khẩu mã hóa trong cấu hình..."
                className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono"
              />
            </div>
          )}

          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={onCloseRestore}
              className="px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
            >
              Hủy
            </button>
            <button
              type="button"
              onClick={onConfirmRestore}
              disabled={isRestoring}
              className="px-4 py-2 rounded-lg bg-red-600 text-white text-xs font-semibold hover:bg-red-700 disabled:opacity-50"
            >
              {isRestoring ? 'Đang phục hồi...' : 'Xác nhận Restore'}
            </button>
          </div>
        </div>
      </Modal>

      {/* Delete backup confirmation modal */}
      <Modal
        open={Boolean(deleteTarget)}
        onClose={onCloseDelete}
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
              onClick={onCloseDelete}
              className="px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
            >
              Hủy
            </button>
            <button
              type="button"
              onClick={() => deleteTarget && onConfirmDelete(deleteTarget)}
              disabled={isDeleting}
              className="px-4 py-2 rounded-lg bg-red-600 text-white text-xs font-semibold hover:bg-red-700 disabled:opacity-50"
            >
              {isDeleting ? 'Đang xóa...' : 'Xóa bản sao lưu'}
            </button>
          </div>
        </div>
      </Modal>
    </>
  );
}
