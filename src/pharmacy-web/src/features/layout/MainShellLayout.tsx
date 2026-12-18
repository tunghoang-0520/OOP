import React, { useEffect, useRef, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Archive,
  BarChart3,
  Boxes,
  ChevronDown,
  CreditCard,
  FileText,
  KeyRound,
  LogOut,
  PackageCheck,
  Pill,
  RotateCcw,
  Settings,
  ShieldCheck,
  ShoppingCart,
  SlidersHorizontal,
  Tag,
  Trash2,
  TrendingUp,
  Truck,
  User,
  Users,
  Wallet,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { translateRole, type UserRole } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { usePharmacyProfile } from '../system/usePharmacyProfile';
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
  { featureKey: 'shifts', to: '/shifts', label: 'Quản lý Ca', group: 'SAL', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },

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

  // 5. Báo cáo thống kê (BC01–BC05)
  { featureKey: 'reports-inventory', to: '/reports/inventory', label: 'Báo cáo Tồn kho cận date', group: 'RPT', icon: <PackageCheck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-procurement', to: '/reports/procurement', label: 'Báo cáo Nhập hàng và Công nợ NCC', group: 'RPT', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { featureKey: 'reports-revenue', to: '/reports/revenue', label: 'Báo cáo Doanh thu theo ca', group: 'RPT', icon: <BarChart3 className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'reports-customers', to: '/reports/customers', label: 'Báo cáo Khách hàng và Đơn Rx', group: 'RPT', icon: <Users className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { featureKey: 'reports-profit', to: '/reports/profit', label: 'Báo cáo Tổng hợp Lợi nhuận', group: 'RPT', icon: <TrendingUp className="w-4 h-4" />, roles: ['Admin'] },

  // 1. Quản trị hệ thống (BFD)
  { featureKey: 'users', to: '/users', label: 'Quản lý Tài khoản', group: 'SYS', icon: <Users className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'permissions', to: '/permissions', label: 'Phân quyền', group: 'SYS', icon: <ShieldCheck className="w-4 h-4" />, roles: ['Admin'] },
  { featureKey: 'profile', to: '/change-password', label: 'Đổi mật khẩu', group: 'SYS', icon: <KeyRound className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
];

const SECTIONS: SectionSpec[] = [
  { code: 'SAL', cluster: 'CORE', title: 'Quản lý Bán thuốc', subtitle: 'POS, đơn thuốc, hoàn trả', icon: <ShoppingCart className="w-4 h-4" /> },
  { code: 'INV', cluster: 'CORE', title: 'Quản lý Kho thuốc', subtitle: 'Nhập kho, lô FEFO, hủy, công nợ', icon: <Boxes className="w-4 h-4" /> },
  { code: 'CAT', cluster: 'CORE', title: 'Quản lý Danh mục', subtitle: 'Thuốc, nhà CC, khách hàng, KM', icon: <Pill className="w-4 h-4" /> },
  { code: 'RPT', cluster: 'MONITOR', title: 'Báo cáo thống kê', subtitle: 'Tồn kho, công nợ, doanh thu, khách hàng, lợi nhuận', icon: <BarChart3 className="w-4 h-4" /> },
  { code: 'SYS', cluster: 'MONITOR', title: 'Quản trị Hệ thống', subtitle: 'Tài khoản, vai trò và phân quyền RBAC', icon: <Settings className="w-4 h-4" /> },
];

export function MainShellLayout() {
  const { user, logout } = useAuth();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { data: rbacMatrix } = useRbacMatrix();
  const navigate = useNavigate();
  const location = useLocation();
  const navRef = useRef<HTMLDivElement>(null);

  const [openGroup, setOpenGroup] = useState<GroupCode | null>(null);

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
    const items = NAV_ITEMS.filter((i) => {
      if (i.group !== sec.code || !user) return false;
      const allowedRoles = getAllowedRolesFromMatrix(rbacMatrix?.entries, i.featureKey, i.roles) ?? i.roles;
      return allowedRoles.includes(user.role);
    });
    if (sec.code !== 'SYS' && items.length === 0) return null;

    const hasActiveChild = items.some((i) => location.pathname.startsWith(i.to));
    const isSingleItem = sec.code !== 'SYS' && items.length === 1;
    const isOpen = !isSingleItem && openGroup === sec.code;

    return (
      <div
        key={sec.code}
        className="relative"
      >
        <button
          type="button"
          onClick={() => handleGroupClick(sec.code, items)}
          className={cn(
            'flex items-center gap-1 px-2 xl:px-2.5 py-1.5 rounded-lg text-[11px] xl:text-xs font-semibold transition-all cursor-pointer whitespace-nowrap',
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
              {sec.code === 'SYS' && user?.role === 'Admin' && (
                <NavLink
                  to="/settings"
                  onClick={() => setOpenGroup(null)}
                  className={({ isActive }) => {
                    const isConfigActive =
                      isActive ||
                      location.pathname.startsWith('/reports/excel-template') ||
                      location.pathname.startsWith('/vietqr-settings');
                    return cn(
                      'flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs transition-all',
                      isConfigActive
                        ? 'bg-primary-container text-white font-semibold shadow-xs'
                        : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface font-medium'
                    );
                  }}
                >
                  <SlidersHorizontal className="w-4 h-4 shrink-0" />
                  <span className="truncate">Quản lý Cấu hình</span>
                </NavLink>
              )}
              {sec.code === 'SYS' && (
                <button
                  type="button"
                  onClick={() => {
                    setOpenGroup(null);
                    void handleLogout();
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs font-medium text-on-surface-variant hover:bg-surface-low hover:text-on-surface transition-all cursor-pointer"
                >
                  <LogOut className="w-4 h-4 shrink-0" />
                  <span className="truncate">Đăng xuất</span>
                </button>
              )}
            </div>
          </div>
        )}
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-surface flex flex-col">
      {/* Top Floating Header */}
      <header className="sticky top-0 h-16 glass-topbar border-b border-border-hairline/80 z-30 px-3 lg:px-5 flex items-center justify-between gap-2 shadow-[0_1px_8px_-2px_rgba(11,28,48,0.04)]">
        {/* Brand + Horizontal Function Tabs */}
        <div className="flex items-center gap-2.5 min-w-0 flex-1">
          <div className="flex items-center gap-2.5 shrink-0">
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
            <button
              type="button"
              onClick={() => navigate('/')}
              title={`${pharmacyProfile.pharmacyName} — Tổng quan`}
              className="hidden 2xl:flex flex-col min-w-0 text-left hover:opacity-80 transition-opacity cursor-pointer"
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

          <nav ref={navRef} className="flex items-center gap-0.5 xl:gap-1 flex-nowrap min-w-0">
            {SECTIONS.map(renderTopSection)}
          </nav>
        </div>

        <div className="flex items-center gap-3 shrink-0">
          <div className="flex items-center gap-2.5 px-2 py-1.5 rounded-xl">
            <div className="text-right hidden sm:block">
              <div className="text-xs font-bold text-on-surface leading-tight">{user?.fullName}</div>
              <div className="text-[11px] font-medium text-primary">{translateRole(user?.role)}</div>
            </div>
            <div className="w-9 h-9 rounded-full bg-surface-low border-2 border-primary/25 flex items-center justify-center text-primary relative shrink-0">
              <User className="w-4 h-4" />
              <span className="absolute bottom-0 right-0 w-2.5 h-2.5 rounded-full bg-tertiary ring-2 ring-surface-lowest" />
            </div>
          </div>
        </div>
      </header>

      {/* Main Workspace */}
      <main
        className="flex-1 p-6 max-w-[1600px] w-full mx-auto animate-page-transition"
        key={location.pathname}
      >
        <Outlet />
      </main>
    </div>
  );
}
