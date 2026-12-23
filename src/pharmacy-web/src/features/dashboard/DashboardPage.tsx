import { useMemo, useState, type CSSProperties, type ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import {
  Activity,
  AlertTriangle,
  ArrowRight,
  Award,
  BarChart3,
  BellRing,
  Boxes,
  CheckCircle2,
  Clock,
  FileBadge2,
  FileSpreadsheet,
  Mail,
  MapPin,
  PackageMinus,
  Phone,
  Pill,
  Radio,
  ReceiptText,
  RefreshCw,
  ShieldCheck,
  ShoppingCart,
  Sparkles,
  TrendingUp,
  UserCheck,
  Wallet,
} from 'lucide-react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream, type InventoryAlertItem } from '../../context/AlertStreamContext';
import { apiGet } from '../../lib/apiClient';
import { cn } from '../../lib/cn';
import {
  addDays,
  formatDate,
  formatDateTime,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateRole,
  type UserRole,
} from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { usePharmacyProfile } from '../system/usePharmacyProfile';

interface Bc03Row {
  date: string;
  invoiceCount: number;
  netRevenue: number;
  grossProfit: number;
}

interface Bc01Summary {
  totalBatches: number;
  nearExpiryBatchCount: number;
  expiredBatchCount: number;
  totalUnitsInStock: number;
  totalStockCostValue: number;
}

type AlertFilter = 'all' | 'expired' | 'near' | 'low';

type ClassifiedAlert = {
  item: InventoryAlertItem;
  kind: 'expired' | 'near' | 'low';
  label: string;
  badgeTone: 'danger' | 'warning';
  cardClass: string;
  targetPath: string;
};

interface QuickLinkItem {
  code: string;
  title: string;
  to: string;
  icon: ReactNode;
  roles: UserRole[];
}

const QUICK_LINKS: QuickLinkItem[] = [
  {
    code: 'POS',
    title: 'Bán thuốc POS',
    to: '/pos',
    icon: <ShoppingCart className="w-4 h-4" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    code: 'FEFO',
    title: 'Lô thuốc FEFO',
    to: '/batches',
    icon: <Boxes className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    code: 'IMP',
    title: 'Nhập kho NCC',
    to: '/imports',
    icon: <PackageMinus className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager'],
  },
  {
    code: 'DM',
    title: 'Danh mục thuốc',
    to: '/drugs',
    icon: <Pill className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager', 'Pharmacist'],
  },
  {
    code: 'BC01',
    title: 'Tồn kho & HSD',
    to: '/reports/inventory',
    icon: <Boxes className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager'],
  },
  {
    code: 'BC02',
    title: 'Công nợ NCC',
    to: '/reports/procurement',
    icon: <FileSpreadsheet className="w-4 h-4" />,
    roles: ['Admin', 'WarehouseManager'],
  },
  {
    code: 'BC03',
    title: 'Doanh thu',
    to: '/reports/revenue',
    icon: <BarChart3 className="w-4 h-4" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    code: 'BC04',
    title: 'Thuốc kê đơn',
    to: '/reports/prescriptions',
    icon: <ReceiptText className="w-4 h-4" />,
    roles: ['Admin', 'Pharmacist'],
  },
  {
    code: 'BC05',
    title: 'Lợi nhuận gộp',
    to: '/reports/profit',
    icon: <TrendingUp className="w-4 h-4" />,
    roles: ['Admin'],
  },
];

// Wave 2 chart color tokens aligned with the GPP clinical palette
const CHART_COLORS = {
  primary: '#00685F',
  safe: '#059669',
  near: '#D97706',
  expired: '#DC2626',
  grid: '#e2e8f0',
  axis: '#64748b',
};

function formatCompactVnd(value: number): string {
  if (Math.abs(value) >= 1_000_000_000) return `${(value / 1_000_000_000).toFixed(1)}tỷ`;
  if (Math.abs(value) >= 1_000_000) return `${(value / 1_000_000).toFixed(1)}tr`;
  if (Math.abs(value) >= 1_000) return `${Math.round(value / 1_000)}k`;
  return String(Math.round(value));
}

function classifyAlert(item: InventoryAlertItem, canDispose: boolean): ClassifiedAlert {
  const isExpiryCategory = item.category.toLowerCase().includes('hạn') || item.category.toLowerCase().includes('fefo');
  const titleLower = item.title.toLowerCase();

  if (isExpiryCategory) {
    const isExpired = item.severity === 'Critical' || titleLower.includes('hết hạn');
    if (isExpired) {
      return {
        item,
        kind: 'expired',
        label: 'Quá hạn',
        badgeTone: 'danger',
        cardClass: 'bg-rose-50/75 border-rose-200 hover:border-rose-300',
        targetPath: canDispose ? '/disposals' : '/batches',
      };
    }
    return {
      item,
      kind: 'near',
      label: 'Cận hạn',
      badgeTone: 'warning',
      cardClass: 'bg-amber-50/75 border-amber-200 hover:border-amber-300',
      targetPath: '/batches',
    };
  }

  const isOutOfStock = item.severity === 'Critical' || titleLower.includes('hết hàng');
  return {
    item,
    kind: 'low',
    label: isOutOfStock ? 'Hết tồn' : 'Dưới tồn tối thiểu',
    badgeTone: isOutOfStock ? 'danger' : 'warning',
    cardClass: isOutOfStock
      ? 'bg-rose-50/70 border-rose-200 hover:border-rose-300'
      : 'bg-orange-50/75 border-orange-200 hover:border-orange-300',
    targetPath: '/drugs',
  };
}

export function DashboardPage() {
  const navigate = useNavigate();
  const { user, hasRole } = useAuth();
  const { alerts, metrics, refreshNow } = useAlertStream();
  const { profile, isLoading: loadingProfile } = usePharmacyProfile();

  const [alertFilter, setAlertFilter] = useState<AlertFilter>('all');
  const [refreshing, setRefreshing] = useState(false);

  const canViewSales = hasRole('Admin', 'Pharmacist');
  const canViewInventoryReport = hasRole('Admin', 'WarehouseManager');
  const canDispose = hasRole('Admin', 'WarehouseManager');

  const dateRange = useMemo(
    () => ({
      fromDate: toIsoDateInput(addDays(new Date(), -90)),
      toDate: toIsoDateInput(new Date()),
    }),
    []
  );

  // Role-gated report queries prevent unauthorized 403 requests for any role
  const { data: bc03Rows = [] } = useQuery({
    queryKey: ['dashboard-bc03', dateRange.fromDate, dateRange.toDate],
    queryFn: () => {
      const p = new URLSearchParams(dateRange);
      return apiGet<Bc03Row[]>(`/api/reports/bc03?${p.toString()}`);
    },
    enabled: canViewSales,
    retry: false,
  });

  const { data: bc01 } = useQuery({
    queryKey: ['dashboard-bc01'],
    queryFn: () => apiGet<Bc01Summary>('/api/reports/bc01'),
    enabled: canViewInventoryReport,
    retry: false,
  });

  // Classify realtime SSE alerts into urgency buckets
  const classifiedAlerts = useMemo(
    () => alerts.map((item) => classifyAlert(item, canDispose)),
    [alerts, canDispose]
  );

  const alertCounts = useMemo(() => {
    const expired = classifiedAlerts.filter((a) => a.kind === 'expired').length;
    const near = classifiedAlerts.filter((a) => a.kind === 'near').length;
    const low = classifiedAlerts.filter((a) => a.kind === 'low').length;
    const outOfStock = classifiedAlerts.filter(
      (a) => a.kind === 'low' && a.item.severity === 'Critical'
    ).length;
    return {
      all: classifiedAlerts.length,
      expired,
      near,
      low,
      expiryTotal: expired + near,
      outOfStock,
    };
  }, [classifiedAlerts]);

  const filteredAlerts = useMemo(() => {
    if (alertFilter === 'all') return classifiedAlerts;
    return classifiedAlerts.filter((a) => a.kind === alertFilter);
  }, [classifiedAlerts, alertFilter]);

  // Aggregate BC03 rows by day for the Recharts revenue/profit chart
  const salesSummary = useMemo(() => {
    const totalRevenue = bc03Rows.reduce((s, r) => s + r.netRevenue, 0);
    const totalGrossProfit = bc03Rows.reduce((s, r) => s + r.grossProfit, 0);
    const totalInvoices = bc03Rows.reduce((s, r) => s + r.invoiceCount, 0);

    const byDate = new Map<string, { isoDate: string; label: string; netRevenue: number; grossProfit: number }>();
    for (const row of bc03Rows) {
      const isoDate = row.date.slice(0, 10);
      const existing = byDate.get(isoDate);
      if (existing) {
        existing.netRevenue += row.netRevenue;
        existing.grossProfit += row.grossProfit;
      } else {
        byDate.set(isoDate, {
          isoDate,
          label: formatDate(row.date).slice(0, 5),
          netRevenue: row.netRevenue,
          grossProfit: row.grossProfit,
        });
      }
    }
    const chartData = Array.from(byDate.values())
      .sort((a, b) => a.isoDate.localeCompare(b.isoDate))
      .slice(-10);

    return { totalRevenue, totalGrossProfit, totalInvoices, chartData };
  }, [bc03Rows]);

  const inventoryChartData = useMemo(() => {
    const total = bc01?.totalBatches ?? 0;
    const expired = bc01?.expiredBatchCount ?? 0;
    const near = bc01?.nearExpiryBatchCount ?? 0;
    const safe = Math.max(0, total - expired - near);
    return {
      safe,
      data: [
        { name: 'An toàn', count: safe, color: CHART_COLORS.safe },
        { name: 'Cận hạn', count: near, color: CHART_COLORS.near },
        { name: 'Quá hạn', count: expired, color: CHART_COLORS.expired },
      ],
    };
  }, [bc01]);

  const visibleQuickLinks = QUICK_LINKS.filter(
    (item) => !user?.role || item.roles.includes(user.role)
  );

  const primaryAction =
    user?.role === 'WarehouseManager'
      ? { label: 'Quản lý Lô thuốc FEFO', to: '/batches' }
      : { label: 'Mở quầy Bán thuốc POS', to: '/pos' };

  const handleManualRefresh = async () => {
    setRefreshing(true);
    try {
      await refreshNow();
    } finally {
      setRefreshing(false);
    }
  };

  return (
    <div className="space-y-4">
      {/* Hero Welcome Banner */}
      <section
        className="group rounded-2xl px-5 py-4 border border-border-hairline shadow-clinical relative overflow-hidden animate-intro-reveal"
        style={{ background: 'linear-gradient(135deg, #eff6ff 0%, #eaf4f6 48%, #d7f5ec 100%)' }}
      >
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 hero-aurora opacity-85" />
        <div aria-hidden="true" className="pointer-events-none absolute -top-24 -right-16 w-64 h-64 rounded-full bg-primary/15 blur-3xl animate-float-slow" />
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 intro-dot-grid opacity-45 [mask-image:radial-gradient(ellipse_at_top_right,black,transparent_75%)]" />

        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4 relative z-10">
          <div className="flex items-start sm:items-center gap-4 max-w-3xl">
            {profile.pharmacyLogoUrl ? (
              <img
                src={profile.pharmacyLogoUrl}
                alt={profile.pharmacyName}
                className="w-14 h-14 rounded-2xl object-contain bg-white/95 border border-white shadow-sm p-1.5 shrink-0"
              />
            ) : (
              <div className="w-14 h-14 rounded-2xl btn-primary-gradient text-white flex items-center justify-center shrink-0 shadow-md">
                <ShieldCheck className="w-7 h-7" />
              </div>
            )}

            <div className="space-y-1">
              <div className="flex flex-wrap items-center gap-2">
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-primary text-white text-[10px] font-bold tracking-wide shadow-xs">
                  <Sparkles className="w-3 h-3" />
                  TỔNG QUAN VẬN HÀNH
                </span>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full bg-emerald-50 border border-emerald-200 text-emerald-800 text-[11px] font-semibold">
                  <span className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse" />
                  SSE Realtime
                </span>
                {user && (
                  <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full bg-white/85 border border-primary/15 text-primary text-[11px] font-semibold">
                    {translateRole(user.role)}
                  </span>
                )}
              </div>

              <h1 className="font-headline text-xl sm:text-2xl font-extrabold text-on-surface tracking-tight leading-tight">
                {profile.pharmacyName}
                {user && (
                  <span className="text-on-surface-variant font-semibold text-base sm:text-lg ml-2">
                    — Xin chào, {user.fullName}
                  </span>
                )}
              </h1>
              <p className="text-xs text-on-surface-variant font-medium">
                Giám sát doanh thu, tồn kho theo lô FEFO và cảnh báo nghiệp vụ thời gian thực đạt chuẩn GPP.
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2 shrink-0">
            <button
              type="button"
              onClick={handleManualRefresh}
              disabled={refreshing}
              className="h-9 px-3 rounded-xl bg-white/90 hover:bg-white border border-border-hairline text-xs font-semibold text-primary inline-flex items-center gap-1.5 cursor-pointer transition-colors shadow-xs disabled:opacity-60"
            >
              <RefreshCw className={cn('w-3.5 h-3.5', refreshing && 'animate-spin')} />
              <span>Làm mới</span>
            </button>
            <button
              type="button"
              onClick={() => navigate(primaryAction.to)}
              className="group/btn btn-shine btn-primary-gradient inline-flex items-center justify-center gap-2 h-9 px-4 rounded-xl text-white text-xs font-bold cursor-pointer shadow-sm active:scale-[0.98]"
            >
              <span>{primaryAction.label}</span>
              <ArrowRight className="w-4 h-4 transition-transform duration-200 group-hover/btn:translate-x-0.5" />
            </button>
          </div>
        </div>
      </section>

      {/* Cross-Module 4-Card KPI Summary Grid */}
      <section
        className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        {canViewSales ? (
          <>
            <KpiCard
              title="Doanh thu thuần (90 ngày)"
              valueText={formatVnd(salesSummary.totalRevenue)}
              badgeText={
                metrics && metrics.netSessionRevenue > 0
                  ? `Phiên SSE: +${formatVnd(metrics.netSessionRevenue)}`
                  : 'BC03 • Thực thu'
              }
              subText={`Lợi nhuận gộp: ${formatVnd(salesSummary.totalGrossProfit)}`}
              tone="primary"
              progressRatio={salesSummary.totalRevenue > 0 ? 0.85 : 0.12}
              icon={<Wallet className="w-4 h-4" />}
              onClick={() => navigate('/reports/revenue')}
            />
            <KpiCard
              title="Đơn hoàn tất"
              valueText={formatNumber(salesSummary.totalInvoices)}
              unitText="đơn"
              badgeText={
                metrics && metrics.completedInvoiceCount > 0
                  ? `Phiên SSE: +${metrics.completedInvoiceCount}`
                  : 'POS & VietQR'
              }
              subText="Mở nhanh quầy bán thuốc"
              tone="success"
              progressRatio={salesSummary.totalInvoices > 0 ? 0.78 : 0.12}
              icon={<CheckCircle2 className="w-4 h-4" />}
              onClick={() => navigate('/pos')}
            />
          </>
        ) : (
          <>
            <KpiCard
              title="Giá trị vốn tồn kho"
              valueText={formatVnd(bc01?.totalStockCostValue ?? 0)}
              badgeText={`${formatNumber(bc01?.totalBatches ?? 0)} lô`}
              subText={`Tổng tồn: ${formatNumber(bc01?.totalUnitsInStock ?? 0)} ĐVT`}
              tone="primary"
              progressRatio={(bc01?.totalStockCostValue ?? 0) > 0 ? 0.84 : 0.12}
              icon={<Wallet className="w-4 h-4" />}
              onClick={() => navigate('/reports/inventory')}
            />
            <KpiCard
              title="Lô đang lưu kho (FEFO)"
              valueText={formatNumber(bc01?.totalBatches ?? 0)}
              unitText="lô"
              badgeText={`An toàn: ${formatNumber(inventoryChartData.safe)}`}
              subText="Theo dõi hạn dùng & xuất FEFO"
              tone="success"
              progressRatio={
                (bc01?.totalBatches ?? 0) > 0
                  ? inventoryChartData.safe / (bc01?.totalBatches ?? 1)
                  : 0.12
              }
              icon={<Boxes className="w-4 h-4" />}
              onClick={() => navigate('/batches')}
            />
          </>
        )}

        <KpiCard
          title="Cảnh báo tồn thấp"
          valueText={formatNumber(alertCounts.low)}
          unitText="mặt hàng"
          badgeText={alertCounts.outOfStock > 0 ? `Hết tồn: ${alertCounts.outOfStock}` : 'Dưới định mức Min'}
          subText="Nhấp để kiểm tra danh mục thuốc"
          tone={alertCounts.low > 0 ? 'warning' : 'success'}
          progressRatio={alertCounts.all > 0 ? alertCounts.low / alertCounts.all : 0.1}
          icon={<PackageMinus className="w-4 h-4" />}
          onClick={() => navigate('/drugs')}
        />

        <KpiCard
          title="Cảnh báo cận hạn / quá hạn"
          valueText={formatNumber(alertCounts.expiryTotal)}
          unitText="lô"
          badgeText={`Quá hạn: ${alertCounts.expired} • Cận hạn: ${alertCounts.near}`}
          subText="Xử lý lô FEFO / xuất hủy"
          tone={alertCounts.expired > 0 ? 'danger' : alertCounts.near > 0 ? 'warning' : 'success'}
          progressRatio={alertCounts.all > 0 ? alertCounts.expiryTotal / alertCounts.all : 0.1}
          icon={<AlertTriangle className="w-4 h-4" />}
          onClick={() => navigate('/batches')}
        />
      </section>

      {/* Main Analytics + Realtime SSE Alerts Section */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-4">
        {/* Left: Recharts + Quick Action Shortcuts */}
        <div
          className="lg:col-span-7 flex flex-col gap-4 animate-intro-reveal"
          style={{ '--stagger-delay': '120ms' } as CSSProperties}
        >
          <div className="bg-surface-lowest rounded-2xl p-4 sm:p-5 border border-border-hairline shadow-clinical">
            <div className="flex items-start sm:items-center justify-between gap-2 pb-3 border-b border-surface-container">
              <div className="flex items-center gap-2.5 min-w-0">
                <div className="w-8 h-8 rounded-lg bg-teal-50 text-primary flex items-center justify-center shrink-0">
                  <BarChart3 className="w-4 h-4" />
                </div>
                <div className="min-w-0">
                  <h2 className="font-headline text-sm sm:text-base font-bold text-on-surface leading-snug">
                    {canViewSales
                      ? 'Biểu đồ Doanh thu & Lợi nhuận gộp (BC03)'
                      : 'Phân bố tình trạng Lô thuốc FEFO (BC01)'}
                  </h2>
                  <p className="text-[11px] text-outline">
                    {canViewSales
                      ? 'Tổng hợp 10 ngày phát sinh hóa đơn gần nhất'
                      : 'Số lượng lô đang tồn kho phân loại theo hạn sử dụng'}
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={() => navigate(canViewSales ? '/reports/revenue' : '/reports/inventory')}
                className="text-xs font-semibold text-primary hover:underline inline-flex items-center gap-1 cursor-pointer shrink-0 whitespace-nowrap"
              >
                Xem báo cáo <ArrowRight className="w-3.5 h-3.5" />
              </button>
            </div>

            <div className="mt-4 h-[240px]">
              {canViewSales ? (
                salesSummary.chartData.length > 0 ? (
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={salesSummary.chartData} margin={{ top: 8, right: 8, left: 0, bottom: 4 }}>
                      <CartesianGrid strokeDasharray="3 3" stroke={CHART_COLORS.grid} vertical={false} />
                      <XAxis dataKey="label" tick={{ fill: CHART_COLORS.axis, fontSize: 11 }} axisLine={false} tickLine={false} />
                      <YAxis tickFormatter={formatCompactVnd} tick={{ fill: CHART_COLORS.axis, fontSize: 11 }} axisLine={false} tickLine={false} width={52} />
                      <Tooltip
                        formatter={(value: number | string, name: string) => [
                          formatVnd(Number(value)),
                          name === 'netRevenue' ? 'Doanh thu thuần' : 'Lợi nhuận gộp',
                        ]}
                        contentStyle={{
                          borderRadius: '12px',
                          border: '1px solid #cbd5e1',
                          boxShadow: '0 8px 24px rgba(15, 23, 42, 0.08)',
                          fontSize: '12px',
                        }}
                      />
                      <Legend
                        formatter={(val) => (val === 'netRevenue' ? 'Doanh thu thuần' : 'Lợi nhuận gộp')}
                        wrapperStyle={{ fontSize: '12px' }}
                      />
                      <Bar dataKey="netRevenue" fill={CHART_COLORS.primary} radius={[6, 6, 0, 0]} maxBarSize={32} />
                      <Bar dataKey="grossProfit" fill={CHART_COLORS.safe} radius={[6, 6, 0, 0]} maxBarSize={32} />
                    </BarChart>
                  </ResponsiveContainer>
                ) : (
                  <div className="h-full flex flex-col items-center justify-center text-xs text-outline gap-1.5">
                    <BarChart3 className="w-7 h-7 opacity-40" />
                    <span>Chưa có dữ liệu doanh thu trong 90 ngày gần nhất.</span>
                  </div>
                )
              ) : (bc01?.totalBatches ?? 0) > 0 ? (
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={inventoryChartData.data} margin={{ top: 8, right: 12, left: 0, bottom: 4 }}>
                    <CartesianGrid strokeDasharray="3 3" stroke={CHART_COLORS.grid} vertical={false} />
                    <XAxis dataKey="name" tick={{ fill: CHART_COLORS.axis, fontSize: 12 }} axisLine={false} tickLine={false} />
                    <YAxis allowDecimals={false} tick={{ fill: CHART_COLORS.axis, fontSize: 11 }} axisLine={false} tickLine={false} width={40} />
                    <Tooltip
                      formatter={(value: number | string) => [`${formatNumber(Number(value))} lô`, 'Số lượng']}
                      contentStyle={{
                        borderRadius: '12px',
                        border: '1px solid #cbd5e1',
                        boxShadow: '0 8px 24px rgba(15, 23, 42, 0.08)',
                        fontSize: '12px',
                      }}
                    />
                    <Bar dataKey="count" radius={[8, 8, 0, 0]} maxBarSize={68}>
                      {inventoryChartData.data.map((entry) => (
                        <Cell key={entry.name} fill={entry.color} />
                      ))}
                    </Bar>
                  </BarChart>
                </ResponsiveContainer>
              ) : (
                <div className="h-full flex flex-col items-center justify-center text-xs text-outline gap-1.5">
                  <Boxes className="w-7 h-7 opacity-40" />
                  <span>Chưa có dữ liệu lô thuốc trong báo cáo BC01.</span>
                </div>
              )}
            </div>
          </div>

          {/* Quick Navigation Links (BC01–BC05, FEFO, POS) */}
          <div className="bg-surface-lowest rounded-2xl p-4 sm:p-5 border border-border-hairline shadow-clinical">
            <div className="flex items-center justify-between gap-2 pb-3 border-b border-surface-container">
              <h2 className="font-headline text-sm font-bold text-on-surface">
                Liên kết xử lý nhanh theo phân quyền
              </h2>
              <span className="text-[11px] font-medium text-outline shrink-0 whitespace-nowrap">{visibleQuickLinks.length} chức năng</span>
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-2.5 mt-3">
              {visibleQuickLinks.map((item) => (
                <button
                  key={item.to}
                  type="button"
                  onClick={() => navigate(item.to)}
                  className="group text-left p-2.5 rounded-xl bg-surface-low/70 hover:bg-teal-50/70 border border-border-hairline/70 hover:border-primary/40 transition-all duration-150 flex items-center gap-2.5 cursor-pointer active:scale-[0.985]"
                >
                  <div className="w-8 h-8 rounded-lg bg-white border border-border-hairline text-primary flex items-center justify-center shrink-0 transition-colors group-hover:bg-primary group-hover:text-white group-hover:border-primary">
                    {item.icon}
                  </div>
                  <div className="min-w-0">
                    <div className="font-mono-data text-[10px] font-bold text-primary/90">{item.code}</div>
                    <div className="text-xs font-semibold text-on-surface leading-snug">{item.title}</div>
                  </div>
                </button>
              ))}
            </div>
          </div>
        </div>

        {/* Right: Realtime SSE Alerts Feed */}
        <div
          className="lg:col-span-5 bg-surface-lowest rounded-2xl p-4 sm:p-5 border border-border-hairline shadow-clinical flex flex-col animate-intro-reveal"
          style={{ '--stagger-delay': '180ms' } as CSSProperties}
        >
          <div className="flex items-start justify-between gap-2 pb-3 border-b border-surface-container">
            <div className="flex items-center gap-2.5">
              <div className="w-8 h-8 rounded-lg bg-rose-50 text-error flex items-center justify-center shrink-0">
                <BellRing className="w-4 h-4" />
              </div>
              <div>
                <h2 className="font-headline text-sm sm:text-base font-bold text-on-surface">
                  Cảnh báo Realtime (SSE)
                </h2>
                <div className="inline-flex items-center gap-1.5 text-[11px] font-semibold text-emerald-700 mt-0.5">
                  <Radio className="w-3 h-3 animate-pulse" />
                  <span>Đang kết nối SSE</span>
                  <span className="text-outline font-normal">• {alertCounts.all} cảnh báo</span>
                </div>
              </div>
            </div>
            <button
              type="button"
              onClick={handleManualRefresh}
              title="Làm mới cảnh báo"
              className="w-8 h-8 rounded-lg border border-border-hairline hover:border-primary/40 hover:bg-surface-low flex items-center justify-center text-primary cursor-pointer transition-colors shrink-0"
            >
              <RefreshCw className={cn('w-3.5 h-3.5', refreshing && 'animate-spin')} />
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-1.5 mt-3">
            {(
              [
                { key: 'all', label: 'Tất cả', count: alertCounts.all },
                { key: 'expired', label: 'Quá hạn', count: alertCounts.expired },
                { key: 'near', label: 'Cận hạn', count: alertCounts.near },
                { key: 'low', label: 'Tồn thấp', count: alertCounts.low },
              ] as { key: AlertFilter; label: string; count: number }[]
            ).map((tab) => (
              <button
                key={tab.key}
                type="button"
                onClick={() => setAlertFilter(tab.key)}
                className={cn(
                  'px-2.5 py-1 rounded-full text-[11px] font-semibold border transition-colors cursor-pointer',
                  alertFilter === tab.key
                    ? 'bg-primary text-white border-primary'
                    : 'bg-surface-low text-on-surface-variant border-border-hairline hover:border-primary/40'
                )}
              >
                {tab.label} ({tab.count})
              </button>
            ))}
          </div>

          <div className="mt-3 flex-1 space-y-2 max-h-[340px] overflow-y-auto custom-scroll pr-1">
            {filteredAlerts.length === 0 ? (
              <div className="py-10 text-center rounded-xl bg-emerald-50/50 border border-emerald-200/70">
                <CheckCircle2 className="w-7 h-7 text-emerald-600 mx-auto mb-1.5" />
                <div className="text-xs font-bold text-emerald-800">Không có cảnh báo ở nhóm này</div>
                <div className="text-[11px] text-emerald-700/80 mt-0.5">Tất cả chỉ số kho đang ở ngưỡng an toàn.</div>
              </div>
            ) : (
              filteredAlerts.map((entry, idx) => (
                <button
                  key={`${entry.item.category}-${entry.item.drugId}-${idx}`}
                  type="button"
                  onClick={() => navigate(entry.targetPath)}
                  className={cn(
                    'w-full text-left p-3 rounded-xl border transition-all cursor-pointer hover:shadow-xs',
                    entry.cardClass
                  )}
                >
                  <div className="flex items-start justify-between gap-2">
                    <span className="text-xs font-bold text-on-surface leading-snug">
                      {entry.item.title}
                    </span>
                    <StatusBadge label={entry.label} tone={entry.badgeTone} />
                  </div>
                  <p className="text-[11px] text-on-surface-variant mt-1 leading-relaxed">
                    {entry.item.message}
                  </p>
                  <div className="flex items-center justify-between gap-2 mt-1.5 text-[10.5px] text-outline font-mono-data">
                    <span>{entry.item.category}</span>
                    <span>{formatDateTime(entry.item.occurredAt)}</span>
                  </div>
                </button>
              ))
            )}
          </div>

          {metrics && metrics.recentActivities && metrics.recentActivities.length > 0 && (
            <div className="mt-3 pt-3 border-t border-surface-container space-y-1.5">
              <div className="inline-flex items-center gap-1.5 text-[10.5px] font-bold uppercase tracking-wider text-outline">
                <Activity className="w-3.5 h-3.5 text-primary" />
                Hoạt động phiên gần nhất (SSE)
              </div>
              <div className="space-y-1">
                {metrics.recentActivities.slice(0, 3).map((act, idx) => (
                  <div
                    key={idx}
                    className="text-[11px] text-on-surface-variant bg-surface-low rounded-lg px-2.5 py-1.5 font-mono-data truncate"
                    title={act}
                  >
                    {act}
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </section>

      {/* Compact Pharmacy GPP Facility Profile Strip */}
      <section
        className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 animate-intro-reveal"
        style={{ '--stagger-delay': '240ms' } as CSSProperties}
      >
        <div className="bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-xs flex items-start gap-3">
          <div className="w-8 h-8 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
            <UserCheck className="w-4 h-4" />
          </div>
          <div className="min-w-0">
            <div className="text-[10.5px] font-bold uppercase tracking-wide text-outline">Dược sĩ phụ trách</div>
            <div className={cn('text-xs font-bold text-on-surface truncate mt-0.5', loadingProfile && 'animate-pulse')}>
              {profile.chiefPharmacistName || 'Chưa cập nhật'}
            </div>
            <div className="inline-flex items-center gap-1 text-[10.5px] text-primary mt-0.5">
              <Award className="w-3 h-3" /> Chuẩn hành nghề GPP
            </div>
          </div>
        </div>

        <div className="bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-xs flex items-start gap-3">
          <div className="w-8 h-8 rounded-lg bg-emerald-50 text-emerald-700 flex items-center justify-center shrink-0">
            <FileBadge2 className="w-4 h-4" />
          </div>
          <div className="min-w-0">
            <div className="text-[10.5px] font-bold uppercase tracking-wide text-outline">Pháp lý / Số GCN</div>
            <div className="font-mono-data text-xs font-bold text-on-surface truncate mt-0.5">
              {profile.gppCertificateNumber || 'Đạt chuẩn GPP'}
            </div>
            <div className="inline-flex items-center gap-1 text-[10.5px] text-emerald-700 mt-0.5">
              <CheckCircle2 className="w-3 h-3" /> Bảo quản GSP / GPP
            </div>
          </div>
        </div>

        <div className="bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-xs flex items-start gap-3">
          <div className="w-8 h-8 rounded-lg bg-surface-container text-primary flex items-center justify-center shrink-0">
            <MapPin className="w-4 h-4" />
          </div>
          <div className="min-w-0">
            <div className="text-[10.5px] font-bold uppercase tracking-wide text-outline">Địa chỉ cơ sở</div>
            <div className="text-xs font-semibold text-on-surface line-clamp-1 mt-0.5">
              {profile.pharmacyAddress || 'Chưa cập nhật địa chỉ'}
            </div>
            <div className="inline-flex items-center gap-1 text-[10.5px] text-outline mt-0.5">
              <Clock className="w-3 h-3 text-primary" /> 07:00 – 22:00 hằng ngày
            </div>
          </div>
        </div>

        <div className="bg-surface-lowest rounded-xl p-3.5 border border-border-hairline shadow-xs flex items-start gap-3">
          <div className="w-8 h-8 rounded-lg bg-teal-50 text-primary flex items-center justify-center shrink-0">
            <Phone className="w-4 h-4" />
          </div>
          <div className="min-w-0">
            <div className="text-[10.5px] font-bold uppercase tracking-wide text-outline">Liên hệ nhà thuốc</div>
            <div className="font-mono-data text-xs font-bold text-primary truncate mt-0.5">
              {profile.pharmacyHotline || 'Chưa cập nhật'}
            </div>
            <div className="inline-flex items-center gap-1 text-[10.5px] text-outline truncate mt-0.5">
              <Mail className="w-3 h-3 shrink-0" /> {profile.pharmacyEmail || 'Chưa cập nhật email'}
            </div>
          </div>
        </div>
      </section>
    </div>
  );
}
