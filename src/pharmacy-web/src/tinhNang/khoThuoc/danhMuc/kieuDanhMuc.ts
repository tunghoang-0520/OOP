export interface TomTatThuocDto {
  idThuoc: number;
  maThuoc: string;
  maVach: string | null;
  tenThuoc: string;
  hoatChat: string;
  donViTinh: string;
  giaNiemYet: number;
  tongTonKhaDung: number;
  dinhMucTonToiThieu: number;
  dinhMucTonToiDa?: number | null;
  dangHoatDong: boolean;
  duocPhepDoiTra?: boolean;
  dieuKienBaoQuan?: string | null;
  viTriLuuTru: string | null;
  soDangKy: string | null;
  dangBaoChe: string | null;
  hamLuong: string | null;
  nhaSanXuat: string | null;
  laThuocKeDon: boolean;
}

/** Sinh mã vạch EAN-13 hợp lệ (tiền tố 893 Việt Nam + 9 chữ số ngẫu nhiên + 1 chữ số kiểm tra). */
export function sinhMaVachEan13(): string {
  let phanThan = '';
  for (let chiSo = 0; chiSo < 9; chiSo += 1) {
    phanThan += Math.floor(Math.random() * 10).toString();
  }
  const muoiHaiSoDau = `893${phanThan}`;

  let tong = 0;
  for (let chiSo = 0; chiSo < 12; chiSo += 1) {
    const chuSo = Number(muoiHaiSoDau[chiSo]);
    tong += chiSo % 2 === 0 ? chuSo : chuSo * 3;
  }
  const chuSoKiemTra = (10 - (tong % 10)) % 10;
  return `${muoiHaiSoDau}${chuSoKiemTra}`;
}

export type TabBieuMauThuoc = 'chung' | 'gpp';
export type BoLocKeDon = 'tatCa' | 'keDon' | 'khongDon';
