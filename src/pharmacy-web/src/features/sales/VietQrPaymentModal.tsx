import { useQuery } from '@tanstack/react-query';
import { CheckCircle2, Copy, QrCode, Settings, ShieldCheck } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { apiPost, ApiError } from '../../lib/apiClient';
import { formatVnd } from '../../lib/formatters';

export interface VietQrPayloadDto {
  qrPayload: string;
  bankBin: string;
  bankShortName: string;
  accountNumber: string;
  accountName: string;
  amount: number;
  invoiceCode: string;
  transferContent: string;
}

interface VietQrPaymentModalProps {
  open: boolean;
  onClose: () => void;
  invoiceCode: string;
  amount: number;
  isAdmin: boolean;
  isSubmitting: boolean;
  submitError: string | null;
  onConfirmPaid: () => void;
}

export function VietQrPaymentModal({
  open,
  onClose,
  invoiceCode,
  amount,
  isAdmin,
  isSubmitting,
  submitError,
  onConfirmPaid,
}: VietQrPaymentModalProps) {
  const navigate = useNavigate();

  const { data, isLoading, error } = useQuery({
    queryKey: ['vietqr-generate', invoiceCode.trim(), Math.round(amount)],
    queryFn: () =>
      apiPost<VietQrPayloadDto>('/api/vietqr/generate', {
        invoiceCode: invoiceCode.trim(),
        amount: Math.round(amount),
      }),
    enabled: open && Boolean(invoiceCode.trim()) && amount > 0,
    retry: false,
  });

  const handleCopy = async (value: string, label: string) => {
    try {
      await navigator.clipboard.writeText(value);
      toast.success(`Đã sao chép ${label}.`);
    } catch {
      toast.error('Không thể sao chép vào clipboard.');
    }
  };

  const generateErrorMessage =
    error instanceof ApiError || error instanceof Error ? error.message : null;

  return (
    <Modal
      open={open}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
      title="Thanh toán Chuyển khoản động (VietQR)"
      subtitle={`Hóa đơn ${invoiceCode.trim()} • Quét mã bằng ứng dụng ngân hàng để điền đúng số tiền & nội dung`}
      maxWidthClass="max-w-xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={submitError} />

        {isLoading && (
          <div className="py-12 text-center text-xs text-outline">
            Đang tạo mã VietQR chuẩn EMVCo Napas 247...
          </div>
        )}

        {generateErrorMessage && (
          <div className="space-y-3">
            <FormErrorBanner message={generateErrorMessage} />
            {isAdmin && (
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => {
                    onClose();
                    navigate('/system-settings?category=VIETQR');
                  }}
                  className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold cursor-pointer"
                >
                  <Settings className="w-3.5 h-3.5" /> Đi tới Cài đặt VietQR
                </button>
              </div>
            )}
          </div>
        )}

        {data && (
          <div className="grid grid-cols-1 sm:grid-cols-12 gap-4 items-center">
            {/* QR Code Box */}
            <div className="sm:col-span-5 flex flex-col items-center justify-center p-4 rounded-xl bg-white border border-border-hairline shadow-clinical">
              <div className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-emerald-50 text-primary text-[10px] font-bold mb-2">
                <QrCode className="w-3 h-3" /> VietQR • Napas 247
              </div>
              <QRCodeSVG
                value={data.qrPayload}
                size={200}
                level="M"
                includeMargin
                bgColor="#FFFFFF"
                fgColor="#0F172A"
              />
              <div className="mt-1.5 inline-flex items-center gap-1 text-[10px] text-outline">
                <ShieldCheck className="w-3 h-3 text-primary" /> Tạo cục bộ 100% offline
              </div>
            </div>

            {/* Transfer Details */}
            <div className="sm:col-span-7 space-y-2.5 text-xs">
              <div className="p-3 rounded-xl bg-emerald-50/70 border border-emerald-200">
                <div className="text-[11px] text-on-surface-variant">Số tiền cần thanh toán</div>
                <div className="font-mono-data text-2xl font-bold text-primary mt-0.5">
                  {formatVnd(data.amount)}
                </div>
              </div>

              <div className="p-3 rounded-xl bg-surface-low border border-border-hairline space-y-2">
                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Ngân hàng:</span>
                  <span className="font-semibold text-on-surface text-right">
                    {data.bankShortName} <span className="font-mono-data text-[11px] text-outline">({data.bankBin})</span>
                  </span>
                </div>

                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Số tài khoản:</span>
                  <div className="inline-flex items-center gap-1.5">
                    <span className="font-mono-data font-bold text-on-surface">{data.accountNumber}</span>
                    <button
                      type="button"
                      onClick={() => handleCopy(data.accountNumber, 'số tài khoản')}
                      className="p-1 rounded hover:bg-surface-lowest text-primary cursor-pointer"
                      title="Sao chép số tài khoản"
                    >
                      <Copy className="w-3.5 h-3.5" />
                    </button>
                  </div>
                </div>

                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Chủ tài khoản:</span>
                  <span className="font-semibold text-on-surface text-right">{data.accountName}</span>
                </div>

                <div className="pt-1.5 border-t border-dashed border-border-hairline flex items-center justify-between gap-2">
                  <span className="text-outline shrink-0">Nội dung CK:</span>
                  <div className="inline-flex items-center gap-1.5 min-w-0">
                    <span className="font-mono-data font-bold text-primary truncate">{data.transferContent}</span>
                    <button
                      type="button"
                      onClick={() => handleCopy(data.transferContent, 'nội dung chuyển khoản')}
                      className="p-1 rounded hover:bg-surface-lowest text-primary shrink-0 cursor-pointer"
                      title="Sao chép nội dung chuyển khoản"
                    >
                      <Copy className="w-3.5 h-3.5" />
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}

        <div className="pt-2 border-t border-surface-container flex items-center justify-end gap-2">
          <button
            type="button"
            disabled={isSubmitting}
            onClick={onClose}
            className="h-10 px-4 rounded-xl border border-input-border text-xs font-semibold text-on-surface hover:bg-surface-low cursor-pointer disabled:opacity-50"
          >
            Quay lại
          </button>
          <button
            type="button"
            disabled={isSubmitting || isLoading || !data}
            onClick={onConfirmPaid}
            className="inline-flex items-center gap-1.5 h-10 px-5 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer disabled:opacity-50"
          >
            <CheckCircle2 className="w-4 h-4" />
            {isSubmitting ? 'Đang xuất kho FEFO...' : 'Xác nhận đã nhận tiền & Xuất kho FEFO'}
          </button>
        </div>
      </div>
    </Modal>
  );
}
