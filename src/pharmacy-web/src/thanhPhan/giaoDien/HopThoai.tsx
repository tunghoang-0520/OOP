import React, { useEffect, useRef } from 'react';
import { X } from 'lucide-react';
import { gopLop } from '../../thuVien/gopLop';

export interface ThuocTinhHopThoai {
  dangMo: boolean;
  khiDong: () => void;
  tieuDe: string;
  phuDe?: string;
  noiDung: React.ReactNode;
  lopChieuRongToiDa?: string;
}

const nganXepHopThoaiDangMo: symbol[] = [];

export function HopThoai({
  dangMo,
  khiDong,
  tieuDe,
  phuDe,
  noiDung,
  lopChieuRongToiDa = 'max-w-2xl',
}: ThuocTinhHopThoai) {
  const khiDongRef = useRef(khiDong);
  khiDongRef.current = khiDong;

  useEffect(() => {
    if (!dangMo) return;
    const maDinhDanh = Symbol('hop-thoai');
    nganXepHopThoaiDangMo.push(maDinhDanh);
    const khiNhanPhim = (suKien: KeyboardEvent) => {
      if (
        suKien.key === 'Escape' &&
        nganXepHopThoaiDangMo[nganXepHopThoaiDangMo.length - 1] === maDinhDanh
      ) {
        khiDongRef.current();
      }
    };
    window.addEventListener('keydown', khiNhanPhim);
    return () => {
      const chiSo = nganXepHopThoaiDangMo.lastIndexOf(maDinhDanh);
      if (chiSo !== -1) nganXepHopThoaiDangMo.splice(chiSo, 1);
      window.removeEventListener('keydown', khiNhanPhim);
    };
  }, [dangMo]);

  if (!dangMo) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/40 backdrop-blur-sm">
      <div
        className={gopLop(
          'w-full bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical-lg flex flex-col max-h-[90vh] overflow-hidden animate-fade-slide-in',
          lopChieuRongToiDa
        )}
      >
        <div className="px-5 py-4 border-b border-surface-container flex items-start justify-between gap-4 bg-gradient-to-r from-surface-low/60 to-surface-lowest">
          <div>
            <h3 className="font-headline text-lg font-bold text-on-surface">{tieuDe}</h3>
            {phuDe && (
              <p className="text-xs text-on-surface-variant mt-0.5">{phuDe}</p>
            )}
          </div>
          <button
            type="button"
            onClick={khiDong}
            className="p-1.5 rounded-lg text-outline hover:text-on-surface hover:bg-surface-low transition-colors cursor-pointer"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
        <div className="p-5 overflow-y-auto">{noiDung}</div>
      </div>
    </div>
  );
}
