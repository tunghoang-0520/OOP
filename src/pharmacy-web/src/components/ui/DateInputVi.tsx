import { useRef } from 'react';
import { Calendar } from 'lucide-react';
import { cn } from '../../lib/cn';
import { formatDate } from '../../lib/formatters';

export interface DateInputViProps {
  value: string;
  onChange: (nextIso: string) => void;
  disabled?: boolean;
  className?: string;
  min?: string;
  max?: string;
  title?: string;
  placeholder?: string;
}

/**
 * Bộ chọn ngày hiển thị cố định chuẩn Việt Nam (dd/MM/yyyy),
 * bọc ngoài input[type="date"] để giữ nguyên date picker của trình duyệt.
 */
export function DateInputVi({
  value,
  onChange,
  disabled = false,
  className = '',
  min,
  max,
  title,
  placeholder = '--/--/----',
}: DateInputViProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const display = value ? formatDate(value) : placeholder;

  if (disabled) {
    return (
      <div
        title={title}
        className={cn(
          'h-9 px-2.5 rounded-md border border-input-border bg-surface-low text-xs font-mono-data flex items-center justify-between text-on-surface',
          className
        )}
      >
        <span className={value ? '' : 'text-outline'}>{display}</span>
        <Calendar className="w-3.5 h-3.5 text-outline shrink-0 ml-2" />
      </div>
    );
  }

  return (
    <div
      title={title}
      onClick={() => {
        if (inputRef.current?.showPicker) {
          inputRef.current.showPicker();
        } else {
          inputRef.current?.focus();
        }
      }}
      className={cn(
        'relative h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data flex items-center justify-between cursor-pointer hover:border-primary/60',
        className
      )}
    >
      <span className={value ? '' : 'text-outline'}>{display}</span>
      <Calendar className="w-3.5 h-3.5 text-outline shrink-0 ml-2" />
      <input
        ref={inputRef}
        type="date"
        value={value}
        min={min}
        max={max}
        onChange={(e) => onChange(e.target.value)}
        className="absolute inset-0 opacity-0 w-full h-full cursor-pointer"
        aria-label={title || 'Chọn ngày'}
      />
    </div>
  );
}
