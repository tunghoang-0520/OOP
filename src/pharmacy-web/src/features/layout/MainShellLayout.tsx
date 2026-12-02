import React, { useEffect, useRef, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import {
  AlertTriangle,
  Archive,
  BarChart3,
  Bell,
  Boxes,
  Camera,
  ChevronDown,
  CreditCard,
  DatabaseBackup,
  FileText,
  PackageCheck,
  Pill,
  RotateCcw,
  Settings,
  ShieldCheck,
  ShoppingCart,
  SlidersHorizontal,
  Tag,
  Trash2,
  Truck,
  TrendingUp,
  Users,
  Wallet,
  X,
} from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { apiPostForm, ApiError } from '../../lib/apiClient';
import { translateRole, type UserRole } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { AccountSettingsModal, type AccountSettingsTab } from '../auth/AccountSettingsModal';
import { usePharmacyProfile, type PharmacyProfileDto } from '../system/usePharmacyProfile';
import { getAllowedRolesFromMatrix, useRbacMatrix } from '../system/useRbacMatrix';

type GroupCode = 'SAL' | 'INV' | 'CAT' | 'RPT' | 'SYS';

interface NavSpec {
  featureKey: string;
  to: string;
  label: string;
  group: GroupCode;
  icon: React.ReactNode;
  roles: UserRole[];
}

interface SectionSpec {
  code: GroupCode;
  cluster: 'CORE' | 'MONITOR';
  title: string;
  subtitle: string;
  icon: React.ReactNode;
}

const NAV_ITEMS: NavSpec[] = [
  // 4. Quản lý bán thuốc (BFD)
  { featureKey: 'pos', to: '/pos', label: 'Bán thuốc', group: 'SAL', icon: <ShoppingCart className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'invoices', to: '/invoices', label: 'Quản lý Hóa đơn', group: 'SAL', icon: <FileText className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'returns', to: '/returns', label: 'Đổi trả', group: 'SAL', icon: <RotateCcw className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'customer-debt-payments', to: '/customer-debt-payments', label: 'Thu nợ Khách hàng', group: 'SAL', icon: <CreditCard className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'shifts', to: '/shifts', label: 'Quản lý Ca', group: 'SAL', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },

  // 3. Quản lý kho thuốc (BFD)
  { featureKey: 'imports', to: '/imports', label: 'Quản lý Nhập kho', group: 'INV', icon: <Archive className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'batches', to: '/batches', label: 'Quản lý Lô thuốc', group: 'INV', icon: <Boxes className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { featureKey: 'disposals', to: '/disposals', label: 'Kiểm kê & Xuất hủy', group: 'INV', icon: <Trash2 className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'debt-payments', to: '/debt-payments', label: 'Thanh toán Công nợ NCC', group: 'INV', icon: <CreditCard className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },

  // 2. Quản lý thông tin danh mục (BFD)
  { featureKey: 'drugs', to: '/drugs', label: 'Danh mục Thuốc', group: 'CAT', icon: <Pill className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { featureKey: 'suppliers', to: '/suppliers', label: 'Nhà cung cấp', group: 'CAT', icon: <Truck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'customers', to: '/customers', label: 'Khách hàng', group: 'CAT', icon: <Users className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },
  { featureKey: 'promotions', to: '/promotions', label: 'Khuyến mãi', group: 'CAT', icon: <Tag className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },
  { featureKey: 'prescription-templates', to: '/prescription-templates', label: 'Đơn thuốc mẫu', group: 'CAT', icon: <FileText className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },
  { featureKey: 'price-books', to: '/price-books', label: 'Bảng giá bán', group: 'CAT', icon: <Tag className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },

  // 5. Báo cáo thống kê (BFD)
  { featureKey: 'reports-revenue', to: '/reports/revenue', label: 'BC Doanh thu & Lợi nhuận', group: 'RPT', icon: <BarChart3 className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'reports-inventory', to: '/reports/inventory', label: 'BC Tồn kho & Cận date', group: 'RPT', icon: <PackageCheck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-procurement', to: '/reports/procurement', label: 'BC Nhập hàng & Công nợ', group: 'RPT', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-forecast', to: '/reports/forecast', label: 'Dự báo nhập hàng, xả kho', group: 'RPT', icon: <TrendingUp className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },

  // 1. Quản trị hệ thống (BFD)
  { featureKey: 'users', to: '/users', label: 'Quản lý Tài khoản', group: 'SYS', icon: <Users className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'permissions', to: '/permissions', label: 'Phân quyền', group: 'SYS', icon: <ShieldCheck className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'system-settings', to: '/system-settings', label: 'Quản lý Cấu hình', group: 'SYS', icon: <SlidersHorizontal className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'backup-restore', to: '/backup-restore', label: 'Sao lưu và Phục hồi', group: 'SYS', icon: <DatabaseBackup className="w-4 h-4" />, roles: ['Admin'] },
];

const SECTIONS: SectionSpec[] = [
  { code: 'SAL', cluster: 'CORE', title: 'Quản lý Bán thuốc', subtitle: 'POS, đơn thuốc, hoàn trả', icon: <ShoppingCart className="w-4 h-4" /> },
  { code: 'INV', cluster: 'CORE', title: 'Quản lý Kho thuốc', subtitle: 'Nhập kho, lô FEFO, hủy, công nợ', icon: <Boxes className="w-4 h-4" /> },
  { code: 'CAT', cluster: 'CORE', title: 'Quản lý Danh mục', subtitle: 'Thuốc, nhà CC, khách hàng, KM', icon: <Pill className="w-4 h-4" /> },
  { code: 'RPT', cluster: 'MONITOR', title: 'Báo cáo & Thống kê', subtitle: 'Doanh thu, tồn kho, công nợ, dự báo', icon: <BarChart3 className="w-4 h-4" /> },
  { code: 'SYS', cluster: 'MONITOR', title: 'Quản trị Hệ thống', subtitle: 'Tài khoản, phân quyền, cấu hình & VietQR', icon: <Settings className="w-4 h-4" /> },
];

export function MainShellLayout() {
  const { user, avatarUrl, logout } = useAuth();
  const { alerts } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { data: rbacMatrix } = useRbacMatrix();
  const navigate = useNavigate();
  const location = useLocation();
  const navRef = useRef<HTMLDivElement>(null);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [accountModalTab, setAccountModalTab] = useState<AccountSettingsTab | null>(null);
  const [openGroup, setOpenGroup] = useState<GroupCode | null>(null);

  const qc = useQueryClient();
  const isAdmin = user?.role === 'Admin';

  const logoUploadMutation = useMutation({
    mutationFn: (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<PharmacyProfileDto>('/api/system-settings/pharmacy-logo', formData);
    },
    onSuccess: () => {
      toast.success('Đã cập nhật logo nhà thuốc.');
      qc.invalidateQueries({ queryKey: ['pharmacy-profile'] });
      qc.invalidateQueries({ queryKey: ['system-settings'] });
    },
    onError: (e) => {
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tải lên logo nhà thuốc.');
    },
  });

  useEffect(() => {
    setOpenGroup(null);
  }, [location.pathname]);

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (navRef.current && !navRef.current.contains(e.target as Node)) {
        setOpenGroup(null);
      }
    };
    const handleEscape = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setOpenGroup(null);
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    window.addEventListener('keydown', handleEscape);
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      window.removeEventListener('keydown', handleEscape);
    };
  }, []);

  const handleLogout = async () => {
    await logout();
    navigate('/login', { replace: true });
  };

  const initials = (user?.fullName || 'PC')
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2)
    .map((p) => p[0]?.toUpperCase() ?? '')
    .join('');

  const criticalCount = alerts.filter((a) => a.severity === 'Critical').length;

  const handleGroupClick = (items: NavSpec[]) => {
    if (items.length > 0) {
      navigate(items[0].to);
      setOpenGroup(null);
    }
  };

  const renderTopSection = (sec: SectionSpec) => {
    const items = NAV_ITEMS.filter((i) => {
      if (i.group !== sec.code || !user) return false;
      const allowedRoles = getAllowedRolesFromMatrix(rbacMatrix?.entries, i.featureKey, i.roles) ?? i.roles;
      return allowedRoles.includes(user.role);
    });
    if (items.length === 0) return null;

    const hasActiveChild = items.some((i) => location.pathname.startsWith(i.to));
    const isOpen = items.length > 1 && openGroup === sec.code;
    const isSingleItem = items.length === 1;

    return (
      <div
        key={sec.code}
        className="relative"
        onMouseEnter={() => {
          if (items.length > 1) setOpenGroup(sec.code);
        }}
        onMouseLeave={() => setOpenGroup(null)}
      >
        <button
          type="button"
          onClick={() => handleGroupClick(items)}
          className={cn(
            'flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold transition-all cursor-pointer whitespace-nowrap',
            hasActiveChild
              ? 'bg-primary-container text-white shadow-xs'
              : isOpen
                ? 'bg-primary/10 text-primary'
                : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface'
          )}
        >
          <span className="shrink-0">{sec.icon}</span>
          <span>{sec.title}</span>
          {!isSingleItem && (
            <ChevronDown
              className={cn(
                'w-3.5 h-3.5 shrink-0 transition-transform duration-150',
                isOpen && 'rotate-180'
              )}
            />
          )}
        </button>

        {isOpen && (
          <div className="absolute left-0 top-full pt-1.5 z-50">
            <div className="w-60 bg-surface-lowest border border-border-hairline rounded-xl shadow-clinical-lg p-1.5 space-y-0.5">
              {items.map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  onClick={() => setOpenGroup(null)}
                  className={({ isActive }) =>
                    cn(
                      'flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs transition-all',
                      isActive
                        ? 'bg-primary-container text-white font-semibold shadow-xs'
                        : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface font-medium'
                    )
                  }
                >
                  <span className="shrink-0">{item.icon}</span>
                  <span className="truncate">{item.label}</span>
                </NavLink>
              ))}
            </div>
          </div>
        )}
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-surface flex flex-col">
      {/* Top Floating Header */}
      <header className="sticky top-0 h-16 glass-topbar border-b border-border-hairline/80 z-30 px-4 lg:px-5 flex items-center justify-between gap-3 shadow-[0_1px_8px_-2px_rgba(11,28,48,0.04)]">
        {/* Brand + Horizontal Function Tabs */}
        <div className="flex items-center gap-3 min-w-0 flex-1">
          <div className="flex items-center gap-2.5 shrink-0">
            {isAdmin ? (
              <label
                title="Bấm vào logo để đổi ảnh nhà thuốc (PNG/JPG/WEBP ≤ 2MB)"
                className="relative group/logo cursor-pointer shrink-0"
              >
                {pharmacyProfile.pharmacyLogoUrl ? (
                  <img
                    src={pharmacyProfile.pharmacyLogoUrl}
                    alt={pharmacyProfile.pharmacyName}
                    className="w-9 h-9 rounded-xl object-contain bg-white border border-border-hairline p-0.5 shadow-sm"
                  />
                ) : (
                  <div className="w-9 h-9 rounded-xl bg-primary flex items-center justify-center text-white shadow-sm">
                    <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                      <path d="M12 4v16M4 12h16" strokeLinecap="round" />
                    </svg>
                  </div>
                )}
                <span className="absolute inset-0 rounded-xl bg-black/45 text-white flex items-center justify-center opacity-0 group-hover/logo:opacity-100 transition-opacity">
                  <Camera className="w-4 h-4" />
                </span>
                <input
                  type="file"
                  accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
                  className="hidden"
                  disabled={logoUploadMutation.isPending}
                  onChange={(e) => {
                    const file = e.target.files?.[0];
                    if (file) {
                      if (file.size > 2 * 1024 * 1024) {
                        toast.error('Kích thước logo không được vượt quá 2 MB.');
                      } else {
                        logoUploadMutation.mutate(file);
                      }
                    }
                    e.target.value = '';
                  }}
                />
              </label>
            ) : (
              <button
                type="button"
                onClick={() => navigate('/')}
                title={`${pharmacyProfile.pharmacyName} — Tổng quan`}
                className="cursor-pointer shrink-0"
              >
                {pharmacyProfile.pharmacyLogoUrl ? (
                  <img
                    src={pharmacyProfile.pharmacyLogoUrl}
                    alt={pharmacyProfile.pharmacyName}
                    className="w-9 h-9 rounded-xl object-contain bg-white border border-border-hairline p-0.5 shadow-sm"
                  />
                ) : (
                  <div className="w-9 h-9 rounded-xl bg-primary flex items-center justify-center text-white shadow-sm">
                    <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                      <path d="M12 4v16M4 12h16" strokeLinecap="round" />
                    </svg>
                  </div>
                )}
              </button>
            )}
            <button
              type="button"
              onClick={() => navigate('/')}
              title={`${pharmacyProfile.pharmacyName} — Tổng quan`}
              className="hidden xl:flex flex-col min-w-0 text-left hover:opacity-80 transition-opacity cursor-pointer"
            >
              <span className="font-headline text-sm font-bold text-primary leading-tight truncate max-w-[160px]">
                {pharmacyProfile.pharmacyName}
              </span>
              <span className="text-[10px] font-bold uppercase tracking-wider text-on-surface-variant truncate">
                {pharmacyProfile.gppCertificateNumber
                  ? `GPP: ${pharmacyProfile.gppCertificateNumber}`
                  : 'Nhà thuốc GPP'}
              </span>
            </button>
          </div>

          <div className="h-6 w-px bg-outline-variant/60 hidden md:block shrink-0" />

          <nav ref={navRef} className="flex items-center gap-1 flex-nowrap">
            {SECTIONS.map(renderTopSection)}
          </nav>
        </div>

        <div className="flex items-center gap-3 shrink-0">
            <button
              type="button"
              onClick={() => setDrawerOpen(true)}
              title="Cảnh báo tồn kho & cận date"
              className="relative p-2 rounded-lg text-on-surface-variant hover:text-on-surface hover:bg-surface-low transition-colors cursor-pointer"
            >
              <Bell className="w-5 h-5" />
              {alerts.length > 0 && (
                <span
                  className={cn(
                    'absolute -top-0.5 -right-0.5 min-w-[18px] h-[18px] px-1 rounded-full text-[10px] font-bold text-white flex items-center justify-center ring-2 ring-surface-lowest',
                    criticalCount > 0 ? 'bg-error' : 'bg-warning'
                  )}
                >
                  {alerts.length}
                </span>
              )}
            </button>

            <div className="h-6 w-px bg-outline-variant/60" />

            <button
              type="button"
              onClick={() => setAccountModalTab('profile')}
              title="Quản lý tài khoản cá nhân"
              className="flex items-center gap-2.5 px-2 py-1.5 rounded-xl border border-transparent hover:bg-surface-low hover:border-border-hairline transition-all cursor-pointer"
            >
              <div className="text-right hidden sm:block">
                <div className="text-xs font-bold text-on-surface leading-tight">{user?.fullName}</div>
                <div className="text-[11px] font-medium text-primary">{translateRole(user?.role)}</div>
              </div>
              <div className="w-9 h-9 rounded-full bg-surface-low border-2 border-primary/25 flex items-center justify-center text-xs font-bold text-primary relative shrink-0 overflow-hidden">
                {avatarUrl ? (
                  <img src={avatarUrl} alt={user?.fullName ?? 'Avatar'} className="w-full h-full object-cover" />
                ) : (
                  initials
                )}
                <span className="absolute bottom-0 right-0 w-2.5 h-2.5 rounded-full bg-tertiary ring-2 ring-surface-lowest" />
              </div>
            </button>
          </div>
        </header>

      {/* Main Workspace */}
      <main className="flex-1 p-6 max-w-[1600px] w-full mx-auto" key={location.pathname}>
        <Outlet />
      </main>

      {/* Alert Slide-Over Drawer (Observer Realtime) */}
      {drawerOpen && (
        <div className="fixed inset-0 z-50 flex justify-end bg-slate-900/25 backdrop-blur-[1px]">
          <div className="w-full max-w-md bg-surface-lowest h-full shadow-clinical-lg border-l border-border-hairline flex flex-col">
            <div className="px-5 py-4 border-b border-surface-container flex items-center justify-between">
              <div>
                <h3 className="font-headline text-sm font-bold text-primary uppercase tracking-wide">
                  Cảnh báo Tồn kho & Cận date
                </h3>
                <p className="text-xs text-outline mt-0.5">
                  Đồng bộ thời gian thực từ LowStock & NearExpiry Observer
                </p>
              </div>
              <button
                type="button"
                onClick={() => setDrawerOpen(false)}
                className="p-1.5 rounded-lg text-outline hover:bg-surface-low cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
            <div className="flex-1 overflow-y-auto p-4 space-y-2.5 bg-surface">
              {alerts.length === 0 ? (
                <div className="text-center py-12 text-sm text-outline">
                  Hiện chưa có cảnh báo tồn kho hay cận date.
                </div>
              ) : (
                alerts.map((a, idx) => (
                  <div
                    key={`${a.category}-${a.drugId}-${idx}`}
                    className={cn(
                      'p-3 rounded-xl border text-xs',
                      a.severity === 'Critical'
                        ? 'bg-rose-50/70 border-rose-200 text-on-error-container'
                        : 'bg-warning-soft border-warning-border text-warning-text'
                    )}
                  >
                    <div className="flex items-center gap-1.5 font-bold">
                      <AlertTriangle className="w-3.5 h-3.5 shrink-0" />
                      <span>{a.title}</span>
                    </div>
                    <p className="mt-1 text-on-surface-variant">{a.message}</p>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      )}

      <AccountSettingsModal
        open={accountModalTab !== null}
        initialTab={accountModalTab ?? 'profile'}
        onClose={() => setAccountModalTab(null)}
        onLogout={handleLogout}
      />
    </div>
  );
}
