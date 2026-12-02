import { VietQrSettingsPanel } from './VietQrSettingsPanel';

export function VietQrSettingsPage() {
  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Cài đặt Thanh toán VietQR (Napas 247)</h2>
        <p className="text-xs text-outline">
          Thiết lập tài khoản ngân hàng nhận tiền mặc định cho POS. Mã QR được sinh theo chuẩn EMVCo hoàn toàn offline.
        </p>
      </div>

      <VietQrSettingsPanel />
    </div>
  );
}
