import { formatDateTime, formatVnd } from '../../../lib/formatters';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { Modal } from '../../../components/ui/Modal';
import { getCashVarianceBannerClass, type WorkShiftDetailDto } from './shiftTypes';

interface CloseShiftModalProps {
  open: boolean;
  activeShift: WorkShiftDetailDto | null;
  actualCashInput: string;
  closeNotesInput: string;
  closeError: string | null;
  previewVariance: number | null;
  isSubmitting: boolean;
  onClose: () => void;
  onActualCashChange: (value: string) => void;
  onCloseNotesChange: (value: string) => void;
  onSubmit: () => void;
}

/** Modal for counting actual drawer cash and closing/handing over the active shift. */
export function CloseShiftModal({
  open,
  activeShift,
  actualCashInput,
  closeNotesInput,
  closeError,
  previewVariance,
  isSubmitting,
  onClose,
  onActualCashChange,
  onCloseNotesChange,
  onSubmit,
}: CloseShiftModalProps) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title={`Đóng & Giao ca ${activeShift?.shiftCode ?? ''}`}
      maxWidthClass="max-w-md"
    >
      {activeShift && (
        <div className="space-y-4">
          {closeError && <FormErrorBanner message={closeError} />}
          <div className="p-3 rounded-xl bg-surface-base border border-border-hairline space-y-1.5 text-xs">
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Tiền đầu ca:</span>
              <span className="font-mono-data font-semibold">
                {formatVnd(activeShift.openingCash)}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-on-surface-variant">
                + Thu tiền mặt ({activeShift.completedInvoiceCount} HĐ):
              </span>
              <span className="font-mono-data font-semibold text-emerald-700">
                +{formatVnd(activeShift.cashSalesTotal)}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-on-surface-variant">
                - Hoàn tiền trả hàng ({activeShift.returnReceiptCount} phiếu):
              </span>
              <span className="font-mono-data font-semibold text-rose-700">
                -{formatVnd(activeShift.cashRefundTotal)}
              </span>
            </div>
            <div className="flex justify-between pt-1.5 border-t border-border-hairline font-bold text-sm">
              <span>Tiền mặt lý thuyết trong két:</span>
              <span className="font-mono-data text-primary">
                {formatVnd(activeShift.expectedCash)}
              </span>
            </div>
            <div className="flex justify-between text-[11px] text-outline pt-1">
              <span>Doanh thu chuyển khoản (không tính két mặt):</span>
              <span className="font-mono-data">
                {formatVnd(activeShift.bankTransferSalesTotal)}
              </span>
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold mb-1">
              Tiền mặt thực kiểm cuối ca (VNĐ) *
            </label>
            <input
              type="number"
              min={0}
              step={1000}
              value={actualCashInput}
              onFocus={(e) => e.target.select()}
              onChange={(e) => onActualCashChange(e.target.value.replace(/^0+(?=\d)/, ''))}
              className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
              placeholder="Nhập số tiền mặt kiểm đếm thực tế..."
            />
          </div>

          {previewVariance !== null && (
            <div
              className={`p-2.5 rounded-lg text-xs font-semibold flex justify-between ${getCashVarianceBannerClass(previewVariance)}`}
            >
              <span>Chênh lệch (Thực kiểm - Lý thuyết):</span>
              <span className="font-mono-data">
                {previewVariance > 0 ? '+' : ''}
                {formatVnd(previewVariance)}
              </span>
            </div>
          )}

          <div>
            <label className="block text-xs font-semibold mb-1">
              Ghi chú giao ca / giải trình chênh lệch
            </label>
            <textarea
              rows={3}
              value={closeNotesInput}
              onChange={(e) => onCloseNotesChange(e.target.value)}
              className="w-full p-2.5 rounded-lg border border-input-border text-xs"
              placeholder="Ghi chú bàn giao ca..."
            />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={isSubmitting}
              onClick={onSubmit}
              className="px-4 py-2 rounded-lg bg-amber-600 hover:bg-amber-700 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
            >
              {isSubmitting ? 'Đang đóng ca...' : 'Xác nhận đóng & giao ca'}
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}

interface ShiftDetailModalProps {
  shift: WorkShiftDetailDto | null;
  onClose: () => void;
}

/** Read-only modal displaying full opening, sales, refund, and reconciliation details for a shift. */
export function ShiftDetailModal({ shift, onClose }: ShiftDetailModalProps) {
  return (
    <Modal
      open={shift !== null}
      onClose={onClose}
      title={`Chi tiết Ca ${shift?.shiftCode ?? ''}`}
      maxWidthClass="max-w-md"
    >
      {shift && (
        <div className="space-y-3 text-xs">
          <div className="grid grid-cols-2 gap-2 p-3 rounded-xl bg-surface-base border border-border-hairline">
            <div>
              <span className="text-outline block">Người mở ca</span>
              <strong>{shift.openedByUserName}</strong>
              <div className="font-mono-data text-[11px] text-outline">
                {formatDateTime(shift.openedAt)}
              </div>
            </div>
            <div>
              <span className="text-outline block">Người đóng ca</span>
              <strong>{shift.closedByUserName ?? 'Chưa đóng'}</strong>
              {shift.closedAt && (
                <div className="font-mono-data text-[11px] text-outline">
                  {formatDateTime(shift.closedAt)}
                </div>
              )}
            </div>
          </div>

          <div className="p-3 rounded-xl border border-border-hairline space-y-1.5">
            <div className="flex justify-between">
              <span>Tiền đầu ca:</span>
              <span className="font-mono-data font-semibold">{formatVnd(shift.openingCash)}</span>
            </div>
            <div className="flex justify-between">
              <span>Hóa đơn hoàn tất / đã hủy:</span>
              <span className="font-mono-data">
                {shift.completedInvoiceCount} / {shift.cancelledInvoiceCount}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Doanh thu tiền mặt:</span>
              <span className="font-mono-data text-emerald-700 font-semibold">
                {formatVnd(shift.cashSalesTotal)}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Doanh thu chuyển khoản:</span>
              <span className="font-mono-data">{formatVnd(shift.bankTransferSalesTotal)}</span>
            </div>
            <div className="flex justify-between">
              <span>Hoàn tiền trả hàng ({shift.returnReceiptCount} phiếu):</span>
              <span className="font-mono-data text-rose-700">
                {formatVnd(shift.cashRefundTotal)}
              </span>
            </div>
            <div className="flex justify-between pt-1.5 border-t border-border-hairline font-bold">
              <span>Tiền mặt lý thuyết:</span>
              <span className="font-mono-data text-primary">{formatVnd(shift.expectedCash)}</span>
            </div>
            {shift.actualClosingCash !== null && (
              <>
                <div className="flex justify-between font-bold">
                  <span>Tiền thực kiểm:</span>
                  <span className="font-mono-data">{formatVnd(shift.actualClosingCash)}</span>
                </div>
                <div className="flex justify-between font-bold">
                  <span>Chênh lệch:</span>
                  <span className="font-mono-data">
                    {(shift.cashVariance ?? 0) > 0 ? '+' : ''}
                    {formatVnd(shift.cashVariance ?? 0)}
                  </span>
                </div>
              </>
            )}
          </div>

          {shift.openNotes && (
            <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
              <strong>Ghi chú mở ca:</strong> {shift.openNotes}
            </div>
          )}
          {shift.closeNotes && (
            <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
              <strong>Ghi chú đóng ca:</strong> {shift.closeNotes}
            </div>
          )}
        </div>
      )}
    </Modal>
  );
}
