import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { layApi, guiPostApi, datXuLyChuaXacThuc } from '../thuVien/khachHangApi';
import type { VaiTroNguoiDung } from '../thuVien/dinhDang';

export interface PhienNguoiDung {
  idNguoiDung: number;
  tenDangNhap: string;
  hoTen: string;
  vaiTro: VaiTroNguoiDung;
}

export interface GiaTriNguCanhXacThuc {
  nguoiDung: PhienNguoiDung | null;
  dangTai: boolean;
  dangNhap: (tenDangNhap: string, matKhau: string) => Promise<PhienNguoiDung>;
  dangXuat: () => Promise<void>;
  doiMatKhauCaNhan: (matKhauHienTai: string, matKhauMoi: string) => Promise<void>;
  coVaiTro: (...cacVaiTro: VaiTroNguoiDung[]) => boolean;
}

const NguCanhXacThuc = createContext<GiaTriNguCanhXacThuc | null>(null);

export function NhaCungCapXacThuc({ children }: { children: React.ReactNode }) {
  const boDemTruyVan = useQueryClient();
  const [nguoiDung, setNguoiDung] = useState<PhienNguoiDung | null>(null);
  const [dangTai, setDangTai] = useState(true);

  const donDepPhien = useCallback(() => {
    setNguoiDung(null);
    boDemTruyVan.clear();
    try {
      sessionStorage.removeItem('pos_checkout_cart_v1');
    } catch {
      // Bỏ qua nếu trình duyệt chặn sessionStorage
    }
  }, [boDemTruyVan]);

  useEffect(() => {
    datXuLyChuaXacThuc(() => {
      donDepPhien();
    });
    layApi<PhienNguoiDung>('/api/xac-thuc/toi')
      .then((phienToi) => setNguoiDung(phienToi))
      .catch(() => setNguoiDung(null))
      .finally(() => setDangTai(false));

    return () => datXuLyChuaXacThuc(null);
  }, [donDepPhien]);

  const dangNhap = useCallback(async (tenDangNhap: string, matKhau: string) => {
    const phien = await guiPostApi<PhienNguoiDung>('/api/xac-thuc/dang-nhap', {
      tenDangNhap,
      matKhau,
    });
    setNguoiDung(phien);
    return phien;
  }, []);

  const dangXuat = useCallback(async () => {
    try {
      await guiPostApi('/api/xac-thuc/dang-xuat');
    } finally {
      donDepPhien();
    }
  }, [donDepPhien]);

  const doiMatKhauCaNhan = useCallback(async (matKhauHienTai: string, matKhauMoi: string) => {
    await guiPostApi('/api/xac-thuc/doi-mat-khau', { matKhauHienTai, matKhauMoi });
  }, []);

  const coVaiTro = useCallback(
    (...cacVaiTro: VaiTroNguoiDung[]) => {
      if (!nguoiDung) return false;
      return cacVaiTro.includes(nguoiDung.vaiTro);
    },
    [nguoiDung]
  );

  return (
    <NguCanhXacThuc.Provider
      value={{ nguoiDung, dangTai, dangNhap, dangXuat, doiMatKhauCaNhan, coVaiTro }}
    >
      {children}
    </NguCanhXacThuc.Provider>
  );
}

export function useXacThuc(): GiaTriNguCanhXacThuc {
  const nguCanh = useContext(NguCanhXacThuc);
  if (!nguCanh) {
    throw new Error('useXacThuc phải được dùng bên trong NhaCungCapXacThuc');
  }
  return nguCanh;
}
