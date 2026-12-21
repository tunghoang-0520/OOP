import { ShieldCheck } from 'lucide-react';
import { VietQrSettingsPanel } from '../sales/VietQrSettingsPanel';

/** Quản lý cấu hình hệ thống: Tài khoản thanh toán VietQR. */
export function ConfigurationManagementPage() {
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Cấu hình</h2>
        </div>
        <div
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-emerald-200 bg-emerald-50 text-xs font-semibold text-emerald-700"
          title="Chỉ tài khoản Quản trị viên mới có quyền chỉnh sửa cấu hình hệ thống."
        >
          <ShieldCheck className="w-4 h-4 shrink-0" />
          <span>Chỉ Admin</span>
        </div>
      </div>

      <VietQrSettingsPanel />
    </div>
  );
}
