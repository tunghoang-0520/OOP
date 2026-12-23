import { AlertCircle } from 'lucide-react';

export function FormErrorBanner({
  message,
  title,
}: {
  message?: string | null;
  title?: string;
}) {
  if (!message) return null;
  return (
    <div
      role="alert"
      className="flex items-start gap-2.5 p-3.5 rounded-xl bg-rose-50/90 border border-rose-200 border-l-4 border-l-error text-on-error-container text-xs font-medium shadow-xs animate-fade-slide-in"
    >
      <AlertCircle className="w-4 h-4 shrink-0 mt-0.5 text-error" />
      <div className="space-y-0.5 min-w-0">
        {title && <div className="font-bold text-rose-900">{title}</div>}
        <span className="leading-relaxed break-words">{message}</span>
      </div>
    </div>
  );
}
