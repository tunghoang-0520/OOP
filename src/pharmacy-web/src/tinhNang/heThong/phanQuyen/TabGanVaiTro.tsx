import type { CSSProperties } from 'react';
import { Save, Search } from 'lucide-react';
import type { VaiTroNguoiDung } from '../../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import type { PhanQuyenNguoiDungDto, TomTatVaiTro } from './kieuPhanQuyen';
import { TheTomTatVaiTro } from './TheTomTatVaiTro';

interface ThuocTinhTabGanVaiTro {
  danhSachNhanVien: PhanQuyenNguoiDungDto[];
  tomTatVaiTro: TomTatVaiTro;
  dangTai: boolean;
  tuKhoa: string;
  khiDoiTuKhoa: (giaTri: string) => void;
  boLocVaiTro: string;
  khiDoiBoLocVaiTro: (giaTri: string) => void;
  vaiTroNhap: Record<number, VaiTroNguoiDung>;
  khiDoiVaiTroNhap: (idNguoiDung: number, vaiTro: VaiTroNguoiDung) => void;
  idNguoiDungDangLuu: number | null;
  dangLuuVaiTro: boolean;
  khiLuuVaiTro: (idNguoiDung: number, vaiTro: VaiTroNguoiDung) => void;
  thongBaoLoi: string | null;
}

/** Giao diện tab tìm kiếm nhân viên và cập nhật vai trò được gán. */
export function TabGanVaiTro({
  danhSachNhanVien,
  tomTatVaiTro,
  dangTai,
  tuKhoa,
  khiDoiTuKhoa,
  boLocVaiTro,
  khiDoiBoLocVaiTro,
  vaiTroNhap,
  khiDoiVaiTroNhap,
  idNguoiDungDangLuu,
  dangLuuVaiTro,
  khiLuuVaiTro,
  thongBaoLoi,
}: ThuocTinhTabGanVaiTro) {
  const cacCot: CotBangDuLieu<PhanQuyenNguoiDungDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã NV',
      hienThi: (nhanVien) => (
        <span className="font-mono-data font-bold text-primary">{nhanVien.maNguoiDung}</span>
      ),
    },
    {
      khoa: 'username',
      tieuDe: 'Tài khoản',
      hienThi: (nhanVien) => (
        <span className="font-mono-data text-xs text-on-surface-variant">
          @{nhanVien.tenDangNhap}
        </span>
      ),
    },
    {
      khoa: 'fullName',
      tieuDe: 'Họ tên',
      hienThi: (nhanVien) => (
        <span className="font-semibold text-on-surface">{nhanVien.hoTen}</span>
      ),
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (nhanVien) => (
        <NhanTrangThai
          nhan={nhanVien.dangHoatDong ? 'Hoạt động' : 'Đã khóa'}
          sacThai={nhanVien.dangHoatDong ? 'safe' : 'danger'}
        />
      ),
    },
    {
      khoa: 'assignRole',
      tieuDe: 'Vai trò',
      hienThi: (nhanVien) => {
        const vaiTroDaChon = vaiTroNhap[nhanVien.id] ?? nhanVien.vaiTro;
        const daThayDoi = vaiTroDaChon !== nhanVien.vaiTro;
        const dangLuuDongNay = idNguoiDungDangLuu === nhanVien.id && dangLuuVaiTro;

        return (
          <div className="flex items-center gap-2">
            <select
              value={vaiTroDaChon}
              disabled={dangLuuDongNay}
              onChange={(suKien) => {
                const vaiTroTiepTheo = suKien.target.value as VaiTroNguoiDung;
                khiDoiVaiTroNhap(nhanVien.id, vaiTroTiepTheo);
              }}
              className={`h-8 px-2.5 rounded border text-xs transition-all duration-150 cursor-pointer focus:outline-none focus:ring-2 focus:ring-primary/20 ${
                daThayDoi
                  ? 'border-amber-400 bg-amber-50/60 text-amber-900 ring-1 ring-amber-300'
                  : 'border-input-border bg-surface-lowest hover:border-primary/50'
              }`}
            >
              <option value="ThuKho">Thủ kho</option>
              <option value="DuocSi">Dược sĩ bán hàng</option>
            </select>
            <button
              type="button"
              disabled={!daThayDoi || dangLuuDongNay}
              onClick={() => khiLuuVaiTro(nhanVien.id, vaiTroDaChon)}
              className={`inline-flex items-center gap-1 h-8 px-3 rounded text-white text-xs font-semibold cursor-pointer transition-all duration-150 disabled:opacity-45 disabled:cursor-not-allowed active:scale-95 ${
                daThayDoi && !dangLuuDongNay
                  ? 'btn-primary-gradient btn-shine animate-pulse-ring'
                  : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{dangLuuDongNay ? 'Đang lưu...' : 'Lưu quyền'}</span>
            </button>
          </div>
        );
      },
    },
  ];

  return (
    <div className="space-y-4 animate-fade-slide-in">
      <TheTomTatVaiTro tomTatVaiTro={tomTatVaiTro} />

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '220ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2 transition-colors" />
          <input
            type="text"
            value={tuKhoa}
            onChange={(suKien) => khiDoiTuKhoa(suKien.target.value)}
            placeholder="Tìm mã NV, tên đăng nhập, họ tên..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs transition-all duration-150 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={boLocVaiTro}
          onChange={(suKien) => khiDoiBoLocVaiTro(suKien.target.value)}
          className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả vai trò nhân viên</option>
          <option value="ThuKho">Thủ kho</option>
          <option value="DuocSi">Dược sĩ bán hàng</option>
        </select>
      </div>

      <BieuNguLoiBieuMau thongBao={thongBaoLoi} />

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '260ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={danhSachNhanVien}
          khoaDong={(nhanVien) => nhanVien.id}
          dangTai={dangTai}
        />
      </div>
    </div>
  );
}
