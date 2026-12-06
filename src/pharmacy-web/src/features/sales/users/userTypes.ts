import type { UserRole } from '../../../lib/formatters';

export interface UserDto {
  id: number;
  userCode: string;
  username: string;
  fullName: string;
  role: UserRole;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  degree: string | null;
  degreeNumber: string | null;
  degreeIssuedBy: string | null;
  degreeIssuedDate: string | null;
  degreeImageUrl: string | null;
  isActive: boolean;
}

export function toDateInputValue(isoOrDate: string | null | undefined): string {
  if (!isoOrDate) return '';
  return isoOrDate.slice(0, 10);
}

export function formatDegreeDate(isoOrDate: string | null | undefined): string {
  if (!isoOrDate) return '';
  const datePart = isoOrDate.slice(0, 10);
  const parts = datePart.split('-');
  if (parts.length !== 3) return datePart;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}
