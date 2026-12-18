import { useQuery } from '@tanstack/react-query';
import { apiGet } from '../../lib/apiClient';
import type { UserRole } from '../../lib/formatters';
import { useAuth } from '../../context/AuthContext';

export interface RbacMatrixEntryDto {
  featureKey: string;
  group: string;
  featureName: string;
  routePath: string | null;
  adminAccess: string | null;
  warehouseManagerAccess: string | null;
  pharmacistAccess: string | null;
  isAdminLocked: boolean;
}

export interface RbacMatrixSnapshotDto {
  entries: RbacMatrixEntryDto[];
  lastUpdatedAt: string | null;
  lastUpdatedByName: string | null;
}

export interface RbacMatrixEntryUpdate {
  featureKey: string;
  adminAccess: string | null;
  warehouseManagerAccess: string | null;
  pharmacistAccess: string | null;
}

export const RBAC_MATRIX_QUERY_KEY = ['rbac-matrix'] as const;

export function useRbacMatrix() {
  const { user } = useAuth();
  return useQuery({
    queryKey: RBAC_MATRIX_QUERY_KEY,
    queryFn: () => apiGet<RbacMatrixSnapshotDto>('/api/rbac-matrix'),
    enabled: Boolean(user),
    staleTime: 60_000,
  });
}

export function getAllowedRolesFromMatrix(
  entries: RbacMatrixEntryDto[] | undefined,
  featureKey: string | undefined,
  fallbackRoles?: UserRole[]
): UserRole[] | undefined {
  if (!featureKey || !entries || entries.length === 0) {
    return fallbackRoles;
  }

  const entry = entries.find((e) => e.featureKey === featureKey);
  if (!entry) {
    return fallbackRoles;
  }

  const roles: UserRole[] = [];
  if (entry.adminAccess && entry.adminAccess.trim().length > 0) roles.push('Admin');
  if (entry.warehouseManagerAccess && entry.warehouseManagerAccess.trim().length > 0) roles.push('WarehouseManager');
  if (entry.pharmacistAccess && entry.pharmacistAccess.trim().length > 0) roles.push('Pharmacist');
  return roles;
}
