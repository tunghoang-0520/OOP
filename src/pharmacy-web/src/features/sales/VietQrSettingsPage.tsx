import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, CheckCircle2, QrCode, Save, ShieldCheck } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { formatVnd } from '../../lib/formatters';
import type { VietQrPayloadDto } from './VietQrPaymentModal';

interface VietQrSettingDto {
  id: number;
  bankBin: string;
  bankShortName: string;
  accountNumber: string;
  accountName: string;
  transferPrefix: string | null;
  updatedByUserId: number | null;
  updatedAt: string | null;
}

interface VietQrSettingResponse {
  configured: boolean;
  setting: VietQrSettingDto | null;
}

interface BankPreset {
  bin: string;
  shortName: string;
  label: string;
}

const VIETNAMESE_BANKS: BankPreset[] = [
  { bin: '970436', shortName: 'Vietcombank', label: 'Vietcombank (VCB) — 970436' },
  { bin: '970415', shortName: 'VietinBank', label: 'VietinBank (CTG) — 970415' },
  { bin: '970418', shortName: 'BIDV', label: 'BIDV — 970418' },
  { bin: '970405', shortName: 'Agribank', label: 'Agribank — 970405' },
  { bin: '970407', shortName: 'Techcombank', label: 'Techcombank (TCB) — 970407' },
  { bin: '970422', shortName: 'MBBank', label: 'MBBank (MB) — 970422' },
  { bin: '970416', shortName: 'ACB', label: 'ACB — 970416' },
  { bin: '970432', shortName: 'VPBank', label: 'VPBank — 970432' },
  { bin: '970423', shortName: 'TPBank', label: 'TPBank — 970423' },
  { bin: '970403', shortName: 'Sacombank', label: 'Sacombank (STB) — 970403' },
  { bin: '970437', shortName: 'HDBank', label: 'HDBank — 970437' },
  { bin: '970441', shortName: 'VIB', label: 'VIB — 970441' },
  { bin: '970443', shortName: 'SHB', label: 'SHB — 970443' },
  { bin: '970426', shortName: 'MSB', label: 'MSB — 970426' },
  { bin: '970448', shortName: 'OCB', label: 'OCB — 970448' },
  { bin: '970449', shortName: 'LPBank', label: 'LPBank — 970449' },
  { bin: '970440', shortName: 'SeABank', label: 'SeABank — 970440' },
  { bin: '970431', shortName: 'Eximbank', label: 'Eximbank — 970431' },
  { bin: '970428', shortName: 'NamABank', label: 'Nam A Bank — 970428' },
  { bin: '970425', shortName: 'ABBank', label: 'ABBank — 970425' },
];

export function VietQrSettingsPage() {
  const qc = useQueryClient();

  const [bankBin, setBankBin] = useState('970436');
  const [bankShortName, setBankShortName] = useState('Vietcombank');
  const [accountNumber, setAccountNumber] = useState('');
  const [accountName, setAccountName] = useState('');
  const [transferPrefix, setTransferPrefix] = useState('PHARMCARE');
  const [error, setError] = useState<string | null>(null);

  const { data: settingsRes, isLoading } = useQuery({
    queryKey: ['vietqr-settings'],
    queryFn: () => apiGet<VietQrSettingResponse>('/api/vietqr/settings'),
  });

  useEffect(() => {
    if (settingsRes?.setting) {
      setBankBin(settingsRes.setting.bankBin);
      setBankShortName(settingsRes.setting.bankShortName);
      setAccountNumber(settingsRes.setting.accountNumber);
      setAccountName(settingsRes.setting.accountName);
      setTransferPrefix(settingsRes.setting.transferPrefix ?? '');
    }
  }, [settingsRes]);

  const { data: demoQr } = useQuery({
    queryKey: ['vietqr-demo-preview', settingsRes?.setting?.updatedAt, settingsRes?.setting?.accountNumber, settingsRes?.setting?.bankBin],
    queryFn: () =>
      apiPost<VietQrPayloadDto>('/api/vietqr/generate', {
        invoiceCode: 'HD-DEMO01',
        amount: 100000,
      }),
    enabled: Boolean(settingsRes?.configured),
    retry: false,
  });

  const saveMutation = useMutation({
    mutationFn: () =>
      apiPut<VietQrSettingResponse>('/api/vietqr/settings', {
        bankBin: bankBin.trim(),
        bankShortName: bankShortName.trim(),
        accountNumber: accountNumber.trim(),
        accountName: accountName.trim(),
        transferPrefix: transferPrefix.trim() || null,
      }),
    onSuccess: () => {
      setError(null);
      toast.success('Đã lưu cấu hình tài khoản VietQR.');
      qc.invalidateQueries({ queryKey: ['vietqr-settings'] });
      qc.invalidateQueries({ queryKey: ['vietqr-demo-preview'] });
      qc.invalidateQueries({ queryKey: ['vietqr-generate'] });
    },
    onError: (e) => {
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể lưu cấu hình VietQR.');
    },
  });

  const handleBankPresetChange = (selectedBin: string) => {
    setBankBin(selectedBin);
    const matched = VIETNAMESE_BANKS.find((b) => b.bin === selectedBin);
    if (matched) {
      setBankShortName(matched.shortName);
    }
  };

  const selectedPreset = VIETNAMESE_BANKS.some((b) => b.bin === bankBin) ? bankBin : 'CUSTOM';

  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Cài đặt Thanh toán VietQR (Napas 247)</h2>
        <p className="text-xs text-outline">
          Thiết lập tài khoản ngân hàng nhận tiền mặc định cho POS. Mã QR được sinh theo chuẩn EMVCo hoàn toàn offline.
        </p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        {/* Form Card */}
        <form
          onSubmit={(e) => {
            e.preventDefault();
            saveMutation.mutate();
          }}
          className="lg:col-span-7 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4"
        >
          <div className="flex items-center gap-2 pb-3 border-b border-surface-container">
            <Building2 className="w-4 h-4 text-primary" />
            <h3 className="font-headline text-sm font-bold text-on-surface">Thông tin Tài khoản Ngân hàng Mặc định</h3>
          </div>

          <FormErrorBanner message={error} />

          {isLoading ? (
            <div className="py-8 text-center text-xs text-outline">Đang tải cấu hình hiện tại...</div>
          ) : (
            <div className="space-y-3.5">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Chọn nhanh Ngân hàng (Napas BIN)</label>
                <select
                  value={selectedPreset}
                  onChange={(e) => {
                    if (e.target.value !== 'CUSTOM') {
                      handleBankPresetChange(e.target.value);
                    }
                  }}
                  className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
                >
                  {VIETNAMESE_BANKS.map((b) => (
                    <option key={b.bin} value={b.bin}>
                      {b.label}
                    </option>
                  ))}
                  <option value="CUSTOM">-- Nhập mã BIN khác --</option>
                </select>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Mã BIN Ngân hàng (6 số) *</label>
                  <input
                    type="text"
                    maxLength={6}
                    value={bankBin}
                    onChange={(e) => setBankBin(e.target.value)}
                    placeholder="970436"
                    className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Tên viết tắt Ngân hàng *</label>
                  <input
                    type="text"
                    maxLength={50}
                    value={bankShortName}
                    onChange={(e) => setBankShortName(e.target.value)}
                    placeholder="Vietcombank"
                    className="w-full h-9 px-2.5 rounded border border-input-border text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Số tài khoản nhận tiền *</label>
                  <input
                    type="text"
                    maxLength={30}
                    value={accountNumber}
                    onChange={(e) => setAccountNumber(e.target.value)}
                    placeholder="0123456789"
                    className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Tiền tố nội dung chuyển khoản</label>
                  <input
                    type="text"
                    maxLength={20}
                    value={transferPrefix}
                    onChange={(e) => setTransferPrefix(e.target.value)}
                    placeholder="PHARMCARE"
                    className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data"
                  />
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-semibold mb-1">Tên chủ tài khoản *</label>
                <input
                  type="text"
                  maxLength={120}
                  value={accountName}
                  onChange={(e) => setAccountName(e.target.value)}
                  placeholder="NHA THUOC PHARMCARE PRO"
                  className="w-full h-9 px-2.5 rounded border border-input-border text-xs uppercase"
                />
              </div>

              <div className="pt-2 flex items-center justify-between gap-3">
                <div className="text-[11px] text-outline">
                  Nội dung mẫu trên POS:{' '}
                  <span className="font-mono-data font-bold text-primary">
                    {transferPrefix.trim() ? `${transferPrefix.trim()} HD-123456` : 'HD-123456'}
                  </span>
                </div>
                <button
                  type="submit"
                  disabled={saveMutation.isPending}
                  className="inline-flex items-center gap-1.5 h-9 px-4 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer disabled:opacity-50"
                >
                  <Save className="w-3.5 h-3.5" />
                  {saveMutation.isPending ? 'Đang lưu...' : 'Lưu cấu hình VietQR'}
                </button>
              </div>
            </div>
          )}
        </form>

        {/* Live QR Preview */}
        <div className="lg:col-span-5 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3">
          <div className="flex items-center justify-between pb-3 border-b border-surface-container">
            <div className="flex items-center gap-2">
              <QrCode className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold text-on-surface">Xem trước Mã QR Mẫu</h3>
            </div>
            {settingsRes?.configured && (
              <span className="inline-flex items-center gap-1 text-[11px] font-semibold text-primary">
                <CheckCircle2 className="w-3.5 h-3.5" /> Đã cấu hình
              </span>
            )}
          </div>

          {demoQr ? (
            <div className="flex flex-col items-center text-center space-y-3">
              <div className="p-3 rounded-xl bg-white border border-border-hairline">
                <QRCodeSVG
                  value={demoQr.qrPayload}
                  size={196}
                  level="M"
                  includeMargin
                  bgColor="#FFFFFF"
                  fgColor="#0F172A"
                />
              </div>
              <div className="w-full p-3 rounded-xl bg-surface-low border border-border-hairline text-xs space-y-1 text-left">
                <div className="flex justify-between">
                  <span className="text-outline">Ngân hàng:</span>
                  <span className="font-semibold">{demoQr.bankShortName} ({demoQr.bankBin})</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-outline">Số TK:</span>
                  <span className="font-mono-data font-bold">{demoQr.accountNumber}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-outline">Số tiền mẫu:</span>
                  <span className="font-mono-data font-bold text-primary">{formatVnd(demoQr.amount)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-outline">Nội dung mẫu:</span>
                  <span className="font-mono-data font-bold">{demoQr.transferContent}</span>
                </div>
              </div>
              <div className="inline-flex items-center gap-1 text-[11px] text-outline">
                <ShieldCheck className="w-3.5 h-3.5 text-primary" />
                Hãy dùng app ngân hàng quét thử mã trên để kiểm tra trước khi bán hàng.
              </div>
            </div>
          ) : (
            <div className="py-10 text-center text-xs text-outline">
              Lưu thông tin tài khoản bên trái để xem trước mã QR mẫu.
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
