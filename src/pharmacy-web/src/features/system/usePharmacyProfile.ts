export interface PharmacyProfileDto {
  pharmacyName: string;
  pharmacyAddress: string;
  pharmacyHotline: string;
  pharmacyEmail: string;
  pharmacyLogoUrl: string;
  pharmacyTaxCode: string;
  businessLicenseNumber: string;
  gppCertificateNumber: string;
  chiefPharmacistName: string;
}

export const DEFAULT_PHARMACY_PROFILE: PharmacyProfileDto = {
  pharmacyName: 'PharmCare Pro',
  pharmacyAddress: 'Số 1 Đại Cồ Việt, Hai Bà Trưng, Hà Nội',
  pharmacyHotline: '1900 1234',
  pharmacyEmail: 'lienhe@pharmcarepro.vn',
  pharmacyLogoUrl: '',
  pharmacyTaxCode: '0109876543',
  businessLicenseNumber: '01G8024567',
  gppCertificateNumber: 'GPP-HN-2026-0842',
  chiefPharmacistName: 'DS. Nguyễn Minh Anh',
};

export function usePharmacyProfile() {
  return {
    profile: DEFAULT_PHARMACY_PROFILE,
    isLoading: false,
  };
}
