import { Modal } from '../../../components/ui/Modal';
import type { UserDto } from './userTypes';

interface UserModalsProps {
  resetTarget: UserDto | null;
  newResetPw: string;
  onNewResetPwChange: (v: string) => void;
  onCloseReset: () => void;
  onConfirmReset: () => void;
  deleteTarget: UserDto | null;
  isDeleting: boolean;
  onCloseDelete: () => void;
  onConfirmDelete: (u: UserDto) => void;
  previewImage: { url: string; title: string } | null;
  onClosePreview: () => void;
}

export function UserModals({
  resetTarget,
  newResetPw,
  onNewResetPwChange,
  onCloseReset,
  onConfirmReset,
  deleteTarget,
  isDeleting,
  onCloseDelete,
  onConfirmDelete,
  previewImage,
  onClosePreview,
}: UserModalsProps) {
  return (
    <>
      <Modal
        open={Boolean(resetTarget)}
        onClose={onCloseReset}
        title={`Reset mật khẩu: ${resetTarget?.username}`}
        maxWidthClass="max-w-sm"
      >
        <div className="space-y-3">
          <input
            type="password"
            value={newResetPw}
            onChange={(e) => onNewResetPwChange(e.target.value)}
            placeholder="Nhập mật khẩu mới (≥ 6 ký tự)..."
            className="w-full h-9 px-3 rounded border border-input-border text-xs"
          />
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={onCloseReset}
              className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              onClick={onConfirmReset}
              className="h-8 px-4 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
            >
              Xác nhận Reset
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        open={Boolean(deleteTarget)}
        onClose={onCloseDelete}
        title={`Xóa tài khoản: ${deleteTarget?.username}`}
        maxWidthClass="max-w-sm"
      >
        <div className="space-y-3">
          <p className="text-xs text-on-surface-variant">
            Bạn có chắc chắn muốn xóa tài khoản{' '}
            <span className="font-semibold text-on-surface">{deleteTarget?.fullName}</span> (@
            {deleteTarget?.username})? Hành động này không thể hoàn tác.
          </p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={onCloseDelete}
              className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={isDeleting}
              onClick={() => deleteTarget && onConfirmDelete(deleteTarget)}
              className="h-8 px-4 rounded bg-error text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
            >
              {isDeleting ? 'Đang xóa...' : 'Xác nhận Xóa'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        open={Boolean(previewImage)}
        onClose={onClosePreview}
        title={previewImage?.title || 'Ảnh bằng cấp / chứng chỉ'}
        maxWidthClass="max-w-2xl"
      >
        {previewImage && (
          <div className="flex flex-col items-center gap-3">
            <div className="w-full max-h-[70vh] overflow-auto rounded-lg border border-border-hairline bg-surface-low flex items-center justify-center p-2">
              <img
                src={previewImage.url}
                alt={previewImage.title}
                className="max-w-full max-h-[65vh] object-contain rounded"
              />
            </div>
            <div className="w-full flex justify-end">
              <button
                type="button"
                onClick={onClosePreview}
                className="h-8 px-4 rounded border border-input-border text-xs font-medium cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>
    </>
  );
}
