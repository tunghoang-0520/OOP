import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { HopThoaiHoaDonPos } from './banHangTaiQuay/HopThoaiHoaDonPos';
import { KhungTimThuocPos } from './banHangTaiQuay/KhungTimThuocPos';
import { BangGioHangPos } from './banHangTaiQuay/BangGioHangPos';
import { KhungKhachHangKhuyenMaiPos } from './banHangTaiQuay/KhungKhachHangKhuyenMaiPos';
import { KhungThanhToanPos } from './banHangTaiQuay/KhungThanhToanPos';
import { useThanhToanPos } from './banHangTaiQuay/useThanhToanPos';

export function TrangBanHangTaiQuay() {
  const state = useThanhToanPos();
  const {
    cashierName,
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
        <KhungTimThuocPos
          drugSearch={drugSearch}
          onDrugSearchChange={setDrugSearch}
          filteredDrugs={filteredDrugs}
          unitConversionsByDrug={unitConversionsByDrug}
          onAddDrug={addDrugToCart}
        />
        <div className="lg:col-span-5 space-y-4">
          <BangGioHangPos
            cart={cart}
            setCart={setCart}
            onClearManualPromo={() => setManualPromoOverride(false)}
            unitConversionsByDrug={unitConversionsByDrug}
            drugMap={drugMap}
          />
          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 lg:sticky lg:top-20">
            <BieuNguLoiBieuMau thongBao={error} />
            <KhungKhachHangKhuyenMaiPos state={state} />
            <KhungThanhToanPos state={state} />
          </div>
        </div>
      </div>

      <HopThoaiHoaDonPos
        completedReceipt={completedReceipt}
        onClose={() => setCompletedReceipt(null)}
        pharmacyProfile={pharmacyProfile}
        salesRules={salesRules}
        drugMap={drugMap}
        tenThuNgan={cashierName}
      />
    </div>
  );
}
