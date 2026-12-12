import { Cloud, Download, HardDrive, Lock, RotateCcw, Trash2 } from 'lucide-react';
import { formatDateTime } from '../../../lib/formatters';
import { formatSize, type BackupFileInfoDto } from './backupTypes';

interface BackupFilesTableProps {
  files?: BackupFileInfoDto[];
  isLoading: boolean;
  onDownload: (file: BackupFileInfoDto) => void;
  onRestore: (file: BackupFileInfoDto) => void;
  onDelete: (file: BackupFileInfoDto) => void;
}

/** Renders the list of backup files with storage, encryption, and row action controls. */
export function BackupFilesTable({
  files,
  isLoading,
  onDownload,
  onRestore,
  onDelete,
}: BackupFilesTableProps) {
  return (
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
          ) : !files || files.length === 0 ? (
            <tr>
              <td colSpan={8} className="px-3 py-4 text-center text-outline">
                Chưa có bản sao lưu nào. Nhấn "Sao lưu ngày (Daily)" để tạo bản sao lưu đầu tiên.
              </td>
            </tr>
          ) : (
            files.map((file) => (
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
                  {formatDateTime(file.createdAt)}
                </td>
                <td className="px-3 py-2 text-right">
                  <div className="inline-flex items-center gap-1.5">
                    <button
                      type="button"
                      onClick={() => onDownload(file)}
                      title="Tải xuống"
                      className="inline-flex items-center gap-1 px-2 py-1 rounded-md border border-border-hairline text-on-surface hover:bg-surface-container text-[11px] font-semibold"
                    >
                      <Download className="w-3 h-3" />
                      Tải về
                    </button>
                    <button
                      type="button"
                      onClick={() => onRestore(file)}
                      className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md border border-red-200 text-red-700 hover:bg-red-50 text-[11px] font-semibold"
                    >
                      <RotateCcw className="w-3 h-3" />
                      Phục hồi
                    </button>
                    <button
                      type="button"
                      onClick={() => onDelete(file)}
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
  );
}
