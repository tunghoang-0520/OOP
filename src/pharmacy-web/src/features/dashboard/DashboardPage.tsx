import type { ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowRight,
  Award,
  BarChart3,
  Boxes,
  Building2,
  CheckCircle2,
  Clock,
  FileBadge2,
  HeartPulse,
  Mail,
  MapPin,
  Phone,
  Pill,
  Settings,
  ShieldCheck,
  ShoppingCart,
  Sparkles,
  Stethoscope,
  UserCheck,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { translateRole, type UserRole } from '../../lib/formatters';
import { usePharmacyProfile } from '../system/usePharmacyProfile';
import { cn } from '../../lib/cn';

interface QuickLinkItem {
  title: string;
  description: string;
  to: string;
  icon: ReactNode;
  roles: UserRole[];
}

const QUICK_LINKS: QuickLinkItem[] = [
  {
    title: 'Bán thuốc (POS)',
    description: 'Lập hóa đơn, quét mã vạch, thanh toán tiền mặt & VietQR',
    to: '/pos',
    icon: <ShoppingCart className="w-6 h-6" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    title: 'Quản lý Lô thuốc',
    description: 'Theo dõi tồn kho theo lô, hạn dùng FEFO & cảnh báo cận date',
    to: '/batches',
    icon: <Boxes className="w-6 h-6" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    title: 'Quản lý Danh mục Thuốc',
    description: 'Tra cứu biệt dược, hoạt chất, đơn vị quy đổi & giá niêm yết',
    to: '/drugs',
    icon: <Pill className="w-6 h-6" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    title: 'Báo cáo Doanh thu & Lợi nhuận',
    description: 'Thống kê doanh thu, lợi nhuận gộp & hiệu quả kinh doanh',
    to: '/reports/revenue',
    icon: <BarChart3 className="w-6 h-6" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    title: 'Báo cáo Tồn kho & Cận date',
    description: 'Kiểm soát giá trị tồn kho, định mức an toàn & hàng sắp hết hạn',
    to: '/reports/inventory',
    icon: <CheckCircle2 className="w-6 h-6" />,
    roles: ['Admin', 'WarehouseManager'],
  },
  {
    title: 'Cấu hình Thông tin Nhà thuốc',
    description: 'Cập nhật tên, địa chỉ, hotline, giấy phép GPP & dược sĩ phụ trách',
    to: '/system-settings',
    icon: <Settings className="w-6 h-6" />,
    roles: ['Admin'],
  },
];

const CORE_PILLARS = [
  {
    title: 'Thuốc chính hãng 100%',
    description: 'Nguồn gốc minh bạch từ các công ty dược phẩm uy tín, đầy đủ hóa đơn và chứng từ kiểm định chất lượng.',
    icon: <ShieldCheck className="w-7 h-7 text-primary" />,
    bg: 'bg-primary/10',
  },
  {
    title: 'Kiểm soát lô & hạn dùng FEFO',
    description: 'Quản lý chặt chẽ từng lô nhập, ưu tiên xuất trước các lô có hạn sử dụng gần hơn nhằm đảm bảo an toàn.',
    icon: <Boxes className="w-7 h-7 text-tertiary" />,
    bg: 'bg-tertiary/10',
  },
  {
    title: 'Bảo quản đạt chuẩn GSP / GPP',
    description: 'Theo dõi điều kiện nhiệt độ, độ ẩm tiêu chuẩn giúp giữ nguyên vẹn chất lượng và hoạt lực của thuốc.',
    icon: <HeartPulse className="w-7 h-7 text-primary" />,
    bg: 'bg-secondary-fixed/50',
  },
  {
    title: 'Tư vấn dược lâm sàng tận tâm',
    description: 'Đội ngũ dược sĩ chuyên môn cao hỗ trợ tra cứu tương tác thuốc, hướng dẫn sử dụng đúng liều, an toàn.',
    icon: <Stethoscope className="w-7 h-7 text-primary" />,
    bg: 'bg-surface-container',
  },
];

export function DashboardPage() {
  const navigate = useNavigate();
  const { user } = useAuth();
  const { profile, isLoading } = usePharmacyProfile();

  const isAdmin = user?.role === 'Admin';
  const visibleQuickLinks = QUICK_LINKS.filter(
    (item) => !user?.role || item.roles.includes(user.role)
  ).slice(0, 5);

  const primaryAction =
    user?.role === 'WarehouseManager'
      ? { label: 'Quản lý Lô thuốc', to: '/batches' }
      : { label: 'Mở quầy Bán thuốc (POS)', to: '/pos' };

  return (
    <div className="space-y-7">
      {/* Hero Intro Banner */}
      <section
        className="group rounded-3xl p-8 sm:p-10 border border-border-hairline shadow-clinical-lg relative overflow-hidden animate-intro-reveal"
        style={{ background: 'linear-gradient(135deg, #eff4ff 0%, #e4edff 48%, #d4f7ee 100%)' }}
      >
        {/* Ambient Decorative Effects */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 hero-aurora opacity-90"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-24 -right-16 w-80 h-80 rounded-full bg-primary/15 blur-3xl animate-float-slow"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-28 -left-14 w-72 h-72 rounded-full bg-secondary-container/50 blur-3xl animate-float-reverse"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 intro-dot-grid opacity-50 [mask-image:radial-gradient(ellipse_at_top_right,black,transparent_75%)]"
        />

        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-8 relative z-10">
          <div className="flex flex-col sm:flex-row items-start sm:items-center gap-6 max-w-3xl">
            {profile.pharmacyLogoUrl ? (
              <img
                src={profile.pharmacyLogoUrl}
                alt={profile.pharmacyName}
                className="w-24 h-24 rounded-2xl object-contain bg-white/95 border border-white shadow-md p-2.5 shrink-0 transition-all duration-500 ease-out group-hover:scale-105 group-hover:-rotate-2 group-hover:shadow-lg"
              />
            ) : (
              <div className="w-24 h-24 rounded-2xl btn-primary-gradient text-white flex items-center justify-center shrink-0 shadow-lg transition-all duration-500 ease-out group-hover:scale-105 group-hover:-rotate-2">
                <ShieldCheck className="w-12 h-12" />
              </div>
            )}

            <div className="space-y-4">
              <div className="flex flex-wrap items-center gap-3">
                <span className="inline-flex items-center gap-2 px-4 py-2 rounded-full bg-primary text-white text-sm sm:text-base font-bold tracking-wide shadow-xs">
                  <Sparkles className="w-4 h-4" />
                  GIỚI THIỆU NHÀ THUỐC
                </span>
                <span className="inline-flex items-center gap-2.5 px-5 py-2 rounded-full bg-surface-lowest/90 backdrop-blur-md text-primary border border-primary/15 text-base sm:text-lg font-semibold shadow-xs">
                  <span className="w-3 h-3 rounded-full bg-tertiary animate-pulse-ring" />
                  Đạt chuẩn Thực hành tốt Nhà thuốc (GPP)
                </span>
              </div>

              <h1 className="font-headline text-4xl sm:text-5xl lg:text-[3.75rem] font-extrabold text-on-surface tracking-tight leading-[1.12]">
                {profile.pharmacyName}
              </h1>

              <p className="text-lg sm:text-xl text-on-surface-variant leading-relaxed max-w-3xl font-medium">
                Hệ thống nhà thuốc chuyên nghiệp cam kết cung ứng thuốc chính hãng, nguồn gốc minh bạch,
                bảo quản theo tiêu chuẩn GSP và tư vấn sử dụng thuốc an toàn, hiệu quả cho cộng đồng.
              </p>
            </div>
          </div>

          <div className="flex flex-col sm:flex-row lg:flex-col items-stretch sm:items-center lg:items-end gap-4 shrink-0">
            {user && (
              <div className="px-6 py-3.5 rounded-2xl bg-surface-lowest/85 backdrop-blur-md border border-white/90 shadow-xs text-left lg:text-right transition-transform duration-300 hover:-translate-y-0.5">
                <div className="text-base sm:text-xl text-outline font-medium">
                  Xin chào, <span className="font-bold text-on-surface">{user.fullName}</span>
                </div>
                <div className="text-base sm:text-lg font-mono-data font-semibold text-primary mt-1">
                  Vai trò: {translateRole(user.role)}
                </div>
              </div>
            )}

            <div className="flex flex-wrap items-center gap-3.5">
              <button
                type="button"
                onClick={() => navigate(primaryAction.to)}
                className="group/btn btn-shine btn-primary-gradient inline-flex items-center justify-center gap-3 px-7 py-4 rounded-2xl text-white text-lg sm:text-xl font-bold cursor-pointer active:scale-[0.98]"
              >
                <span>{primaryAction.label}</span>
                <ArrowRight className="w-6 h-6 transition-transform duration-300 ease-out group-hover/btn:translate-x-1.5" />
              </button>
              {isAdmin && (
                <button
                  type="button"
                  onClick={() => navigate('/system-settings')}
                  className="inline-flex items-center justify-center gap-2.5 px-6 py-4 rounded-2xl bg-surface-lowest/95 backdrop-blur-md text-on-surface border border-border-hairline text-lg sm:text-xl font-bold hover:bg-white hover:border-primary/35 hover:-translate-y-0.5 transition-all duration-200 cursor-pointer shadow-xs active:scale-[0.98]"
                >
                  <Settings className="w-5 h-5 text-primary" />
                  <span>Cập nhật thông tin</span>
                </button>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* 4 Pharmacy Info Cards */}
      <section className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
        {/* Card 1: Chief Pharmacist */}
        <div
          style={{ '--stagger-delay': '80ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-4 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-base sm:text-lg font-bold uppercase tracking-wide text-outline">
              Dược sĩ phụ trách
            </span>
            <div className="w-12 h-12 rounded-xl bg-primary/10 text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <UserCheck className="w-6 h-6" />
            </div>
          </div>
          <div>
            <div className={cn('font-headline text-2xl sm:text-3xl font-extrabold text-on-surface leading-snug', isLoading && 'animate-pulse')}>
              {profile.chiefPharmacistName || 'Chưa cập nhật'}
            </div>
            <p className="text-base sm:text-lg text-on-surface-variant mt-1.5 leading-relaxed">
              Chịu trách nhiệm chuyên môn dược &amp; tư vấn lâm sàng
            </p>
          </div>
          <div className="pt-3 border-t border-surface-container flex items-center gap-2 text-base sm:text-lg font-semibold text-primary">
            <Award className="w-5 h-5 shrink-0" />
            <span>Dược sĩ Đại học phụ trách chuyên môn</span>
          </div>
        </div>

        {/* Card 2: GPP & Business License */}
        <div
          style={{ '--stagger-delay': '140ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-4 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-base sm:text-lg font-bold uppercase tracking-wide text-outline">
              Pháp lý &amp; Chứng nhận
            </span>
            <div className="w-12 h-12 rounded-xl bg-tertiary/10 text-tertiary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <FileBadge2 className="w-6 h-6" />
            </div>
          </div>
          <div className="space-y-1.5">
            <div className="font-mono-data text-2xl sm:text-3xl font-extrabold text-on-surface break-words">
              {profile.gppCertificateNumber || 'Đạt chuẩn GPP'}
            </div>
            <p className="text-base sm:text-lg text-on-surface-variant">
              Số GCN GPP: <span className="font-mono-data font-bold text-on-surface">{profile.gppCertificateNumber || 'Chưa cập nhật'}</span>
            </p>
          </div>
          <div className="pt-3 border-t border-surface-container flex items-center gap-2 text-base sm:text-lg font-medium text-on-surface-variant">
            <Building2 className="w-5 h-5 text-outline shrink-0" />
            <span className="truncate">
              GPKD: <span className="font-mono-data font-bold text-on-surface">{profile.businessLicenseNumber || 'Chưa cập nhật'}</span>
            </span>
          </div>
        </div>

        {/* Card 3: Address & Opening Hours */}
        <div
          style={{ '--stagger-delay': '200ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-4 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-base sm:text-lg font-bold uppercase tracking-wide text-outline">
              Địa chỉ cơ sở
            </span>
            <div className="w-12 h-12 rounded-xl bg-surface-container text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <MapPin className="w-6 h-6" />
            </div>
          </div>
          <div className="font-headline text-2xl sm:text-3xl font-extrabold text-on-surface leading-snug">
            {profile.pharmacyAddress || 'Chưa cập nhật địa chỉ'}
          </div>
          <div className="pt-3 border-t border-surface-container flex items-center gap-2 text-base sm:text-lg font-medium text-on-surface-variant">
            <Clock className="w-5 h-5 text-primary shrink-0" />
            <span>07:00 – 22:00 (Thứ 2 – Chủ nhật)</span>
          </div>
        </div>

        {/* Card 4: Contact & Tax Code */}
        <div
          style={{ '--stagger-delay': '260ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical intro-card-hover flex flex-col justify-between gap-4 animate-intro-reveal"
        >
          <div className="flex items-center justify-between gap-2">
            <span className="text-base sm:text-lg font-bold uppercase tracking-wide text-outline">
              Liên hệ &amp; Mã số thuế
            </span>
            <div className="w-12 h-12 rounded-xl bg-secondary-fixed/60 text-primary flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3">
              <Phone className="w-6 h-6" />
            </div>
          </div>
          <div className="space-y-1.5">
            <div className="font-mono-data text-2xl sm:text-3xl font-extrabold text-primary">
              {profile.pharmacyHotline || 'Chưa cập nhật'}
            </div>
            <div className="flex items-center gap-2 text-base sm:text-lg text-on-surface-variant truncate">
              <Mail className="w-5 h-5 text-outline shrink-0" />
              <span className="truncate">{profile.pharmacyEmail || 'Chưa cập nhật email'}</span>
            </div>
          </div>
          <div className="pt-3 border-t border-surface-container flex items-center justify-between text-base sm:text-lg font-medium text-on-surface-variant">
            <span>MST:</span>
            <span className="font-mono-data font-bold text-on-surface">
              {profile.pharmacyTaxCode || 'Chưa cập nhật'}
            </span>
          </div>
        </div>
      </section>

      {/* About & Quick Access Grid */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        {/* Left: Core Values & Commitments (7 cols) */}
        <div
          style={{ '--stagger-delay': '320ms' } as React.CSSProperties}
          className="lg:col-span-7 bg-surface-lowest rounded-2xl p-6 sm:p-8 border border-border-hairline shadow-clinical space-y-6 animate-intro-reveal"
        >
          <div className="border-b border-surface-container pb-4">
            <h2 className="font-headline text-2xl sm:text-3xl font-extrabold text-on-surface">
              Giá trị cốt lõi &amp; Tiêu chuẩn hoạt động
            </h2>
            <p className="text-base sm:text-lg text-on-surface-variant mt-1">
              Quy trình vận hành chuẩn hóa giúp đảm bảo an toàn thuốc và trải nghiệm khách hàng
            </p>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-5">
            {CORE_PILLARS.map((pillar) => (
              <div
                key={pillar.title}
                className="group p-6 rounded-2xl bg-surface-low/70 border border-border-hairline/70 intro-card-hover hover:bg-surface-lowest space-y-3"
              >
                <div className={cn('w-14 h-14 rounded-xl flex items-center justify-center shrink-0 transition-transform duration-300 ease-out group-hover:scale-110 group-hover:-rotate-3', pillar.bg)}>
                  {pillar.icon}
                </div>
                <h3 className="font-headline text-xl sm:text-2xl font-bold text-on-surface leading-snug">
                  {pillar.title}
                </h3>
                <p className="text-base sm:text-lg text-on-surface-variant leading-relaxed">
                  {pillar.description}
                </p>
              </div>
            ))}
          </div>
        </div>

        {/* Right: Quick Access Navigation (5 cols) */}
        <div
          style={{ '--stagger-delay': '380ms' } as React.CSSProperties}
          className="lg:col-span-5 bg-surface-lowest rounded-2xl p-6 sm:p-8 border border-border-hairline shadow-clinical flex flex-col justify-between gap-6 animate-intro-reveal"
        >
          <div className="space-y-5">
            <div className="border-b border-surface-container pb-4">
              <h2 className="font-headline text-2xl sm:text-3xl font-extrabold text-on-surface">
                Truy cập nhanh chức năng
              </h2>
              <p className="text-base sm:text-lg text-on-surface-variant mt-1">
                Các phân hệ nghiệp vụ chính dành cho tài khoản của bạn
              </p>
            </div>

            <div className="space-y-3.5">
              {visibleQuickLinks.map((item) => (
                <button
                  key={item.to}
                  type="button"
                  onClick={() => navigate(item.to)}
                  className="w-full text-left px-5 py-4 rounded-2xl bg-surface-low hover:bg-surface-container/80 border border-transparent hover:border-primary/30 hover:shadow-sm hover:-translate-y-0.5 active:scale-[0.985] transition-all duration-200 flex items-center justify-between gap-4 cursor-pointer group"
                >
                  <div className="flex items-center gap-4 min-w-0">
                    <div className="w-12 h-12 rounded-xl bg-surface-lowest border border-border-hairline text-primary flex items-center justify-center shrink-0 transition-all duration-300 ease-out group-hover:scale-110 group-hover:bg-primary group-hover:text-white group-hover:border-primary">
                      {item.icon}
                    </div>
                    <div className="min-w-0">
                      <div className="text-lg sm:text-xl font-bold text-on-surface truncate">{item.title}</div>
                      <div className="text-sm sm:text-base text-on-surface-variant truncate mt-0.5">
                        {item.description}
                      </div>
                    </div>
                  </div>
                  <ArrowRight className="w-6 h-6 text-outline group-hover:text-primary group-hover:translate-x-1.5 transition-all duration-200 shrink-0" />
                </button>
              ))}
            </div>
          </div>

          <div className="px-5 py-4 rounded-2xl bg-surface-low border border-border-hairline flex items-center justify-between text-lg sm:text-xl">
            <span className="text-on-surface-variant font-semibold">Trạng thái hệ thống</span>
            <span className="inline-flex items-center gap-2.5 font-mono-data font-bold text-primary">
              <span className="w-3 h-3 rounded-full bg-tertiary animate-pulse-ring" />
              Sẵn sàng phục vụ
            </span>
          </div>
        </div>
      </section>
    </div>
  );
}
