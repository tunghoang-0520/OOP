import type { CSSProperties } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  Clock,
  DollarSign,
  Lock,
  PlayCircle,
  Wallet,
} from 'lucide-react';
import { formatDateTime, formatNumber, formatVnd } from '../../../lib/formatters';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import type { WorkShiftDetailDto } from './shiftTypes';

interface ActiveShiftCardProps {
  loading: boolean;
  activeShift: WorkShiftDetailDto | null;
  onOpenNewShift: () => void;
  onOpenCloseShift: () => void;
}

/** Displays the currently open shift KPI summary or an empty-state call to open a new shift. */
export function ActiveShiftCard({
  loading,
  activeShift,
  onOpenNewShift,
  onOpenCloseShift,
}: ActiveShiftCardProps) {
  return (
    <div
      className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal"
      style={{ '--stagger-delay': '40ms' } as CSSProperties}
    >
      {loading ? (
        <div className="text-xs text-outline p-4">Đang kiểm tra trạng thái ca hiện tại...</div>
      ) : activeShift ? (
        <>
          <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3">
              <div className="w-9 h-9 rounded-lg bg-emerald-100 text-emerald-700 flex items-center justify-center shrink-0">
                <CheckCircle2 className="w-4 h-4" />
              </div>
              <div>
                <div className="flex items-center gap-2">
                  <span className="font-mono-data font-bold text-base text-primary">
                    {activeShift.shiftCode}
                  </span>
                  <StatusBadge label="Đang mở" tone="safe" />
                </div>
                <div className="text-xs text-on-surface-variant mt-0.5">
                  Mở bởi <strong>{activeShift.openedByUserName}</strong> lúc{' '}
                  <span className="font-mono-data">{formatDateTime(activeShift.openedAt)}</span>
                </div>
              </div>
            </div>

            <button
              type="button"
              onClick={onOpenCloseShift}
              className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-[0.98]"
            >
              <Lock className="w-4 h-4" /> Đóng ca &amp; Bàn giao
            </button>
          </div>

          <div className="p-4 space-y-3">
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
              <div
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': '60ms' } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">Tiền mặt đầu ca</div>
                  <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                    <Wallet className="w-3.5 h-3.5" />
                  </div>
                </div>
                <div className="font-mono-data text-lg font-bold text-on-surface mt-1">
                  {formatVnd(activeShift.openingCash)}
                </div>
                <div className="text-[11px] text-outline mt-0.5">Quỹ đầu ca</div>
              </div>

              <div
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': '120ms' } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">Thu tiền mặt</div>
                  <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                    <DollarSign className="w-3.5 h-3.5" />
                  </div>
                </div>
                <div className="font-mono-data text-lg font-bold text-tertiary mt-1">
                  {formatVnd(activeShift.cashSalesTotal)}
                </div>
                <div className="text-[11px] text-outline mt-0.5">
                  {formatNumber(activeShift.completedInvoiceCount)} hóa đơn hoàn tất
                </div>
              </div>

              <div
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': '180ms' } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">Chuyển khoản VietQR</div>
                  <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                    <Clock className="w-3.5 h-3.5" />
                  </div>
                </div>
                <div className="font-mono-data text-lg font-bold text-on-surface mt-1">
                  {formatVnd(activeShift.bankTransferSalesTotal)}
                </div>
                <div className="text-[11px] text-outline mt-0.5">Không cộng vào két mặt</div>
              </div>

              <div
                className={`group card-elevated p-3.5 hover:-translate-y-0.5 hover:shadow-md animate-intro-reveal ${
                  activeShift.cashRefundTotal > 0 ? 'hover:border-amber-400/60' : 'hover:border-primary/40'
                }`}
                style={{ '--stagger-delay': '240ms' } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">Hoàn tiền trả hàng</div>
                  <div
                    className={`w-7 h-7 rounded-lg flex items-center justify-center transition-transform duration-200 group-hover:scale-110 ${
                      activeShift.cashRefundTotal > 0
                        ? 'bg-amber-500/10 text-amber-700'
                        : 'bg-primary/10 text-primary'
                    }`}
                  >
                    <AlertTriangle className="w-3.5 h-3.5" />
                  </div>
                </div>
                <div className="font-mono-data text-lg font-bold text-on-surface mt-1">
                  {formatVnd(activeShift.cashRefundTotal)}
                </div>
                <div className="text-[11px] text-outline mt-0.5">
                  {formatNumber(activeShift.returnReceiptCount)} phiếu trả hàng
                </div>
              </div>

              <div
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': '300ms' } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">Tiền mặt lý thuyết</div>
                  <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                    <CheckCircle2 className="w-3.5 h-3.5" />
                  </div>
                </div>
                <div className="font-mono-data text-lg font-bold text-primary mt-1">
                  {formatVnd(activeShift.expectedCash)}
                </div>
                <div className="text-[11px] text-outline mt-0.5">Đầu ca + Tiền mặt - Hoàn trả</div>
              </div>
            </div>

            {activeShift.openNotes && (
              <div className="text-xs text-on-surface-variant bg-surface-low rounded-lg px-3 py-2 border border-border-hairline">
                <strong>Ghi chú mở ca:</strong> {activeShift.openNotes}
              </div>
            )}
          </div>
        </>
      ) : (
        <div className="p-4 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-lg bg-amber-100 text-amber-700 flex items-center justify-center shrink-0">
              <AlertTriangle className="w-4 h-4" />
            </div>
            <div>
              <h3 className="text-sm font-bold text-on-surface">
                Hiện chưa có ca làm việc nào đang mở
              </h3>
              <p className="text-xs text-on-surface-variant">
                Nhân viên cần mở ca thu ngân trước khi thực hiện thanh toán hóa đơn tại quầy POS.
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onOpenNewShift}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] shrink-0"
          >
            <PlayCircle className="w-4 h-4" /> Mở ca ngay
          </button>
        </div>
      )}
    </div>
  );
}
