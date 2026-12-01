import React, { useEffect, useRef, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  Archive,
  BarChart3,
  Bell,
  Boxes,
  ChevronDown,
  ChevronRight,
  CreditCard,
  FileText,
  KeyRound,
  LayoutDashboard,
  LogOut,
  PackageCheck,
  PanelLeftClose,
  PanelLeftOpen,
  Pill,
  QrCode,
  RotateCcw,
  Search,
  Settings,
  ShieldCheck,
  Tag,
  Trash2,
  Truck,
  TrendingUp,
  UserCog,
  Users,
  Wallet,
  X,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { translateRole, type UserRole } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { AccountSettingsModal, type AccountSettingsTab } from '../auth/AccountSettingsModal';

type GroupCode = 'SAL' | 'INV' | 'CAT' | 'RPT' | 'SYS';

interface NavSpec {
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
  { to: '/pos', label: 'Bán thuốc', group: 'SAL', icon: <FileText className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { to: '/returns', label: 'Đổi trả', group: 'SAL', icon: <RotateCcw className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },

  // 3. Quản lý kho thuốc (BFD)
  { to: '/imports', label: 'Quản lý Nhập kho', group: 'INV', icon: <Archive className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { to: '/batches', label: 'Quản lý Lô thuốc', group: 'INV', icon: <Boxes className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { to: '/disposals', label: 'Kiểm kê & Xuất hủy', group: 'INV', icon: <Trash2 className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { to: '/debt-payments', label: 'Thanh toán Công nợ NCC', group: 'INV', icon: <CreditCard className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },

  // 2. Quản lý thông tin danh mục (BFD)
  { to: '/drugs', label: 'Danh mục Thuốc', group: 'CAT', icon: <Pill className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager', 'Pharmacist'] },
  { to: '/suppliers', label: 'Nhà cung cấp', group: 'CAT', icon: <Truck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { to: '/customers', label: 'Khách hàng', group: 'CAT', icon: <Users className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },
  { to: '/promotions', label: 'Khuyến mãi', group: 'CAT', icon: <Tag className="w-4 h-4" />, roles: ['Admin', 'Pharmacist', 'WarehouseManager'] },

  // 5. Báo cáo thống kê (BFD)
  { to: '/reports/revenue', label: 'BC Doanh thu & Lợi nhuận', group: 'RPT', icon: <BarChart3 className="w-4 h-4" />, roles: ['Admin', 'Pharmacist'] },
  { to: '/reports/inventory', label: 'BC Tồn kho & Cận date', group: 'RPT', icon: <PackageCheck className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { to: '/reports/procurement', label: 'BC Nhập hàng & Công nợ', group: 'RPT', icon: <Wallet className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },
  { to: '/reports/forecast', label: 'Dự báo nhập hàng, xả kho', group: 'RPT', icon: <TrendingUp className="w-4 h-4" />, roles: ['Admin', 'WarehouseManager'] },

  // 1. Quản trị hệ thống (BFD)
  { to: '/users', label: 'Quản lý Tài khoản', group: 'SYS', icon: <Settings className="w-4 h-4" />, roles: ['Admin'] },
  { to: '/vietqr-settings', label: 'Cài đặt VietQR', group: 'SYS', icon: <QrCode className="w-4 h-4" />, roles: ['Admin'] },
];

const SECTIONS: SectionSpec[] = [
  { code: 'SAL', cluster: 'CORE', title: 'Quản lý Bán thuốc', subtitle: 'POS, đơn thuốc, hoàn trả', icon: <FileText className="w-4 h-4" /> },
  { code: 'INV', cluster: 'CORE', title: 'Quản lý Kho thuốc', subtitle: 'Nhập kho, lô FEFO, hủy, công nợ', icon: <Boxes className="w-4 h-4" /> },
  { code: 'CAT', cluster: 'CORE', title: 'Quản lý Danh mục', subtitle: 'Thuốc, nhà CC, khách hàng, KM', icon: <Pill className="w-4 h-4" /> },
  { code: 'RPT', cluster: 'MONITOR', title: 'Báo cáo & Thống kê', subtitle: 'Doanh thu, tồn kho, công nợ, dự báo', icon: <BarChart3 className="w-4 h-4" /> },
  { code: 'SYS', cluster: 'MONITOR', title: 'Quản trị Hệ thống', subtitle: 'Tài khoản, phân quyền RBAC', icon: <Settings className="w-4 h-4" /> },
];

const SIDEBAR_STORAGE_KEY = 'pharmcare_sidebar_collapsed';

export function MainShellLayout() {
  const { user, avatarUrl, logout, hasRole } = useAuth();
  const { alerts } = useAlertStream();
  const navigate = useNavigate();
  const location = useLocation();
  const searchInputRef = useRef<HTMLInputElement>(null);
  const accountMenuRef = useRef<HTMLDivElement>(null);

  const [searchKeyword, setSearchKeyword] = useState('');
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [accountMenuOpen, setAccountMenuOpen] = useState(false);
  const [accountModalTab, setAccountModalTab] = useState<AccountSettingsTab | null>(null);
  const [openGroup, setOpenGroup] = useState<GroupCode | null>(null);
  const [sidebarCollapsed, setSidebarCollapsed] = useState<boolean>(() => {
    try {
      return localStorage.getItem(SIDEBAR_STORAGE_KEY) === 'true';
    } catch {
      return false;
    }
  });

  const canPos = hasRole('Admin', 'Pharmacist');
  const canImport = hasRole('Admin', 'WarehouseManager');

  useEffect(() => {
    try {
      localStorage.setItem(SIDEBAR_STORAGE_KEY, String(sidebarCollapsed));
    } catch {
      // Ignore storage quota errors
    }
  }, [sidebarCollapsed]);

  // Tự động đồng bộ mở nhóm tương ứng khi điều hướng tới trang con (F2/F3/F4/KPI)
  useEffect(() => {
    if (location.pathname === '/') {
      return;
    }
    const matched = NAV_ITEMS.find((item) => location.pathname.startsWith(item.to));
    if (matched) {
      const itemsInGroup = NAV_ITEMS.filter((i) => i.group === matched.group && user && i.roles.includes(user.role));
      if (itemsInGroup.length > 1) {
        setOpenGroup(matched.group);
      } else {
        setOpenGroup(null);
      }
    }
  }, [location.pathname, user]);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'F2' && canPos) {
        e.preventDefault();
        navigate('/pos');
      } else if (e.key === 'F3') {
        e.preventDefault();
        searchInputRef.current?.focus();
      } else if (e.key === 'F4' && canImport) {
        e.preventDefault();
        navigate('/imports');
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [canPos, canImport, navigate]);

  useEffect(() => {
    if (!accountMenuOpen) return;
    const handleClickOutside = (e: MouseEvent) => {
      if (accountMenuRef.current && !accountMenuRef.current.contains(e.target as Node)) {
        setAccountMenuOpen(false);
      }
    };
    const handleEsc = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setAccountMenuOpen(false);
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    window.addEventListener('keydown', handleEsc);
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      window.removeEventListener('keydown', handleEsc);
    };
  }, [accountMenuOpen]);

  const handleGlobalSearch = (e: React.FormEvent) => {
    e.preventDefault();
    const q = searchKeyword.trim();
    navigate(q ? `/batches?q=${encodeURIComponent(q)}` : '/batches');
  };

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

  const handleGroupClick = (sec: SectionSpec, items: NavSpec[]) => {
    if (items.length === 1) {
      navigate(items[0].to);
      return;
    }
    if (sidebarCollapsed) {
      setSidebarCollapsed(false);
      setOpenGroup(sec.code);
      return;
    }
    setOpenGroup((prev) => (prev === sec.code ? null : sec.code));
  };

  const renderSection = (sec: SectionSpec) => {
    const items = NAV_ITEMS.filter((i) => i.group === sec.code && user && i.roles.includes(user.role));
    if (items.length === 0) return null;

    const hasActiveChild = items.some((i) => location.pathname.startsWith(i.to));
    const isExpanded = !sidebarCollapsed && items.length > 1 && openGroup === sec.code;
    const isSingleItem = items.length === 1;

    if (sidebarCollapsed) {
      return (
        <button
          key={sec.code}
          type="button"
          title={sec.title}
          onClick={() => handleGroupClick(sec, items)}
          className={cn(
            'w-full flex items-center justify-center h-10 rounded-lg transition-all cursor-pointer',
            hasActiveChild
              ? 'bg-primary-container text-white shadow-xs'
              : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface'
          )}
        >
          {sec.icon}
        </button>
      );
    }

    return (
      <div key={sec.code} className="space-y-1">
        <button
          type="button"
          onClick={() => handleGroupClick(sec, items)}
          className={cn(
            'w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-left transition-all cursor-pointer',
            hasActiveChild && (isSingleItem || !isExpanded)
              ? 'bg-primary-container text-white shadow-xs'
              : hasActiveChild
                ? 'bg-primary/10 text-primary'
                : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface'
          )}
        >
          <span className="shrink-0">{sec.icon}</span>
          <div className="flex flex-col min-w-0 flex-1">
            <span className="text-[13px] font-semibold leading-tight truncate">{sec.title}</span>
          </div>
          {!isSingleItem && (
            <ChevronRight
              className={cn(
                'w-4 h-4 shrink-0 transition-transform duration-150',
                isExpanded && 'rotate-90'
              )}
            />
          )}
        </button>

        {isExpanded && (
          <div className="ml-4 pl-2.5 border-l border-border-hairline space-y-0.5 py-0.5">
            {items.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  cn(
                    'flex items-center gap-2 px-2.5 py-1.5 rounded-md text-xs transition-all',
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
        )}
      </div>
    );
  };

  const coreSections = SECTIONS.filter((s) => s.cluster === 'CORE');
  const monitorSections = SECTIONS.filter((s) => s.cluster === 'MONITOR');

  return (
    <div className="min-h-screen bg-surface flex">
      {/* Sidebar trái thu gọn 2 cấp (Accordion + Mini Icon Rail) */}
      <aside
        className={cn(
          'fixed left-0 top-0 bottom-0 bg-surface-lowest border-r border-surface-container z-40 flex flex-col transition-all duration-200',
          sidebarCollapsed ? 'w-[68px]' : 'w-72'
        )}
      >
        {/* Brand */}
        <button
          type="button"
          onClick={() => navigate('/')}
          title="PharmCare Pro — Tổng quan"
          className={cn(
            'h-16 flex items-center text-left hover:bg-surface-low/40 transition-colors cursor-pointer shrink-0',
            sidebarCollapsed ? 'justify-center px-2' : 'px-5 gap-3'
          )}
        >
          <div className="w-9 h-9 rounded-xl bg-primary flex items-center justify-center text-white shadow-sm shrink-0">
            <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
              <path d="M12 4v16M4 12h16" strokeLinecap="round" />
            </svg>
          </div>
          {!sidebarCollapsed && (
            <div className="flex flex-col min-w-0">
              <span className="font-headline text-base font-bold text-primary leading-tight truncate">PharmCare Pro</span>
              <span className="text-[10px] font-bold uppercase tracking-wider text-on-surface-variant truncate">
                Hệ thống Nhà thuốc GPP
              </span>
            </div>
          )}
        </button>

        {/* Quick Actions F2 / F4 */}
        {(canPos || canImport) && (
          <div
            className={cn(
              'shrink-0',
              sidebarCollapsed ? 'px-2.5 pb-2 flex flex-col gap-1.5' : 'px-3.5 pb-2 grid grid-cols-2 gap-2'
            )}
          >
            {canPos && (
              <button
                type="button"
                title="Bán nhanh (F2)"
                onClick={() => navigate('/pos')}
                className="flex items-center justify-center gap-1.5 py-2 px-2 rounded-lg btn-primary-gradient text-white text-xs font-semibold cursor-pointer"
              >
                <FileText className="w-3.5 h-3.5 shrink-0" />
                {!sidebarCollapsed && <span>Bán (F2)</span>}
              </button>
            )}
            {canImport && (
              <button
                type="button"
                title="Nhập kho (F4)"
                onClick={() => navigate('/imports')}
                className="flex items-center justify-center gap-1.5 py-2 px-2 rounded-lg bg-secondary-container text-on-secondary-container text-xs font-semibold hover:bg-secondary hover:text-white transition-colors cursor-pointer"
              >
                <Archive className="w-3.5 h-3.5 shrink-0" />
                {!sidebarCollapsed && <span>Nhập (F4)</span>}
              </button>
            )}
          </div>
        )}

        {/* Navigation 5 nhóm Accordion chuẩn Stitch */}
        <nav className={cn('flex-1 overflow-y-auto sidebar-scroll space-y-1', sidebarCollapsed ? 'px-2.5 py-2' : 'px-3 py-2')}>
          <NavLink
            to="/"
            end
            title="Tổng quan Hệ thống"
            className={({ isActive }) =>
              cn(
                'flex items-center rounded-lg text-[13px] transition-all',
                sidebarCollapsed ? 'justify-center h-10' : 'gap-2.5 px-3 py-2',
                isActive
                  ? 'bg-primary-container text-white font-semibold shadow-xs'
                  : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface font-medium'
              )
            }
          >
            <LayoutDashboard className="w-4 h-4 shrink-0" />
            {!sidebarCollapsed && <span>Tổng quan Hệ thống</span>}
          </NavLink>

          {!sidebarCollapsed && (
            <div className="px-3 pt-3 pb-1 text-[10px] font-bold uppercase tracking-wider text-outline">
              Chức năng
            </div>
          )}
          <div className="space-y-1">{coreSections.map(renderSection)}</div>

          {!sidebarCollapsed && (
            <div className="px-3 pt-3 pb-1 text-[10px] font-bold uppercase tracking-wider text-outline">
              Giám sát &amp; Hệ thống
            </div>
          )}
          <div className="space-y-1">{monitorSections.map(renderSection)}</div>
        </nav>

        {/* Footer GPP */}
        <div className={cn('border-t border-surface-container shrink-0', sidebarCollapsed ? 'p-2.5' : 'p-3.5')}>
          <div
            title="GPP Verified v3.2.0"
            className={cn(
              'flex items-center bg-surface-low rounded-lg border border-border-hairline',
              sidebarCollapsed ? 'justify-center py-2' : 'justify-between px-3 py-2'
            )}
          >
            <div className="flex items-center gap-2">
              <ShieldCheck className="w-4 h-4 text-primary shrink-0" />
              {!sidebarCollapsed && <span className="text-[11px] font-semibold text-on-surface">GPP Verified</span>}
            </div>
            {!sidebarCollapsed && <span className="font-mono-data text-[11px] text-outline">v3.2.0</span>}
          </div>
        </div>
      </aside>

      {/* Main Column */}
      <div className={cn('flex-1 flex flex-col min-w-0 transition-all duration-200', sidebarCollapsed ? 'pl-[68px]' : 'pl-72')}>
        {/* Top Floating Header */}
        <header className="sticky top-0 h-16 glass-topbar border-b border-border-hairline/80 z-30 px-6 flex items-center justify-between gap-4 shadow-[0_1px_8px_-2px_rgba(11,28,48,0.04)]">
          <div className="flex items-center gap-3 flex-1 max-w-2xl">
            <button
              type="button"
              onClick={() => setSidebarCollapsed((c) => !c)}
              title={sidebarCollapsed ? 'Mở rộng thanh điều hướng' : 'Thu gọn thanh điều hướng'}
              className="p-2 rounded-lg border border-border-hairline bg-surface-lowest text-on-surface-variant hover:text-primary hover:border-primary/40 hover:bg-surface-low transition-colors cursor-pointer shrink-0"
            >
              {sidebarCollapsed ? <PanelLeftOpen className="w-4 h-4" /> : <PanelLeftClose className="w-4 h-4" />}
            </button>

            <form onSubmit={handleGlobalSearch} className="flex-1 max-w-xl relative">
              <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                ref={searchInputRef}
                type="text"
                value={searchKeyword}
                onChange={(e) => setSearchKeyword(e.target.value)}
                placeholder="Tìm kiếm thuốc theo tên, hoạt chất, số lô (F3)..."
                className="w-full h-10 pl-9 pr-12 bg-surface-lowest text-sm text-on-surface placeholder:text-outline rounded-lg border border-border-hairline outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary shadow-xs"
              />
              <kbd className="absolute right-2.5 top-1/2 -translate-y-1/2 px-1.5 py-0.5 text-[10px] font-mono-data bg-surface-low text-on-surface-variant rounded border border-outline-variant">
                F3
              </kbd>
            </form>
          </div>

          <div className="flex items-center gap-3">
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

            <div className="relative" ref={accountMenuRef}>
              <button
                type="button"
                onClick={() => setAccountMenuOpen((prev) => !prev)}
                aria-expanded={accountMenuOpen}
                aria-haspopup="menu"
                title="Thao tác tài khoản"
                className={cn(
                  'flex items-center gap-2.5 px-2 py-1.5 rounded-xl border transition-all cursor-pointer',
                  accountMenuOpen
                    ? 'bg-surface-low border-primary/40 shadow-xs'
                    : 'border-transparent hover:bg-surface-low hover:border-border-hairline'
                )}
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
                <ChevronDown
                  className={cn(
                    'w-3.5 h-3.5 text-outline transition-transform duration-150 hidden sm:block',
                    accountMenuOpen && 'rotate-180 text-primary'
                  )}
                />
              </button>

              {accountMenuOpen && (
                <div
                  role="menu"
                  className="absolute right-0 mt-2 w-60 rounded-xl bg-surface-lowest border border-border-hairline shadow-clinical-lg py-1.5 z-50"
                >
                  <div className="px-3.5 py-2.5 border-b border-surface-container">
                    <div className="text-xs font-bold text-on-surface truncate">{user?.fullName}</div>
                    <div className="text-[11px] text-outline truncate mt-0.5">
                      @{user?.username} • <span className="text-primary font-medium">{translateRole(user?.role)}</span>
                    </div>
                  </div>

                  <div className="py-1">
                    <button
                      type="button"
                      role="menuitem"
                      onClick={() => {
                        setAccountMenuOpen(false);
                        setAccountModalTab('profile');
                      }}
                      className="w-full px-3.5 py-2 flex items-center gap-2.5 text-xs font-medium text-on-surface hover:bg-surface-low transition-colors cursor-pointer text-left"
                    >
                      <UserCog className="w-4 h-4 text-primary shrink-0" />
                      <span>Thông tin tài khoản</span>
                    </button>

                    <button
                      type="button"
                      role="menuitem"
                      onClick={() => {
                        setAccountMenuOpen(false);
                        setAccountModalTab('password');
                      }}
                      className="w-full px-3.5 py-2 flex items-center gap-2.5 text-xs font-medium text-on-surface hover:bg-surface-low transition-colors cursor-pointer text-left"
                    >
                      <KeyRound className="w-4 h-4 text-primary shrink-0" />
                      <span>Đổi mật khẩu</span>
                    </button>
                  </div>

                  <div className="my-1 border-t border-surface-container" />

                  <button
                    type="button"
                    role="menuitem"
                    onClick={() => {
                      setAccountMenuOpen(false);
                      handleLogout();
                    }}
                    className="w-full px-3.5 py-2 flex items-center gap-2.5 text-xs font-semibold text-error hover:bg-rose-50 transition-colors cursor-pointer text-left"
                  >
                    <LogOut className="w-4 h-4 shrink-0" />
                    <span>Đăng xuất</span>
                  </button>
                </div>
              )}
            </div>
          </div>
        </header>

        {/* Main Workspace */}
        <main className="flex-1 p-6 max-w-[1600px] w-full mx-auto" key={location.pathname}>
          <Outlet />
        </main>
      </div>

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
      />
    </div>
  );
}
