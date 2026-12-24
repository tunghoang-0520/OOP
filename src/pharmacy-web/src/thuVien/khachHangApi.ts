export interface TaiTrongLoiApi {
  maLoi: string;
  thongBao: string;
  chiTiet?: Record<string, unknown> | null;
}

export class LoiApi extends Error {
  public readonly trangThai: number;
  public readonly maLoi: string;
  public readonly chiTiet?: Record<string, unknown>;

  constructor(trangThai: number, maLoi: string, thongBao: string, chiTiet?: Record<string, unknown>) {
    super(thongBao);
    this.name = 'LoiApi';
    this.trangThai = trangThai;
    this.maLoi = maLoi;
    this.chiTiet = chiTiet;
  }
}

let xuLyChuaXacThuc: (() => void) | null = null;

export function datXuLyChuaXacThuc(boXuLy: (() => void) | null) {
  xuLyChuaXacThuc = boXuLy;
}

async function xuLyPhanHoi<T>(phanHoi: Response): Promise<T> {
  if (phanHoi.ok) {
    if (phanHoi.status === 204) {
      return undefined as T;
    }
    const vanBan = await phanHoi.text();
    return (vanBan ? JSON.parse(vanBan) : undefined) as T;
  }

  let taiTrong: TaiTrongLoiApi = {
    maLoi: 'HTTP_ERROR',
    thongBao: `Lỗi kết nối máy chủ (HTTP ${phanHoi.status}).`,
  };

  try {
    const tho = await phanHoi.text();
    if (tho) {
      const daPhanTich = JSON.parse(tho) as Partial<TaiTrongLoiApi> & {
        title?: string;
        errors?: Record<string, string[]>;
      };
      const thongBaoXacThucDauTien = daPhanTich.errors
        ? Object.values(daPhanTich.errors).flat().find((thongDiep) => Boolean(thongDiep))
        : undefined;
      taiTrong = {
        maLoi: daPhanTich.maLoi || 'HTTP_ERROR',
        thongBao: daPhanTich.thongBao || thongBaoXacThucDauTien || daPhanTich.title || taiTrong.thongBao,
        chiTiet: daPhanTich.chiTiet ?? undefined,
      };
    }
  } catch (loi) {
    // Giữ thông báo mặc định nếu không parse được JSON
    console.warn(`Không thể parse phản hồi lỗi JSON (HTTP ${phanHoi.status}):`, loi);
  }

  if (phanHoi.status === 401 && xuLyChuaXacThuc) {
    xuLyChuaXacThuc();
  }

  throw new LoiApi(phanHoi.status, taiTrong.maLoi, taiTrong.thongBao, taiTrong.chiTiet ?? undefined);
}

export async function layApi<T>(duongDan: string): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'GET',
    credentials: 'include',
    cache: 'no-store',
    headers: { Accept: 'application/json' },
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function guiPostApi<T>(duongDan: string, thanDuLieu?: unknown): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'POST',
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      Accept: 'application/json',
    },
    body: thanDuLieu !== undefined ? JSON.stringify(thanDuLieu) : undefined,
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function guiPostFormApi<T>(duongDan: string, duLieuBieuMau: FormData): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'POST',
    credentials: 'include',
    headers: {
      Accept: 'application/json',
    },
    body: duLieuBieuMau,
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function guiPutApi<T>(duongDan: string, thanDuLieu?: unknown): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'PUT',
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      Accept: 'application/json',
    },
    body: thanDuLieu !== undefined ? JSON.stringify(thanDuLieu) : undefined,
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function guiPatchApi<T>(duongDan: string, thanDuLieu?: unknown): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'PATCH',
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      Accept: 'application/json',
    },
    body: thanDuLieu !== undefined ? JSON.stringify(thanDuLieu) : undefined,
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function xoaApi<T>(duongDan: string): Promise<T> {
  const phanHoi = await fetch(duongDan, {
    method: 'DELETE',
    credentials: 'include',
    headers: { Accept: 'application/json' },
  });
  return xuLyPhanHoi<T>(phanHoi);
}

export async function taiXuongApi(duongDan: string, tenTepDuPhong: string): Promise<void> {
  const phanHoi = await fetch(duongDan, {
    method: 'GET',
    credentials: 'include',
  });

  if (!phanHoi.ok) {
    await xuLyPhanHoi(phanHoi);
    return;
  }

  const khoiDuLieu = await phanHoi.blob();
  const tieuDeTep = phanHoi.headers.get('Content-Disposition') || '';
  const ketQuaKhop = tieuDeTep.match(/filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i);
  const tenTep = decodeURIComponent(ketQuaKhop?.[1] || ketQuaKhop?.[2] || tenTepDuPhong);

  const duongDanTam = URL.createObjectURL(khoiDuLieu);
  const theLienKet = document.createElement('a');
  theLienKet.href = duongDanTam;
  theLienKet.download = tenTep;
  document.body.appendChild(theLienKet);
  theLienKet.click();
  theLienKet.remove();
  URL.revokeObjectURL(duongDanTam);
}
