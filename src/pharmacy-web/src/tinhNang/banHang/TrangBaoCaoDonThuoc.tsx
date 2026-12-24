import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ClipboardList, PieChart, Pill, Wallet } from 'lucide-react';
import { layApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  congNgay,
  dinhDangNgay,
  dinhDangSo,
  dinhDangTienVnd,
  chuyenSangONhapNgayIso,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { ThanhXuatBaoCao } from '../../thanhPhan/giaoDien/ThanhXuatBaoCao';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';

interface DongBaoCaoDonThuocDto {
  idHoaDon: number;
  maHoaDon: string;
  ngayLap: string;
  maKhachHang: string | null;
  tenKhachHang: string;
  maNhanVien: string;
  tenNhanVien: string;
  idThuoc: number;
  maThuoc: string;
  tenThuoc: string;
  hoatChat: string;
  donViTinh: string;
  soLo: string;
  laThuocKeDon: boolean;
  soLuong: number;
  donGiaBanLichSu: number;
  thanhTien: number;
}

interface KetQuaBaoCaoDonThuocDto {
  tuNgay: string;
  denNgay: string;
  cheDoLoc: string;
  tongSoHoaDon: number;
  soHoaDonKeDon: number;
  soHoaDonChiOtc: number;
  tongSoLuongThuocKeDon: number;
  doanhThuThuocKeDon: number;
  doanhThuThuocOtc: number;
  tyTrongDoanhThuRxPhanTram: number;
  chiTiet: DongBaoCaoDonThuocDto[];
}

export function TrangBaoCaoDonThuoc() {
  const [tuNgay, setTuNgay] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -90)));
  const [denNgay, setDenNgay] = useState(chuyenSangONhapNgayIso(new Date()));
  const [boLocRx, setBoLocRx] = useState<string>('RX');
  const [tuKhoa, setTuKhoa] = useState('');

  const {
    data: duLieuBc04,
    isLoading: dangTai,
    isError: coLoi,
    error: loiTruyVan,
  } = useQuery({
    queryKey: ['report-bc04', tuNgay, denNgay, boLocRx, tuKhoa],
    queryFn: () => {
      const thamSo = new URLSearchParams({ tuNgay, denNgay, boLocRx });
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      return layApi<KetQuaBaoCaoDonThuocDto>(`/api/bao-cao/bc04?${thamSo.toString()}`);
    },
  });

  const cacCot: CotBangDuLieu<DongBaoCaoDonThuocDto>[] = [
    {
      khoa: 'date',
      tieuDe: 'Ngày bán',
      hienThi: (dong) => <span className="font-mono-data text-xs">{dinhDangNgay(dong.ngayLap)}</span>,
    },
    {
      khoa: 'inv',
      tieuDe: 'Mã HĐ',
      hienThi: (dong) => <span className="font-mono-data font-bold text-primary">{dong.maHoaDon}</span>,
    },
    {
      khoa: 'customer',
      tieuDe: 'Khách hàng',
      hienThi: (dong) => (
        <div>
          <div className="font-medium">{dong.tenKhachHang}</div>
          {dong.maKhachHang && <div className="font-mono-data text-[11px] text-outline">{dong.maKhachHang}</div>}
        </div>
      ),
    },
    {
      khoa: 'staff',
      tieuDe: 'Dược sĩ',
      hienThi: (dong) => (
        <div>
          <div className="font-medium">{dong.tenNhanVien}</div>
          <div className="font-mono-data text-[11px] text-outline">{dong.maNhanVien}</div>
        </div>
      ),
    },
    {
      khoa: 'drug',
      tieuDe: 'Thuốc & Hoạt chất',
      hienThi: (dong) => (
        <div className="space-y-0.5">
          <div className="font-semibold">{dong.tenThuoc}</div>
          <div className="text-[11px] text-outline">
            {dong.maThuoc} • {dong.hoatChat}
          </div>
          <NhanTrangThai
            nhan={dong.laThuocKeDon ? 'Kê đơn (Rx)' : 'OTC'}
            sacThai={dong.laThuocKeDon ? 'warning' : 'safe'}
          />
        </div>
      ),
    },
    {
      khoa: 'batch',
      tieuDe: 'Số lô',
      hienThi: (dong) => <span className="font-mono-data text-xs">{dong.soLo}</span>,
    },
    {
      khoa: 'qty',
      tieuDe: 'SL',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data">
          {dinhDangSo(dong.soLuong)} {dong.donViTinh}
        </span>
      ),
    },
    {
      khoa: 'total',
      tieuDe: 'Thành tiền',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold text-primary">{dinhDangTienVnd(dong.thanhTien)}</span>
      ),
    },
  ];

  const danhSachTheKpi = [
    {
      nhan: 'Đơn có thuốc Rx',
      giaTri: `${dinhDangSo(duLieuBc04?.soHoaDonKeDon)} / ${dinhDangSo(duLieuBc04?.tongSoHoaDon)}`,
      donVi: 'HĐ',
      bieuTuong: <ClipboardList className="w-3.5 h-3.5" />,
      lopBieuTuong: 'bg-primary/10 text-primary',
      lopGiaTri: 'text-on-surface',
      doTre: '60ms',
    },
    {
      nhan: 'SL thuốc Rx đã bán',
      giaTri: dinhDangSo(duLieuBc04?.tongSoLuongThuocKeDon),
      donVi: 'ĐVT',
      bieuTuong: <Pill className="w-3.5 h-3.5" />,
      lopBieuTuong: 'bg-surface-low text-on-surface-variant',
      lopGiaTri: 'text-on-surface',
      doTre: '120ms',
    },
    {
      nhan: 'Doanh thu thuốc Rx',
      giaTri: dinhDangSo(duLieuBc04?.doanhThuThuocKeDon),
      donVi: 'đ',
      bieuTuong: <Wallet className="w-3.5 h-3.5" />,
      lopBieuTuong: 'bg-primary/10 text-primary',
      lopGiaTri: 'text-primary',
      doTre: '180ms',
    },
    {
      nhan: 'Tỷ trọng Rx / Tổng',
      giaTri: `${duLieuBc04?.tyTrongDoanhThuRxPhanTram ?? 0}%`,
      donVi: '',
      bieuTuong: <PieChart className="w-3.5 h-3.5" />,
      lopBieuTuong: 'bg-tertiary/10 text-tertiary',
      lopGiaTri: 'text-tertiary',
      doTre: '240ms',
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Đơn thuốc</h2>
        <ThanhXuatBaoCao
          loaiBaoCao="bc04"
          thamSoTruyVan={{ tuNgay, denNgay, boLocRx, tuKhoa: tuKhoa.trim() || undefined }}
        />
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
        <select
          value={boLocRx}
          onChange={(suKien) => setBoLocRx(suKien.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="RX">Chỉ thuốc kê đơn (Rx)</option>
          <option value="ALL">Tất cả Rx &amp; OTC</option>
          <option value="OTC">Không kê đơn (OTC)</option>
        </select>
        <input
          type="text"
          value={tuKhoa}
          onChange={(suKien) => setTuKhoa(suKien.target.value)}
          placeholder="Tìm mã HĐ, thuốc, hoạt chất, khách hàng..."
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs min-w-[240px] transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
      </div>

      {coLoi ? (
        <BieuNguLoiBieuMau
          thongBao={
            loiTruyVan instanceof LoiApi
              ? loiTruyVan.message
              : 'Không thể tải báo cáo đơn thuốc. Vui lòng thử lại sau.'
          }
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            {danhSachTheKpi.map((the) => (
              <div
                key={the.nhan}
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': the.doTre } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">{the.nhan}</div>
                  <div
                    className={`w-7 h-7 rounded-lg ${the.lopBieuTuong} flex items-center justify-center transition-transform duration-200 group-hover:scale-110`}
                  >
                    {the.bieuTuong}
                  </div>
                </div>
                <div className={`font-mono-data text-2xl font-bold ${the.lopGiaTri} mt-1`}>
                  {the.giaTri}
                  {the.donVi && <span className="font-sans text-xs font-medium text-outline ml-1">{the.donVi}</span>}
                </div>
              </div>
            ))}
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '280ms' } as CSSProperties}>
            <BangDuLieu
              cacCot={cacCot}
              duLieu={duLieuBc04?.chiTiet ?? []}
              khoaDong={(dong) => `${dong.idHoaDon}-${dong.idThuoc}-${dong.soLo}`}
              dangTai={dangTai}
            />
          </div>
        </>
      )}
    </div>
  );
}
