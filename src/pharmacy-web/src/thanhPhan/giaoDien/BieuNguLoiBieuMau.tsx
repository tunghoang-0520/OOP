import { AlertCircle } from 'lucide-react';

export function BieuNguLoiBieuMau({ thongBao }: { thongBao?: string | null }) {
  if (!thongBao) return null;
  return (
    <div className="flex items-start gap-2.5 p-3 rounded-lg bg-error-container/50 border border-rose-200 text-on-error-container text-xs font-medium">
      <AlertCircle className="w-4 h-4 shrink-0 mt-0.5 text-error" />
      <span>{thongBao}</span>
    </div>
  );
}
