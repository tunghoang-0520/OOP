import { Printer } from 'lucide-react';
import {
  dinhDangNgayGio,
  dinhDangSo,
  dinhDangTienVnd,
  dichTrangThaiChungTu,
  dichPhuongThucThanhToan,
} from '../../../thuVien/dinhDang';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import { NhanTrangThai } from '../../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import type { HoSoNhaThuocDto } from '../../heThong/useHoSoNhaThuoc';
import {
  MauInHoaDonNhaThuoc,
  inHoaDonNhaThuoc,
  type DuLieuHoaDonInDuoc,
} from '../MauInHoaDonNhaThuoc';
import type {
  ChiTietQuanLyHoaDonDto,
  TomTatQuanLyHoaDonDto,
} from './kieuHoaDon';

const MA_PHAN_TU_IN_LAI_HOA_DON = 'invoice-reprint-receipt';

interface ThuocTinhHopThoaiHoaDon {
  idHoaDonChiTiet: number | null;
  khiDongChiTiet: () => void;
  idHoaDonIn: number | null;
  khiDongIn: () => void;
  khiChuyenSangIn: (id: number) => void;
  chiTietHoaDon: ChiTietQuanLyHoaDonDto | undefined;
  dangTaiChiTiet: boolean;
  hoSoNhaThuoc: HoSoNhaThuocDto;
  hoaDonCanHuy: TomTatQuanLyHoaDonDto | null;
  lyDoHuy: string;
  loiHuy: string | null;
  dangHuy: boolean;
  khiThayDoiLyDoHuy: (giaTri: string) => void;
  khiDongHuy: () => void;
  khiXacNhanHuy: () => void;
}

export function HopThoaiHoaDon({
  idHoaDonChiTiet,
  khiDongChiTiet,
  idHoaDonIn,
  khiDongIn,
  khiChuyenSangIn,
  chiTietHoaDon,
  dangTaiChiTiet,
  hoSoNhaThuoc,
  hoaDonCanHuy,
  lyDoHuy,
  loiHuy,
  dangHuy,
  khiThayDoiLyDoHuy,
  khiDongHuy,
  khiXacNhanHuy,
}: ThuocTinhHopThoaiHoaDon) {
  return (
    <>
      <HopThoai
        dangMo={idHoaDonChiTiet !== null}
        khiDong={khiDongChiTiet}
        tieuDe={`Chi tiết Hóa đơn ${chiTietHoaDon?.tieuDe.maHoaDon ?? ''}`}
        lopChieuRongToiDa="max-w-3xl"
        noiDung={
          dangTaiChiTiet || !chiTietHoaDon ? (
            <div className="py-6 text-xs text-outline">Đang tải chi tiết hóa đơn...</div>
          ) : (
            <div className="space-y-4 text-xs">
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 p-3 rounded-xl bg-surface-base border border-border-hairline">
                <div>
                  <span className="text-outline block">Khách hàng</span>
                  <strong className="text-on-surface">{chiTietHoaDon.tieuDe.tenKhachHang}</strong>
                  {chiTietHoaDon.tieuDe.soDienThoaiKhachHang && (
                    <div className="font-mono-data text-outline">
                      {chiTietHoaDon.tieuDe.soDienThoaiKhachHang}
                    </div>
                  )}
                </div>
                <div>
                  <span className="text-outline block">Người bán &amp; Thời gian</span>
                  <strong className="text-on-surface">
                    {chiTietHoaDon.tieuDe.tenNguoiLap}
                  </strong>
                  <div className="font-mono-data text-outline">
                    {dinhDangNgayGio(chiTietHoaDon.tieuDe.ngayLap)}
                  </div>
                </div>
                <div>
                  <span className="text-outline block">Thanh toán &amp; Trạng thái</span>
                  <div className="flex items-center gap-2 mt-0.5">
                    <span className="font-semibold">
                      {dichPhuongThucThanhToan(chiTietHoaDon.tieuDe.phuongThucThanhToan)}
                    </span>
                    <NhanTrangThai
                      nhan={dichTrangThaiChungTu(chiTietHoaDon.tieuDe.trangThai)}
                      sacThai={
                        chiTietHoaDon.tieuDe.trangThai === 'HoanTat'
                          ? 'safe'
                          : chiTietHoaDon.tieuDe.trangThai === 'DaHuy'
                            ? 'danger'
                            : 'mint'
                      }
                    />
                  </div>
                </div>
              </div>

              {chiTietHoaDon.tieuDe.trangThai === 'DaHuy' && (
                <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-900 space-y-1">
                  <div>
                    <strong>Hóa đơn đã bị hủy</strong> bởi{' '}
                    {chiTietHoaDon.tieuDe.tenNguoiHuy ?? 'Admin'} lúc{' '}
                    <span className="font-mono-data">
                      {chiTietHoaDon.tieuDe.thoiDiemHuy
                        ? dinhDangNgayGio(chiTietHoaDon.tieuDe.thoiDiemHuy)
                        : '—'}
                    </span>
                  </div>
                  <div>
                    <strong>Lý do hủy:</strong> {chiTietHoaDon.tieuDe.lyDoHuy ?? '—'}
                  </div>
                </div>
              )}

              <div className="overflow-x-auto border border-border-hairline rounded-xl">
                <table className="w-full text-left border-collapse">
                  <thead>
                    <tr className="bg-surface-low border-b border-border-hairline text-[11px] text-on-surface-variant">
                      <th className="py-2 px-3">Mã / Tên thuốc</th>
                      <th className="py-2 px-3">ĐVT</th>
                      <th className="py-2 px-3 text-right">Lô (#Id)</th>
                      <th className="py-2 px-3 text-right">SL</th>
                      <th className="py-2 px-3 text-right">Đơn giá</th>
                      <th className="py-2 px-3 text-right">Thành tiền</th>
                    </tr>
                  </thead>
                  <tbody>
                    {chiTietHoaDon.chiTiet.map((dong, chiSo) => (
                      <tr
                        key={`${dong.idThuoc}-${dong.idLoThuoc}-${chiSo}`}
                        className="border-b border-border-hairline last:border-0"
                      >
                        <td className="py-2 px-3">
                          <div className="font-semibold text-on-surface">{dong.tenThuoc}</div>
                          <div className="font-mono-data text-[11px] text-outline">
                            {dong.maThuoc}
                          </div>
                        </td>
                        <td className="py-2 px-3">{dong.donViTinh}</td>
                        <td className="py-2 px-3 text-right font-mono-data">#{dong.idLoThuoc}</td>
                        <td className="py-2 px-3 text-right font-mono-data font-semibold">
                          {dinhDangSo(dong.soLuong)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data">
                          {dinhDangTienVnd(dong.donGiaBanLichSu)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">
                          {dinhDangTienVnd(dong.thanhTien)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="p-3 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1">
                <div className="flex justify-between">
                  <span>Tạm tính:</span>
                  <span className="font-mono-data font-semibold">
                    {dinhDangTienVnd(chiTietHoaDon.tieuDe.tamTinh)}
                  </span>
                </div>
                <div className="flex justify-between">
                  <span>Chiết khấu / Giảm giá ({chiTietHoaDon.tieuDe.maChienLuocGiamGia}):</span>
                  <span className="font-mono-data text-emerald-700 font-semibold">
                    -{dinhDangTienVnd(chiTietHoaDon.tieuDe.soTienGiam)}
                  </span>
                </div>
                <div className="flex justify-between text-sm font-bold pt-1 border-t border-emerald-200">
                  <span>Tổng thanh toán:</span>
                  <span className="font-mono-data text-primary">
                    {dinhDangTienVnd(chiTietHoaDon.tieuDe.tongThanhToan)}
                  </span>
                </div>
                {chiTietHoaDon.tieuDe.diemTichLuyNhanDuoc > 0 && (
                  <div className="flex justify-between text-[11px] text-emerald-800">
                    <span>Điểm tích lũy cộng:</span>
                    <span className="font-mono-data font-semibold">
                      +{dinhDangSo(chiTietHoaDon.tieuDe.diemTichLuyNhanDuoc)} điểm
                    </span>
                  </div>
                )}
              </div>

              {chiTietHoaDon.tieuDe.ghiChu && (
                <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
                  <strong>Ghi chú:</strong> {chiTietHoaDon.tieuDe.ghiChu}
                </div>
              )}

              <div className="flex justify-end gap-2 pt-2">
                {idHoaDonChiTiet !== null && (
                  <button
                    type="button"
                    onClick={() => khiChuyenSangIn(idHoaDonChiTiet)}
                    className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
                  >
                    <Printer className="w-3.5 h-3.5" /> In lại hóa đơn
                  </button>
                )}
                <button
                  type="button"
                  onClick={khiDongChiTiet}
                  className="px-4 py-2 rounded-lg btn-primary-gradient text-white text-xs font-bold cursor-pointer"
                >
                  Đóng
                </button>
              </div>
            </div>
          )
        }
      />

      <HopThoai
        dangMo={idHoaDonIn !== null}
        khiDong={khiDongIn}
        tieuDe="In lại Hóa đơn Bán thuốc"
        lopChieuRongToiDa="max-w-lg"
        noiDung={
          dangTaiChiTiet || !chiTietHoaDon ? (
            <div className="py-6 text-xs text-outline">Đang chuẩn bị bản in...</div>
          ) : (
            (() => {
              const duLieuInLai: DuLieuHoaDonInDuoc = {
                maHoaDon: chiTietHoaDon.tieuDe.maHoaDon,
                ngayLap: chiTietHoaDon.tieuDe.ngayLap,
                laBanSao: true,
                tenNhaThuoc: hoSoNhaThuoc.tenNhaThuoc,
                diaChiNhaThuoc: hoSoNhaThuoc.diaChiNhaThuoc,
                duongDayNongNhaThuoc: hoSoNhaThuoc.duongDayNongNhaThuoc,
                maSoThueNhaThuoc: hoSoNhaThuoc.maSoThueNhaThuoc,
                soChungNhanGpp: hoSoNhaThuoc.soChungNhanGpp,
                tenDuocSiPhuTrach: hoSoNhaThuoc.tenDuocSiPhuTrach,
                tenKhachHang: chiTietHoaDon.tieuDe.tenKhachHang || 'Khách lẻ',
                soDienThoaiKhachHang: chiTietHoaDon.tieuDe.soDienThoaiKhachHang || undefined,
                tenThuNgan: chiTietHoaDon.tieuDe.tenNguoiLap,
                phuongThucThanhToan: chiTietHoaDon.tieuDe.phuongThucThanhToan,
                tamTinh: chiTietHoaDon.tieuDe.tamTinh,
                soTienGiam: chiTietHoaDon.tieuDe.soTienGiam,
                tongThanhToan: chiTietHoaDon.tieuDe.tongThanhToan,
                danhSachMatHang: chiTietHoaDon.chiTiet.map((dong) => ({
                  tenThuoc: dong.tenThuoc,
                  thongTinLo: `Lô #${dong.idLoThuoc}`,
                  donViTinh: dong.donViTinh || '—',
                  soLuong: dong.soLuong,
                  donGia: dong.donGiaBanLichSu,
                  thanhTien: dong.thanhTien,
                })),
              };
              return (
                <div className="space-y-4">
                  <MauInHoaDonNhaThuoc duLieu={duLieuInLai} maPhanTu={MA_PHAN_TU_IN_LAI_HOA_DON} />

                  <div className="flex justify-end gap-2">
                    <button
                      type="button"
                      onClick={() =>
                        inHoaDonNhaThuoc(
                          MA_PHAN_TU_IN_LAI_HOA_DON,
                          `Hóa đơn ${duLieuInLai.maHoaDon}`
                        )
                      }
                      className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
                    >
                      <Printer className="w-4 h-4" /> In hóa đơn
                    </button>
                    <button
                      type="button"
                      onClick={khiDongIn}
                      className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
                    >
                      Đóng
                    </button>
                  </div>
                </div>
              );
            })()
          )
        }
      />

      <HopThoai
        dangMo={hoaDonCanHuy !== null}
        khiDong={khiDongHuy}
        tieuDe={`Hủy Hóa đơn ${hoaDonCanHuy?.maHoaDon ?? ''}`}
        lopChieuRongToiDa="max-w-md"
        noiDung={
          hoaDonCanHuy ? (
            <div className="space-y-4">
              {loiHuy && <BieuNguLoiBieuMau thongBao={loiHuy} />}
              <p className="text-xs text-on-surface-variant">
                Thao tác này chỉ áp dụng cho hóa đơn lập trong vòng <strong>24 giờ</strong>. Hệ thống
                sẽ tự động hoàn tồn kho FEFO và trừ lại điểm tích lũy (nếu có).
              </p>
              <div>
                <label className="block text-xs font-semibold mb-1">Lý do hủy hóa đơn *</label>
                <textarea
                  rows={3}
                  value={lyDoHuy}
                  onChange={(suKien) => khiThayDoiLyDoHuy(suKien.target.value)}
                  className="w-full p-2.5 rounded-lg border border-input-border text-xs"
                  placeholder="Nhập lý do hủy hóa đơn..."
                />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={khiDongHuy}
                  className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
                >
                  Đóng
                </button>
                <button
                  type="button"
                  disabled={dangHuy}
                  onClick={khiXacNhanHuy}
                  className="px-4 py-2 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
                >
                  {dangHuy ? 'Đang hủy...' : 'Xác nhận hủy hóa đơn'}
                </button>
              </div>
            </div>
          ) : null
        }
      />
    </>
  );
}
