import { type CSSProperties, useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertCircle, Building2, CheckCircle2, Hash, QrCode, Save, ShieldCheck, Undo2 } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { formatDateTime, formatVnd } from '../../lib/formatters';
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

interface VietQrFormSnapshot {
  bankBin: string;
  bankShortName: string;
  accountNumber: string;
  accountName: string;
  transferPrefix: string;
}

const DEFAULT_SNAPSHOT: VietQrFormSnapshot = {
  bankBin: '',
  bankShortName: '',
  accountNumber: '',
  accountName: '',
  transferPrefix: '',
};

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

function getFieldClassName(isDirty: boolean, extra = ''): string {
  const base =
    'w-full h-9 px-2.5 rounded-md border text-xs transition-all duration-150 focus:outline-none focus:ring-2 focus:ring-primary/20';
  const state = isDirty
    ? 'border-amber-400 bg-amber-50/60 text-amber-900 ring-1 ring-amber-300'
    : 'border-input-border bg-surface-lowest hover:border-primary/50 focus:border-primary';
  return `${base} ${state} ${extra}`.trim();
}

export function VietQrSettingsPanel() {
  const qc = useQueryClient();

  const [bankBin, setBankBin] = useState(DEFAULT_SNAPSHOT.bankBin);
  const [bankShortName, setBankShortName] = useState(DEFAULT_SNAPSHOT.bankShortName);
  const [accountNumber, setAccountNumber] = useState(DEFAULT_SNAPSHOT.accountNumber);
  const [accountName, setAccountName] = useState(DEFAULT_SNAPSHOT.accountName);
  const [transferPrefix, setTransferPrefix] = useState(DEFAULT_SNAPSHOT.transferPrefix);
  const [error, setError] = useState<string | null>(null);

  const { data: settingsRes, isLoading } = useQuery({
    queryKey: ['vietqr-settings'],
    queryFn: () => apiGet<VietQrSettingResponse>('/api/vietqr/settings'),
  });

  const savedSnapshot = useMemo<VietQrFormSnapshot>(() => {
    const s = settingsRes?.setting;
    if (!s) {
      return DEFAULT_SNAPSHOT;
    }
    return {
      bankBin: s.bankBin,
      bankShortName: s.bankShortName,
      accountNumber: s.accountNumber,
      accountName: s.accountName,
      transferPrefix: s.transferPrefix ?? '',
    };
  }, [settingsRes]);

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
    queryKey: [
      'vietqr-demo-preview',
      settingsRes?.setting?.updatedAt,
      settingsRes?.setting?.accountNumber,
      settingsRes?.setting?.bankBin,
      settingsRes?.setting?.transferPrefix,
      settingsRes?.setting?.accountName,
    ],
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
      qc.invalidateQueries({ queryKey: ['pos-inline-vietqr'] });
    },
    onError: (e) => {
      setError(
        e instanceof ApiError || e instanceof Error
          ? e.message
          : 'Không thể lưu cấu hình VietQR.',
      );
    },
  });

  const isBankBinDirty = bankBin.trim() !== savedSnapshot.bankBin.trim();
  const isBankShortNameDirty = bankShortName.trim() !== savedSnapshot.bankShortName.trim();
  const isAccountNumberDirty = accountNumber.trim() !== savedSnapshot.accountNumber.trim();
  const isAccountNameDirty = accountName.trim() !== savedSnapshot.accountName.trim();
  const isTransferPrefixDirty = transferPrefix.trim() !== savedSnapshot.transferPrefix.trim();

  const dirtyFieldCount =
    Number(isBankBinDirty) +
    Number(isBankShortNameDirty) +
    Number(isAccountNumberDirty) +
    Number(isAccountNameDirty) +
    Number(isTransferPrefixDirty);

  const handleDiscardDraft = () => {
    setBankBin(savedSnapshot.bankBin);
    setBankShortName(savedSnapshot.bankShortName);
    setAccountNumber(savedSnapshot.accountNumber);
    setAccountName(savedSnapshot.accountName);
    setTransferPrefix(savedSnapshot.transferPrefix);
    setError(null);
  };

  const handleBankPresetChange = (selectedBin: string) => {
    setBankBin(selectedBin);
    const matched = VIETNAMESE_BANKS.find((b) => b.bin === selectedBin);
    if (matched) {
      setBankShortName(matched.shortName);
    }
  };

  const selectedPreset = VIETNAMESE_BANKS.some((b) => b.bin === bankBin) ? bankBin : 'CUSTOM';
  const isConfigured = Boolean(settingsRes?.configured);
  const canSave = dirtyFieldCount > 0 && !saveMutation.isPending && !isLoading;

  return (
    <div className="space-y-4 animate-fade-slide-in">
      {/* 3-card KPI Summary Strip */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Trạng thái VietQR</div>
            <div
              className={`w-7 h-7 rounded-lg flex items-center justify-center transition-transform duration-200 group-hover:scale-110 ${
                isConfigured ? 'bg-primary/10 text-primary' : 'bg-amber-500/10 text-amber-700'
              }`}
            >
              {isConfigured ? (
                <CheckCircle2 className="w-3.5 h-3.5" />
              ) : (
                <AlertCircle className="w-3.5 h-3.5" />
              )}
            </div>
          </div>
          <div
            className={`font-headline text-lg font-bold mt-1 ${
              isConfigured ? 'text-primary' : 'text-amber-700'
            }`}
          >
            {isConfigured ? 'Đã cấu hình' : 'Chưa cấu hình'}
          </div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '120ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Ngân hàng mặc định</div>
            <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <Building2 className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="mt-1 flex items-baseline gap-2 flex-wrap">
            <span className="font-headline text-lg font-bold text-on-surface">
              {bankShortName.trim() || '—'}
            </span>
            <span className="font-mono-data text-xs text-outline">{bankBin.trim() || '—'}</span>
          </div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '180ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Tiền tố chuyển khoản</div>
            <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <Hash className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-lg font-bold text-tertiary mt-1 truncate">
            {transferPrefix.trim() || '—'}
          </div>
        </div>
      </div>

      <FormErrorBanner message={error} />

      {/* Main Card Container */}
      <form
        onSubmit={(e) => {
          e.preventDefault();
          saveMutation.mutate();
        }}
        className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden"
      >
        {/* Header Toolbar */}
        <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="font-headline text-sm font-bold text-on-surface">
              Cấu hình tài khoản nhận tiền VietQR
            </h3>
            {settingsRes?.setting?.updatedAt && (
              <p className="text-[11px] text-outline mt-0.5">
                Cập nhật gần nhất: {formatDateTime(settingsRes.setting.updatedAt)}
              </p>
            )}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {dirtyFieldCount > 0 && (
              <>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold animate-fade-slide-in">
                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                  {dirtyFieldCount} thay đổi chưa lưu
                </span>
                <button
                  type="button"
                  disabled={saveMutation.isPending}
                  onClick={handleDiscardDraft}
                  className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low active:scale-95 text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150 disabled:opacity-50"
                >
                  <Undo2 className="w-3.5 h-3.5" />
                  <span>Hủy thay đổi</span>
                </button>
              </>
            )}

            <button
              type="submit"
              disabled={!canSave}
              className={`inline-flex items-center gap-1.5 h-8 px-3.5 rounded-lg disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-95 ${
                canSave ? 'btn-primary-gradient btn-shine' : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{saveMutation.isPending ? 'Đang lưu...' : 'Lưu cấu hình'}</span>
            </button>
          </div>
        </div>

        {/* Card Body */}
        <div className="p-4 sm:p-5 grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          {/* Left: Form Fields */}
          <div className="lg:col-span-7 space-y-4">
            {isLoading ? (
              <div className="py-10 text-center text-xs text-outline">
                Đang tải cấu hình VietQR hiện tại...
              </div>
            ) : (
              <>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                  <div>
                    <label className="block text-xs font-semibold text-on-surface mb-1">
                      Ngân hàng *
                    </label>
                    <select
                      value={selectedPreset === 'CUSTOM' ? '' : selectedPreset}
                      onChange={(e) => {
                        if (e.target.value) {
                          handleBankPresetChange(e.target.value);
                        }
                      }}
                      className={getFieldClassName(isBankBinDirty, 'cursor-pointer')}
                    >
                      {selectedPreset === 'CUSTOM' && (
                        <option value="">{bankShortName || '-- Chọn ngân hàng --'}</option>
                      )}
                      {VIETNAMESE_BANKS.map((b) => (
                        <option key={b.bin} value={b.bin}>
                          {b.label.replace(/\s*—\s*\d+$/, '')}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="block text-xs font-semibold text-on-surface mb-1">
                      Tên viết tắt Ngân hàng *
                    </label>
                    <input
                      type="text"
                      maxLength={50}
                      value={bankShortName}
                      onChange={(e) => setBankShortName(e.target.value)}
                      placeholder="Vietcombank"
                      className={getFieldClassName(isBankShortNameDirty)}
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                  <div>
                    <label className="block text-xs font-semibold text-on-surface mb-1">
                      Số tài khoản nhận tiền *
                    </label>
                    <input
                      type="text"
                      maxLength={30}
                      value={accountNumber}
                      onChange={(e) => setAccountNumber(e.target.value)}
                      placeholder="0123456789"
                      className={getFieldClassName(isAccountNumberDirty, 'font-mono-data')}
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-semibold text-on-surface mb-1">
                      Tiền tố nội dung chuyển khoản
                    </label>
                    <input
                      type="text"
                      maxLength={20}
                      value={transferPrefix}
                      onChange={(e) => setTransferPrefix(e.target.value)}
                      placeholder="PHARMCARE"
                      className={getFieldClassName(isTransferPrefixDirty, 'font-mono-data')}
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-on-surface mb-1">
                    Tên chủ tài khoản *
                  </label>
                  <input
                    type="text"
                    maxLength={120}
                    value={accountName}
                    onChange={(e) => setAccountName(e.target.value)}
                    placeholder="NHA THUOC PHARMCARE PRO"
                    className={getFieldClassName(isAccountNameDirty, 'uppercase')}
                  />
                </div>

                <div className="rounded-lg bg-surface-low border border-border-hairline px-3 py-2 text-xs flex flex-wrap items-center justify-between gap-2">
                  <span className="text-outline">Nội dung mẫu trên POS:</span>
                  <span className="font-mono-data font-bold text-primary">
                    {transferPrefix.trim() ? `${transferPrefix.trim()} HD-123456` : 'HD-123456'}
                  </span>
                </div>
              </>
            )}
          </div>

          {/* Right: Live QR Preview */}
          <div className="lg:col-span-5 rounded-xl border border-border-hairline bg-surface-low/50 p-4 space-y-3">
            <div className="flex items-center justify-between gap-2 pb-2.5 border-b border-border-hairline">
              <div className="flex items-center gap-2">
                <QrCode className="w-4 h-4 text-primary" />
                <h4 className="font-headline text-sm font-bold text-on-surface">
                  Xem trước Mã QR Mẫu
                </h4>
              </div>
              <StatusBadge
                label={isConfigured ? 'Đã cấu hình' : 'Chưa cấu hình'}
                tone={isConfigured ? 'safe' : 'warning'}
                dot
              />
            </div>

            {dirtyFieldCount > 0 && isConfigured && (
              <div className="rounded-lg border border-amber-200 bg-amber-50/80 px-3 py-2 text-[11px] font-medium text-amber-800">
                Bản xem trước đang hiển thị theo cấu hình đã lưu gần nhất. Hãy lưu cấu hình để cập
                nhật mã QR.
              </div>
            )}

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
                <div className="w-full p-3 rounded-xl bg-surface-lowest border border-border-hairline text-xs space-y-1.5 text-left">
                  <div className="flex justify-between gap-2">
                    <span className="text-outline">Ngân hàng:</span>
                    <span className="font-semibold text-on-surface">
                      {demoQr.bankShortName} ({demoQr.bankBin})
                    </span>
                  </div>
                  <div className="flex justify-between gap-2">
                    <span className="text-outline">Số TK:</span>
                    <span className="font-mono-data font-bold text-on-surface">
                      {demoQr.accountNumber}
                    </span>
                  </div>
                  <div className="flex justify-between gap-2">
                    <span className="text-outline">Số tiền mẫu:</span>
                    <span className="font-mono-data font-bold text-primary">
                      {formatVnd(demoQr.amount)}
                    </span>
                  </div>
                  <div className="flex justify-between gap-2">
                    <span className="text-outline">Nội dung mẫu:</span>
                    <span className="font-mono-data font-bold text-on-surface">
                      {demoQr.transferContent}
                    </span>
                  </div>
                </div>
                <div className="inline-flex items-center gap-1.5 text-[11px] text-outline">
                  <ShieldCheck className="w-3.5 h-3.5 text-primary shrink-0" />
                  <span>
                    Hãy dùng app ngân hàng quét thử mã trên để kiểm tra trước khi bán hàng.
                  </span>
                </div>
              </div>
            ) : (
              <div className="py-10 text-center text-xs text-outline">
                Lưu thông tin tài khoản bên trái để xem trước mã QR mẫu.
              </div>
            )}
          </div>
        </div>
      </form>
    </div>
  );
}
