import type { CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { CheckCircle2, ShieldCheck, Users } from 'lucide-react';
import { useQuanLyPhanQuyen } from './phanQuyen/useQuanLyPhanQuyen';
import { TabGanVaiTro } from './phanQuyen/TabGanVaiTro';
import { BangMaTranPhanQuyen } from './phanQuyen/BangMaTranPhanQuyen';

/** Điều phối các tab phân quyền tài khoản và ma trận phân quyền RBAC. */
export function TrangQuanLyPhanQuyen() {
  const quanLy = useQuanLyPhanQuyen();

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Phân quyền</h2>
        </div>
        <Link
          to="/users"
          className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200"
        >
          <Users className="w-4 h-4 transition-transform duration-200 group-hover:scale-110" />
          <span>Đi tới Quản lý Tài khoản</span>
        </Link>
      </div>

      <div
        className="flex items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => quanLy.setTabHoatDong('assign')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            quanLy.tabHoatDong === 'assign'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Phân quyền tài khoản</span>
        </button>
        <button
          type="button"
          onClick={() => quanLy.setTabHoatDong('matrix')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            quanLy.tabHoatDong === 'matrix'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <CheckCircle2 className="w-4 h-4" />
          <span>Ma trận phân quyền</span>
        </button>
      </div>

      {quanLy.tabHoatDong === 'assign' ? (
        <TabGanVaiTro
          key="tab-assign"
          danhSachNhanVien={quanLy.danhSachNhanVien}
          tomTatVaiTro={quanLy.tomTatVaiTro}
          dangTai={quanLy.dangTai}
          tuKhoa={quanLy.tuKhoa}
          khiDoiTuKhoa={quanLy.setTuKhoa}
          boLocVaiTro={quanLy.boLocVaiTro}
          khiDoiBoLocVaiTro={quanLy.setBoLocVaiTro}
          vaiTroNhap={quanLy.vaiTroNhap}
          khiDoiVaiTroNhap={quanLy.xuLyDoiVaiTroNhap}
          idNguoiDungDangLuu={quanLy.idNguoiDungDangLuu}
          dangLuuVaiTro={quanLy.dangDoiVaiTro}
          khiLuuVaiTro={quanLy.xuLyLuuVaiTroNguoiDung}
          thongBaoLoi={quanLy.thongBaoLoi}
        />
      ) : (
        <BangMaTranPhanQuyen
          key="tab-matrix"
          anhChupMaTran={quanLy.anhChupMaTran}
          cacDongMaTran={quanLy.cacDongMaTran}
          cacDongMaTranHieuLuc={quanLy.cacDongMaTranHieuLuc}
          soDongChuaLuu={quanLy.soDongChuaLuu}
          dangTai={quanLy.dangTaiMaTran}
          dangBan={quanLy.dangBanMaTran}
          dangLuu={quanLy.dangLuuMaTran}
          dangKhoiPhuc={quanLy.dangKhoiPhucMaTran}
          thongBaoLoi={quanLy.loiMaTran}
          khiDoiO={quanLy.xuLyDoiO}
          khiHuyBanNhap={quanLy.xuLyHuyBanNhapMaTran}
          khiKhoiPhuc={quanLy.xuLyKhoiPhucMaTran}
          khiLuu={quanLy.xuLyLuuMaTran}
        />
      )}
    </div>
  );
}
