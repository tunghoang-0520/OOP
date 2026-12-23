import React, { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  Archive,
  BarChart3,
  Bell,
  Boxes,
  ChevronDown,
  ClipboardList,
  CreditCard,
  FileText,
  KeyRound,
  LogOut,
  PackageCheck,
  Pill,
  RefreshCw,
  RotateCcw,
  Settings,
  ShieldCheck,
  ShoppingCart,
  Tag,
  Trash2,
  TrendingUp,
  Truck,
  User,
  Users,
  Wallet,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { formatDateTime, translateRole, type UserRole } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { usePharmacyProfile } from '../system/usePharmacyProfile';
import { getAllowedRolesFromMatrix, useRbacMatrix } from '../system/useRbacMatrix';

type GroupCode = 'SAL' | 'INV' | 'CAT' | 'RPT' | 'SYS';

interface NavSpec {
  featureKey: string;
  to: string;
  label: string;
  group: GroupCode;
  subGroup?: string;
  icon: React.ReactNode;
  roles: UserRole[];
}

interface SectionSpec {
  code: GroupCode;
  cluster: 'CORE' | 'MONITOR';
  title: string;
  shortTitle: string;
  compactTitle?: string;
  subtitle: string;
  icon: React.ReactNode;
}

const NAV_ITEMS: NavSpec[] = [
  // 4. Quản lý bán thuốc (BFD)
  { featureKey: 'pos', to: '/pos', label: 'Bán thuốc', group: 'SAL', icon: <ShoppingCart className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'invoices', to: '/invoices', label: 'Quản lý Hóa đơn', group: 'SAL', icon: <FileText className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'returns', to: '/returns', label: 'Trả hàng', group: 'SAL', icon: <RotateCcw className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },

  // 3. Quản lý kho thuốc (BFD)
  { featureKey: 'imports', to: '/imports', label: 'Quản lý Nhập kho', group: 'INV', icon: <Archive className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'batches', to: '/batches', label: 'Quản lý Lô thuốc', group: 'INV', icon: <Boxes className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { featureKey: 'disposals', to: '/disposals', label: 'Kiểm kê và Xuất hủy', group: 'INV', icon: <Trash2 className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'debt-payments', to: '/debt-payments', label: 'Thanh toán Công nợ', group: 'INV', icon: <CreditCard className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },

  // 2. Quản lý thông tin danh mục (BFD)
  { featureKey: 'drugs', to: '/drugs', label: 'Quản lý Danh mục Thuốc', group: 'CAT', icon: <Pill className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { featureKey: 'suppliers', to: '/suppliers', label: 'Quản lý Nhà cung cấp', group: 'CAT', icon: <Truck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'customers', to: '/customers', label: 'Quản lý Khách hàng', group: 'CAT', icon: <Users className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },
  { featureKey: 'promotions', to: '/promotions', label: 'Quản lý Khuyến mãi', group: 'CAT', icon: <Tag className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },

  // 5. Báo cáo & Thống kê (BC01–BC05)
  { featureKey: 'reports-inventory', to: '/reports/inventory', label: 'Báo cáo Tồn kho', group: 'RPT', subGroup: 'Báo cáo Kho', icon: <PackageCheck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-procurement', to: '/reports/procurement', label: 'Báo cáo Nhập hàng', group: 'RPT', subGroup: 'Báo cáo Kho', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-revenue', to: '/reports/revenue', label: 'Báo cáo Doanh thu', group: 'RPT', subGroup: 'Báo cáo Doanh thu', icon: <BarChart3 className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'reports-prescriptions', to: '/reports/prescriptions', label: 'Báo cáo Đơn thuốc', group: 'RPT', subGroup: 'Báo cáo Doanh thu', icon: <ClipboardList className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'reports-profit', to: '/reports/profit', label: 'Báo cáo Lợi nhuận', group: 'RPT', subGroup: 'Báo cáo Doanh thu', icon: <TrendingUp className="w-4 h-4" />, roles: ['Admin'] },

  // 1. Quản trị hệ thống (BFD)
  { featureKey: 'users', to: '/users', label: 'Quản lý Tài khoản', group: 'SYS', icon: <Users className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'permissions', to: '/permissions', label: 'Phân quyền', group: 'SYS', icon: <ShieldCheck className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'profile', to: '/change-password', label: 'Đổi mật khẩu', group: 'SYS', icon: <KeyRound className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
];

const SECTIONS: SectionSpec[] = [
  { code: 'SAL', cluster: 'CORE', title: 'Quản lý Bán thuốc', shortTitle: 'Quản lý Bán thuốc', subtitle: 'POS, hóa đơn, hoàn trả', icon: <ShoppingCart className="w-4 h-4" /> },
  { code: 'INV', cluster: 'CORE', title: 'Quản lý Kho thuốc', shortTitle: 'Quản lý Kho thuốc', subtitle: 'Nhập kho, lô FEFO, hủy, công nợ', icon: <Boxes className="w-4 h-4" /> },
  { code: 'CAT', cluster: 'CORE', title: 'Quản lý Danh mục', shortTitle: 'Quản lý Danh mục', subtitle: 'Thuốc, nhà CC, khách hàng, KM', icon: <Pill className="w-4 h-4" /> },
  { code: 'RPT', cluster: 'MONITOR', title: 'Báo cáo & Thống kê', shortTitle: 'Báo cáo & Thống kê', compactTitle: 'Báo cáo', subtitle: 'Tồn kho, nhập hàng, doanh thu, đơn thuốc, lợi nhuận', icon: <BarChart3 className="w-4 h-4" /> },
  { code: 'SYS', cluster: 'MONITOR', title: 'Quản trị Hệ thống', shortTitle: 'Quản trị Hệ thống', subtitle: 'Tài khoản, vai trò và phân quyền RBAC', icon: <Settings className="w-4 h-4" /> },
];

const ROLE_BADGE_STYLES: Record<UserRole, string> = {
  Admin: 'bg-teal-50 text-teal-800 border-teal-200/90',
  WarehouseManager: 'bg-amber-50 text-amber-800 border-amber-200/90',
  Pharmacist: 'bg-sky-50 text-sky-800 border-sky-200/90',
};

export function MainShellLayout() {
  const { user, logout } = useAuth();
  const { alerts, refreshNow } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { data: rbacMatrix } = useRbacMatrix();
  const navigate = useNavigate();
  const location = useLocation();
  const navRef = useRef<HTMLElement>(null);
  const bellRef = useRef<HTMLDivElement>(null);

  const [openGroup, setOpenGroup] = useState<GroupCode | null>(null);
  const [bellOpen, setBellOpen] = useState(false);
  const [refreshingAlerts, setRefreshingAlerts] = useState(false);

  const handleRefreshAlerts = async () => {
    if (refreshingAlerts) return;
    setRefreshingAlerts(true);
    try {
      await refreshNow();
    } finally {
      setRefreshingAlerts(false);
    }
  };

  const criticalCount = alerts.filter((a) => a.severity === 'Critical').length;
  const warningCount = alerts.filter((a) => a.severity === 'Warning').length;
  const alertBadgeCount = alerts.length;

  useEffect(() => {
    setOpenGroup(null);
    setBellOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (navRef.current && !navRef.current.contains(e.target as Node)) {
        setOpenGroup(null);
      }
      if (bellRef.current && !bellRef.current.contains(e.target as Node)) {
        setBellOpen(false);
      }
    };
    const handleEscape = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setOpenGroup(null);
        setBellOpen(false);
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

  const getVisibleItemsForSection = (secCode: GroupCode) =>
    NAV_ITEMS.filter((i) => {
      if (i.group !== secCode || !user) return false;
      const allowedRoles = getAllowedRolesFromMatrix(rbacMatrix?.entries, i.featureKey, i.roles) ?? i.roles;
      return allowedRoles.includes(user.role);
    });

  const handleGroupClick = (secCode: GroupCode, items: NavSpec[]) => {
    if (secCode !== 'SYS' && items.length === 1) {
      navigate(items[0].to);
      setOpenGroup(null);
      return;
    }
    if (secCode === 'SYS' || items.length > 1) {
      setOpenGroup((prev) => (prev === secCode ? null : secCode));
    }
  };

  const renderTopSection = (sec: SectionSpec) => {
    const items = getVisibleItemsForSection(sec.code);
    if (sec.code !== 'SYS' && items.length === 0) return null;

    const hasActiveChild = items.some((i) => location.pathname.startsWith(i.to));
    const isSingleItem = sec.code !== 'SYS' && items.length === 1;
    const isOpen = !isSingleItem && openGroup === sec.code;
    const alignRight = sec.code === 'SYS' || sec.code === 'RPT';
    const hasMultipleSubGroups = new Set(items.map((i) => i.subGroup).filter(Boolean)).size > 1;

    return (
      <div key={sec.code} className="relative">
        <button
          type="button"
          onClick={() => handleGroupClick(sec.code, items)}
          className={cn(
            'flex items-center gap-1 xl:gap-1.5 px-1.5 lg:px-2.5 py-1.5 xl:py-2 rounded-xl text-[11px] xl:text-xs font-semibold transition-all duration-150 cursor-pointer whitespace-nowrap',
            hasActiveChild
              ? 'btn-primary-gradient text-white shadow-xs'
              : isOpen
                ? 'bg-primary/10 text-primary'
                : 'text-on-surface-variant hover:bg-surface-low hover:text-primary'
          )}
          title={sec.title}
        >
          <span className="shrink-0 [&_svg]:w-3.5 [&_svg]:h-3.5 xl:[&_svg]:w-4 xl:[&_svg]:h-4">{sec.icon}</span>
          {sec.compactTitle ? (
            <>
              <span className="lg:hidden">{sec.compactTitle}</span>
              <span className="hidden lg:inline 2xl:hidden">{sec.shortTitle}</span>
            </>
          ) : (
            <span className="2xl:hidden">{sec.shortTitle}</span>
          )}
          <span className="hidden 2xl:inline">{sec.title}</span>
          {!isSingleItem && (
            <ChevronDown
              className={cn(
                'w-3 h-3 xl:w-3.5 xl:h-3.5 shrink-0 transition-transform duration-150',
                isOpen && 'rotate-180'
              )}
            />
          )}
        </button>

        {isOpen && (
          <div className={cn('absolute top-full pt-2 z-50 animate-fade-slide-in', alignRight ? 'right-0' : 'left-0')}>
            <div className="w-64 bg-surface-lowest border border-border-hairline rounded-2xl shadow-clinical-lg overflow-hidden">
              <div className="px-3.5 py-2.5 border-b border-border-hairline/80 bg-surface-low/65">
                <div className="text-xs font-bold text-on-surface leading-tight">{sec.title}</div>
                <div className="text-[11px] text-outline mt-0.5">{sec.subtitle}</div>
              </div>
              <div className="p-1.5 space-y-0.5">
                {items.map((item, idx) => {
                  const showSubHeader =
                    hasMultipleSubGroups &&
                    item.subGroup &&
                    (idx === 0 || items[idx - 1].subGroup !== item.subGroup);
                  return (
                    <React.Fragment key={item.to}>
                      {showSubHeader && (
                        <>
                          {idx > 0 && <div className="my-1.5 border-t border-border-hairline/70" />}
                          <div className="px-3.5 pt-1 pb-0.5 text-[10px] font-bold uppercase tracking-wider text-outline">
                            {item.subGroup}
                          </div>
                        </>
                      )}
                      <NavLink
                        to={item.to}
                        onClick={() => setOpenGroup(null)}
                        className={({ isActive }) =>
                          cn(
                            'relative flex items-center gap-2.5 pl-3.5 pr-3 py-2 rounded-xl text-xs transition-all duration-150',
                            isActive
                              ? 'bg-primary/10 text-primary font-semibold'
                              : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface font-medium'
                          )
                        }
                      >
                        {({ isActive }) => (
                          <>
                            {isActive && (
                              <span className="absolute left-0 top-1.5 bottom-1.5 w-1 rounded-r-full bg-primary" />
                            )}
                            <span className={cn('shrink-0', isActive ? 'text-primary' : 'text-outline')}>
                              {item.icon}
                            </span>
                            <span className="truncate">{item.label}</span>
                          </>
                        )}
                      </NavLink>
                    </React.Fragment>
                  );
                })}
                {sec.code === 'SYS' && (
                  <>
                    <div className="my-1 border-t border-border-hairline/70" />
                    <button
                      type="button"
                      onClick={() => {
                        setOpenGroup(null);
                        void handleLogout();
                      }}
                      className="w-full flex items-center gap-2.5 pl-3.5 pr-3 py-2 rounded-xl text-xs font-semibold text-rose-700 hover:bg-rose-50 transition-colors cursor-pointer"
                    >
                      <LogOut className="w-4 h-4 shrink-0" />
                      <span className="truncate">Đăng xuất</span>
                    </button>
                  </>
                )}
              </div>
            </div>
          </div>
        )}
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-surface flex flex-col">
      {/* Sticky Horizontal Top Header */}
      <header className="sticky top-0 min-h-16 py-1.5 bg-surface-lowest/95 backdrop-blur-md border-b border-border-hairline/90 z-30 px-2.5 lg:px-5 flex items-center justify-between gap-2 shadow-[0_1px_10px_-3px_rgba(15,23,42,0.06)]">
        {/* Brand + Horizontal Function Bar */}
        <div className="flex items-center gap-2 xl:gap-3 min-w-0 flex-1">
          {/* Brand logo */}
          <div className="flex items-center gap-2 shrink-0">
            <button
              type="button"
              onClick={() => navigate('/')}
              title={`${pharmacyProfile.pharmacyName} — Tổng quan`}
              className="flex items-center gap-2.5 cursor-pointer hover:opacity-90 transition-opacity text-left"
            >
              {pharmacyProfile.pharmacyLogoUrl ? (
                <img
                  src={pharmacyProfile.pharmacyLogoUrl}
                  alt={pharmacyProfile.pharmacyName}
                  className="w-9 h-9 rounded-xl object-contain bg-white border border-border-hairline p-0.5 shadow-xs shrink-0"
                />
              ) : (
                <div className="w-9 h-9 rounded-xl bg-gradient-to-br from-primary to-primary-container flex items-center justify-center text-white shadow-xs shrink-0">
                  <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                    <path d="M12 4v16M4 12h16" strokeLinecap="round" />
                  </svg>
                </div>
              )}
              <span className="hidden 2xl:flex flex-col min-w-0">
                <span className="font-headline text-sm font-bold text-primary leading-tight truncate max-w-[160px]">
                  {pharmacyProfile.pharmacyName}
                </span>
                <span className="text-[9.5px] font-semibold uppercase tracking-wider text-outline">
                  Chuẩn GPP
                </span>
              </span>
            </button>
          </div>

          <div className="h-6 w-px bg-border-hairline hidden sm:block shrink-0" />

          {/* Always-visible Horizontal Function Groups */}
          <nav ref={navRef} className="flex items-center gap-0.5 xl:gap-1 flex-wrap md:flex-nowrap min-w-0">
            {SECTIONS.map(renderTopSection)}
          </nav>
        </div>

        {/* Right Controls: SSE Alert Bell + User Profile */}
        <div className="flex items-center gap-2 sm:gap-2.5 shrink-0">
          {/* SSE Alert Bell */}
          <div ref={bellRef} className="relative">
            <button
              type="button"
              onClick={() => setBellOpen((prev) => !prev)}
              aria-label="Cảnh báo kho thuốc"
              title="Cảnh báo tồn kho thấp & cận hạn (SSE realtime)"
              className={cn(
                'relative w-9 h-9 rounded-xl border border-border-hairline bg-surface-lowest flex items-center justify-center text-on-surface-variant hover:text-primary hover:border-primary/40 transition-all cursor-pointer shadow-xs',
                bellOpen && 'border-primary/50 text-primary bg-primary/5'
              )}
            >
              <Bell className="w-4 h-4" />
              {alertBadgeCount > 0 && (
                <span
                  className={cn(
                    'absolute -top-1.5 -right-1.5 min-w-[18px] h-[18px] px-1 rounded-full text-[10px] font-bold text-white flex items-center justify-center shadow-xs ring-2 ring-surface-lowest',
                    criticalCount > 0 ? 'bg-rose-600' : warningCount > 0 ? 'bg-amber-500' : 'bg-primary'
                  )}
                >
                  {alertBadgeCount > 99 ? '99+' : alertBadgeCount}
                </span>
              )}
            </button>

            {bellOpen && (
              <div className="absolute right-0 top-full pt-2 z-50 animate-fade-slide-in">
                <div className="w-80 sm:w-96 bg-surface-lowest border border-border-hairline rounded-2xl shadow-clinical-lg overflow-hidden">
                  <div className="px-4 py-3 border-b border-border-hairline/80 bg-surface-low/70 flex items-center justify-between gap-2">
                    <div className="flex items-center gap-1.5">
                      <AlertTriangle className="w-4 h-4 text-amber-600" />
                      <span className="text-xs font-bold text-on-surface">
                        Cảnh báo kho ({alertBadgeCount})
                      </span>
                      <span className="w-1.5 h-1.5 rounded-full bg-emerald-500 animate-pulse-ring ml-1" title="SSE Realtime" />
                    </div>
                    <div className="flex items-center gap-1.5 text-[10px] font-semibold">
                      {criticalCount > 0 && (
                        <span className="px-1.5 py-0.5 rounded-md bg-rose-100 text-rose-700">
                          {criticalCount} khẩn cấp
                        </span>
                      )}
                      {warningCount > 0 && (
                        <span className="px-1.5 py-0.5 rounded-md bg-amber-100 text-amber-700">
                          {warningCount} cảnh báo
                        </span>
                      )}
                      <button
                        type="button"
                        onClick={() => void handleRefreshAlerts()}
                        disabled={refreshingAlerts}
                        aria-label="Làm mới cảnh báo kho"
                        title="Làm mới cảnh báo"
                        className="p-1 rounded-md text-on-surface-variant hover:text-primary hover:bg-surface-container/70 transition-colors cursor-pointer disabled:opacity-50"
                      >
                        <RefreshCw className={cn('w-3.5 h-3.5', refreshingAlerts && 'animate-spin')} />
                      </button>
                    </div>
                  </div>

                  <div className="max-h-72 overflow-y-auto custom-scroll divide-y divide-border-hairline/60">
                    {alerts.length === 0 ? (
                      <div className="px-4 py-8 text-center text-xs text-outline">
                        Không có cảnh báo tồn kho thấp hoặc cận hạn.
                      </div>
                    ) : (
                      alerts.slice(0, 15).map((alert, idx) => (
                        <div
                          key={`${alert.category}-${alert.drugId}-${idx}`}
                          className="px-4 py-2.5 hover:bg-surface-low/60 transition-colors space-y-1"
                        >
                          <div className="flex items-start justify-between gap-2">
                            <span className="text-xs font-semibold text-on-surface leading-snug">
                              {alert.title}
                            </span>
                            <span
                              className={cn(
                                'shrink-0 px-1.5 py-0.5 rounded-md text-[10px] font-bold whitespace-nowrap',
                                alert.severity === 'Critical'
                                  ? 'bg-rose-100 text-rose-700'
                                  : alert.severity === 'Warning'
                                    ? 'bg-amber-100 text-amber-700'
                                    : 'bg-sky-100 text-sky-700'
                              )}
                            >
                              {alert.severity === 'Critical'
                                ? 'Khẩn cấp'
                                : alert.severity === 'Warning'
                                  ? 'Cảnh báo'
                                  : 'Thông tin'}
                            </span>
                          </div>
                          <p className="text-[11px] text-on-surface-variant leading-snug">
                            {alert.message}
                          </p>
                          <div className="text-[10px] text-outline font-mono-data">
                            {formatDateTime(alert.occurredAt)}
                          </div>
                        </div>
                      ))
                    )}
                  </div>

                  <div className="px-4 py-2.5 border-t border-border-hairline/80 bg-surface-low/40 flex items-center justify-between gap-2 text-xs font-semibold">
                    <Link
                      to="/batches"
                      onClick={() => setBellOpen(false)}
                      className="text-primary hover:underline"
                    >
                      Xem Lô thuốc →
                    </Link>
                    <Link
                      to="/drugs"
                      onClick={() => setBellOpen(false)}
                      className="text-primary hover:underline"
                    >
                      Danh mục Thuốc →
                    </Link>
                  </div>
                </div>
              </div>
            )}
          </div>

          <div className="h-6 w-px bg-border-hairline hidden lg:block" />

          {/* User profile + RBAC badge */}
          <div className="flex items-center gap-2 pl-0.5 pr-1 py-1 rounded-xl" title={`${user?.fullName ?? ''} (${translateRole(user?.role)})`}>
            <div className="text-right hidden lg:block">
              <div className="text-xs font-bold text-on-surface leading-tight whitespace-nowrap">{user?.fullName}</div>
              {user?.role && (
                <span
                  className={cn(
                    'inline-flex items-center mt-0.5 px-1.5 py-px rounded-full text-[10px] font-semibold border whitespace-nowrap',
                    ROLE_BADGE_STYLES[user.role]
                  )}
                >
                  {translateRole(user.role)}
                </span>
              )}
            </div>
            <div className="w-9 h-9 rounded-full bg-primary/10 border border-primary/25 flex items-center justify-center text-primary relative shrink-0">
              <User className="w-4 h-4" />
              <span className="absolute bottom-0 right-0 w-2.5 h-2.5 rounded-full bg-tertiary ring-2 ring-surface-lowest" />
            </div>
          </div>
        </div>
      </header>

      {/* Full-Width Main Workspace */}
      <main
        className="flex-1 p-4 sm:p-5 lg:p-6 max-w-[1600px] w-full mx-auto animate-page-transition"
        key={location.pathname}
      >
        <Outlet />
      </main>
    </div>
  );
}
