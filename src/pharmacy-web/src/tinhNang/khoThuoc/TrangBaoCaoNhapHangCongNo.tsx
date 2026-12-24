import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { CreditCard, PackageCheck, Wallet } from 'lucide-react';
import { layApi, LoiApi } from '../../thuVien/khachHangApi';
import { congNgay, dinhDangSo, dinhDangTienVnd, chuyenSangONhapNgayIso } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { ThanhXuatBaoCao } from '../../thanhPhan/giaoDien/ThanhXuatBaoCao';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';

interface KetQuaBc02 {
  tuNgay: string;
  denNgay: string;
  tongSoPhieuNhapHoanTat: number;
  tongTienNhap: number;
  tongCongNoHienTai: number;
  tongCongNoDaTraTrongKy: number;
  tomTatNhaCungCap: {
    idNhaCungCap: number;
    maNhaCungCap: string;
    tenNhaCungCap: string;
    soPhieuNhapHoanTatTrongKy: number;
    tongTienNhapTrongKy: number;
    congNoHienTai: number;
    tongDaThanhToanTrongKy: number;
  }[];
}

export function TrangBaoCaoNhapHangCongNo() {
  const [tuNgay, datTuNgay] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -90)));
  const [denNgay, datDenNgay] = useState(chuyenSangONhapNgayIso(new Date()));

  const { data: bc02, isLoading: dangTai, isError: biLoi, error: loi } = useQuery({
    queryKey: ['report-bc02', tuNgay, denNgay],
    queryFn: () => {
      const thamSo = new URLSearchParams({ tuNgay, denNgay });
      return layApi<KetQuaBc02>(`/api/bao-cao/bc02?${thamSo.toString()}`);
    },
  });

  const cacCot: CotBangDuLieu<KetQuaBc02['tomTatNhaCungCap'][number]>[] = [
    { khoa: 'maNhaCungCap', tieuDe: 'Mã NCC', hienThi: (dong) => <span className="font-mono-data font-bold text-primary">{dong.maNhaCungCap}</span> },
    { khoa: 'tenNhaCungCap', tieuDe: 'Nhà cung cấp', hienThi: (dong) => <span className="font-semibold">{dong.tenNhaCungCap}</span> },
    { khoa: 'soPhieu', tieuDe: 'Số phiếu nhập', canLe: 'right', hienThi: (dong) => <span className="font-mono-data">{dinhDangSo(dong.soPhieuNhapHoanTatTrongKy)}</span> },
    { khoa: 'tongNhap', tieuDe: 'Tổng nhập kỳ', canLe: 'right', hienThi: (dong) => <span className="font-mono-data font-bold">{dinhDangTienVnd(dong.tongTienNhapTrongKy)}</span> },
    { khoa: 'daTra', tieuDe: 'Đã thanh toán kỳ', canLe: 'right', hienThi: (dong) => <span className="font-mono-data text-tertiary font-bold">{dinhDangTienVnd(dong.tongDaThanhToanTrongKy)}</span> },
    { khoa: 'congNo', tieuDe: 'Công nợ hiện tại', canLe: 'right', hienThi: (dong) => <span className="font-mono-data text-error font-bold">{dinhDangTienVnd(dong.congNoHienTai)}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Nhập hàng
        </h2>
        <ThanhXuatBaoCao loaiBaoCao="bc02" thamSoTruyVan={{ tuNgay, denNgay }} />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <span className="font-semibold text-on-surface-variant">Từ ngày:</span>
        <OChonNgayVi
          giaTri={tuNgay}
          khiThayDoi={datTuNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <span className="font-semibold text-on-surface-variant">Đến ngày:</span>
        <OChonNgayVi
          giaTri={denNgay}
          khiThayDoi={datDenNgay}
          lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
      </div>

      {biLoi ? (
        <BieuNguLoiBieuMau
          thongBao={loi instanceof LoiApi ? loi.message : 'Không thể tải báo cáo nhập hàng. Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Phiếu nhập hoàn tất</div>
                <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <PackageCheck className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{dinhDangSo(bc02?.tongSoPhieuNhapHoanTat)} <span className="font-sans text-xs font-medium text-outline">phiếu</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng nhập trong kỳ</div>
                <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{dinhDangSo(bc02?.tongTienNhap)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '180ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Đã thanh toán kỳ</div>
                <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <CreditCard className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{dinhDangSo(bc02?.tongCongNoDaTraTrongKy)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '240ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Công nợ hiện tại</div>
                <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-error mt-1">{dinhDangSo(bc02?.tongCongNoHienTai)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '280ms' } as CSSProperties}>
            <BangDuLieu cacCot={cacCot} duLieu={bc02?.tomTatNhaCungCap ?? []} khoaDong={(dong) => dong.idNhaCungCap} dangTai={dangTai} />
          </div>
        </>
      )}
    </div>
  );
}
