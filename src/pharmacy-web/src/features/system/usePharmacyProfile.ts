import { useQuery } from '@tanstack/react-query';
import { apiGet } from '../../lib/apiClient';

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
  const query = useQuery({
    queryKey: ['pharmacy-profile'],
    queryFn: () => apiGet<PharmacyProfileDto>('/api/system-settings/pharmacy-profile'),
    staleTime: 5 * 60_000,
    retry: 1,
  });

  return {
    ...query,
    profile: query.data ?? DEFAULT_PHARMACY_PROFILE,
  };
}
