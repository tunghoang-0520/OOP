import React from 'react';
import { ArrowDownRight, ArrowUpRight, Minus } from 'lucide-react';
import { cn } from '../../lib/cn';

export type KpiTone = 'primary' | 'primaryDark' | 'success' | 'warning' | 'danger';

interface KpiCardProps {
  title: string;
  valueText: string;
  unitText?: string;
  badgeText?: string;
  subText?: string;
  trendText?: string;
  trendDirection?: 'up' | 'down' | 'neutral';
  tone?: KpiTone;
  progressRatio?: number;
  icon?: React.ReactNode;
  onClick?: () => void;
}

const TONE_MAP: Record<
  KpiTone,
  {
    borderAccent: string;
    glow: string;
    iconBg: string;
    valueText: string;
    badge: string;
    bar: string;
    accentLine: string;
  }
> = {
  primary: {
    borderAccent: 'hover:border-primary/45',
    glow: 'bg-teal-500/8',
    iconBg: 'bg-teal-50 text-primary ring-1 ring-teal-200/80',
    valueText: 'text-on-surface',
    badge: 'bg-teal-50 text-teal-800 border border-teal-200/70',
    bar: 'bg-primary',
    accentLine: 'from-primary via-primary-container to-teal-400',
  },
  primaryDark: {
    borderAccent: 'hover:border-slate-400/50',
    glow: 'bg-slate-400/10',
    iconBg: 'bg-slate-100 text-slate-700 ring-1 ring-slate-200/90',
    valueText: 'text-on-surface',
    badge: 'bg-slate-100 text-slate-700 border border-slate-200/80',
    bar: 'bg-slate-600',
    accentLine: 'from-slate-700 via-slate-500 to-teal-500',
  },
  success: {
    borderAccent: 'hover:border-emerald-400/50',
    glow: 'bg-emerald-500/8',
    iconBg: 'bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200/80',
    valueText: 'text-on-surface',
    badge: 'bg-emerald-50 text-emerald-800 border border-emerald-200/70',
    bar: 'bg-tertiary',
    accentLine: 'from-emerald-600 via-emerald-500 to-teal-400',
  },
  warning: {
    borderAccent: 'hover:border-amber-400/60',
    glow: 'bg-amber-500/10',
    iconBg: 'bg-amber-50 text-amber-700 ring-1 ring-amber-200/80',
    valueText: 'text-on-surface',
    badge: 'bg-amber-50 text-amber-800 border border-amber-200/80',
    bar: 'bg-warning',
    accentLine: 'from-amber-500 via-amber-400 to-orange-400',
  },
  danger: {
    borderAccent: 'hover:border-rose-400/60',
    glow: 'bg-rose-500/10',
    iconBg: 'bg-rose-50 text-rose-700 ring-1 ring-rose-200/80',
    valueText: 'text-error',
    badge: 'bg-rose-50 text-rose-800 border border-rose-200/80',
    bar: 'bg-error',
    accentLine: 'from-rose-600 via-rose-500 to-orange-400',
  },
};

export function KpiCard({
  title,
  valueText,
  unitText,
  badgeText,
  subText,
  trendText,
  trendDirection,
  tone = 'primary',
  progressRatio = 0.72,
  icon,
  onClick,
}: KpiCardProps) {
  const styles = TONE_MAP[tone];
  const pct = Math.max(8, Math.min(100, Math.round(progressRatio * 100)));

  const trendStyle =
    trendDirection === 'up'
      ? 'text-emerald-700 bg-emerald-50'
      : trendDirection === 'down'
        ? 'text-rose-700 bg-rose-50'
        : 'text-slate-600 bg-slate-100';

  return (
    <div
      onClick={onClick}
      className={cn(
        'bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between relative overflow-hidden group transition-all duration-200',
        styles.borderAccent,
        onClick
          ? 'cursor-pointer hover:-translate-y-0.5 hover:shadow-clinical-lg'
          : 'hover:shadow-clinical-lg/70'
      )}
    >
      <div className={cn('absolute top-0 left-0 right-0 h-1 bg-gradient-to-r opacity-90', styles.accentLine)} />
      <div
        className={cn(
          'absolute -right-5 -top-5 w-28 h-28 rounded-full blur-2xl transition-transform duration-300 group-hover:scale-125 pointer-events-none',
          styles.glow
        )}
      />

      <div className="flex items-start justify-between gap-2.5 relative">
        <span className="text-[11px] font-bold uppercase tracking-wider text-outline leading-snug pt-0.5">
          {title}
        </span>
        {icon && (
          <div className={cn('w-9 h-9 rounded-xl flex items-center justify-center shrink-0 transition-transform duration-200 group-hover:scale-105', styles.iconBg)}>
            {icon}
          </div>
        )}
      </div>

      <div className="mt-3 relative">
        <div className={cn('font-mono-data text-2xl font-bold leading-tight tracking-tight', styles.valueText)}>
          {valueText}{' '}
          {unitText && <span className="font-sans text-xs font-semibold text-outline ml-0.5">{unitText}</span>}
        </div>
        {(badgeText || subText || trendText) && (
          <div className="flex items-center gap-1.5 mt-2.5 flex-wrap">
            {trendText && (
              <span className={cn('inline-flex items-center gap-0.5 text-[11px] font-semibold px-1.5 py-0.5 rounded-md', trendStyle)}>
                {trendDirection === 'up' && <ArrowUpRight className="w-3 h-3" />}
                {trendDirection === 'down' && <ArrowDownRight className="w-3 h-3" />}
                {trendDirection === 'neutral' && <Minus className="w-3 h-3" />}
                {trendText}
              </span>
            )}
            {badgeText && (
              <span className={cn('inline-flex items-center text-[11px] font-semibold px-2 py-0.5 rounded-md', styles.badge)}>
                {badgeText}
              </span>
            )}
            {subText && <span className="text-xs text-outline leading-snug">{subText}</span>}
          </div>
        )}
      </div>

      <div className="w-full bg-surface-container/90 mt-3.5 h-1.5 rounded-full overflow-hidden">
        <div
          className={cn('h-full rounded-full transition-all duration-300', styles.bar)}
          style={{ width: `${pct}%` }}
        />
      </div>
    </div>
  );
}
