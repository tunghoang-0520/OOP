import { formatNumber, formatVnd } from '../../../lib/formatters';
import type { usePosCheckout } from './usePosCheckout';

type PosState = ReturnType<typeof usePosCheckout>;

export function PosPaymentPanel({ state }: { state: PosState }) {
  const {
    isAdmin, inventoryRules,
    invoiceCode, paymentMethod,
    discountMode, staticStrategies, selectedPolicyCode, parsedRedeemPoints,
    overrideNearExpiryLock, setOverrideNearExpiryLock,
    cart, setError, hasOpenShift,
    subtotal, discountAmount, finalTotal, estimatedPoints, includedVatAmount,
    checkoutMutation,
  } = state;

  const selectedPolicy = staticStrategies.find((s) => s.code === selectedPolicyCode);
  const discountLabel =
    discountMode === 'points' && parsedRedeemPoints > 0
      ? ` (Đổi ${formatNumber(parsedRedeemPoints)} điểm)`
      : discountMode === 'policy' && selectedPolicy && selectedPolicy.code !== 'NONE'
        ? ` (${selectedPolicy.displayName})`
        : '';

  return (
    <>
      <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1.5">
        <div className="flex justify-between text-xs text-on-surface-variant">
          <span>Tạm tính:</span>
          <span className="font-mono-data font-semibold">{formatVnd(subtotal)}</span>
        </div>
        <div className="flex justify-between text-xs text-emerald-700">
          <span>
            Đã giảm giá{discountLabel}:
          </span>
          <span className="font-mono-data font-semibold">-{formatVnd(discountAmount)}</span>
        </div>
        {includedVatAmount > 0 && (
          <div className="flex justify-between text-[11px] text-on-surface-variant">
            <span>Trong đó VAT (đã bao gồm):</span>
            <span className="font-mono-data">{formatVnd(Math.round(includedVatAmount))}</span>
          </div>
        )}
        <div className="pt-1.5 border-t border-dashed border-emerald-300 flex items-baseline justify-between">
          <span className="text-xs font-bold text-on-surface uppercase">Tổng thanh toán:</span>
          <span className="font-mono-data text-[22px] font-bold text-primary">{formatVnd(finalTotal)}</span>
        </div>
        {estimatedPoints > 0 && (
          <div className="flex justify-between text-[11px] text-primary">
            <span>Điểm tích lũy dự kiến (BR10):</span>
            <span className="font-mono-data font-semibold">+{formatNumber(estimatedPoints)} điểm</span>
          </div>
        )}
      </div>

      {isAdmin && inventoryRules.nearExpiryLockDays > 0 && inventoryRules.allowAdminOverrideNearExpiryLock && (
        <label className="flex items-center gap-2 text-[11px] font-semibold text-error bg-rose-50 border border-rose-200 rounded-lg px-2.5 py-1.5 cursor-pointer">
          <input type="checkbox" checked={overrideNearExpiryLock} onChange={(e) => setOverrideNearExpiryLock(e.target.checked)} />
          <span>Admin: Mở khóa xuất bán lô cận hạn (&lt;= {inventoryRules.nearExpiryLockDays} ngày)</span>
        </label>
      )}

      <button
        type="button"
        disabled={checkoutMutation.isPending || cart.length === 0 || !hasOpenShift}
        onClick={() => {
          if (!hasOpenShift) { setError('Chưa có ca làm việc nào đang mở. Vui lòng mở ca trước khi thanh toán.'); return; }
          if (!invoiceCode.trim()) { setError('Mã hóa đơn không được để trống.'); return; }
          if (cart.length === 0) { setError('Giỏ hàng đang trống.'); return; }
          setError(null);
          checkoutMutation.mutate();
        }}
        className="w-full h-11 rounded-xl btn-primary-gradient text-white text-sm font-bold cursor-pointer disabled:opacity-50"
      >
        {!hasOpenShift
          ? 'Vui lòng mở ca trước khi thanh toán'
          : checkoutMutation.isPending
            ? 'Đang xuất kho FEFO...'
            : paymentMethod === 'BankTransfer' && finalTotal > 0
              ? 'Xác nhận đã nhận tiền & Xuất kho FEFO'
              : 'Thanh toán & Xuất kho FEFO'}
      </button>
    </>
  );
}
