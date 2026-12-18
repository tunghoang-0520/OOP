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
  pharmacyName: 'PharmCare Pro — Nhà thuốc GPP',
  pharmacyAddress: 'Chi nhánh Trung tâm - Hà Nội',
  pharmacyHotline: '1900 1234',
  pharmacyEmail: '',
  pharmacyLogoUrl: '',
  pharmacyTaxCode: '',
  businessLicenseNumber: '',
  gppCertificateNumber: '',
  chiefPharmacistName: '',
};

export function usePharmacyProfile() {
  return {
    profile: DEFAULT_PHARMACY_PROFILE,
    isLoading: false,
  };
}
