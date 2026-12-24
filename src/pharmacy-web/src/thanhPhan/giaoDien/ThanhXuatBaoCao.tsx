import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Download } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, LoiApi, taiXuongApi } from '../../thuVien/khachHangApi';

export interface TuyChonDinhDangBaoCao {
  maDinhDang: string;
  tenHienThi: string;
  phanMoRongTep: string;
}

export interface ThuocTinhThanhXuatBaoCao {
  loaiBaoCao: 'bc01' | 'bc02' | 'bc03' | 'bc04' | 'bc05';
  thamSoTruyVan?: Record<string, string | number | boolean | undefined | null>;
  nhan?: string;
}

export function ThanhXuatBaoCao({
  loaiBaoCao,
  thamSoTruyVan = {},
  nhan = 'Xuất báo cáo',
}: ThuocTinhThanhXuatBaoCao) {
  const { data: danhSachDinhDang = [] } = useQuery({
    queryKey: ['report-export-formats'],
    queryFn: () => layApi<TuyChonDinhDangBaoCao[]>('/api/bao-cao/dinh-dang-xuat'),
    staleTime: 60_000,
  });

  const [dinhDangDaChon, setDinhDangDaChon] = useState<string>('');
  const [dangXuat, setDangXuat] = useState(false);

  const dinhDangHoatDong = dinhDangDaChon || danhSachDinhDang[0]?.maDinhDang || 'EXCEL';

  const xuLyXuat = async () => {
    setDangXuat(true);
    try {
      const thamSo = new URLSearchParams();
      thamSo.set('dinhDang', dinhDangHoatDong);
      for (const [khoa, giaTri] of Object.entries(thamSoTruyVan)) {
        if (giaTri !== undefined && giaTri !== null && giaTri !== '') {
          thamSo.set(khoa, String(giaTri));
        }
      }

      const phanMoRong =
        danhSachDinhDang.find((muc) => muc.maDinhDang === dinhDangHoatDong)?.phanMoRongTep || '.xlsx';
      await taiXuongApi(
        `/api/bao-cao/xuat/${loaiBaoCao}?${thamSo.toString()}`,
        `${loaiBaoCao}${phanMoRong}`
      );
      toast.success(`Xuất báo cáo ${dinhDangHoatDong} thành công.`);
    } catch (loi) {
      const thongBao = loi instanceof LoiApi ? loi.message : 'Không thể xuất báo cáo.';
      toast.error(thongBao);
    } finally {
      setDangXuat(false);
    }
  };

  return (
    <div className="inline-flex items-center gap-2">
      <select
        value={dinhDangHoatDong}
        onChange={(suKien) => setDinhDangDaChon(suKien.target.value)}
        className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs font-medium text-on-surface outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
      >
        {danhSachDinhDang.map((muc) => (
          <option key={muc.maDinhDang} value={muc.maDinhDang}>
            {muc.tenHienThi}
          </option>
        ))}
      </select>
      <button
        type="button"
        disabled={dangXuat}
        onClick={xuLyXuat}
        className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low transition-colors cursor-pointer disabled:opacity-50"
      >
        <Download className="w-3.5 h-3.5 text-primary" />
        <span>{dangXuat ? 'Đang xuất...' : nhan}</span>
      </button>
    </div>
  );
}
