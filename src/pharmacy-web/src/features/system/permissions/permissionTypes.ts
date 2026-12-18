import type { UserRole } from '../../../lib/formatters';
import type { RbacMatrixEntryDto } from '../useRbacMatrix';

export interface UserPermissionDto {
  id: number;
  userCode: string;
  username: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
}

export type PermissionTab = 'assign' | 'matrix';
export type MatrixRoleField = 'adminAccess' | 'warehouseManagerAccess' | 'pharmacistAccess';

export type MatrixDraftMap = Record<string, Partial<Pick<RbacMatrixEntryDto, MatrixRoleField>>>;

export interface RoleSummary {
  total: number;
  warehouseCount: number;
  pharmacistCount: number;
}

export const ACCESS_LEVEL_OPTIONS: string[] = [
  'Toàn quyền',
  'Xem',
];

/** Normalizes legacy or descriptive access labels into the two selectable options. */
export function toSimpleAccessOption(value: string): string {
  if (!value) return '';
  if (value === 'Toàn quyền' || value === 'Xem') return value;
  return value.toLowerCase().startsWith('xem') ? 'Xem' : 'Toàn quyền';
}

/** Checks whether any role access column in a matrix row differs from its saved snapshot. */
export function isMatrixRowDirty(
  row: RbacMatrixEntryDto,
  orig: RbacMatrixEntryDto | undefined
): boolean {
  if (!orig) return false;
  return (
    (row.adminAccess ?? '') !== (orig.adminAccess ?? '') ||
    (row.warehouseManagerAccess ?? '') !== (orig.warehouseManagerAccess ?? '') ||
    (row.pharmacistAccess ?? '') !== (orig.pharmacistAccess ?? '')
  );
}

/** Strips parenthetical annotations from feature display names in the matrix table. */
export function formatMatrixFeatureName(featureName: string): string {
  return featureName.replace(/\s*\([^)]*\)/g, '').trim();
}

/** Returns Tailwind styling classes for an editable matrix access dropdown cell. */
export function getMatrixCellSelectClassName(isChanged: boolean, normalizedValue: string): string {
  const baseClass =
    'h-8 w-full min-w-[155px] px-2 rounded-md border text-[11px] font-medium transition-all duration-150 cursor-pointer focus:outline-none focus:ring-2 focus:ring-primary/20';

  if (isChanged) {
    return `${baseClass} border-amber-400 bg-amber-50/70 text-amber-900 ring-1 ring-amber-300 shadow-xs`;
  }
  if (normalizedValue) {
    return `${baseClass} border-emerald-200 bg-emerald-50/60 text-emerald-800 hover:border-emerald-400`;
  }
  return `${baseClass} border-border-hairline bg-surface-low text-outline hover:border-primary/40`;
}
