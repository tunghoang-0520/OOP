import type { CSSProperties } from 'react';
import { CheckCircle2, ShieldCheck, Users } from 'lucide-react';
import type { TomTatVaiTro } from './kieuPhanQuyen';

interface ThuocTinhTheTomTatVaiTro {
  tomTatVaiTro: TomTatVaiTro;
}

/** Hiển thị thống kê số lượng nhân viên theo từng vai trò có thể phân quyền. */
export function TheTomTatVaiTro({ tomTatVaiTro }: ThuocTinhTheTomTatVaiTro) {
  return (
    <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
      <div
        className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="flex items-center justify-between">
          <div className="text-[11px] font-semibold text-outline uppercase">
            Tổng nhân viên phân quyền
          </div>
          <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
            <Users className="w-3.5 h-3.5" />
          </div>
        </div>
        <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">
          {tomTatVaiTro.tong}
        </div>
      </div>
      <div
        className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
        style={{ '--stagger-delay': '120ms' } as CSSProperties}
      >
        <div className="flex items-center justify-between">
          <div className="text-[11px] font-semibold text-outline uppercase">Thủ kho</div>
          <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
            <ShieldCheck className="w-3.5 h-3.5" />
          </div>
        </div>
        <div className="font-mono-data text-2xl font-bold text-primary mt-1">
          {tomTatVaiTro.soThuKho}
        </div>
      </div>
      <div
        className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
        style={{ '--stagger-delay': '180ms' } as CSSProperties}
      >
        <div className="flex items-center justify-between">
          <div className="text-[11px] font-semibold text-outline uppercase">Dược sĩ bán hàng</div>
          <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
            <CheckCircle2 className="w-3.5 h-3.5" />
          </div>
        </div>
        <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">
          {tomTatVaiTro.soDuocSi}
        </div>
      </div>
    </div>
  );
}
