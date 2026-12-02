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
    title: 'Danh mục Thuốc',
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
    <div className="space-y-5 animate-fade-slide-in">
      {/* Hero Intro Banner */}
      <section
        className="rounded-2xl p-6 border border-border-hairline shadow-clinical relative overflow-hidden"
        style={{ background: 'linear-gradient(135deg, #eff4ff 0%, #e5eeff 52%, #d9f9f1 100%)' }}
      >
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-6 relative">
          <div className="flex items-start gap-4 max-w-3xl">
            {profile.pharmacyLogoUrl ? (
              <img
                src={profile.pharmacyLogoUrl}
                alt={profile.pharmacyName}
                className="w-16 h-16 rounded-2xl object-contain bg-white border border-border-hairline p-1.5 shadow-sm shrink-0"
              />
            ) : (
              <div className="w-16 h-16 rounded-2xl bg-primary text-white flex items-center justify-center shrink-0 shadow-sm">
                <ShieldCheck className="w-8 h-8" />
              </div>
            )}

            <div className="space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-primary text-white text-[11px] font-semibold tracking-wide">
                  <Sparkles className="w-3 h-3" />
                  GIỚI THIỆU NHÀ THUỐC
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-surface-lowest text-primary border border-border-hairline font-mono-data text-[11px] font-semibold">
                  <span className="w-2 h-2 rounded-full bg-tertiary" />
                  Đạt chuẩn Thực hành tốt Nhà thuốc (GPP)
                </span>
              </div>

              <h1 className="font-headline text-xl sm:text-2xl font-bold text-on-surface tracking-tight">
                {profile.pharmacyName}
              </h1>

              <p className="text-sm text-on-surface-variant leading-relaxed">
                Hệ thống nhà thuốc chuyên nghiệp cam kết cung ứng thuốc chính hãng, nguồn gốc minh bạch,
                bảo quản theo tiêu chuẩn GSP và tư vấn sử dụng thuốc an toàn, hiệu quả cho cộng đồng.
              </p>
            </div>
          </div>

          <div className="flex flex-col sm:flex-row lg:flex-col items-stretch sm:items-center lg:items-end gap-2.5 shrink-0">
            {user && (
              <div className="px-3.5 py-2 rounded-xl bg-surface-lowest/90 border border-border-hairline text-left lg:text-right">
                <div className="text-[11px] text-outline font-medium">
                  Xin chào, <span className="font-semibold text-on-surface">{user.fullName}</span>
                </div>
                <div className="text-[11px] font-mono-data font-semibold text-primary">
                  Vai trò: {translateRole(user.role)}
                </div>
              </div>
            )}

            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={() => navigate(primaryAction.to)}
                className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded-xl bg-primary text-white text-xs font-semibold hover:bg-primary-container transition-colors shadow-xs cursor-pointer"
              >
                <span>{primaryAction.label}</span>
                <ArrowRight className="w-3.5 h-3.5" />
              </button>
              {isAdmin && (
                <button
                  type="button"
                  onClick={() => navigate('/system-settings')}
                  className="inline-flex items-center justify-center gap-1.5 px-3.5 py-2 rounded-xl bg-surface-lowest text-on-surface border border-border-hairline text-xs font-semibold hover:bg-surface-low transition-colors cursor-pointer"
                >
                  <Settings className="w-3.5 h-3.5 text-primary" />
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
        <div className="bg-surface-lowest rounded-2xl p-4 border border-border-hairline shadow-clinical flex flex-col justify-between gap-3">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
              Dược sĩ phụ trách
            </span>
            <div className="w-8 h-8 rounded-lg bg-primary/10 text-primary flex items-center justify-center">
              <UserCheck className="w-4 h-4" />
            </div>
          </div>
          <div>
            <div className={cn('font-headline text-base font-bold text-on-surface', isLoading && 'animate-pulse')}>
              {profile.chiefPharmacistName || 'Chưa cập nhật'}
            </div>
            <p className="text-xs text-on-surface-variant mt-1">
              Chịu trách nhiệm chuyên môn dược &amp; tư vấn lâm sàng
            </p>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-medium text-primary">
            <Award className="w-3.5 h-3.5 shrink-0" />
            <span>Dược sĩ Đại học phụ trách chuyên môn</span>
          </div>
        </div>

        {/* Card 2: GPP & Business License */}
        <div className="bg-surface-lowest rounded-2xl p-4 border border-border-hairline shadow-clinical flex flex-col justify-between gap-3">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
              Pháp lý &amp; Chứng nhận
            </span>
            <div className="w-8 h-8 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center">
              <FileBadge2 className="w-4 h-4" />
            </div>
          </div>
          <div className="space-y-1">
            <div className="font-mono-data text-sm font-bold text-on-surface">
              {profile.gppCertificateNumber || 'Đạt chuẩn GPP'}
            </div>
            <p className="text-xs text-on-surface-variant">
              Số GCN GPP: <span className="font-mono-data font-semibold">{profile.gppCertificateNumber || 'Chưa cập nhật'}</span>
            </p>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-medium text-on-surface-variant">
            <Building2 className="w-3.5 h-3.5 text-outline shrink-0" />
            <span className="truncate">
              GPKD: <span className="font-mono-data font-semibold text-on-surface">{profile.businessLicenseNumber || 'Chưa cập nhật'}</span>
            </span>
          </div>
        </div>

        {/* Card 3: Address & Opening Hours */}
        <div className="bg-surface-lowest rounded-2xl p-4 border border-border-hairline shadow-clinical flex flex-col justify-between gap-3">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
              Địa chỉ cơ sở
            </span>
            <div className="w-8 h-8 rounded-lg bg-surface-container text-primary flex items-center justify-center">
              <MapPin className="w-4 h-4" />
            </div>
          </div>
          <div>
            <div className="text-sm font-bold text-on-surface leading-snug">
              {profile.pharmacyAddress || 'Chưa cập nhật địa chỉ'}
            </div>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center gap-1.5 text-[11px] font-medium text-on-surface-variant">
            <Clock className="w-3.5 h-3.5 text-primary shrink-0" />
            <span>Mở cửa: 07:00 – 22:00 (Thứ 2 – Chủ nhật)</span>
          </div>
        </div>

        {/* Card 4: Contact & Tax Code */}
        <div className="bg-surface-lowest rounded-2xl p-4 border border-border-hairline shadow-clinical flex flex-col justify-between gap-3">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
              Liên hệ &amp; Mã số thuế
            </span>
            <div className="w-8 h-8 rounded-lg bg-secondary-fixed/60 text-primary flex items-center justify-center">
              <Phone className="w-4 h-4" />
            </div>
          </div>
          <div className="space-y-1">
            <div className="font-mono-data text-base font-bold text-primary">
              {profile.pharmacyHotline || 'Chưa cập nhật'}
            </div>
            <div className="flex items-center gap-1.5 text-xs text-on-surface-variant truncate">
              <Mail className="w-3.5 h-3.5 text-outline shrink-0" />
              <span className="truncate">{profile.pharmacyEmail || 'Chưa cập nhật email'}</span>
            </div>
          </div>
          <div className="pt-2 border-t border-surface-container flex items-center justify-between text-[11px] font-medium text-on-surface-variant">
            <span>Mã số thuế:</span>
            <span className="font-mono-data font-semibold text-on-surface">
              {profile.pharmacyTaxCode || 'Chưa cập nhật'}
            </span>
          </div>
        </div>
      </section>

      {/* About & Quick Access Grid */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-4">
        {/* Left: Core Values & Commitments (7 cols) */}
        <div className="lg:col-span-7 bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical space-y-4">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div>
              <h2 className="font-headline text-sm font-bold text-on-surface">
                Giá trị cốt lõi &amp; Tiêu chuẩn hoạt động
              </h2>
              <p className="text-xs text-on-surface-variant mt-0.5">
                Quy trình vận hành chuẩn hóa giúp đảm bảo an toàn thuốc và trải nghiệm khách hàng
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
            {CORE_PILLARS.map((pillar) => (
              <div
                key={pillar.title}
                className="p-4 rounded-xl bg-surface-low/70 border border-border-hairline/70 space-y-2"
              >
                <div className={cn('w-9 h-9 rounded-xl flex items-center justify-center', pillar.bg)}>
                  {pillar.icon}
                </div>
                <h3 className="font-headline text-sm font-bold text-on-surface">{pillar.title}</h3>
                <p className="text-xs text-on-surface-variant leading-relaxed">{pillar.description}</p>
              </div>
            ))}
          </div>
        </div>

        {/* Right: Quick Access Navigation (5 cols) */}
        <div className="lg:col-span-5 bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between gap-4">
          <div className="space-y-3">
            <div className="border-b border-surface-container pb-3">
              <h2 className="font-headline text-sm font-bold text-on-surface">
                Truy cập nhanh chức năng
              </h2>
              <p className="text-xs text-on-surface-variant mt-0.5">
                Các phân hệ nghiệp vụ chính dành cho tài khoản của bạn
              </p>
            </div>

            <div className="space-y-2">
              {visibleQuickLinks.map((item) => (
                <button
                  key={item.to}
                  type="button"
                  onClick={() => navigate(item.to)}
                  className="w-full text-left p-3 rounded-xl bg-surface-low hover:bg-surface-container/70 border border-transparent hover:border-border-hairline transition-all flex items-center justify-between gap-3 cursor-pointer group"
                >
                  <div className="flex items-center gap-3 min-w-0">
                    <div className="w-9 h-9 rounded-lg bg-surface-lowest border border-border-hairline text-primary flex items-center justify-center shrink-0">
                      {item.icon}
                    </div>
                    <div className="min-w-0">
                      <div className="text-xs font-bold text-on-surface truncate">{item.title}</div>
                      <div className="text-[11px] text-on-surface-variant truncate mt-0.5">
                        {item.description}
                      </div>
                    </div>
                  </div>
                  <ArrowRight className="w-4 h-4 text-outline group-hover:text-primary group-hover:translate-x-0.5 transition-all shrink-0" />
                </button>
              ))}
            </div>
          </div>

          <div className="p-3 rounded-xl bg-surface-low border border-border-hairline flex items-center justify-between text-xs">
            <span className="text-on-surface-variant font-medium">Trạng thái hệ thống</span>
            <span className="inline-flex items-center gap-1.5 font-mono-data font-semibold text-primary">
              <span className="w-2 h-2 rounded-full bg-tertiary animate-pulse" />
              Sẵn sàng phục vụ
            </span>
          </div>
        </div>
      </section>
    </div>
  );
}
