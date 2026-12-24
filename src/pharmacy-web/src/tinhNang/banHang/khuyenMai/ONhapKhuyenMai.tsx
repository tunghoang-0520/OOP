import { useEffect, useRef, useState } from 'react';
import { Check, ChevronDown } from 'lucide-react';
import { dinhDangSo } from '../../../thuVien/dinhDang';
import { gopLop } from '../../../thuVien/gopLop';
import type { PresetOption } from './kieuKhuyenMai';

export function PresetDropdownInput({
  value,
  displayValue,
  onChange,
  presets,
  disabled,
  placeholder,
  type = 'text',
  inputMode = 'numeric',
  min,
  max,
}: {
  value: string;
  displayValue?: string;
  onChange: (next: string) => void;
  presets: PresetOption[];
  disabled?: boolean;
  placeholder?: string;
  type?: 'text' | 'number';
  inputMode?: 'numeric' | 'decimal';
  min?: number;
  max?: number;
}) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!open) return;
    const handleOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    };
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false);
    };
    document.addEventListener('mousedown', handleOutside);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handleOutside);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  return (
    <div ref={containerRef} className="relative">
      <input
        type={type}
        inputMode={inputMode}
        min={min}
        max={max}
        disabled={disabled}
        value={displayValue ?? value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={placeholder}
        className="w-full h-11 pl-3 pr-9 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all disabled:bg-surface-low"
      />
      {!disabled && (
        <button
          type="button"
          tabIndex={-1}
          title="Chọn nhanh giá trị hay dùng"
          onClick={() => setOpen((v) => !v)}
          className="absolute right-1.5 top-1/2 -translate-y-1/2 w-7 h-7 rounded-md flex items-center justify-center text-outline hover:text-primary hover:bg-surface-low transition-colors cursor-pointer"
        >
          <ChevronDown
            className={gopLop(
              'w-4 h-4 transition-transform duration-200',
              open && 'rotate-180 text-primary'
            )}
          />
        </button>
      )}
      {open && !disabled && (
        <div className="absolute z-30 left-0 right-0 mt-1.5 py-1 rounded-xl border border-border-hairline bg-surface-lowest shadow-lg max-h-52 overflow-y-auto animate-in fade-in-0 zoom-in-95 duration-150">
          <div className="px-2.5 py-1 text-[10px] font-semibold uppercase tracking-wider text-outline">
            Giá trị hay dùng
          </div>
          {presets.map((opt) => {
            const isSelected = value === opt.value;
            return (
              <button
                key={opt.label}
                type="button"
                onClick={() => {
                  onChange(opt.value);
                  setOpen(false);
                }}
                className={gopLop(
                  'w-full px-3 py-2 text-left text-sm flex items-center justify-between transition-colors cursor-pointer',
                  isSelected
                    ? 'bg-secondary-fixed/50 text-primary font-semibold'
                    : 'text-on-surface hover:bg-surface-low'
                )}
              >
                <span className="font-mono-data">{opt.label}</span>
                {isSelected && <Check className="w-3.5 h-3.5 text-primary" />}
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}

export function UsageProgress({
  usedCount,
  usageLimit,
}: {
  usedCount: number;
  usageLimit: number | null | undefined;
}) {
  if (usageLimit === null || usageLimit === undefined || usageLimit <= 0) {
    return (
      <div className="text-xs font-mono-data text-on-surface-variant">
        {dinhDangSo(usedCount)} / <span className="text-outline">∞</span>
      </div>
    );
  }

  const pct = Math.min(100, Math.round((usedCount / usageLimit) * 100));
  const barColor =
    usedCount >= usageLimit ? 'bg-error' : pct >= 80 ? 'bg-warning' : 'bg-primary';
  const textColor =
    usedCount >= usageLimit ? 'text-error font-semibold' : 'text-on-surface';

  return (
    <div className="space-y-1 min-w-[96px]">
      <div className={`text-xs font-mono-data ${textColor}`}>
        {dinhDangSo(usedCount)} / {dinhDangSo(usageLimit)}
      </div>
      <div className="h-1.5 w-full rounded-full bg-surface-container overflow-hidden">
        <div
          className={`h-full rounded-full transition-all duration-500 ease-out ${barColor}`}
          style={{ width: `${pct}%` }}
        />
      </div>
    </div>
  );
}

export { UsageProgress as ThanhTienDoLuotDung };
