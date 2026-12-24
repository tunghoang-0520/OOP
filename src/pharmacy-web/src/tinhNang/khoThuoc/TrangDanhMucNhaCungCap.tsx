import type { CSSProperties } from 'react';
import { useNavigate } from 'react-router-dom';
import { CreditCard, Plus, Search } from 'lucide-react';
import { dinhDangTienVnd } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { gopLop } from '../../thuVien/gopLop';
import { HopThoaiNhaCungCap } from './nhaCungCap/HopThoaiNhaCungCap';
import { useDanhMucNhaCungCap } from './nhaCungCap/useDanhMucNhaCungCap';
import type { NhaCungCapDto } from './nhaCungCap/kieuNhaCungCap';

export function TrangDanhMucNhaCungCap() {
  const dieuHuong = useNavigate();
  const quanLy = useDanhMucNhaCungCap();

  const cacCot: CotBangDuLieu<NhaCungCapDto>[] = [
    {
      khoa: 'maNhaCungCap',
      tieuDe: 'Mã NCC',
      hienThi: (dong) => <span className="font-mono-data text-base font-bold text-primary">{dong.maNhaCungCap}</span>,
    },
    {
      khoa: 'tenNhaCungCap',
      tieuDe: 'Tên nhà cung cấp',
      hienThi: (dong) => (
        <div>
          <span className="text-base font-semibold text-on-surface">{dong.tenNhaCungCap}</span>
          <div className="text-xs text-outline mt-0.5">{dong.diaChi || 'Chưa cập nhật địa chỉ'}</div>
        </div>
      ),
    },
    {
      khoa: 'lienHe',
      tieuDe: 'Liên hệ / MST',
      hienThi: (dong) => (
        <div className="text-sm">
          <div className="font-medium text-on-surface">{dong.nguoiLienHe || '—'}</div>
          <div className="font-mono-data text-xs">{dong.soDienThoai || '—'}</div>
          <div className="font-mono-data text-xs text-outline">MST: {dong.maSoThue || '—'}</div>
        </div>
      ),
    },
    {
      khoa: 'congNo',
      tieuDe: 'Công nợ',
      canLe: 'right',
      hienThi: (dong) => {
        const coNo = dong.congNoHienTai > 0;
        return (
          <div className="flex flex-col items-end gap-1">
            <span className={gopLop('font-mono-data text-base font-bold', coNo ? 'text-error' : 'text-tertiary')}>
              {dinhDangTienVnd(dong.congNoHienTai)}
            </span>
            {coNo && (
              <button
                type="button"
                onClick={(suKien) => {
                  suKien.stopPropagation();
                  dieuHuong(`/debt-payments?idNhaCungCap=${dong.id}`);
                }}
                className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-rose-50 border border-rose-200 text-[11px] font-semibold text-error hover:bg-rose-100 transition-colors cursor-pointer"
              >
                <CreditCard className="w-3 h-3" />
                <span>Trả nợ</span>
              </button>
            )}
          </div>
        );
      },
    },
    {
      khoa: 'trangThai',
      tieuDe: 'Trạng thái',
      hienThi: (dong) => (
        <NhanTrangThai nhan={dong.dangHoatDong ? 'Hoạt động' : 'Đã khóa'} sacThai={dong.dangHoatDong ? 'safe' : 'neutral'} />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Nhà cung cấp</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {quanLy.coQuyenSua && (
            <button
              type="button"
              onClick={quanLy.batDauThemMoi}
              className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm nhà cung cấp</span>
            </button>
          )}
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={quanLy.tuKhoa}
            onChange={(suKien) => quanLy.datTuKhoa(suKien.target.value)}
            placeholder="Tìm mã NCC, tên nhà cung cấp, số điện thoại..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={quanLy.baoGomNgungHoatDong}
            onChange={(suKien) => quanLy.datBaoGomNgungHoatDong(suKien.target.checked)}
          />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={quanLy.danhSachNhaCungCap}
          khoaDong={(dong) => dong.id}
          dangTai={quanLy.dangTai}
          khiNhanDong={quanLy.chonDong}
          lopDong={(dong) =>
            quanLy.idDangChon === dong.id && quanLy.dangMoHopThoaiBieuMau ? 'bg-secondary-fixed/25' : ''
          }
        />
      </div>

      <HopThoaiNhaCungCap
        dangMo={quanLy.dangMoHopThoaiBieuMau}
        khiDong={() => quanLy.datDangMoHopThoaiBieuMau(false)}
        coQuyenSua={quanLy.coQuyenSua}
        idDangChon={quanLy.idDangChon}
        loiBieuMau={quanLy.loiBieuMau}
        congNoDangChon={quanLy.congNoDangChon}
        dangHoatDongDangChon={quanLy.dangHoatDongDangChon}
        maNhaCungCap={quanLy.maNhaCungCap}
        khiDoiMaNhaCungCap={quanLy.datMaNhaCungCap}
        maSoThue={quanLy.maSoThue}
        khiDoiMaSoThue={quanLy.datMaSoThue}
        tenNhaCungCap={quanLy.tenNhaCungCap}
        khiDoiTenNhaCungCap={quanLy.datTenNhaCungCap}
        nguoiLienHe={quanLy.nguoiLienHe}
        khiDoiNguoiLienHe={quanLy.datNguoiLienHe}
        soDienThoai={quanLy.soDienThoai}
        khiDoiSoDienThoai={quanLy.datSoDienThoai}
        email={quanLy.email}
        khiDoiEmail={quanLy.datEmail}
        diaChi={quanLy.diaChi}
        khiDoiDiaChi={quanLy.datDiaChi}
        dangLuu={quanLy.thaoTacLuu.isPending}
        khiLuu={() => {
          quanLy.datLoiBieuMau(null);
          quanLy.thaoTacLuu.mutate();
        }}
        khiDoiTrangThai={() =>
          quanLy.idDangChon &&
          quanLy.thaoTacDoiTrangThai.mutate({ id: quanLy.idDangChon, trangThaiTiepTheo: !quanLy.dangHoatDongDangChon })
        }
      />
    </div>
  );
}
