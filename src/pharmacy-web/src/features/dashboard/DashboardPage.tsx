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
    icon: <ShoppingCart className="w-4 h-4" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    title: 'Quản lý Lô thuốc',
    description: 'Theo dõi tồn kho theo lô, hạn dùng FEFO & cảnh báo cận date',
    to: '/batches',
    icon: <Boxes className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    title: 'Quản lý Danh mục Thuốc',
    description: 'Tra cứu biệt dược, hoạt chất, đơn vị quy đổi & giá niêm yết',
    to: '/drugs',
    icon: <Pill className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    title: 'Báo cáo Doanh thu & Lợi nhuận',
    description: 'Thống kê doanh thu, lợi nhuận gộp & hiệu quả kinh doanh',
    to: '/reports/revenue',
    icon: <BarChart3 className="w-4 h-4" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    title: 'Báo cáo Tồn kho & Cận date',
    description: 'Kiểm soát giá trị tồn kho, định mức an toàn & hàng sắp hết hạn',
    to: '/reports/inventory',
    icon: <CheckCircle2 className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager'],
  },
  {
    title: 'Cấu hình Thông tin Nhà thuốc',
    description: 'Cập nhật tên, địa chỉ, hotline, giấy phép GPP & dược sĩ phụ trách',
    to: '/system-settings',
    icon: <Settings className="w-4 h-4" />,
    roles: ['Admin'],
  },
];

const CORE_PILLARS = [
  {
    title: 'Thuốc chính hãng 100%',
    description: 'Nguồn gốc minh bạch từ các công ty dược phẩm uy tín, đầy đủ hóa đơn và chứng từ kiểm định chất lượng.',
    icon: <ShieldCheck className="w-5 h-5 text-primary" />,
    bg: 'bg-primary/10',
  },
  {
    title: 'Kiểm soát lô & hạn dùng FEFO',
    description: 'Quản lý chặt chẽ từng lô nhập, ưu tiên xuất trước các lô có hạn sử dụng gần hơn nhằm đảm bảo an toàn.',
    icon: <Boxes className="w-5 h-5 text-tertiary" />,
    bg: 'bg-tertiary/10',
  },
  {
    title: 'Bảo quản đạt chuẩn GSP / GPP',
    description: 'Theo dõi điều kiện nhiệt độ, độ ẩm tiêu chuẩn giúp giữ nguyên vẹn chất lượng và hoạt lực của thuốc.',
    icon: <HeartPulse className="w-5 h-5 text-primary" />,
    bg: 'bg-secondary-fixed/50',
  },
  {
    title: 'Tư vấn dược lâm sàng tận tâm',
    description: 'Đội ngũ dược sĩ chuyên môn cao hỗ trợ tra cứu tương tác thuốc, hướng dẫn sử dụng đúng liều, an toàn.',
    icon: <Stethoscope className="w-5 h-5 text-primary" />,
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
    <div className="space-y-6">
      {/* Hero Intro Banner */}
      <section
        className="group rounded-3xl p-7 sm:p-8 border border-border-hairline shadow-clinical-lg relative overflow-hidden animate-intro-reveal"
        style={{ background: 'linear-gradient(135deg, #eff4ff 0%, #e4edff 48%, #d4f7ee 100%)' }}
      >
        {/* Ambient Decorative Effects */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-20 -right-16 w-72 h-72 rounded-full bg-primary/15 blur-3xl animate-float-slow"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-24 -left-12 w-64 h-64 rounded-full bg-secondary-container/45 blur-3xl animate-float-reverse"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 intro-dot-grid opacity-45 [mask-image:radial-gradient(ellipse_at_top_right,black,transparent_75%)]"
        />

        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-7 relative z-10">
          <div className="flex flex-col sm:flex-row items-start gap-5 max-w-3xl">
            {profile.pharmacyLogoUrl ? (
              <img
                src={profile.pharmacyLogoUrl}
                alt={profile.pharmacyName}
                className="w-20 h-20 rounded-2xl object-contain bg-white/95 border border-border-hairline p-2 shadow-sm shrink-0 transition-transform duration-300 group-hover:scale-105"
              />
            ) : (
              <div className="w-20 h-20 rounded-2xl btn-primary-gradient text-white flex items-center justify-center shrink-0 transition-transform duration-300 group-hover:scale-105">
                <ShieldCheck className="w-10 h-10" />
              </div>
            )}

            <div className="space-y-2.5">
              <div className="flex flex-wrap items-center gap-2.5">
                <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-primary text-white text-xs sm:text-[13px] font-semibold tracking-wide shadow-xs">
                  <Sparkles className="w-3.5 h-3.5" />
                  GIỚI THIỆU NHÀ THUỐC
                </span>
                <span className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-surface-lowest/95 backdrop-blur-xs text-primary border border-border-hairline font-mono-data text-xs sm:text-[13px] font-semibold shadow-2xs">
                  <span className="w-2.5 h-2.5 rounded-full bg-tertiary animate-pulse-ring" />
                  Đạt chuẩn Thực hành tốt Nhà thuốc (GPP)
                </span>
              </div>

              <h1 className="font-headline text-2xl sm:text-3xl lg:text-[2.15rem] font-extrabold text-on-surface tracking-tight leading-tight">
                {profile.pharmacyName}
              </h1>

              <p className="text-[15px] sm:text-base text-on-surface-variant leading-relaxed max-w-2xl">
                Hệ thống nhà thuốc chuyên nghiệp cam kết cung ứng thuốc chính hãng, nguồn gốc minh bạch,
                bảo quản theo tiêu chuẩn GSP và tư vấn sử dụng thuốc an toàn, hiệu quả cho cộng đồng.
              </p>
            </div>
          </div>

          <div className="flex flex-col sm:flex-row lg:flex-col items-stretch sm:items-center lg:items-end gap-3 shrink-0">
            {user && (
              <div className="px-4 py-2.5 rounded-2xl bg-surface-lowest/85 backdrop-blur-md border border-border-hairline/90 shadow-2xs text-left lg:text-right">
                <div className="text-xs sm:text-sm text-outline font-medium">
                  Xin chào, <span className="font-bold text-on-surface">{user.fullName}</span>
                </div>
                <div className="text-xs font-mono-data font-semibold text-primary mt-0.5">
                  Vai trò: {translateRole(user.role)}
                </div>
              </div>
            )}

            <div className="flex flex-wrap items-center gap-2.5">
              <button
                type="button"
                onClick={() => navigate(primaryAction.to)}
                className="group/btn btn-shine btn-primary-gradient inline-flex items-center justify-center gap-2 px-5 py-2.5 rounded-xl text-white text-sm font-semibold cursor-pointer"
              >
                <span>{primaryAction.label}</span>
                <ArrowRight className="w-4 h-4 transition-transform duration-200 group-hover/btn:translate-x-1" />
              </button>
              {isAdmin && (
                <button
                  type="button"
                  onClick={() => navigate('/system-settings')}
                  className="inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-xl bg-surface-lowest/95 backdrop-blur-xs text-on-surface border border-border-hairline text-sm font-semibold hover:bg-surface-low hover:border-primary/30 transition-all cursor-pointer shadow-2xs"
                >
                  <Settings className="w-4 h-4 text-primary" />
                  <span>Cập nhật thông tin</span>
                </button>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* 4 Pharmacy Info Cards */}
      <section className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Card 1: Chief Pharmacist */}
        <div
          style={{ '--stagger-delay': '80ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical hover:-translate-y-1 hover:shadow-md hover:border-primary/30 transition-all duration-300 flex flex-col justify-between gap-3.5 animate-intro-reveal"
        >
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wider text-outline">
              Dược sĩ phụ trách
            </span>
            <div className="w-9 h-9 rounded-xl bg-primary/10 text-primary flex items-center justify-center transition-transform duration-300 group-hover:scale-110">
              <UserCheck className="w-4.5 h-4.5" />
            </div>
          </div>
          <div>
            <div className={cn('font-headline text-base sm:text-lg font-bold text-on-surface', isLoading && 'animate-pulse')}>
              {profile.chiefPharmacistName || 'Chưa cập nhật'}
            </div>
            <p className="text-[13px] text-on-surface-variant mt-1 leading-relaxed">
              Chịu trách nhiệm chuyên môn dược &amp; tư vấn lâm sàng
            </p>
          </div>
          <div className="pt-2.5 border-t border-surface-container flex items-center gap-1.5 text-xs font-medium text-primary">
            <Award className="w-4 h-4 shrink-0" />
            <span>Dược sĩ Đại học phụ trách chuyên môn</span>
          </div>
        </div>

        {/* Card 2: GPP & Business License */}
        <div
          style={{ '--stagger-delay': '140ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical hover:-translate-y-1 hover:shadow-md hover:border-primary/30 transition-all duration-300 flex flex-col justify-between gap-3.5 animate-intro-reveal"
        >
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wider text-outline">
              Pháp lý &amp; Chứng nhận
            </span>
            <div className="w-9 h-9 rounded-xl bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-300 group-hover:scale-110">
              <FileBadge2 className="w-4.5 h-4.5" />
            </div>
          </div>
          <div className="space-y-1">
            <div className="font-mono-data text-base font-bold text-on-surface">
              {profile.gppCertificateNumber || 'Đạt chuẩn GPP'}
            </div>
            <p className="text-[13px] text-on-surface-variant">
              Số GCN GPP: <span className="font-mono-data font-semibold">{profile.gppCertificateNumber || 'Chưa cập nhật'}</span>
            </p>
          </div>
          <div className="pt-2.5 border-t border-surface-container flex items-center gap-1.5 text-xs font-medium text-on-surface-variant">
            <Building2 className="w-4 h-4 text-outline shrink-0" />
            <span className="truncate">
              GPKD: <span className="font-mono-data font-semibold text-on-surface">{profile.businessLicenseNumber || 'Chưa cập nhật'}</span>
            </span>
          </div>
        </div>

        {/* Card 3: Address & Opening Hours */}
        <div
          style={{ '--stagger-delay': '200ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical hover:-translate-y-1 hover:shadow-md hover:border-primary/30 transition-all duration-300 flex flex-col justify-between gap-3.5 animate-intro-reveal"
        >
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wider text-outline">
              Địa chỉ cơ sở
            </span>
            <div className="w-9 h-9 rounded-xl bg-surface-container text-primary flex items-center justify-center transition-transform duration-300 group-hover:scale-110">
              <MapPin className="w-4.5 h-4.5" />
            </div>
          </div>
          <div>
            <div className="text-base font-bold text-on-surface leading-snug">
              {profile.pharmacyAddress || 'Chưa cập nhật địa chỉ'}
            </div>
          </div>
          <div className="pt-2.5 border-t border-surface-container flex items-center gap-1.5 text-xs font-medium text-on-surface-variant">
            <Clock className="w-4 h-4 text-primary shrink-0" />
            <span>Mở cửa: 07:00 – 22:00 (Thứ 2 – Chủ nhật)</span>
          </div>
        </div>

        {/* Card 4: Contact & Tax Code */}
        <div
          style={{ '--stagger-delay': '260ms' } as React.CSSProperties}
          className="group bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical hover:-translate-y-1 hover:shadow-md hover:border-primary/30 transition-all duration-300 flex flex-col justify-between gap-3.5 animate-intro-reveal"
        >
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wider text-outline">
              Liên hệ &amp; Mã số thuế
            </span>
            <div className="w-9 h-9 rounded-xl bg-secondary-fixed/60 text-primary flex items-center justify-center transition-transform duration-300 group-hover:scale-110">
              <Phone className="w-4.5 h-4.5" />
            </div>
          </div>
          <div className="space-y-1">
            <div className="font-mono-data text-lg font-bold text-primary">
              {profile.pharmacyHotline || 'Chưa cập nhật'}
            </div>
            <div className="flex items-center gap-1.5 text-[13px] text-on-surface-variant truncate">
              <Mail className="w-3.5 h-3.5 text-outline shrink-0" />
              <span className="truncate">{profile.pharmacyEmail || 'Chưa cập nhật email'}</span>
            </div>
          </div>
          <div className="pt-2.5 border-t border-surface-container flex items-center justify-between text-xs font-medium text-on-surface-variant">
            <span>Mã số thuế:</span>
            <span className="font-mono-data font-semibold text-on-surface">
              {profile.pharmacyTaxCode || 'Chưa cập nhật'}
            </span>
          </div>
        </div>
      </section>

      {/* About & Quick Access Grid */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-5">
        {/* Left: Core Values & Commitments (7 cols) */}
        <div
          style={{ '--stagger-delay': '320ms' } as React.CSSProperties}
          className="lg:col-span-7 bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical space-y-4 animate-intro-reveal"
        >
          <div className="flex items-center justify-between border-b border-surface-container pb-3.5">
            <div>
              <h2 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                Giá trị cốt lõi &amp; Tiêu chuẩn hoạt động
              </h2>
              <p className="text-sm text-on-surface-variant mt-0.5">
                Quy trình vận hành chuẩn hóa giúp đảm bảo an toàn thuốc và trải nghiệm khách hàng
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            {CORE_PILLARS.map((pillar) => (
              <div
                key={pillar.title}
                className="group p-4 rounded-xl bg-surface-low/70 border border-border-hairline/70 hover:-translate-y-0.5 hover:bg-surface-lowest hover:shadow-sm hover:border-primary/25 transition-all duration-200 space-y-2.5"
              >
                <div className={cn('w-10 h-10 rounded-xl flex items-center justify-center transition-transform duration-200 group-hover:scale-105', pillar.bg)}>
                  {pillar.icon}
                </div>
                <h3 className="font-headline text-[15px] font-bold text-on-surface">{pillar.title}</h3>
                <p className="text-[13px] text-on-surface-variant leading-relaxed">{pillar.description}</p>
              </div>
            ))}
          </div>
        </div>

        {/* Right: Quick Access Navigation (5 cols) */}
        <div
          style={{ '--stagger-delay': '380ms' } as React.CSSProperties}
          className="lg:col-span-5 bg-surface-lowest rounded-2xl p-6 border border-border-hairline shadow-clinical flex flex-col justify-between gap-4 animate-intro-reveal"
        >
          <div className="space-y-3.5">
            <div className="border-b border-surface-container pb-3.5">
              <h2 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                Truy cập nhanh chức năng
              </h2>
              <p className="text-sm text-on-surface-variant mt-0.5">
                Các phân hệ nghiệp vụ chính dành cho tài khoản của bạn
              </p>
            </div>

            <div className="space-y-2.5">
              {visibleQuickLinks.map((item) => (
                <button
                  key={item.to}
                  type="button"
                  onClick={() => navigate(item.to)}
                  className="w-full text-left p-3.5 rounded-xl bg-surface-low hover:bg-surface-container/75 border border-transparent hover:border-primary/25 hover:shadow-2xs transition-all flex items-center justify-between gap-3 cursor-pointer group"
                >
                  <div className="flex items-center gap-3.5 min-w-0">
                    <div className="w-10 h-10 rounded-xl bg-surface-lowest border border-border-hairline text-primary flex items-center justify-center shrink-0 transition-transform duration-200 group-hover:scale-105">
                      {item.icon}
                    </div>
                    <div className="min-w-0">
                      <div className="text-sm font-bold text-on-surface truncate">{item.title}</div>
                      <div className="text-xs text-on-surface-variant truncate mt-0.5">
                        {item.description}
                      </div>
                    </div>
                  </div>
                  <ArrowRight className="w-4 h-4 text-outline group-hover:text-primary group-hover:translate-x-1 transition-all shrink-0" />
                </button>
              ))}
            </div>
          </div>

          <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline flex items-center justify-between text-xs sm:text-sm">
            <span className="text-on-surface-variant font-medium">Trạng thái hệ thống</span>
            <span className="inline-flex items-center gap-2 font-mono-data font-semibold text-primary">
              <span className="w-2.5 h-2.5 rounded-full bg-tertiary animate-pulse-ring" />
              Sẵn sàng phục vụ
            </span>
          </div>
        </div>
      </section>
    </div>
  );
}
