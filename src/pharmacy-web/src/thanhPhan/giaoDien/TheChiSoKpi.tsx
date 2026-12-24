import React from 'react';
import { gopLop } from '../../thuVien/gopLop';

export type SacThaiKpi = 'primary' | 'primaryDark' | 'success' | 'warning' | 'danger';

export interface ThuocTinhTheChiSoKpi {
  tieuDe: string;
  chuoiGiaTri: string;
  donVi?: string;
  nhanPhu?: string;
  moTaPhu?: string;
  sacThai?: SacThaiKpi;
  tyLeTienDo?: number;
  bieuTuong?: React.ReactNode;
  khiNhan?: () => void;
}

const BANG_SAC_THAI: Record<
  SacThaiKpi,
  {
    anhSang: string;
    nenBieuTuong: string;
    chuGiaTri: string;
    nhan: string;
    thanh: string;
  }
> = {
  primary: {
    anhSang: 'bg-primary/5',
    nenBieuTuong: 'bg-secondary-fixed text-on-secondary-fixed',
    chuGiaTri: 'text-on-surface',
    nhan: 'bg-surface-low text-tertiary',
    thanh: 'bg-primary',
  },
  primaryDark: {
    anhSang: 'bg-surface-highest/60',
    nenBieuTuong: 'bg-surface-highest text-on-surface',
    chuGiaTri: 'text-on-surface',
    nhan: 'bg-secondary-fixed/50 text-primary',
    thanh: 'bg-primary-container',
  },
  success: {
    anhSang: 'bg-tertiary/5',
    nenBieuTuong: 'bg-surface-high text-primary',
    chuGiaTri: 'text-on-surface',
    nhan: 'bg-emerald-50 text-emerald-700',
    thanh: 'bg-tertiary',
  },
  warning: {
    anhSang: 'bg-amber-500/10',
    nenBieuTuong: 'bg-warning-soft text-warning-text',
    chuGiaTri: 'text-on-surface',
    nhan: 'bg-warning-soft text-warning-text',
    thanh: 'bg-warning',
  },
  danger: {
    anhSang: 'bg-error-container/40',
    nenBieuTuong: 'bg-error-container text-on-error-container',
    chuGiaTri: 'text-error',
    nhan: 'bg-error-container/50 text-error',
    thanh: 'bg-error',
  },
};

export function TheChiSoKpi({
  tieuDe,
  chuoiGiaTri,
  donVi,
  nhanPhu,
  moTaPhu,
  sacThai = 'primary',
  tyLeTienDo = 0.72,
  bieuTuong,
  khiNhan,
}: ThuocTinhTheChiSoKpi) {
  const kieuDang = BANG_SAC_THAI[sacThai];
  const phanTram = Math.max(8, Math.min(100, Math.round(tyLeTienDo * 100)));

  return (
    <div
      onClick={khiNhan}
      className={gopLop(
        'bg-surface-lowest rounded-2xl p-5 border border-border-hairline shadow-clinical flex flex-col justify-between relative overflow-hidden group transition-all duration-200',
        khiNhan && 'cursor-pointer hover:-translate-y-0.5 hover:shadow-clinical-lg hover:border-primary/40'
      )}
    >
      <div className={gopLop('absolute top-0 left-0 right-0 h-1 opacity-85', kieuDang.thanh)} />
      <div
        className={gopLop(
          'absolute -right-4 -top-4 w-24 h-24 rounded-full blur-xl transition-transform duration-300 group-hover:scale-125 pointer-events-none',
          kieuDang.anhSang
        )}
      />

      <div className="flex items-center justify-between gap-2 relative">
        <span className="text-[11px] font-semibold uppercase tracking-wider text-outline">
          {tieuDe}
        </span>
        {bieuTuong && (
          <div className={gopLop('w-8 h-8 rounded-lg flex items-center justify-center shrink-0', kieuDang.nenBieuTuong)}>
            {bieuTuong}
          </div>
        )}
      </div>

      <div className="mt-3 relative">
        <div className={gopLop('font-mono-data text-[22px] font-bold leading-7 tracking-tight', kieuDang.chuGiaTri)}>
          {chuoiGiaTri}{' '}
          {donVi && <span className="font-sans text-xs font-medium text-outline">{donVi}</span>}
        </div>
        {(nhanPhu || moTaPhu) && (
          <div className="flex items-center gap-1.5 mt-2 flex-wrap">
            {nhanPhu && (
              <span className={gopLop('inline-flex items-center text-[11px] font-semibold px-1.5 py-0.5 rounded', kieuDang.nhan)}>
                {nhanPhu}
              </span>
            )}
            {moTaPhu && <span className="text-xs text-outline">{moTaPhu}</span>}
          </div>
        )}
      </div>

      <div className="w-full bg-surface-container mt-3 h-1 rounded-full overflow-hidden">
        <div className={gopLop('h-full rounded-full transition-all', kieuDang.thanh)} style={{ width: `${phanTram}%` }} />
      </div>
    </div>
  );
}
