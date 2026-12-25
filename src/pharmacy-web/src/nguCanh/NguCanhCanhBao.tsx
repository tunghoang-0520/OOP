import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { layApi } from '../thuVien/khachHangApi';
import { useXacThuc } from './NguCanhXacThuc';

export interface MucCanhBaoTonKho {
  danhMuc: string;
  mucDo: 'ThongTin' | 'CanhBao' | 'NghiemTrong';
  idThuoc: number;
  tieuDe: string;
  thongDiep: string;
  thoiDiemPhatSinh: string;
}

export interface AnhChupChiSoTongQuan {
  soHoaDonHoanTat: number;
  soHoaDonDaHuy: number;
  tongDoanhThuHoanTat: number;
  tongTienDaHuy: number;
  doanhThuThuanPhien: number;
  capNhatLanCuoiLuc: string | null;
  hoatDongGanDay?: string[];
}

export interface GiaTriNguCanhCanhBao {
  cacCanhBao: MucCanhBaoTonKho[];
  chiSo: AnhChupChiSoTongQuan | null;
  lamMoiNgay: () => Promise<void>;
}

const NguCanhCanhBao = createContext<GiaTriNguCanhCanhBao | null>(null);

export function NhaCungCapCanhBao({ children }: { children: React.ReactNode }) {
  const { nguoiDung } = useXacThuc();
  const [cacCanhBao, setCacCanhBao] = useState<MucCanhBaoTonKho[]>([]);
  const [chiSo, setChiSo] = useState<AnhChupChiSoTongQuan | null>(null);

  const lamMoiNgay = useCallback(async () => {
    if (!nguoiDung) return;

    const taiCanhBao = async () => {
      try {
        const danhSachCanhBao = await layApi<MucCanhBaoTonKho[]>('/api/su-kien/canh-bao');
        setCacCanhBao(danhSachCanhBao);
      } catch (loi) {
        // Bỏ qua lỗi mạng tạm thời
        console.warn('Không thể tải cảnh báo tồn kho:', loi);
      }
    };

    const taiChiSo = async () => {
      if (nguoiDung.vaiTro !== 'QuanTriVien' && nguoiDung.vaiTro !== 'DuocSi') {
        setChiSo(null);
        return;
      }
      try {
        const anhChupChiSo = await layApi<AnhChupChiSoTongQuan>('/api/su-kien/chi-so');
        setChiSo(anhChupChiSo);
      } catch (loi) {
        // Bỏ qua lỗi mạng tạm thời
        console.warn('Không thể tải chỉ số tổng quan:', loi);
      }
    };

    await Promise.all([taiCanhBao(), taiChiSo()]);
  }, [nguoiDung]);

  useEffect(() => {
    if (!nguoiDung) {
      setCacCanhBao([]);
      setChiSo(null);
      return;
    }

    lamMoiNgay();

    const nguonSuKien = new EventSource('/api/su-kien/luong', { withCredentials: true });
    nguonSuKien.onmessage = (suKien) => {
      try {
        const daPhanTich = JSON.parse(suKien.data) as { tenSuKien?: string };
        if (
          daPhanTich.tenSuKien === 'cap-nhat-canh-bao' ||
          daPhanTich.tenSuKien === 'cap-nhat-chi-so'
        ) {
          lamMoiNgay();
        }
      } catch {
        // Bỏ qua các khung nhịp tim SSE không phải JSON hoặc lỗi định dạng
      }
    };
    nguonSuKien.onerror = () => {
      nguonSuKien.close();
    };

    return () => {
      nguonSuKien.close();
    };
  }, [nguoiDung, lamMoiNgay]);

  return (
    <NguCanhCanhBao.Provider value={{ cacCanhBao, chiSo, lamMoiNgay }}>
      {children}
    </NguCanhCanhBao.Provider>
  );
}

export function useLuongCanhBao(): GiaTriNguCanhCanhBao {
  const nguCanh = useContext(NguCanhCanhBao);
  if (!nguCanh) {
    throw new Error('useLuongCanhBao phải được dùng bên trong NhaCungCapCanhBao');
  }
  return nguCanh;
}
