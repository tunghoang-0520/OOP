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
  const { data: maTran } = useMaTranPhanQuyen();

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

  const vaiTroHieuLuc = layVaiTroChoPhepTuMaTran(maTran?.cacMuc, maChucNang, vaiTroChoPhep);

  if (vaiTroHieuLuc && !vaiTroHieuLuc.includes(nguoiDung.vaiTro)) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
