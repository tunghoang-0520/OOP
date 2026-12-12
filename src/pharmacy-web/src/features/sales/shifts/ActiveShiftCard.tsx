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
import { KpiCard } from '../../../components/ui/KpiCard';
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
    <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-5 shadow-sm space-y-4">
      {loading ? (
        <div className="text-xs text-outline py-4">Đang kiểm tra trạng thái ca hiện tại...</div>
      ) : activeShift ? (
        <>
          <div className="flex flex-col md:flex-row md:items-center justify-between gap-3 pb-3 border-b border-border-hairline">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-xl bg-emerald-100 text-emerald-700 flex items-center justify-center">
                <CheckCircle2 className="w-5 h-5" />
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
              className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-amber-600 hover:bg-amber-700 text-white text-xs font-bold cursor-pointer"
            >
              <Lock className="w-4 h-4" /> Đóng ca &amp; Bàn giao
            </button>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
            <KpiCard
              title="Tiền mặt đầu ca"
              valueText={formatVnd(activeShift.openingCash)}
              subText="Quỹ đầu ca"
              icon={<Wallet className="w-4 h-4" />}
            />
            <KpiCard
              title="Thu tiền mặt"
              valueText={formatVnd(activeShift.cashSalesTotal)}
              subText={`${formatNumber(activeShift.completedInvoiceCount)} hóa đơn hoàn tất`}
              icon={<DollarSign className="w-4 h-4" />}
              tone="success"
            />
            <KpiCard
              title="Chuyển khoản VietQR"
              valueText={formatVnd(activeShift.bankTransferSalesTotal)}
              subText="Không cộng vào két mặt"
              icon={<Clock className="w-4 h-4" />}
            />
            <KpiCard
              title="Hoàn tiền đổi trả"
              valueText={formatVnd(activeShift.cashRefundTotal)}
              subText={`${formatNumber(activeShift.returnReceiptCount)} phiếu đổi trả`}
              icon={<AlertTriangle className="w-4 h-4" />}
              tone={activeShift.cashRefundTotal > 0 ? 'warning' : 'primary'}
            />
            <KpiCard
              title="Tiền mặt lý thuyết"
              valueText={formatVnd(activeShift.expectedCash)}
              subText="Đầu ca + Tiền mặt - Hoàn trả"
              icon={<CheckCircle2 className="w-4 h-4" />}
              tone="primary"
            />
          </div>

          {activeShift.openNotes && (
            <div className="text-xs text-on-surface-variant bg-surface-base rounded-lg px-3 py-2 border border-border-hairline">
              <strong>Ghi chú mở ca:</strong> {activeShift.openNotes}
            </div>
          )}
        </>
      ) : (
        <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 py-2">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-xl bg-amber-100 text-amber-700 flex items-center justify-center shrink-0">
              <AlertTriangle className="w-5 h-5" />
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
            className="inline-flex items-center gap-2 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer shrink-0"
          >
            <PlayCircle className="w-4 h-4" /> Mở ca ngay
          </button>
        </div>
      )}
    </div>
  );
}
