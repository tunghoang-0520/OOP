import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { translateRole, type UserRole } from '../../../lib/formatters';
import {
  RBAC_MATRIX_QUERY_KEY,
  useRbacMatrix,
  type RbacMatrixEntryUpdate,
  type RbacMatrixSnapshotDto,
} from '../useRbacMatrix';
import {
  isMatrixRowDirty,
  type MatrixDraftMap,
  type MatrixRoleField,
  type PermissionTab,
  type RoleSummary,
  type UserPermissionDto,
} from './permissionTypes';

/** Encapsulates user role assignment and RBAC permission matrix state, queries, and mutations. */
export function usePermissionManagement() {
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<PermissionTab>('assign');
  const [keyword, setKeyword] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [draftRoles, setDraftRoles] = useState<Record<number, UserRole>>({});
  const [savingUserId, setSavingUserId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [matrixDraft, setMatrixDraft] = useState<MatrixDraftMap>({});
  const [matrixError, setMatrixError] = useState<string | null>(null);

  const { data: users = [], isLoading } = useQuery({
    queryKey: ['users', 'permissions', keyword, roleFilter],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (roleFilter) p.set('role', roleFilter);
      return apiGet<UserPermissionDto[]>(`/api/users?${p.toString()}`);
    },
  });

  const { data: matrixSnapshot, isLoading: isMatrixLoading } = useRbacMatrix();

  const employees = useMemo(() => users.filter((u) => u.role !== 'Admin'), [users]);

  const roleSummary = useMemo<RoleSummary>(() => {
    const warehouseCount = employees.filter((u) => u.role === 'WarehouseManager').length;
    const pharmacistCount = employees.filter((u) => u.role === 'Pharmacist').length;
    return {
      total: employees.length,
      warehouseCount,
      pharmacistCount,
    };
  }, [employees]);

  const matrixRows = matrixSnapshot?.entries ?? [];

  const effectiveMatrixRows = useMemo(() => {
    return matrixRows.map((row) => {
      const patch = matrixDraft[row.featureKey];
      if (!patch) return row;
      return {
        ...row,
        adminAccess: patch.adminAccess !== undefined ? patch.adminAccess : row.adminAccess,
        warehouseManagerAccess:
          patch.warehouseManagerAccess !== undefined ? patch.warehouseManagerAccess : row.warehouseManagerAccess,
        pharmacistAccess: patch.pharmacistAccess !== undefined ? patch.pharmacistAccess : row.pharmacistAccess,
      };
    });
  }, [matrixRows, matrixDraft]);

  const dirtyRowCount = useMemo(() => {
    return effectiveMatrixRows.filter((row, idx) => isMatrixRowDirty(row, matrixRows[idx])).length;
  }, [effectiveMatrixRows, matrixRows]);

  const changeRoleMutation = useMutation({
    mutationFn: async ({ userId, role }: { userId: number; role: UserRole }) => {
      setSavingUserId(userId);
      setError(null);
      return apiPut<UserPermissionDto>(`/api/users/${userId}/role`, { role });
    },
    onSuccess: (updated) => {
      toast.success(`Đã cập nhật vai trò cho ${updated.fullName} thành ${translateRole(updated.role)}.`);
      setDraftRoles((prev) => {
        const next = { ...prev };
        delete next[updated.id];
        return next;
      });
      qc.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (e) => {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể cập nhật phân quyền.';
      setError(msg);
      toast.error(msg);
    },
    onSettled: () => {
      setSavingUserId(null);
    },
  });

  const saveMatrixMutation = useMutation({
    mutationFn: async (entries: RbacMatrixEntryUpdate[]) => {
      setMatrixError(null);
      return apiPut<RbacMatrixSnapshotDto>('/api/rbac-matrix', { entries });
    },
    onSuccess: (snapshot) => {
      qc.setQueryData(RBAC_MATRIX_QUERY_KEY, snapshot);
      setMatrixDraft({});
      toast.success('Đã lưu ma trận phân quyền và áp dụng ngay cho toàn hệ thống.');
    },
    onError: (e) => {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể lưu ma trận phân quyền.';
      setMatrixError(msg);
      toast.error(msg);
    },
  });

  const resetMatrixMutation = useMutation({
    mutationFn: async () => {
      setMatrixError(null);
      return apiPost<RbacMatrixSnapshotDto>('/api/rbac-matrix/reset', {});
    },
    onSuccess: (snapshot) => {
      qc.setQueryData(RBAC_MATRIX_QUERY_KEY, snapshot);
      setMatrixDraft({});
      toast.success('Đã khôi phục ma trận phân quyền về mặc định.');
    },
    onError: (e) => {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể khôi phục ma trận phân quyền.';
      setMatrixError(msg);
      toast.error(msg);
    },
  });

  const handleDraftRoleChange = (userId: number, role: UserRole) => {
    setDraftRoles((prev) => ({ ...prev, [userId]: role }));
  };

  const handleSaveUserRole = (userId: number, role: UserRole) => {
    changeRoleMutation.mutate({ userId, role });
  };

  const handleCellChange = (featureKey: string, field: MatrixRoleField, nextValue: string | null) => {
    setMatrixDraft((prev) => ({
      ...prev,
      [featureKey]: {
        ...prev[featureKey],
        [field]: nextValue,
      },
    }));
  };

  const handleDiscardMatrixDraft = () => {
    setMatrixDraft({});
    setMatrixError(null);
  };

  const handleSaveMatrix = () => {
    const payload: RbacMatrixEntryUpdate[] = effectiveMatrixRows.map((r) => ({
      featureKey: r.featureKey,
      adminAccess: r.adminAccess,
      warehouseManagerAccess: r.warehouseManagerAccess,
      pharmacistAccess: r.pharmacistAccess,
    }));
    saveMatrixMutation.mutate(payload);
  };

  const handleResetMatrix = () => {
    if (!window.confirm('Khôi phục toàn bộ ma trận phân quyền về cấu hình mặc định ban đầu?')) {
      return;
    }
    resetMatrixMutation.mutate();
  };

  const isMatrixBusy = saveMatrixMutation.isPending || resetMatrixMutation.isPending;

  return {
    activeTab,
    setActiveTab,
    keyword,
    setKeyword,
    roleFilter,
    setRoleFilter,
    draftRoles,
    savingUserId,
    isChangingRole: changeRoleMutation.isPending,
    error,
    employees,
    isLoading,
    roleSummary,
    handleDraftRoleChange,
    handleSaveUserRole,
    matrixSnapshot,
    matrixRows,
    effectiveMatrixRows,
    dirtyRowCount,
    isMatrixLoading,
    isMatrixBusy,
    isSavingMatrix: saveMatrixMutation.isPending,
    isResettingMatrix: resetMatrixMutation.isPending,
    matrixError,
    handleCellChange,
    handleDiscardMatrixDraft,
    handleSaveMatrix,
    handleResetMatrix,
  };
}
