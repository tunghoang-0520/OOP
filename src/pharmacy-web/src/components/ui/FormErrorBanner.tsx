import { AlertCircle } from 'lucide-react';

export function FormErrorBanner({ message }: { message?: string | null }) {
  if (!message) return null;
  return (
    <div className="flex items-start gap-2.5 p-3 rounded-lg bg-error-container/50 border border-rose-200 text-on-error-container text-xs font-medium">
      <AlertCircle className="w-4 h-4 shrink-0 mt-0.5 text-error" />
      <span>{message}</span>
    </div>
  );
}
