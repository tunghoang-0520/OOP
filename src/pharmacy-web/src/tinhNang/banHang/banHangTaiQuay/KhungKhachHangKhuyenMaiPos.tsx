import { AlertOctagon, Search, Tag, UserPlus, X } from 'lucide-react';
import { gopLop } from '../../../thuVien/gopLop';
import { dinhDangSo, dinhDangTienVnd, type PhuongThucThanhToan } from '../../../thuVien/dinhDang';
import type { useThanhToanPos } from './useThanhToanPos';

type PosState = ReturnType<typeof useThanhToanPos>;

export function KhungKhachHangKhuyenMaiPos({ state }: { state: PosState }) {
  const {
    paymentMethod, setPaymentMethod,
    phoneInput, setPhoneInput, matchedCustomer, setMatchedCustomer, phoneLookupStatus, setPhoneLookupStatus,
    phoneLookupError, newCustomerName, setNewCustomerName, creatingCustomer,
    discountMode, setDiscountMode, staticStrategies, selectedPolicyCode, setSelectedPolicyCode,
    redeemPointsInput, setRedeemPointsInput,
    promoCodeInput, setPromoCodeInput, appliedPromo, manualPromoOverride, setManualPromoOverride, promoError, checkingPromo,
    effectivePromotionsCount,
    subtotal, effectivePointValue, effectiveMaxRedeemPercent, maxRedeemablePoints,
    clearCustomerSelection, lookupCustomerByPhone, quickCreateCustomer, clearPromoCode, applyPromoCode,
  } = state;

  return (
    <>
      {matchedCustomer?.ghiChuDiUng?.trim() && (
        <div className="p-3 rounded-xl border-2 border-rose-400 bg-error-container/80 text-on-error-container text-xs flex items-start gap-2.5 shadow-sm">
          <AlertOctagon className="w-5 h-5 shrink-0 mt-0.5 text-error" />
          <div>
            <div className="font-bold uppercase tracking-wide text-[11px] text-error">
              Cảnh báo dị ứng bệnh nhân ({matchedCustomer.hoTen})
            </div>
            <div className="mt-0.5 font-semibold">{matchedCustomer.ghiChuDiUng}</div>
            <div className="mt-1 text-[11px] opacity-90">
              Dược sĩ cần đối chiếu kỹ hoạt chất trước khi cấp phát thuốc.
            </div>
          </div>
        </div>
      )}

      <div>
        <label className="block text-xs font-semibold mb-1.5 text-on-surface">Phương thức thanh toán</label>
        <div className="grid grid-cols-2 gap-2">
          {(['TienMat', 'ChuyenKhoan'] as PhuongThucThanhToan[]).map((method) => (
            <button
              key={method}
              type="button"
              onClick={() => setPaymentMethod(method)}
              className={gopLop(
                'h-10 px-3 rounded-lg border text-sm font-semibold transition-all cursor-pointer flex items-center justify-center',
                paymentMethod === method
                  ? 'border-primary bg-primary/10 text-primary shadow-sm'
                  : 'border-input-border bg-surface-lowest text-on-surface-variant hover:bg-surface-low'
              )}
            >
              {method === 'TienMat' ? 'Tiền mặt' : 'Chuyển khoản'}
            </button>
          ))}
        </div>
      </div>

      <div className="space-y-2">
        <label className="block text-xs font-semibold text-on-surface">Số điện thoại</label>
        <div className="flex gap-1.5">
          <input
            type="tel"
            value={phoneInput}
            onChange={(e) => {
              const val = e.target.value;
              setPhoneInput(val);
              if (!val.trim()) clearCustomerSelection();
              else if (matchedCustomer && val.trim() !== (matchedCustomer.soDienThoai || '')) {
                setMatchedCustomer(null);
                setPhoneLookupStatus('idle');
              }
            }}
            onKeyDown={(e) => {
              if (e.key === 'Enter') { e.preventDefault(); lookupCustomerByPhone(); }
            }}
            onBlur={() => {
              if (phoneInput.trim() && phoneLookupStatus === 'idle') lookupCustomerByPhone();
            }}
            placeholder="Nhập số điện thoại..."
            className="flex-1 h-9 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest"
          />
          <button
            type="button"
            onClick={() => lookupCustomerByPhone()}
            disabled={phoneLookupStatus === 'searching' || !phoneInput.trim()}
            className="h-9 px-3 rounded border border-input-border bg-surface-low text-xs font-semibold hover:border-primary disabled:opacity-50 inline-flex items-center gap-1 cursor-pointer"
          >
            <Search className="w-3.5 h-3.5" />
            {phoneLookupStatus === 'searching' ? 'Đang tìm...' : 'Tìm'}
          </button>
          {(phoneInput || matchedCustomer) && (
            <button
              type="button"
              onClick={clearCustomerSelection}
              title="Xóa / Khách vãng lai"
              className="h-9 px-2.5 rounded border border-input-border bg-surface-low text-xs text-on-surface-variant hover:text-error cursor-pointer"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          )}
        </div>

        {phoneLookupError && <p className="text-[11px] text-error font-medium">{phoneLookupError}</p>}

        {matchedCustomer && (
          <div className="p-2.5 rounded-lg bg-emerald-50/70 border border-emerald-200 flex items-center justify-between gap-2 text-xs">
            <div>
              <div className="font-semibold text-on-surface">
                {matchedCustomer.hoTen}{' '}
                <span className="font-mono-data text-[11px] text-on-surface-variant">({matchedCustomer.maKhachHang})</span>
              </div>
              <div className="text-[11px] text-on-surface-variant mt-0.5">
                Điểm hiện tại: <span className="font-mono-data font-semibold text-primary">{dinhDangSo(matchedCustomer.diemTichLuy)}</span>
              </div>
            </div>
          </div>
        )}

        {phoneLookupStatus === 'not_found' && (
          <div className="p-2.5 rounded-lg bg-amber-50/70 border border-amber-200 space-y-2">
            <div className="text-[11px] font-semibold text-amber-800 flex items-center gap-1.5">
              <UserPlus className="w-3.5 h-3.5" />
              SĐT chưa có trong hệ thống — Nhập họ tên để tạo nhanh &amp; tích điểm:
            </div>
            <div className="flex gap-1.5">
              <input
                type="text"
                value={newCustomerName}
                onChange={(e) => setNewCustomerName(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter') { e.preventDefault(); quickCreateCustomer(); }
                }}
                placeholder="Họ tên khách hàng mới *"
                className="flex-1 h-8 px-2.5 rounded border border-amber-300 bg-white text-xs"
              />
              <button
                type="button"
                onClick={() => quickCreateCustomer()}
                disabled={creatingCustomer || !newCustomerName.trim()}
                className="h-8 px-3 rounded bg-primary text-white text-xs font-semibold hover:opacity-90 disabled:opacity-50 cursor-pointer"
              >
                {creatingCustomer ? 'Đang tạo...' : 'Tạo nhanh'}
              </button>
            </div>
          </div>
        )}
      </div>

      <div className="space-y-2">
        <label className="block text-xs font-semibold text-on-surface">Giảm giá</label>
        <div className="grid grid-cols-3 gap-1 p-1 rounded-lg bg-surface-container text-xs font-semibold">
          <button
            type="button"
            onClick={() => { setDiscountMode('policy'); setRedeemPointsInput(''); }}
            className={gopLop('py-1.5 px-2 rounded-md transition-colors cursor-pointer', discountMode === 'policy' ? 'bg-surface-lowest text-primary shadow-sm' : 'text-on-surface-variant hover:text-on-surface')}
          >
            Chính sách
          </button>
          <button
            type="button"
            onClick={() => { setDiscountMode('promo'); setRedeemPointsInput(''); }}
            className={gopLop('py-1.5 px-2 rounded-md transition-colors cursor-pointer', discountMode === 'promo' ? 'bg-surface-lowest text-primary shadow-sm' : 'text-on-surface-variant hover:text-on-surface')}
          >
            Mã KM
          </button>
          <button
            type="button"
            disabled={!matchedCustomer || matchedCustomer.diemTichLuy <= 0}
            onClick={() => { setDiscountMode('points'); clearPromoCode(); }}
            className={gopLop('py-1.5 px-2 rounded-md transition-colors cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed', discountMode === 'points' ? 'bg-surface-lowest text-primary shadow-sm' : 'text-on-surface-variant hover:text-on-surface')}
          >
            Đổi điểm
          </button>
        </div>

        {discountMode === 'policy' && (
          <div className="space-y-1.5">
            <select
              value={selectedPolicyCode}
              onChange={(e) => setSelectedPolicyCode(e.target.value)}
              className="w-full h-10 px-3 rounded-lg border border-input-border text-sm bg-surface-lowest cursor-pointer focus:border-primary outline-none"
            >
              {staticStrategies.length === 0 ? (
                <option value="NONE">Không giảm giá</option>
              ) : (
                staticStrategies.map((s) => (
                  <option key={s.ma} value={s.ma}>
                    {s.tenHienThi}
                  </option>
                ))
              )}
            </select>
          </div>
        )}

        {discountMode === 'promo' && (
          <div className="space-y-1.5">
            <div className="flex gap-1.5">
              <div className="relative flex-1">
                <Tag className="w-3.5 h-3.5 text-on-surface-variant absolute left-2.5 top-1/2 -translate-y-1/2" />
                <input
                  type="text"
                  value={promoCodeInput}
                  onChange={(e) => setPromoCodeInput(e.target.value.toUpperCase())}
                  onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); applyPromoCode(); } }}
                  placeholder="Nhập mã giảm giá..."
                  className="w-full h-10 pl-8 pr-2.5 rounded-lg border border-input-border text-sm font-mono-data uppercase bg-surface-lowest"
                />
              </div>
              <button
                type="button"
                onClick={applyPromoCode}
                disabled={checkingPromo || !promoCodeInput.trim()}
                className="h-10 px-3.5 rounded-lg border border-primary text-primary bg-primary/5 text-sm font-semibold hover:bg-primary/10 disabled:opacity-50 cursor-pointer"
              >
                {checkingPromo ? 'Đang kiểm tra...' : 'Áp dụng'}
              </button>
              {appliedPromo && (
                <button
                  type="button"
                  onClick={() => clearPromoCode(true)}
                  title="Xóa mã giảm giá"
                  className="h-10 px-3 rounded-lg border border-input-border bg-surface-low text-sm text-on-surface-variant hover:text-error cursor-pointer"
                >
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>

            {manualPromoOverride && effectivePromotionsCount > 0 && (
              <button type="button" onClick={() => setManualPromoOverride(false)} className="text-xs font-semibold text-primary hover:underline cursor-pointer">
                Tự động chọn mã tốt nhất
              </button>
            )}
            {promoError && <p className="text-xs text-error font-medium">{promoError}</p>}
            {appliedPromo && (
              <div className="px-3 py-2 rounded-lg bg-emerald-50/70 border border-emerald-200 text-xs text-emerald-800 flex items-center justify-between">
                <span>
                  Đang áp dụng: <strong className="font-mono-data">{appliedPromo.maKhuyenMai}</strong> — {appliedPromo.tenChuongTrinh}
                </span>
                {subtotal > 0 && subtotal < appliedPromo.donHangToiThieu && (
                  <span className="text-amber-700 font-semibold ml-2">(Chưa đạt đơn tối thiểu {dinhDangTienVnd(appliedPromo.donHangToiThieu)})</span>
                )}
              </div>
            )}
          </div>
        )}

        {discountMode === 'points' && matchedCustomer && (
          <div className="p-3 rounded-lg bg-surface-low border border-border-hairline space-y-2 text-xs">
            <div className="flex justify-between text-xs text-on-surface-variant">
              <span>Điểm khả dụng: <strong className="font-mono-data text-primary">{dinhDangSo(matchedCustomer.diemTichLuy)}</strong></span>
              <span>1 điểm = {dinhDangTienVnd(effectivePointValue)} (tối đa {effectiveMaxRedeemPercent}%)</span>
            </div>
            <div className="flex gap-1.5">
              <input
                type="number"
                min={0}
                max={maxRedeemablePoints}
                value={redeemPointsInput}
                onChange={(e) => setRedeemPointsInput(e.target.value)}
                placeholder={`Nhập số điểm (tối đa ${dinhDangSo(maxRedeemablePoints)})...`}
                className="flex-1 h-9 px-3 rounded-lg border border-input-border text-sm font-mono-data bg-surface-lowest"
              />
              <button
                type="button"
                onClick={() => setRedeemPointsInput(String(maxRedeemablePoints))}
                className="h-9 px-3 rounded-lg border border-primary text-primary bg-primary/5 text-xs font-semibold hover:bg-primary/10 cursor-pointer"
              >
                Dùng tối đa
              </button>
            </div>
          </div>
        )}
      </div>
    </>
  );
}
