import { Cloud, CloudOff } from 'lucide-react';
import type { GoogleDriveStatusDto } from './backupTypes';

interface GoogleDriveCardProps {
  drive?: GoogleDriveStatusDto;
  connectingDrive: boolean;
  isDisconnecting: boolean;
  onConnect: () => void;
  onDisconnect: () => void;
}

/** Displays Google Drive OAuth 2.0 connection status and connect/disconnect actions. */
export function GoogleDriveCard({
  drive,
  connectingDrive,
  isDisconnecting,
  onConnect,
  onDisconnect,
}: GoogleDriveCardProps) {
  return (
    <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
      <div className="flex items-start gap-3">
        <div
          className={`p-2 rounded-lg ${
            drive?.isConnected ? 'bg-emerald-50 text-emerald-700' : 'bg-surface-container text-outline'
          }`}
        >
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
          {drive?.isConnected && (
            <p className="text-xs text-outline mt-0.5">
              Tài khoản: <strong className="text-on-surface">{drive.connectedEmail || 'Google Account'}</strong>
              {' • '}
              Thư mục: <strong className="font-mono text-on-surface">{drive.folderName}</strong>
              {' • '}
              {drive.autoUpload ? 'Tự động tải lên sau khi sao lưu' : 'Tải lên thủ công'}
            </p>
          )}
        </div>
      </div>

      <div className="flex items-center gap-2 shrink-0">
        {drive?.isConnected ? (
          <button
            type="button"
            onClick={onDisconnect}
            disabled={isDisconnecting}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-red-200 text-red-700 text-xs font-semibold hover:bg-red-50 disabled:opacity-50"
          >
            <CloudOff className="w-3.5 h-3.5" />
            Ngắt kết nối
          </button>
        ) : (
          <button
            type="button"
            onClick={onConnect}
            disabled={connectingDrive || drive?.isAppConfigured === false}
            className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50"
          >
            <Cloud className="w-3.5 h-3.5" />
            {connectingDrive ? 'Đang chuyển hướng...' : 'Kết nối Google Drive'}
          </button>
        )}
      </div>
    </div>
  );
}
