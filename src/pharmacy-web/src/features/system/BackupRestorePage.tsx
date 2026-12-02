import { Link } from 'react-router-dom';
import { DatabaseBackup, SlidersHorizontal } from 'lucide-react';
import { BackupRestorePanel } from './BackupRestorePanel';

export function BackupRestorePage() {
  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="p-2.5 rounded-xl bg-primary/10 text-primary">
            <DatabaseBackup className="w-5 h-5" />
          </div>
          <div>
            <h1 className="font-headline text-lg font-bold text-on-surface">
              Sao lưu và Phục hồi Dữ liệu
            </h1>
            <p className="text-xs text-outline">
              Sao lưu toàn bộ cơ sở dữ liệu hoặc cấu hình hệ thống, đồng bộ Google Drive và phục hồi an toàn.
            </p>
          </div>
        </div>

        <Link
          to="/system-settings?group=SYSTEM_SECURITY"
          className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface hover:bg-surface-container self-start sm:self-auto"
        >
          <SlidersHorizontal className="w-3.5 h-3.5 text-primary" />
          Cấu hình chính sách sao lưu
        </Link>
      </div>

      <BackupRestorePanel />
    </div>
  );
}
