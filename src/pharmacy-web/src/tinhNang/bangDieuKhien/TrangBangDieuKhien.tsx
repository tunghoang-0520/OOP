import type { ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowRight,
  Award,
  BarChart3,
  Boxes,
  CheckCircle2,
  Clock,
  FileBadge2,
  HeartPulse,
  Mail,
  MapPin,
  Phone,
  Pill,
  ShieldCheck,
  ShoppingCart,
  Sparkles,
  Stethoscope,
  UserCheck,
} from 'lucide-react';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { dichVaiTro, type VaiTroNguoiDung } from '../../thuVien/dinhDang';
import { useHoSoNhaThuoc } from '../heThong/useHoSoNhaThuoc';
import { layVaiTroChoPhepTuMaTran, useMaTranPhanQuyen } from '../heThong/useMaTranPhanQuyen';
import { gopLop } from '../../thuVien/gopLop';

interface MucTruyCapNhanh {
  tieuDe: string;
  moTa: string;
  duongDan: string;
  maChucNang: string;
  bieuTuong: ReactNode;
  cacVaiTro: VaiTroNguoiDung[];
}

const DANH_SACH_TRUY_CAP_NHANH: MucTruyCapNhanh[] = [
  {
    tieuDe: 'Bán thuốc',
    moTa: 'Lập hóa đơn, quét mã vạch, tiền mặt, VietQR',
    duongDan: '/pos',
    maChucNang: 'pos',
    bieuTuong: <ShoppingCart className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien', 'DuocSi'],
  },
  {
    tieuDe: 'Quản lý Lô thuốc',
    moTa: 'Theo dõi tồn kho theo lô, hạn dùng FEFO, cảnh báo cận date',
    duongDan: '/batches',
    maChucNang: 'batches',
    bieuTuong: <Boxes className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien', 'ThuKho', 'DuocSi'],
  },
  {
    tieuDe: 'Quản lý Danh mục Thuốc',
    moTa: 'Tra cứu biệt dược, hoạt chất, đơn vị quy đổi, giá niêm yết',
    duongDan: '/drugs',
    maChucNang: 'drugs',
    bieuTuong: <Pill className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien', 'ThuKho', 'DuocSi'],
  },
  {
    tieuDe: 'Báo cáo Doanh thu',
    moTa: 'Thống kê doanh thu, lợi nhuận gộp, hiệu quả kinh doanh',
    duongDan: '/reports/revenue',
    maChucNang: 'reports-revenue',
    bieuTuong: <BarChart3 className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien', 'DuocSi'],
  },
  {
    tieuDe: 'Báo cáo Tồn kho',
    moTa: 'Kiểm soát giá trị tồn kho, định mức an toàn, hàng sắp hết hạn',
    duongDan: '/reports/inventory',
    maChucNang: 'reports-inventory',
    bieuTuong: <CheckCircle2 className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien', 'ThuKho'],
  },
  {
    tieuDe: 'Quản lý Tài khoản và Phân quyền',
    moTa: 'Quản lý nhân sự và phân quyền 3 vai trò Admin, Thủ kho, Dược sĩ',
    duongDan: '/users',
    maChucNang: 'users',
    bieuTuong: <ShieldCheck className="w-4 h-4" />,
    cacVaiTro: ['QuanTriVien'],
  },
];

const TRU_COT_COT_LOI = [
  {
    tieuDe: 'Thuốc chính hãng 100%',
    moTa: 'Nguồn gốc minh bạch từ các công ty dược phẩm uy tín, đầy đủ hóa đơn và chứng từ kiểm định.',
    bieuTuong: <ShieldCheck className="w-5 h-5 text-primary" />,
    nen: 'bg-primary/10 ring-1 ring-primary/15',
  },
  {
    tieuDe: 'Kiểm soát lô và hạn dùng FEFO',
    moTa: 'Quản lý chặt chẽ từng lô nhập, ưu tiên xuất trước các lô có hạn sử dụng gần hơn.',
    bieuTuong: <Boxes className="w-5 h-5 text-tertiary" />,
    nen: 'bg-tertiary/10 ring-1 ring-tertiary/15',
  },
  {
    tieuDe: 'Bảo quản đạt chuẩn GSP / GPP',
    moTa: 'Theo dõi điều kiện nhiệt độ, độ ẩm tiêu chuẩn giúp giữ nguyên chất lượng và hoạt lực của thuốc.',
    bieuTuong: <HeartPulse className="w-5 h-5 text-primary" />,
    nen: 'bg-secondary-fixed/50 ring-1 ring-teal-200/70',
  },
  {
    tieuDe: 'Tư vấn dược lâm sàng tận tâm',
    moTa: 'Hỗ trợ tra cứu tương tác thuốc, hướng dẫn sử dụng đúng liều và an toàn cho người bệnh.',
    bieuTuong: <Stethoscope className="w-5 h-5 text-primary" />,
    nen: 'bg-surface-container ring-1 ring-border-hairline',
  },
];

export function TrangBangDieuKhien() {
  const dieuHuong = useNavigate();
  const { nguoiDung } = useXacThuc();
  const { hoSo, dangTai } = useHoSoNhaThuoc();
  const { data: maTran } = useMaTranPhanQuyen();

  const coQuyenMuc = (maChucNang: string, vaiTroMacDinh: VaiTroNguoiDung[]) => {
    if (!nguoiDung?.vaiTro) return true;
    const vaiTroHieuLuc = layVaiTroChoPhepTuMaTran(maTran?.cacMuc, maChucNang, vaiTroMacDinh);
    return !vaiTroHieuLuc || vaiTroHieuLuc.includes(nguoiDung.vaiTro);
  };

  const cacLienKetDuocPhep = DANH_SACH_TRUY_CAP_NHANH.filter((muc) =>
    coQuyenMuc(muc.maChucNang, muc.cacVaiTro)
  );

  const cacLienKetHienThi = cacLienKetDuocPhep.slice(0, 5);

  const coQuyenPos = coQuyenMuc('pos', ['QuanTriVien', 'DuocSi']);
  const hanhDongChinh = coQuyenPos
    ? { nhan: 'Mở quầy Bán thuốc', duongDan: '/pos' }
    : cacLienKetDuocPhep.length > 0
      ? { nhan: cacLienKetDuocPhep[0].tieuDe, duongDan: cacLienKetDuocPhep[0].duongDan }
      : null;

  return (
    <div className="space-y-3">
      {/* Băng rôn giới thiệu */}
      <section
        className="group rounded-2xl px-5 py-4 border border-border-hairline shadow-clinical relative overflow-hidden animate-intro-reveal"
        style={{ background: 'linear-gradient(135deg, #eff4ff 0%, #e4edff 48%, #d4f7ee 100%)' }}
      >
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 hero-aurora opacity-90"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-24 -right-16 w-64 h-64 rounded-full bg-primary/15 blur-3xl animate-float-slow"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-24 -left-14 w-56 h-56 rounded-full bg-secondary-container/50 blur-3xl animate-float-reverse"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 intro-dot-grid opacity-50 [mask-image:radial-gradient(ellipse_at_top_right,black,transparent_75%)]"
        />

        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4 relative z-10">
          <div className="flex flex-col sm:flex-row items-start sm:items-center gap-4 max-w-3xl">
            {hoSo.duongDanLogoNhaThuoc ? (
              <img
                src={hoSo.duongDanLogoNhaThuoc}
                alt={hoSo.tenNhaThuoc}
                className="w-16 h-16 rounded-xl object-contain bg-white/95 border border-white shadow-sm p-1.5 shrink-0 transition-all duration-500 ease-out group-hover:scale-105 group-hover:-rotate-2"
              />
            ) : (
              <div className="w-16 h-16 rounded-xl btn-primary-gradient text-white flex items-center justify-center shrink-0 shadow-md transition-all duration-500 ease-out group-hover:scale-105 group-hover:-rotate-2">
                <ShieldCheck className="w-8 h-8" />
              </div>
            )}

            <div className="space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-primary text-white text-[10px] font-bold tracking-wide shadow-xs">
                  <Sparkles className="w-3 h-3" />
                  GIỚI THIỆU NHÀ THUỐC
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-surface-lowest/90 backdrop-blur-md text-primary border border-primary/15 text-[11px] font-semibold shadow-xs">
                  <span className="w-2 h-2 rounded-full bg-tertiary animate-pulse-ring" />
                  Đạt chuẩn Thực hành tốt Nhà thuốc (GPP)
                </span>
              </div>

              <h1 className="font-headline text-2xl sm:text-3xl font-extrabold text-on-surface tracking-tight leading-tight">
                {hoSo.tenNhaThuoc}
              </h1>

              <p className="text-xs sm:text-sm text-on-surface-variant leading-snug max-w-2xl font-medium">
                Hệ thống nhà thuốc chuyên nghiệp cam kết cung ứng thuốc chính hãng, nguồn gốc minh bạch,
                bảo quản theo tiêu chuẩn GSP và tư vấn sử dụng thuốc an toàn, hiệu quả cho cộng đồng.
              </p>
            </div>
          </div>

          <div className="flex flex-col sm:flex-row lg:flex-col items-stretch sm:items-center lg:items-end gap-2.5 shrink-0">
            {nguoiDung && (
              <div className="px-3.5 py-2 rounded-xl bg-surface-lowest/85 backdrop-blur-md border border-white/90 shadow-xs text-left lg:text-right transition-transform duration-300 hover:-translate-y-0.5">
                <div className="text-xs text-outline font-medium">
                  Xin chào, <span className="font-bold text-on-surface">{nguoiDung.hoTen}</span>
                </div>
                <div className="text-[11px] font-mono-data font-semibold text-primary mt-0.5">
                  Vai trò: {dichVaiTro(nguoiDung.vaiTro)}
                </div>
              </div>
            )}

            {hanhDongChinh && (
              <button
                type="button"
                onClick={() => dieuHuong(hanhDongChinh.duongDan)}
                className="group/btn btn-shine btn-primary-gradient inline-flex items-center justify-center gap-2 px-4 py-2 rounded-xl text-white text-xs sm:text-sm font-bold cursor-pointer active:scale-[0.98]"
              >
                <span>{hanhDongChinh.nhan}</span>
                <ArrowRight className="w-4 h-4 transition-transform duration-300 ease-out group-hover/btn:translate-x-1" />
              </button>
            )}
          </div>
        </div>
      </section>

      {/* 4 thẻ thông tin nhà thuốc */}
      <section className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <div
          style={{ '--stagger-delay': '80ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-2 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wide text-outline">
              Dược sĩ phụ trách
            </span>
            <div className="w-8 h-8 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <UserCheck className="w-4 h-4" />
            </div>
          </div>
          <div>
            <div
              className={gopLop(
                'font-headline text-base font-extrabold text-on-surface leading-snug truncate',
                dangTai && 'animate-pulse'
              )}
            >
              {hoSo.tenDuocSiPhuTrach || 'Chưa cập nhật'}
            </div>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-semibold text-primary">
            <Award className="w-3.5 h-3.5 shrink-0" />
            <span className="truncate">Dược sĩ phụ trách</span>
          </div>
        </div>

        <div
          style={{ '--stagger-delay': '140ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-2 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wide text-outline">
              Pháp lý
            </span>
            <div className="w-8 h-8 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <FileBadge2 className="w-4 h-4" />
            </div>
          </div>
          <div className="font-mono-data text-base font-extrabold text-on-surface truncate">
            {hoSo.soChungNhanGpp || 'Đạt chuẩn GPP'}
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-semibold text-tertiary">
            <CheckCircle2 className="w-3.5 h-3.5 shrink-0" />
            <span className="truncate">Đạt chuẩn GPP</span>
          </div>
        </div>

        <div
          style={{ '--stagger-delay': '200ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-2 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wide text-outline">
              Địa chỉ cơ sở
            </span>
            <div className="w-8 h-8 rounded-lg bg-surface-container text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <MapPin className="w-4 h-4" />
            </div>
          </div>
          <div className="font-headline text-sm font-extrabold text-on-surface leading-snug line-clamp-2">
            {hoSo.diaChiNhaThuoc || 'Chưa cập nhật địa chỉ'}
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-medium text-on-surface-variant">
            <Clock className="w-3.5 h-3.5 text-primary shrink-0" />
            <span className="truncate">07:00 – 22:00 (Thứ 2 – Chủ nhật)</span>
          </div>
        </div>

        <div
          style={{ '--stagger-delay': '260ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-2 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wide text-outline">
              Liên hệ
            </span>
            <div className="w-8 h-8 rounded-lg bg-secondary-fixed/60 text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <Phone className="w-4 h-4" />
            </div>
          </div>
          <div className="space-y-0.5">
            <div className="font-mono-data text-base font-extrabold text-primary truncate">
              {hoSo.duongDayNongNhaThuoc || 'Chưa cập nhật'}
            </div>
            <div className="flex items-center gap-1.5 text-[11px] text-on-surface-variant truncate">
              <Mail className="w-3.5 h-3.5 text-outline shrink-0" />
              <span className="truncate">{hoSo.emailNhaThuoc || 'Chưa cập nhật email'}</span>
            </div>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-medium text-on-surface-variant">
            <Phone className="w-3.5 h-3.5 text-primary shrink-0" />
            <span className="truncate">Hỗ trợ tư vấn và đặt thuốc nhanh</span>
          </div>
        </div>
      </section>

      {/* Giá trị cốt lõi và truy cập nhanh */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-3">
        <div
          style={{ '--stagger-delay': '320ms' } as React.CSSProperties}
          className="lg:col-span-7 bg-surface-lowest rounded-xl p-5 border border-border-hairline shadow-clinical flex flex-col gap-3.5 animate-intro-reveal"
        >
          <div className="border-b border-surface-container pb-2.5 flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <Sparkles className="w-4 h-4" />
            </div>
            <h2 className="font-headline text-base sm:text-lg font-extrabold text-on-surface">
              Giá trị cốt lõi
            </h2>
          </div>

          <div className="flex-1 grid grid-cols-1 sm:grid-cols-2 gap-3.5">
            {TRU_COT_COT_LOI.map((truCot) => (
              <div
                key={truCot.tieuDe}
                className="group flex flex-col justify-start gap-2.5 p-4 rounded-xl bg-gradient-to-br from-surface-low/90 to-surface-lowest border border-border-hairline hover:border-primary/40 shadow-xs intro-card-hover"
              >
                <div
                  className={gopLop(
                    'w-10 h-10 rounded-xl flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3',
                    truCot.nen
                  )}
                >
                  {truCot.bieuTuong}
                </div>
                <div className="space-y-1">
                  <h3 className="font-headline text-sm sm:text-base font-bold text-on-surface leading-snug">
                    {truCot.tieuDe}
                  </h3>
                  <p className="text-xs sm:text-[13px] text-on-surface-variant leading-relaxed">
                    {truCot.moTa}
                  </p>
                </div>
              </div>
            ))}
          </div>
        </div>

        <div
          style={{ '--stagger-delay': '380ms' } as React.CSSProperties}
          className="lg:col-span-5 bg-surface-lowest rounded-xl p-4 border border-border-hairline shadow-clinical flex flex-col justify-between gap-3 animate-intro-reveal"
        >
          <div className="space-y-2.5">
            <div className="border-b border-surface-container pb-2.5">
              <h2 className="font-headline text-sm font-extrabold text-on-surface">
                Truy cập nhanh chức năng
              </h2>
            </div>

            <div className="space-y-2">
              {cacLienKetHienThi.map((muc) => (
                <button
                  key={muc.duongDan}
                  type="button"
                  onClick={() => dieuHuong(muc.duongDan)}
                  className="w-full text-left px-3 py-2 rounded-xl bg-surface-low hover:bg-surface-container/80 border border-transparent hover:border-primary/30 hover:shadow-sm hover:-translate-y-0.5 active:scale-[0.985] transition-all duration-200 flex items-center justify-between gap-3 cursor-pointer group"
                >
                  <div className="flex items-center gap-2.5 min-w-0">
                    <div className="w-8 h-8 rounded-lg bg-surface-lowest border border-border-hairline text-primary flex items-center justify-center shrink-0 transition-all duration-300 ease-out group-hover:scale-110 group-hover:bg-primary group-hover:text-white group-hover:border-primary">
                      {muc.bieuTuong}
                    </div>
                    <div className="min-w-0">
                      <div className="text-xs font-bold text-on-surface truncate">{muc.tieuDe}</div>
                      <div className="text-[11px] text-on-surface-variant truncate">
                        {muc.moTa}
                      </div>
                    </div>
                  </div>
                  <ArrowRight className="w-4 h-4 text-outline group-hover:text-primary group-hover:translate-x-1 transition-all duration-200 shrink-0" />
                </button>
              ))}
            </div>
          </div>

          <div className="px-3 py-2 rounded-lg bg-surface-low border border-border-hairline flex items-center justify-between text-xs">
            <span className="text-on-surface-variant font-semibold">Trạng thái hệ thống</span>
            <span className="inline-flex items-center gap-2 font-mono-data font-bold text-primary">
              <span className="w-2 h-2 rounded-full bg-tertiary animate-pulse-ring" />
              Sẵn sàng phục vụ
            </span>
          </div>
        </div>
      </section>
    </div>
  );
}
