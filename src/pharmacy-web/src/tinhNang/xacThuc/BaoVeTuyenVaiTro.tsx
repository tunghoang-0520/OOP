import React from 'react';
import { Navigate } from 'react-router-dom';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import type { VaiTroNguoiDung } from '../../thuVien/dinhDang';
import { layVaiTroChoPhepTuMaTran, useMaTranPhanQuyen } from '../heThong/useMaTranPhanQuyen';

export interface ThuocTinhBaoVeTuyenVaiTro {
  vaiTroChoPhep?: VaiTroNguoiDung[];
  maChucNang?: string;
  children: React.ReactNode;
}

export function BaoVeTuyenVaiTro({
  vaiTroChoPhep,
  maChucNang,
  children,
}: ThuocTinhBaoVeTuyenVaiTro) {
  const { nguoiDung, dangTai } = useXacThuc();
  const { data: maTran, isLoading: dangTaiMaTran } = useMaTranPhanQuyen();

  if (dangTai) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-surface text-sm text-outline">
        Đang kiểm tra phiên đăng nhập...
      </div>
    );
  }

  if (!nguoiDung) {
    return <Navigate to="/login" replace />;
  }

  if (maChucNang && dangTaiMaTran) {
    return (
      <div className="min-h-[240px] flex items-center justify-center text-sm text-outline">
        Đang kiểm tra quyền truy cập...
      </div>
    );
  }

  const vaiTroHieuLuc = layVaiTroChoPhepTuMaTran(maTran?.cacMuc, maChucNang, vaiTroChoPhep);

  if (vaiTroHieuLuc && !vaiTroHieuLuc.includes(nguoiDung.vaiTro)) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
