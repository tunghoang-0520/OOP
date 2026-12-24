import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { layApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  congNgay,
  dinhDangNgay,
  dinhDangSo,
  dinhDangTienVnd,
  chuyenSangONhapNgayIso,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { ThanhXuatBaoCao } from '../../thanhPhan/giaoDien/ThanhXuatBaoCao';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { useLuongCanhBao } from '../../nguCanh/NguCanhCanhBao';

interface DongBaoCaoDoanhThuDto {
  ngay: string;
  idNguoiLap: number;
  maNguoiDung: string;
  tenNhanVien: string;
  soHoaDon: number;
  tongTamTinh: number;
  tongGiamGia: number;
  tongTienHoanDoiTra: number;
  doanhThuThuan: number;
  tongGiaVon: number;
  loiNhuanGop: number;
}

export function TrangBaoCaoDoanhThu() {
  const { chiSo } = useLuongCanhBao();
  const [tuNgay, setTuNgay] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -90)));
  const [denNgay, setDenNgay] = useState(chuyenSangONhapNgayIso(new Date()));

  const {
    data: duLieuBc03 = [],
    isLoading: dangTai,
    isError: coLoi,
    error: loiTruyVan,
  } = useQuery({
    queryKey: ['report-bc03', tuNgay, denNgay],
    queryFn: () => {
      const thamSo = new URLSearchParams({ tuNgay, denNgay });
      return layApi<DongBaoCaoDoanhThuDto[]>(`/api/bao-cao/bc03?${thamSo.toString()}`);
    },
  });

  const duLieuBieuDo = duLieuBc03.slice(0, 12).map((dong) => ({
    name: `${dinhDangNgay(dong.ngay)} (${dong.maNguoiDung})`,
    doanhThuThuan: dong.doanhThuThuan,
    loiNhuanGop: dong.loiNhuanGop,
  }));

  const cacCot: CotBangDuLieu<DongBaoCaoDoanhThuDto>[] = [
    {
      khoa: 'date',
      tieuDe: 'Ngày',
      hienThi: (dong) => <span className="font-mono-data text-xs">{dinhDangNgay(dong.ngay)}</span>,
    },
    {
      khoa: 'staff',
      tieuDe: 'Nhân viên',
      hienThi: (dong) => (
        <span className="font-medium">
          {dong.tenNhanVien} ({dong.maNguoiDung})
        </span>
      ),
    },
    {
      khoa: 'cnt',
      tieuDe: 'Số HĐ',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data">{dinhDangSo(dong.soHoaDon)}</span>,
    },
    {
      khoa: 'ret',
      tieuDe: 'Hoàn trả',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data text-error">{dinhDangTienVnd(dong.tongTienHoanDoiTra)}</span>,
    },
    {
      khoa: 'net',
      tieuDe: 'Doanh thu thuần',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold text-primary">{dinhDangTienVnd(dong.doanhThuThuan)}</span>
      ),
    },
    {
      khoa: 'prof',
      tieuDe: 'Lợi nhuận gộp',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold text-tertiary">{dinhDangTienVnd(dong.loiNhuanGop)}</span>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Doanh thu</h2>
        <ThanhXuatBaoCao loaiBaoCao="bc03" thamSoTruyVan={{ tuNgay, denNgay }} />
      </div>

      {chiSo && (
        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal flex flex-wrap items-center justify-between gap-3 text-xs"
          style={{ '--stagger-delay': '40ms' } as CSSProperties}
        >
          <span className="inline-flex items-center gap-1.5 font-semibold text-primary">
            <span className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse" />
            Cập nhật trực tiếp trong phiên:
          </span>
          <div className="flex flex-wrap gap-4 font-mono-data">
            <span>
              HĐ hoàn tất: <strong>{chiSo.soHoaDonHoanTat}</strong>
            </span>
            <span>
              HĐ hủy: <strong className="text-error">{chiSo.soHoaDonDaHuy}</strong>
            </span>
            <span>
              Doanh thu phiên: <strong className="text-primary">{dinhDangTienVnd(chiSo.doanhThuThuanPhien)}</strong>
            </span>
          </div>
        </div>
      )}

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal text-xs"
        style={{ '--stagger-delay': '80ms' } as CSSProperties}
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
              : 'Không thể tải báo cáo doanh thu. Vui lòng thử lại sau.'
          }
        />
      ) : (
        <div className="space-y-4 animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
          {duLieuBieuDo.length > 0 && (
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
              <div className="p-4 h-64">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={duLieuBieuDo}>
                    <CartesianGrid strokeDasharray="3 3" stroke="#e5eeff" />
                    <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                    <YAxis tick={{ fontSize: 11 }} />
                    <Tooltip formatter={(giaTri: number) => dinhDangTienVnd(giaTri)} />
                    <Legend wrapperStyle={{ fontSize: 12 }} />
                    <Bar dataKey="doanhThuThuan" name="Doanh thu thuần" fill="#00685f" radius={[4, 4, 0, 0]} />
                    <Bar dataKey="loiNhuanGop" name="Lợi nhuận gộp" fill="#008378" radius={[4, 4, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </div>
          )}
          <BangDuLieu
            cacCot={cacCot}
            duLieu={duLieuBc03}
            khoaDong={(dong, chiSoDong) => `${dong.ngay}-${dong.maNguoiDung}-${chiSoDong}`}
            dangTai={dangTai}
          />
        </div>
      )}
    </div>
  );
}
