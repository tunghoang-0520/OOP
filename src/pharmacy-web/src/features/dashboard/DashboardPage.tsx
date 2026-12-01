import { useQuery } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import {
  ArrowRight,
  Calendar,
  CreditCard,
  FileCheck,
  Pill,
  Receipt,
  ShieldCheck,
  Wallet,
} from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd } from '../../lib/formatters';
import { KpiCard, type KpiTone } from '../../components/ui/KpiCard';
import { StatusBadge, type BadgeTone } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { cn } from '../../lib/cn';

interface DashboardResponse {
  bannerTitle: string;
  bannerSubtitle: string;
  updatedAtText: string;
  kpis: {
    title: string;
    valueText: string;
    unitText: string;
    badgeText: string;
    subText: string;
    tone: string;
    progressRatio: number;
    targetRoute: string;
  }[];
  gridTitle: string;
  gridCountBadge: string;
  batches: {
    batchId: number;
    batchNumber: string;
    drugName: string;
    subtitle: string;
    supplierName: string;
    quantityOnHand: number;
    unit: string;
    manufactureDate: string;
    expiryDate: string;
    daysRemaining: number;
    historicalCostPrice: number;
    listPrice: number;
    statusBadge: string;
    severity: 'safe' | 'warning' | 'danger' | 'neutral';
  }[];
  leftFeedTitle: string;
  leftFeedActionLabel: string;
  leftFeedRoute: string;
  recentDocs: {
    code: string;
    statusText: string;
    subtitle: string;
    metaText: string;
    amountText: string;
    actionLabel: string;
    targetRoute: string;
  }[];
  rightFeedTitle: string;
  rightFeedBadge: string;
  scheduleItems: {
    title: string;
    subtitle: string;
    amountText: string;
    actionLabel: string;
    isUrgent: boolean;
    targetRoute: string;
  }[];
  rightFooterLabel: string;
  rightFooterValue: string;
}

const KPI_ICONS = [
  <Wallet className="w-4 h-4" />,
  <Pill className="w-4 h-4" />,
  <Calendar className="w-4 h-4" />,
  <Receipt className="w-4 h-4" />,
];

export function DashboardPage() {
  const navigate = useNavigate();
  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['dashboard'],
    queryFn: () => apiGet<DashboardResponse>('/api/dashboard'),
  });

  const errorMessage = isError
    ? error instanceof ApiError
      ? error.message
      : 'Không thể tải dữ liệu bảng điều khiển. Vui lòng thử lại sau.'
    : null;

  if (isError && !data) {
    return (
      <div className="space-y-4">
        <FormErrorBanner message={errorMessage} />
      </div>
    );
  }

  if (isLoading || !data) {
    return (
      <div className="space-y-4">
        <div className="h-20 rounded-xl bg-surface-low animate-pulse" />
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="h-36 rounded-xl bg-surface-lowest border border-border-hairline animate-pulse" />
          ))}
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-5 animate-fade-slide-in">
      <FormErrorBanner message={errorMessage} />
      {/* Top GSP Operational Banner */}
      <div
        className="rounded-2xl p-5 border border-border-hairline flex flex-col md:flex-row items-start md:items-center justify-between gap-3 shadow-clinical relative overflow-hidden"
        style={{ background: 'linear-gradient(135deg, #eff4ff 0%, #e5eeff 55%, #d9f9f1 100%)' }}
      >
        <div className="flex items-center gap-3.5 relative">
          <div className="w-11 h-11 rounded-xl bg-primary text-white flex items-center justify-center shrink-0 shadow-sm">
            <ShieldCheck className="w-5 h-5" />
          </div>
          <div>
            <p className="font-headline text-base font-bold text-on-surface">{data.bannerTitle}</p>
            <p className="text-xs text-on-surface-variant mt-0.5">{data.bannerSubtitle}</p>
          </div>
        </div>
        <div className="flex items-center gap-2 self-end md:self-auto shrink-0">
          <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-surface-lowest text-primary font-mono-data text-[11px] font-semibold border border-border-hairline">
            <span className="w-2 h-2 rounded-full bg-primary animate-pulse" />
            GSP-TEMP: 21.4°C / 58% RH
          </span>
          <span className="font-mono-data text-[11px] text-on-surface-variant bg-surface-container px-2.5 py-1 rounded-lg">
            {data.updatedAtText}
          </span>
        </div>
      </div>

      {/* 4 KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {data.kpis.map((kpi, idx) => (
          <KpiCard
            key={kpi.title}
            title={kpi.title}
            valueText={kpi.valueText}
            unitText={kpi.unitText}
            badgeText={kpi.badgeText}
            subText={kpi.subText}
            tone={(kpi.tone as KpiTone) || 'primary'}
            progressRatio={kpi.progressRatio}
            icon={KPI_ICONS[idx % KPI_ICONS.length]}
            onClick={() => navigate(kpi.targetRoute)}
          />
        ))}
      </div>

      {/* Bảng Danh Mục Lô Thuốc Hiện Hành (FEFO) */}
      <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden">
        <div className="px-5 py-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 border-b border-surface-container">
          <div className="flex items-center gap-2.5">
            <h3 className="font-headline text-sm font-bold text-on-surface">{data.gridTitle}</h3>
            <span className="font-mono-data text-[11px] font-semibold text-primary bg-secondary-fixed/60 px-2.5 py-0.5 rounded-full">
              {data.gridCountBadge}
            </span>
          </div>
          <div className="flex items-center gap-4 text-[11px] font-medium text-on-surface-variant">
            <span className="inline-flex items-center gap-1.5">
              <span className="w-2.5 h-2.5 rounded-full bg-tertiary" /> &gt; 30 Ngày
            </span>
            <span className="inline-flex items-center gap-1.5">
              <span className="w-2.5 h-2.5 rounded-full bg-warning" /> Cận date (≤ 30n)
            </span>
            <span className="inline-flex items-center gap-1.5">
              <span className="w-2.5 h-2.5 rounded-full bg-error" /> Hết hạn
            </span>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-surface-low text-outline text-[11px] font-semibold uppercase tracking-wider border-b border-border-hairline">
                <th className="py-3 px-4">Mã Lô</th>
                <th className="py-3 px-4">Tên Biệt Dược &amp; Hoạt Chất</th>
                <th className="py-3 px-4">Nhà Cung Cấp</th>
                <th className="py-3 px-4 text-right">Tồn Kho</th>
                <th className="py-3 px-4">ĐVT</th>
                <th className="py-3 px-4">NSX</th>
                <th className="py-3 px-4">Hạn Sử Dụng (EXP)</th>
                <th className="py-3 px-4 text-right">Giá Nhập</th>
                <th className="py-3 px-4 text-right">Giá Lẻ</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-surface-container text-[13px]">
              {data.batches.map((b) => (
                <tr
                  key={b.batchId}
                  onClick={() => navigate('/batches')}
                  className={cn(
                    'cursor-pointer transition-colors hover:bg-surface-low/60',
                    b.severity === 'danger' && 'bg-rose-50/40',
                    b.severity === 'warning' && 'bg-amber-50/40'
                  )}
                >
                  <td className="py-3 px-4 font-mono-data font-bold text-primary whitespace-nowrap">
                    {b.batchNumber}
                  </td>
                  <td className="py-3 px-4">
                    <div className="font-semibold text-on-surface">{b.drugName}</div>
                    <div className="text-[11px] text-outline">{b.subtitle}</div>
                  </td>
                  <td className="py-3 px-4 text-on-surface-variant">{b.supplierName}</td>
                  <td className="py-3 px-4 text-right font-mono-data font-bold">{formatNumber(b.quantityOnHand)}</td>
                  <td className="py-3 px-4">
                    <span className="px-2 py-0.5 rounded bg-surface-container text-[11px] font-medium">
                      {b.unit}
                    </span>
                  </td>
                  <td className="py-3 px-4 font-mono-data text-outline text-xs">{formatDate(b.manufactureDate)}</td>
                  <td className="py-3 px-4">
                    <div className="flex flex-col gap-1 items-start">
                      <span className="font-mono-data font-semibold text-xs">{formatDate(b.expiryDate)}</span>
                      <StatusBadge
                        label={b.statusBadge}
                        tone={b.severity as BadgeTone}
                        dot
                        pulse={b.severity === 'danger'}
                      />
                    </div>
                  </td>
                  <td className="py-3 px-4 text-right font-mono-data text-outline">{formatVnd(b.historicalCostPrice)}</td>
                  <td className="py-3 px-4 text-right font-mono-data font-bold text-primary">{formatVnd(b.listPrice)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* Bottom 12-Col Feed Section */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
        {/* Left Feed (7 cols) */}
        <div className="lg:col-span-7 bg-surface-lowest rounded-xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between pb-3">
              <div className="flex items-center gap-2">
                <FileCheck className="w-5 h-5 text-primary" />
                <h4 className="font-headline text-sm font-bold text-on-surface">{data.leftFeedTitle}</h4>
              </div>
              <button
                type="button"
                onClick={() => navigate(data.leftFeedRoute)}
                className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
              >
                <span>{data.leftFeedActionLabel}</span>
                <ArrowRight className="w-3.5 h-3.5" />
              </button>
            </div>

            <div className="space-y-2.5 mt-1">
              {data.recentDocs.length === 0 ? (
                <div className="py-8 text-center text-xs text-outline bg-surface-low rounded-xl">
                  Chưa có chứng từ phát sinh gần đây.
                </div>
              ) : (
                data.recentDocs.map((doc) => (
                  <div
                    key={doc.code}
                    className="p-3.5 rounded-xl bg-surface-low hover:bg-surface-container/70 transition-colors flex flex-col sm:flex-row sm:items-center justify-between gap-3"
                  >
                    <div className="space-y-0.5">
                      <div className="flex items-center gap-2">
                        <span className="font-mono-data text-sm font-bold text-on-surface">{doc.code}</span>
                        <StatusBadge
                          label={doc.statusText}
                          tone={doc.statusText.toLowerCase().includes('hủy') ? 'danger' : doc.statusText.includes('Nháp') || doc.statusText.includes('kiểm') ? 'mint' : 'safe'}
                        />
                      </div>
                      <p className="text-xs text-on-surface-variant">{doc.subtitle}</p>
                      <p className="font-mono-data text-[11px] text-outline">{doc.metaText}</p>
                    </div>
                    <div className="text-right shrink-0">
                      <div className="font-mono-data text-sm font-bold text-on-surface">{doc.amountText}</div>
                      <button
                        type="button"
                        onClick={() => navigate(doc.targetRoute)}
                        className="mt-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                      >
                        {doc.actionLabel}
                      </button>
                    </div>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>

        {/* Right Feed (5 cols) */}
        <div className="lg:col-span-5 bg-surface-lowest rounded-xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between">
          <div>
            <div className="flex items-center justify-between pb-3">
              <div className="flex items-center gap-2">
                <CreditCard className="w-5 h-5 text-primary" />
                <h4 className="font-headline text-sm font-bold text-on-surface">{data.rightFeedTitle}</h4>
              </div>
              <StatusBadge label={data.rightFeedBadge} tone="warning" />
            </div>

            <div className="space-y-2.5 mt-1">
              {data.scheduleItems.length === 0 ? (
                <div className="py-8 text-center text-xs text-outline bg-surface-low rounded-xl">
                  Không có khoản cần xử lý.
                </div>
              ) : (
                data.scheduleItems.map((item, idx) => (
                  <div
                    key={idx}
                    className={cn(
                      'p-3.5 rounded-xl flex items-center justify-between gap-3',
                      item.isUrgent ? 'bg-error-container/35' : 'bg-surface-low'
                    )}
                  >
                    <div className="min-w-0">
                      <div className="text-xs font-bold text-on-surface truncate">{item.title}</div>
                      <div className="text-[11px] text-outline truncate mt-0.5">{item.subtitle}</div>
                    </div>
                    <div className="text-right shrink-0">
                      <div className={cn('font-mono-data text-xs font-bold', item.isUrgent ? 'text-error' : 'text-on-surface')}>
                        {item.amountText}
                      </div>
                      <button
                        type="button"
                        onClick={() => navigate(item.targetRoute)}
                        className={cn(
                          'mt-1 px-2.5 py-1 rounded text-[11px] font-semibold cursor-pointer',
                          item.isUrgent
                            ? 'bg-primary text-white hover:bg-primary-container'
                            : 'bg-surface-high text-on-surface hover:bg-surface-container'
                        )}
                      >
                        {item.actionLabel}
                      </button>
                    </div>
                  </div>
                ))
              )}
            </div>
          </div>

          <div className="mt-4 p-2.5 bg-surface-low rounded-lg flex items-center justify-between border border-border-hairline">
            <span className="text-xs font-medium text-on-surface-variant">{data.rightFooterLabel}</span>
            <span className="font-mono-data text-xs font-bold text-primary">{data.rightFooterValue}</span>
          </div>
        </div>
      </div>
    </div>
  );
}
