import { useRef } from 'react';
import { Calendar } from 'lucide-react';
import { gopLop } from '../../thuVien/gopLop';
import { dinhDangNgay } from '../../thuVien/dinhDang';

export interface ThuocTinhOChonNgayVi {
  giaTri: string;
  khiThayDoi: (ngayIsoTiepTheo: string) => void;
  voHieuHoa?: boolean;
  lopCss?: string;
  nhoNhat?: string;
  lonNhat?: string;
  tieuDe?: string;
  goiY?: string;
}

/**
 * Bộ chọn ngày hiển thị cố định chuẩn Việt Nam (dd/MM/yyyy),
 * bọc ngoài input[type="date"] để giữ nguyên date picker của trình duyệt.
 */
export function OChonNgayVi({
  giaTri,
  khiThayDoi,
  voHieuHoa = false,
  lopCss = '',
  nhoNhat,
  lonNhat,
  tieuDe,
  goiY = '--/--/----',
}: ThuocTinhOChonNgayVi) {
  const thamChieuONhap = useRef<HTMLInputElement>(null);
  const hienThi = giaTri ? dinhDangNgay(giaTri) : goiY;

  if (voHieuHoa) {
    return (
      <div
        title={tieuDe}
        className={gopLop(
          'h-9 px-2.5 rounded-md border border-input-border bg-surface-low text-xs font-mono-data flex items-center justify-between text-on-surface',
          lopCss
        )}
      >
        <span className={giaTri ? '' : 'text-outline'}>{hienThi}</span>
        <Calendar className="w-3.5 h-3.5 text-outline shrink-0 ml-2" />
      </div>
    );
  }

  return (
    <div
      title={tieuDe}
      onClick={() => {
        if (thamChieuONhap.current?.showPicker) {
          thamChieuONhap.current.showPicker();
        } else {
          thamChieuONhap.current?.focus();
        }
      }}
      className={gopLop(
        'relative h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data flex items-center justify-between cursor-pointer hover:border-primary/60',
        lopCss
      )}
    >
      <span className={giaTri ? '' : 'text-outline'}>{hienThi}</span>
      <Calendar className="w-3.5 h-3.5 text-outline shrink-0 ml-2" />
      <input
        ref={thamChieuONhap}
        type="date"
        value={giaTri}
        min={nhoNhat}
        max={lonNhat}
        onChange={(suKien) => khiThayDoi(suKien.target.value)}
        className="absolute inset-0 opacity-0 w-full h-full cursor-pointer"
        aria-label={tieuDe || 'Chọn ngày'}
      />
    </div>
  );
}
