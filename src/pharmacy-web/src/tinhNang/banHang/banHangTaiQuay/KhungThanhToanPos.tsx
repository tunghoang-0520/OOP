import { Copy, QrCode } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { LoiApi } from '../../../thuVien/khachHangApi';
import { dinhDangSo, dinhDangTienVnd } from '../../../thuVien/dinhDang';
import type { useThanhToanPos } from './useThanhToanPos';

type PosState = ReturnType<typeof useThanhToanPos>;

export function KhungThanhToanPos({ state }: { state: PosState }) {
  const {
    isAdmin, inventoryRules,
    invoiceCode, discountMode, staticStrategies, selectedPolicyCode, parsedRedeemPoints, appliedPromo,
    paymentMethod, overrideNearExpiryLock, setOverrideNearExpiryLock,
    cart, setError,
    subtotal, discountAmount, finalTotal, estimatedPoints, includedVatAmount,
    inlineVietQr, loadingInlineQr, inlineQrError, copyText, checkoutMutation,
  } = state;

  const selectedPolicy = staticStrategies.find((s) => s.ma === selectedPolicyCode);
  const discountLabel =
    discountMode === 'points' && parsedRedeemPoints > 0
      ? ` (Đổi ${dinhDangSo(parsedRedeemPoints)} điểm)`
      : discountMode === 'promo' && appliedPromo && discountAmount > 0
        ? ` (${appliedPromo.maKhuyenMai})`
        : discountMode === 'policy' && selectedPolicy && selectedPolicy.ma !== 'NONE'
          ? ` (${selectedPolicy.tenHienThi})`
          : '';

  return (
    <>
      <div className="p-3.5 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1.5">
        <div className="flex justify-between text-xs text-on-surface-variant">
          <span>Tạm tính:</span>
          <span className="font-mono-data font-semibold">{dinhDangTienVnd(subtotal)}</span>
        </div>
        <div className="flex justify-between text-xs text-emerald-700">
          <span>
            Đã giảm giá{discountLabel}:
          </span>
          <span className="font-mono-data font-semibold">-{dinhDangTienVnd(discountAmount)}</span>
        </div>
        {includedVatAmount > 0 && (
          <div className="flex justify-between text-[11px] text-on-surface-variant">
            <span>Trong đó VAT (đã bao gồm):</span>
            <span className="font-mono-data">{dinhDangTienVnd(Math.round(includedVatAmount))}</span>
          </div>
        )}
        <div className="pt-1.5 border-t border-dashed border-emerald-300 flex items-baseline justify-between">
          <span className="text-xs font-bold text-on-surface uppercase">Tổng thanh toán:</span>
          <span className="font-mono-data text-[22px] font-bold text-primary">{dinhDangTienVnd(finalTotal)}</span>
        </div>
        {estimatedPoints > 0 && (
          <div className="flex justify-between text-[11px] text-primary">
            <span>Điểm tích lũy dự kiến:</span>
            <span className="font-mono-data font-semibold">+{dinhDangSo(estimatedPoints)} điểm</span>
          </div>
        )}
      </div>

      {paymentMethod === 'ChuyenKhoan' && (
        <div className="p-3.5 rounded-xl bg-sky-50/70 border border-sky-200 text-xs space-y-2.5">
          <div className="flex items-center justify-between gap-2">
            <div className="inline-flex items-center gap-1.5 font-bold text-on-surface">
              <QrCode className="w-4 h-4 text-primary" />
              <span>Mã VietQR</span>
            </div>
            <div className="inline-flex items-center gap-2">
              <span className="text-[11px] font-medium text-outline">Thanh toán chuyển khoản tự động</span>
            </div>
          </div>

          {cart.length === 0 || finalTotal <= 0 ? (
            <div className="py-3 text-center text-[11px] text-outline bg-white/70 rounded-lg border border-dashed border-sky-200">
              Thêm thuốc vào giỏ để tự động sinh mã VietQR.
            </div>
          ) : !invoiceCode.trim() ? (
            <div className="py-3 text-center text-[11px] text-error bg-white/70 rounded-lg border border-dashed border-rose-200">
              Nhập mã hóa đơn (HD-...) để tạo mã VietQR.
            </div>
          ) : loadingInlineQr ? (
            <div className="py-5 text-center text-[11px] text-outline bg-white/70 rounded-lg">
              Đang sinh mã VietQR chuẩn Napas 247...
            </div>
          ) : inlineQrError ? (
            <div className="p-2.5 rounded-lg bg-rose-50 border border-rose-200 text-error text-[11px] space-y-1.5">
              <div>{inlineQrError instanceof LoiApi || inlineQrError instanceof Error ? inlineQrError.message : 'Không thể tạo mã VietQR.'}</div>
              <div className="text-[11px] text-error/90">Vui lòng kiểm tra lại cấu hình tài khoản ngân hàng nhận chuyển khoản với quản trị viên.</div>
            </div>
          ) : inlineVietQr ? (
            <div className="flex flex-col sm:flex-row items-center gap-3 bg-white p-2.5 rounded-xl border border-sky-200">
              <div className="shrink-0 p-1.5 rounded-lg border border-border-hairline bg-white">
                <QRCodeSVG value={inlineVietQr.chuoiQr} size={140} level="M" includeMargin bgColor="#FFFFFF" fgColor="#0F172A" />
              </div>
              <div className="flex-1 min-w-0 w-full space-y-1.5 text-[11px]">
                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Ngân hàng:</span>
                  <span className="font-semibold text-on-surface truncate">{inlineVietQr.tenNganHang} ({inlineVietQr.maBinNganHang})</span>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Số TK:</span>
                  <span className="inline-flex items-center gap-1 font-mono-data font-bold text-on-surface">
                    {inlineVietQr.soTaiKhoan}
                    <button type="button" onClick={() => copyText(inlineVietQr.soTaiKhoan, 'số tài khoản')} className="text-primary hover:opacity-75 cursor-pointer" title="Sao chép số tài khoản">
                      <Copy className="w-3 h-3" />
                    </button>
                  </span>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Chủ TK:</span>
                  <span className="font-semibold text-on-surface truncate">{inlineVietQr.tenChuTaiKhoan}</span>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <span className="text-outline">Số tiền:</span>
                  <span className="font-mono-data font-bold text-primary text-xs">{dinhDangTienVnd(inlineVietQr.soTien)}</span>
                </div>
                <div className="flex items-center justify-between gap-2 pt-1 border-t border-dashed border-border-hairline">
                  <span className="text-outline shrink-0">Nội dung:</span>
                  <span className="inline-flex items-center gap-1 font-mono-data font-bold text-primary truncate">
                    {inlineVietQr.noiDungChuyenKhoan}
                    <button type="button" onClick={() => copyText(inlineVietQr.noiDungChuyenKhoan, 'nội dung chuyển khoản')} className="text-primary hover:opacity-75 shrink-0 cursor-pointer" title="Sao chép nội dung chuyển khoản">
                      <Copy className="w-3 h-3" />
                    </button>
                  </span>
                </div>
              </div>
            </div>
          ) : null}
        </div>
      )}

      {isAdmin && inventoryRules.soNgayKhoaCanHan > 0 && inventoryRules.choPhepQuanTriMoKhoaCanHan && (
        <label className="flex items-center gap-2 text-[11px] font-semibold text-error bg-rose-50 border border-rose-200 rounded-lg px-2.5 py-1.5 cursor-pointer">
          <input type="checkbox" checked={overrideNearExpiryLock} onChange={(e) => setOverrideNearExpiryLock(e.target.checked)} />
          <span>Admin: Mở khóa xuất bán lô cận hạn (&lt;= {inventoryRules.soNgayKhoaCanHan} ngày)</span>
        </label>
      )}

      <button
        type="button"
        disabled={checkoutMutation.isPending || cart.length === 0}
        onClick={() => {
          if (!invoiceCode.trim()) { setError('Mã hóa đơn không được để trống.'); return; }
          if (cart.length === 0) { setError('Giỏ hàng đang trống.'); return; }
          setError(null);
          checkoutMutation.mutate();
        }}
        className="w-full h-11 rounded-xl btn-primary-gradient text-white text-sm font-bold cursor-pointer disabled:opacity-50"
      >
        {checkoutMutation.isPending
          ? 'Đang xuất kho FEFO...'
          : paymentMethod === 'ChuyenKhoan' && finalTotal > 0
            ? 'Xác nhận đã nhận tiền & Xuất kho FEFO'
            : 'Thanh toán & Xuất kho FEFO'}
      </button>
    </>
  );
}
