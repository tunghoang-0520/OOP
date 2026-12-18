import { Link } from 'react-router-dom';
import { ArrowLeft, ShieldCheck } from 'lucide-react';
import { VietQrSettingsPanel } from './VietQrSettingsPanel';

export function VietQrSettingsPage() {
  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <Link
            to="/pos"
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary text-xs font-semibold text-on-surface-variant hover:text-primary transition-colors"
          >
            <ArrowLeft className="w-3.5 h-3.5" />
            <span>Quay lại POS</span>
          </Link>
          <h2 className="font-headline text-xl sm:text-2xl font-bold text-on-surface">
            Cài đặt Tài khoản VietQR
          </h2>
        </div>
        <div className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant bg-surface-lowest border border-border-hairline rounded-xl px-3 py-1.5">
          <ShieldCheck className="w-4 h-4 text-primary" />
          <span>Chỉ Admin</span>
        </div>
      </div>

      <VietQrSettingsPanel />
    </div>
  );
}
