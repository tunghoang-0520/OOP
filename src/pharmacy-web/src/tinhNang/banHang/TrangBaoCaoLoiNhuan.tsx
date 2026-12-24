import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { BarChart3, ShieldCheck, TrendingUp, Users, Wallet } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  congNgay,
  dinhDangSo,
  dinhDangTienVnd,
  chuyenSangONhapNgayIso,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { HopThoai } from '../../thanhPhan/giaoDien/HopThoai';
import { ThanhXuatBaoCao } from '../../thanhPhan/giaoDien/ThanhXuatBaoCao';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';

interface LoiNhuanHopNhatDto {
  tuNgay: string;
  denNgay: string;
  soHoaDonHoanTat: number;
  soHoaDonDaHuy: number;
  tongTamTinh: number;
  tongGiamGia: number;
  tongTienHoanDoiTra: number;
  doanhThuThuan: number;
  tongGiaVon: number;
  tongThietHaiXuatHuy: number;
  tongGiaTriNhap: number;
  loiNhuanGop: number;
  bienLoiNhuanGopPhanTram: number;
  chiTietThuoc: {
    idThuoc: number;
    maThuoc: string;
    tenThuoc: string;
    donViTinh: string;
    tongSoLuongNhap: number;
    tongGiaTriNhap: number;
    tongSoLuongBan: number;
    tongDoanhSoGop: number;
    tongGiaVonBan: number;
    tongSoLuongXuatHuy: number;
    tongThietHaiXuatHuy: number;
    soLuongTonHienTai: number;
  }[];
}

interface BaoCaoKiemToanChungTuDto {
  tongSoChungTu: number;
  soHoanTat: number;
  soNhap: number;
  soDaHuy: number;
  tongTienHoanTat: number;
  phanBoTheoLoai: { maLoaiChungTu: string; soLuong: number; tongTien: number }[];
}

export function TrangBaoCaoLoiNhuan() {
  const [tuNgay, setTuNgay] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -90)));
  const [denNgay, setDenNgay] = useState(chuyenSangONhapNgayIso(new Date()));

  const [dangMoHopThoaiDoiSoat, setDangMoHopThoaiDoiSoat] = useState(false);
  const [baoCaoDoiSoat, setBaoCaoDoiSoat] = useState<BaoCaoKiemToanChungTuDto | null>(null);
  const [dangDoiSoat, setDangDoiSoat] = useState(false);

  const {
    data: duLieuBc05,
    isLoading: dangTai,
    isError: coLoi,
    error: loiTruyVan,
  } = useQuery({
    queryKey: ['report-bc05', tuNgay, denNgay],
    queryFn: () => layApi<LoiNhuanHopNhatDto>(`/api/bao-cao/bc05?tuNgay=${tuNgay}&denNgay=${denNgay}`),
  });

  const chayDoiSoatLsp = async () => {
    setDangDoiSoat(true);
    try {
      const phanHoi = await layApi<BaoCaoKiemToanChungTuDto>(
        `/api/bao-cao/kiem-toan-chung-tu?tuNgay=${tuNgay}&denNgay=${denNgay}`
      );
      setBaoCaoDoiSoat(phanHoi);
      setDangMoHopThoaiDoiSoat(true);
    } catch (loi) {
      toast.error(loi instanceof LoiApi ? loi.message : 'Không thể đối soát chứng từ LSP.');
    } finally {
      setDangDoiSoat(false);
    }
  };

  const cacCot: CotBangDuLieu<LoiNhuanHopNhatDto['chiTietThuoc'][number]>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã',
      hienThi: (dong) => <span className="font-mono-data font-bold text-primary">{dong.maThuoc}</span>,
    },
    {
      khoa: 'name',
      tieuDe: 'Tên thuốc',
      hienThi: (dong) => <span className="font-semibold">{dong.tenThuoc}</span>,
    },
    {
      khoa: 'imp',
      tieuDe: 'SL Nhập',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data">{dinhDangSo(dong.tongSoLuongNhap)}</span>,
    },
    {
      khoa: 'sold',
      tieuDe: 'SL Bán',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data font-bold">{dinhDangSo(dong.tongSoLuongBan)}</span>,
    },
    {
      khoa: 'sales',
      tieuDe: 'Doanh thu',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold text-primary">{dinhDangTienVnd(dong.tongDoanhSoGop)}</span>
      ),
    },
    {
      khoa: 'cogs',
      tieuDe: 'Giá vốn',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data">{dinhDangTienVnd(dong.tongGiaVonBan)}</span>,
    },
    {
      khoa: 'loss',
      tieuDe: 'Hủy',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data text-error">{dinhDangTienVnd(dong.tongThietHaiXuatHuy)}</span>,
    },
    {
      khoa: 'stock',
      tieuDe: 'Tồn hiện tại',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data font-bold">{dinhDangSo(dong.soLuongTonHienTai)}</span>,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Lợi nhuận
        </h2>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={dangDoiSoat}
            onClick={chayDoiSoatLsp}
            className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200 cursor-pointer disabled:opacity-45"
          >
            <ShieldCheck className="w-4 h-4" />
            <span>{dangDoiSoat ? 'Đang đối soát...' : 'Đối soát Sổ chứng từ (LSP)'}</span>
          </button>
          <ThanhXuatBaoCao loaiBaoCao="bc05" thamSoTruyVan={{ tuNgay, denNgay }} />
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal text-xs"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <OChonNgayVi
          giaTri={tuNgay}
          khiThayDoi={setTuNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <span>đến</span>
        <OChonNgayVi
          giaTri={denNgay}
          khiThayDoi={setDenNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
      </div>

      {coLoi ? (
        <BieuNguLoiBieuMau
          thongBao={
            loiTruyVan instanceof LoiApi
              ? loiTruyVan.message
              : 'Không thể tải báo cáo lợi nhuận. Vui lòng thử lại sau.'
          }
        />
      ) : (
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
            {[
              {
                nhan: 'Doanh thu thuần',
                giaTri: `${dinhDangSo(duLieuBc05?.doanhThuThuan)} đ`,
                lopGiaTri: 'text-primary',
                lopBieuTuong: 'bg-primary/10 text-primary',
                bieuTuong: <Wallet className="w-3.5 h-3.5" />,
                doTre: '60ms',
              },
              {
                nhan: 'Giá vốn bán',
                giaTri: `${dinhDangSo(duLieuBc05?.tongGiaVon)} đ`,
                lopGiaTri: 'text-on-surface',
                lopBieuTuong: 'bg-primary/10 text-primary',
                bieuTuong: <BarChart3 className="w-3.5 h-3.5" />,
                doTre: '120ms',
              },
              {
                nhan: 'Thiệt hại hủy',
                giaTri: `${dinhDangSo(duLieuBc05?.tongThietHaiXuatHuy)} đ`,
                lopGiaTri: 'text-error',
                lopBieuTuong: 'bg-error/10 text-error',
                bieuTuong: <Users className="w-3.5 h-3.5" />,
                doTre: '180ms',
              },
              {
                nhan: 'Lợi nhuận gộp',
                giaTri: `${dinhDangSo(duLieuBc05?.loiNhuanGop)} đ`,
                lopGiaTri: 'text-tertiary',
                lopBieuTuong: 'bg-tertiary/10 text-tertiary',
                bieuTuong: <TrendingUp className="w-3.5 h-3.5" />,
                doTre: '240ms',
              },
              {
                nhan: 'Biên lợi nhuận',
                giaTri: `${duLieuBc05?.bienLoiNhuanGopPhanTram ?? 0}%`,
                lopGiaTri: 'text-primary',
                lopBieuTuong: 'bg-primary/10 text-primary',
                bieuTuong: <TrendingUp className="w-3.5 h-3.5" />,
                doTre: '300ms',
              },
            ].map((the) => (
              <div
                key={the.nhan}
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': the.doTre } as CSSProperties}
              >
                <div className="flex items-center justify-between gap-2 mb-2">
                  <span className="text-[11px] font-semibold text-outline uppercase">{the.nhan}</span>
                  <div
                    className={`w-7 h-7 rounded-lg ${the.lopBieuTuong} flex items-center justify-center transition-transform duration-200 group-hover:scale-110`}
                  >
                    {the.bieuTuong}
                  </div>
                </div>
                <div className={`font-mono-data text-base font-bold ${the.lopGiaTri}`}>{the.giaTri}</div>
              </div>
            ))}
          </div>
          <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
            <BangDuLieu
              cacCot={cacCot}
              duLieu={duLieuBc05?.chiTietThuoc ?? []}
              khoaDong={(dong) => dong.maThuoc}
              dangTai={dangTai}
            />
          </div>
        </div>
      )}

      <HopThoai
        dangMo={dangMoHopThoaiDoiSoat}
        khiDong={() => setDangMoHopThoaiDoiSoat(false)}
        tieuDe="Kết quả Đối soát Sổ chứng từ Đa hình (Cross-Module LSP)"
        phuDe="BoKiemToanChungTu duyệt 6 lớp con ChungTuCoSo với 0 cast."
        lopChieuRongToiDa="max-w-xl"
        noiDung={
          baoCaoDoiSoat ? (
            <div className="space-y-4 text-xs">
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
                <div className="p-2.5 rounded-lg bg-surface-low">
                  Tổng CT: <strong className="font-mono-data">{baoCaoDoiSoat.tongSoChungTu}</strong>
                </div>
                <div className="p-2.5 rounded-lg bg-emerald-50">
                  Hoàn tất: <strong className="font-mono-data text-tertiary">{baoCaoDoiSoat.soHoanTat}</strong>
                </div>
                <div className="p-2.5 rounded-lg bg-warning-soft">
                  Nháp: <strong className="font-mono-data">{baoCaoDoiSoat.soNhap}</strong>
                </div>
                <div className="p-2.5 rounded-lg bg-rose-50">
                  Đã hủy: <strong className="font-mono-data text-error">{baoCaoDoiSoat.soDaHuy}</strong>
                </div>
              </div>
              <table className="w-full text-left border border-border-hairline rounded-lg overflow-hidden">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px]">
                    <th className="py-2 px-3">Loại chứng từ (MaLoaiChungTu)</th>
                    <th className="py-2 px-3 text-right">Số lượng</th>
                    <th className="py-2 px-3 text-right">Tổng giá trị</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {baoCaoDoiSoat.phanBoTheoLoai.map((nhom) => (
                    <tr key={nhom.maLoaiChungTu}>
                      <td className="py-2 px-3 font-mono-data font-bold text-primary">{nhom.maLoaiChungTu}</td>
                      <td className="py-2 px-3 text-right font-mono-data">{dinhDangSo(nhom.soLuong)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">
                        {dinhDangTienVnd(nhom.tongTien)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : null
        }
      />
    </div>
  );
}
