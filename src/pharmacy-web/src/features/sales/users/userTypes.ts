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
  degreeImageUrl: string | null;
  isActive: boolean;
}
