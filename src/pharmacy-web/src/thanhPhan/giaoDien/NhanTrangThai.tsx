import { gopLop } from '../../thuVien/gopLop';

export type SacThaiNhan = 'safe' | 'warning' | 'danger' | 'mint' | 'neutral' | 'primary';

export interface ThuocTinhNhanTrangThai {
  nhan: string;
  sacThai?: SacThaiNhan;
  hienCham?: boolean;
  nhapNhay?: boolean;
  lopCss?: string;
}

const KIEU_NHAN: Record<SacThaiNhan, { hop: string; cham: string }> = {
  safe: {
    hop: 'bg-emerald-50 text-emerald-700 border border-emerald-200',
    cham: 'bg-tertiary',
  },
  warning: {
    hop: 'bg-warning-soft text-warning-text border border-warning-border',
    cham: 'bg-warning',
  },
  danger: {
    hop: 'bg-error-container/70 text-on-error-container border border-rose-200',
    cham: 'bg-error',
  },
  mint: {
    hop: 'bg-secondary-fixed/70 text-on-secondary-fixed border border-teal-200',
    cham: 'bg-primary',
  },
  primary: {
    hop: 'bg-primary text-white border border-primary',
    cham: 'bg-white',
  },
  neutral: {
    hop: 'bg-surface-container text-on-surface-variant border border-border-hairline',
    cham: 'bg-outline',
  },
};

export function NhanTrangThai({
  nhan,
  sacThai = 'neutral',
  hienCham = false,
  nhapNhay = false,
  lopCss,
}: ThuocTinhNhanTrangThai) {
  const kieuDang = KIEU_NHAN[sacThai];
  return (
    <span
      className={gopLop(
        'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold tracking-wide whitespace-nowrap shadow-[inset_0_1px_0_rgba(255,255,255,0.45)]',
        kieuDang.hop,
        lopCss
      )}
    >
      {hienCham && (
        <span className="relative flex h-1.5 w-1.5">
          {nhapNhay && (
            <span
              className={gopLop(
                'animate-ping absolute inline-flex h-full w-full rounded-full opacity-75',
                kieuDang.cham
              )}
            />
          )}
          <span className={gopLop('relative inline-flex rounded-full h-1.5 w-1.5', kieuDang.cham)} />
        </span>
      )}
      {nhan}
    </span>
  );
}
