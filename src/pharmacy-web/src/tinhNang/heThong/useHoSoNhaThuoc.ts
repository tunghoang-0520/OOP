export interface HoSoNhaThuocDto {
  tenNhaThuoc: string;
  diaChiNhaThuoc: string;
  duongDayNongNhaThuoc: string;
  emailNhaThuoc: string;
  duongDanLogoNhaThuoc: string;
  maSoThueNhaThuoc: string;
  soGiayPhepKinhDoanh: string;
  soChungNhanGpp: string;
  tenDuocSiPhuTrach: string;
}

export const HO_SO_NHA_THUOC_MAC_DINH: HoSoNhaThuocDto = {
  tenNhaThuoc: 'PharmCare Pro',
  diaChiNhaThuoc: 'Số 1 Đại Cồ Việt, Hai Bà Trưng, Hà Nội',
  duongDayNongNhaThuoc: '1900 1234',
  emailNhaThuoc: 'lienhe@pharmcarepro.vn',
  duongDanLogoNhaThuoc: '',
  maSoThueNhaThuoc: '0109876543',
  soGiayPhepKinhDoanh: '01G8024567',
  soChungNhanGpp: 'GPP-HN-2026-0842',
  tenDuocSiPhuTrach: 'DS. Nguyễn Minh Anh',
};

export function useHoSoNhaThuoc() {
  return {
    hoSo: HO_SO_NHA_THUOC_MAC_DINH,
    dangTai: false,
  };
}
