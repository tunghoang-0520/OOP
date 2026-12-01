import { cn } from '../../lib/cn';

export type BadgeTone = 'safe' | 'warning' | 'danger' | 'mint' | 'neutral' | 'primary';

interface StatusBadgeProps {
  label: string;
  tone?: BadgeTone;
  dot?: boolean;
  pulse?: boolean;
  className?: string;
}

const BADGE_STYLES: Record<BadgeTone, { box: string; dot: string }> = {
  safe: {
    box: 'bg-emerald-50 text-emerald-700 border border-emerald-200',
    dot: 'bg-tertiary',
  },
  warning: {
    box: 'bg-warning-soft text-warning-text border border-warning-border',
    dot: 'bg-warning',
  },
  danger: {
    box: 'bg-error-container/70 text-on-error-container border border-rose-200',
    dot: 'bg-error',
  },
  mint: {
    box: 'bg-secondary-fixed/70 text-on-secondary-fixed border border-teal-200',
    dot: 'bg-primary',
  },
  primary: {
    box: 'bg-primary text-white border border-primary',
    dot: 'bg-white',
  },
  neutral: {
    box: 'bg-surface-container text-on-surface-variant border border-border-hairline',
    dot: 'bg-outline',
  },
};

export function StatusBadge({ label, tone = 'neutral', dot = false, pulse = false, className }: StatusBadgeProps) {
  const s = BADGE_STYLES[tone];
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold tracking-wide whitespace-nowrap shadow-[inset_0_1px_0_rgba(255,255,255,0.45)]',
        s.box,
        className
      )}
    >
      {dot && (
        <span className="relative flex h-1.5 w-1.5">
          {pulse && <span className={cn('animate-ping absolute inline-flex h-full w-full rounded-full opacity-75', s.dot)} />}
          <span className={cn('relative inline-flex rounded-full h-1.5 w-1.5', s.dot)} />
        </span>
      )}
      {label}
    </span>
  );
}
