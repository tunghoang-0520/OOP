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
    box: 'bg-emerald-50 text-emerald-800 border border-emerald-200/90',
    dot: 'bg-emerald-500',
  },
  warning: {
    box: 'bg-amber-50 text-amber-800 border border-amber-200/90',
    dot: 'bg-amber-500',
  },
  danger: {
    box: 'bg-rose-50 text-rose-800 border border-rose-200/90',
    dot: 'bg-rose-500',
  },
  mint: {
    box: 'bg-teal-50 text-teal-800 border border-teal-200/90',
    dot: 'bg-teal-600',
  },
  primary: {
    box: 'bg-primary text-white border border-primary-dark/40',
    dot: 'bg-white',
  },
  neutral: {
    box: 'bg-slate-100 text-slate-700 border border-slate-200/90',
    dot: 'bg-slate-400',
  },
};

export function StatusBadge({ label, tone = 'neutral', dot = true, pulse = false, className }: StatusBadgeProps) {
  const s = BADGE_STYLES[tone];
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold tracking-wide whitespace-nowrap transition-colors shadow-[inset_0_1px_0_rgba(255,255,255,0.5)]',
        s.box,
        className
      )}
    >
      {dot && (
        <span className="relative flex h-1.5 w-1.5 shrink-0">
          {pulse && <span className={cn('animate-ping absolute inline-flex h-full w-full rounded-full opacity-75', s.dot)} />}
          <span className={cn('relative inline-flex rounded-full h-1.5 w-1.5', s.dot)} />
        </span>
      )}
      {label}
    </span>
  );
}
