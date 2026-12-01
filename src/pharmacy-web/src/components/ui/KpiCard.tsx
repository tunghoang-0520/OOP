import React from 'react';
import { cn } from '../../lib/cn';

export type KpiTone = 'primary' | 'primaryDark' | 'success' | 'warning' | 'danger';

interface KpiCardProps {
  title: string;
  valueText: string;
  unitText?: string;
  badgeText?: string;
  subText?: string;
  tone?: KpiTone;
  progressRatio?: number;
  icon?: React.ReactNode;
  onClick?: () => void;
}

const TONE_MAP: Record<
  KpiTone,
  {
    glow: string;
    iconBg: string;
    valueText: string;
    badge: string;
    bar: string;
  }
> = {
  primary: {
    glow: 'bg-primary/5',
    iconBg: 'bg-secondary-fixed text-on-secondary-fixed',
    valueText: 'text-on-surface',
    badge: 'bg-surface-low text-tertiary',
    bar: 'bg-primary',
  },
  primaryDark: {
    glow: 'bg-surface-highest/60',
    iconBg: 'bg-surface-highest text-on-surface',
    valueText: 'text-on-surface',
    badge: 'bg-secondary-fixed/50 text-primary',
    bar: 'bg-primary-container',
  },
  success: {
    glow: 'bg-tertiary/5',
    iconBg: 'bg-surface-high text-primary',
    valueText: 'text-on-surface',
    badge: 'bg-emerald-50 text-emerald-700',
    bar: 'bg-tertiary',
  },
  warning: {
    glow: 'bg-amber-500/10',
    iconBg: 'bg-warning-soft text-warning-text',
    valueText: 'text-on-surface',
    badge: 'bg-warning-soft text-warning-text',
    bar: 'bg-warning',
  },
  danger: {
    glow: 'bg-error-container/40',
    iconBg: 'bg-error-container text-on-error-container',
    valueText: 'text-error',
    badge: 'bg-error-container/50 text-error',
    bar: 'bg-error',
  },
};

export function KpiCard({
  title,
  valueText,
  unitText,
  badgeText,
  subText,
  tone = 'primary',
  progressRatio = 0.72,
  icon,
  onClick,
}: KpiCardProps) {
  const styles = TONE_MAP[tone];
  const pct = Math.max(8, Math.min(100, Math.round(progressRatio * 100)));

  return (
    <div
      onClick={onClick}
      className={cn(
        'bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between relative overflow-hidden group transition-all duration-200',
        onClick && 'cursor-pointer hover:-translate-y-0.5 hover:shadow-clinical-lg hover:border-primary/40'
      )}
    >
      <div className={cn('absolute top-0 left-0 right-0 h-1 opacity-85', styles.bar)} />
      <div
        className={cn(
          'absolute -right-4 -top-4 w-24 h-24 rounded-full blur-xl transition-transform duration-300 group-hover:scale-125 pointer-events-none',
          styles.glow
        )}
      />

      <div className="flex items-center justify-between gap-2 relative">
        <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
          {title}
        </span>
        {icon && (
          <div className={cn('w-8 h-8 rounded-lg flex items-center justify-center shrink-0', styles.iconBg)}>
            {icon}
          </div>
        )}
      </div>

      <div className="mt-3 relative">
        <div className={cn('font-mono-data text-[22px] font-bold leading-7 tracking-tight', styles.valueText)}>
          {valueText}{' '}
          {unitText && <span className="font-sans text-xs font-medium text-outline">{unitText}</span>}
        </div>
        {(badgeText || subText) && (
          <div className="flex items-center gap-1.5 mt-2 flex-wrap">
            {badgeText && (
              <span className={cn('inline-flex items-center text-[11px] font-semibold px-1.5 py-0.5 rounded', styles.badge)}>
                {badgeText}
              </span>
            )}
            {subText && <span className="text-xs text-outline">{subText}</span>}
          </div>
        )}
      </div>

      <div className="w-full bg-surface-container mt-3 h-1 rounded-full overflow-hidden">
        <div className={cn('h-full rounded-full transition-all', styles.bar)} style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}
