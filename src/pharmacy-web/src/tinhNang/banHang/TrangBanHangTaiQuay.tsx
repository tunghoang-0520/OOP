import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { PosReceiptModal } from './banHangTaiQuay/HopThoaiHoaDonPos';
import { PosDrugSearchPanel } from './banHangTaiQuay/KhungTimThuocPos';
import { PosCartPanel } from './banHangTaiQuay/BangGioHangPos';
import { PosCustomerPromoPanel } from './banHangTaiQuay/KhungKhachHangKhuyenMaiPos';
import { PosPaymentPanel } from './banHangTaiQuay/KhungThanhToanPos';
import { usePosCheckout } from './banHangTaiQuay/useThanhToanPos';

export function TrangBanHangTaiQuay() {
  const state = usePosCheckout();
  const {
    pharmacyProfile,
    drugSearch,
    setDrugSearch,
    setManualPromoOverride,
    cart,
    setCart,
    error,
    completedReceipt,
    setCompletedReceipt,
    unitConversionsByDrug,
    salesRules,
    drugMap,
    filteredDrugs,
    addDrugToCart,
  } = state;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Bán thuốc</h2>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        <PosDrugSearchPanel
          drugSearch={drugSearch}
          onDrugSearchChange={setDrugSearch}
          filteredDrugs={filteredDrugs}
          unitConversionsByDrug={unitConversionsByDrug}
          onAddDrug={addDrugToCart}
        />
        <div className="lg:col-span-5 space-y-4">
          <PosCartPanel
            cart={cart}
            setCart={setCart}
            onClearManualPromo={() => setManualPromoOverride(false)}
            unitConversionsByDrug={unitConversionsByDrug}
            drugMap={drugMap}
          />
          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 lg:sticky lg:top-20">
            <BieuNguLoiBieuMau thongBao={error} />
            <PosCustomerPromoPanel state={state} />
            <PosPaymentPanel state={state} />
          </div>
        </div>
      </div>

      <PosReceiptModal
        completedReceipt={completedReceipt}
        onClose={() => setCompletedReceipt(null)}
        pharmacyProfile={pharmacyProfile}
        salesRules={salesRules}
        drugMap={drugMap}
      />
    </div>
  );
}
