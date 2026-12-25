import { Printer } from 'lucide-react';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import {
  MauInHoaDonNhaThuoc,
  inHoaDonNhaThuoc,
  type DuLieuHoaDonInDuoc,
} from '../MauInHoaDonNhaThuoc';
import type { HoSoNhaThuocDto } from '../../heThong/useHoSoNhaThuoc';
import type { TrangThaiHoaDonHoanTat, ThuocPosDto, QuyTacGiaThueBanHangDto } from './kieuPos';

interface PosReceiptModalProps {
  completedReceipt: TrangThaiHoaDonHoanTat | null;
  onClose: () => void;
  pharmacyProfile: HoSoNhaThuocDto;
  salesRules: QuyTacGiaThueBanHangDto | undefined;
  drugMap: Map<number, ThuocPosDto>;
  tenThuNgan?: string;
}

const POS_RECEIPT_ELEMENT_ID = 'pos-pharmacy-receipt';

export function HopThoaiHoaDonPos({
  completedReceipt,
  onClose,
  pharmacyProfile,
  salesRules,
  drugMap,
  tenThuNgan,
}: PosReceiptModalProps) {
  return (
    <HopThoai
      dangMo={Boolean(completedReceipt)}
      khiDong={onClose}
      tieuDe="Hóa đơn Thanh toán Thành công"
      phuDe="Đã hoàn tất xuất kho FEFO"
      lopChieuRongToiDa="max-w-lg"
     noiDung={<>
      {completedReceipt && (() => {
        const inv = completedReceipt.result.hoaDon;
        const invSubtotal = inv.tamTinh || 0;
        const ratio = invSubtotal > 0 ? inv.tongThanhToan / invSubtotal : 1;
        const drugVat = salesRules?.thueVatThuocPhanTram ?? 5;
        const vatSum = inv.chiTiet.reduce((s, it) => {
          const linePayable = it.soLuong * it.donGiaBanLichSu * ratio;
          return s + (linePayable * drugVat) / (100 + drugVat);
        }, 0);

        const receiptPayload: DuLieuHoaDonInDuoc = {
          maHoaDon: inv.maHoaDon,
          ngayLap: inv.ngayLap,
          tenNhaThuoc: pharmacyProfile.tenNhaThuoc,
          diaChiNhaThuoc: pharmacyProfile.diaChiNhaThuoc,
          duongDayNongNhaThuoc: pharmacyProfile.duongDayNongNhaThuoc,
          maSoThueNhaThuoc: pharmacyProfile.maSoThueNhaThuoc,
          soChungNhanGpp: pharmacyProfile.soChungNhanGpp,
          tenDuocSiPhuTrach: pharmacyProfile.tenDuocSiPhuTrach,
          tenKhachHang: completedReceipt.customerName,
          soDienThoaiKhachHang: completedReceipt.customerPhone,
          tenThuNgan,
          phuongThucThanhToan: inv.phuongThucThanhToan,
          tamTinh: inv.tamTinh,
          soTienGiam: inv.soTienGiam,
          tienThueVat: vatSum,
          tongThanhToan: inv.tongThanhToan,
          danhSachMatHang: inv.chiTiet.map((it) => {
            const drug = drugMap.get(it.idThuoc);
            return {
              tenThuoc: drug?.tenThuoc || `Thuốc #${it.idThuoc}`,
              thongTinLo: `Lô #${it.idLoThuoc}`,
              donViTinh: drug?.donViTinh || '—',
              soLuong: it.soLuong,
              donGia: it.donGiaBanLichSu,
              thanhTien: it.soLuong * it.donGiaBanLichSu,
            };
          }),
        };

        return (
          <div className="space-y-4">
            <MauInHoaDonNhaThuoc duLieu={receiptPayload} maPhanTu={POS_RECEIPT_ELEMENT_ID} />

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() =>
                  inHoaDonNhaThuoc(POS_RECEIPT_ELEMENT_ID, `Hóa đơn ${inv.maHoaDon}`)
                }
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <Printer className="w-4 h-4" /> In hóa đơn
              </button>
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        );
      })()}
    </>} />
  );
}
