import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, Lock, RotateCcw, Save, Search, ShieldCheck, Undo2, Users } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatDateTime, translateRole, type UserRole } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import {
  RBAC_MATRIX_QUERY_KEY,
  useRbacMatrix,
  type RbacMatrixEntryDto,
  type RbacMatrixEntryUpdate,
  type RbacMatrixSnapshotDto,
} from './useRbacMatrix';

interface UserPermissionDto {
  id: number;
  userCode: string;
  username: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
}

type PermissionTab = 'assign' | 'matrix';
type MatrixRoleField = 'adminAccess' | 'warehouseManagerAccess' | 'pharmacistAccess';

const ACCESS_LEVEL_OPTIONS: string[] = [
  'Toàn quyền',
  'Xem & Tra cứu',
  'Xem',
  'Có',
  'Xem báo cáo',
  'Xem tồn kho',
  'Xem & Áp dụng POS',
  'Kiểm kê & Lập phiếu',
  'Duyệt xuất hủy',
  'Lập & Hoàn tất',
  'Toàn quyền & Hủy phiếu',
  'Toàn quyền & Đối soát',
];

function MatrixEditableCell({
  value,
  savedValue,
  locked,
  disabled,
  onChange,
}: {
  value: string | null;
  savedValue: string | null;
  locked?: boolean;
  disabled?: boolean;
  onChange: (nextValue: string | null) => void;
}) {
  const normalizedValue = value?.trim() || '';
  const normalizedSaved = savedValue?.trim() || '';
  const isChanged = normalizedValue !== normalizedSaved;

  if (locked) {
    return (
      <span
        title="Quyền Quản trị viên (Admin) được khóa để tránh tự khóa tài khoản quản trị."
        className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md bg-emerald-50 text-emerald-700 border border-emerald-200 text-[11px] font-semibold"
      >
        <Lock className="w-3 h-3 shrink-0" />
        <span>{normalizedValue || 'Toàn quyền'}</span>
      </span>
    );
  }

  const options = ACCESS_LEVEL_OPTIONS.includes(normalizedValue) || !normalizedValue
    ? ACCESS_LEVEL_OPTIONS
    : [normalizedValue, ...ACCESS_LEVEL_OPTIONS];

  return (
    <select
      value={normalizedValue}
      disabled={disabled}
      onChange={(e) => {
        const next = e.target.value.trim();
        onChange(next.length > 0 ? next : null);
      }}
      className={`h-8 w-full min-w-[155px] px-2 rounded-md border text-[11px] font-medium transition-colors cursor-pointer ${
        isChanged
          ? 'border-amber-400 bg-amber-50/70 text-amber-900 ring-1 ring-amber-300'
          : normalizedValue
            ? 'border-emerald-200 bg-emerald-50/60 text-emerald-800'
            : 'border-border-hairline bg-surface-low text-outline'
      }`}
    >
      <option value="">— Không (Chặn truy cập)</option>
      {options.map((opt) => (
        <option key={opt} value={opt}>
          {opt}
        </option>
      ))}
    </select>
  );
}

export function PermissionManagementPage() {
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<PermissionTab>('assign');
  const [keyword, setKeyword] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [draftRoles, setDraftRoles] = useState<Record<number, UserRole>>({});
  const [savingUserId, setSavingUserId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [matrixDraft, setMatrixDraft] = useState<Record<string, Partial<Pick<RbacMatrixEntryDto, MatrixRoleField>>>>({});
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

  const roleSummary = useMemo(() => {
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
    return effectiveMatrixRows.filter((row, idx) => {
      const orig = matrixRows[idx];
      if (!orig) return false;
      return (
        (row.adminAccess ?? '') !== (orig.adminAccess ?? '') ||
        (row.warehouseManagerAccess ?? '') !== (orig.warehouseManagerAccess ?? '') ||
        (row.pharmacistAccess ?? '') !== (orig.pharmacistAccess ?? '')
      );
    }).length;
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
      toast.success('Đã lưu ma trận phân quyền RBAC và áp dụng ngay cho toàn hệ thống.');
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
      toast.success('Đã khôi phục ma trận phân quyền RBAC về mặc định.');
    },
    onError: (e) => {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể khôi phục ma trận phân quyền.';
      setMatrixError(msg);
      toast.error(msg);
    },
  });

  const handleCellChange = (featureKey: string, field: MatrixRoleField, nextValue: string | null) => {
    setMatrixDraft((prev) => ({
      ...prev,
      [featureKey]: {
        ...prev[featureKey],
        [field]: nextValue,
      },
    }));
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
    if (!window.confirm('Khôi phục toàn bộ ma trận phân quyền RBAC về cấu hình mặc định ban đầu?')) {
      return;
    }
    resetMatrixMutation.mutate();
  };

  const columns: DataTableColumn<UserPermissionDto>[] = [
    {
      key: 'code',
      header: 'Mã NV',
      render: (u) => <span className="font-mono-data font-bold text-primary">{u.userCode}</span>,
    },
    {
      key: 'user',
      header: 'Tài khoản & Họ tên',
      render: (u) => (
        <div>
          <div className="font-semibold text-on-surface">{u.fullName}</div>
          <div className="font-mono-data text-[11px] text-outline">@{u.username}</div>
        </div>
      ),
    },
    {
      key: 'currentRole',
      header: 'Vai trò hiện tại',
      render: (u) => (
        <StatusBadge
          label={translateRole(u.role)}
          tone={u.role === 'WarehouseManager' ? 'mint' : 'safe'}
        />
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (u) => <StatusBadge label={u.isActive ? 'Hoạt động' : 'Đã khóa'} tone={u.isActive ? 'safe' : 'danger'} />,
    },
    {
      key: 'assignRole',
      header: 'Gán vai trò RBAC',
      render: (u) => {
        const selectedRole = draftRoles[u.id] ?? u.role;
        const isDirty = selectedRole !== u.role;
        const isSaving = savingUserId === u.id && changeRoleMutation.isPending;

        return (
          <div className="flex items-center gap-2">
            <select
              value={selectedRole}
              disabled={isSaving}
              onChange={(e) => {
                const nextRole = e.target.value as UserRole;
                setDraftRoles((prev) => ({ ...prev, [u.id]: nextRole }));
              }}
              className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
            >
              <option value="WarehouseManager">Thủ kho (WarehouseManager)</option>
              <option value="Pharmacist">Dược sĩ bán hàng (Pharmacist)</option>
            </select>
            <button
              type="button"
              disabled={!isDirty || isSaving}
              onClick={() => changeRoleMutation.mutate({ userId: u.id, role: selectedRole })}
              className="inline-flex items-center gap-1 h-8 px-3 rounded bg-primary hover:bg-primary-container disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-colors"
            >
              <Save className="w-3.5 h-3.5" />
              <span>{isSaving ? 'Đang lưu...' : 'Lưu quyền'}</span>
            </button>
          </div>
        );
      },
    },
  ];

  const isMatrixBusy = saveMatrixMutation.isPending || resetMatrixMutation.isPending;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Phân quyền</h2>
          <p className="text-xs text-on-surface-variant mt-0.5">
            Gán vai trò RBAC cho nhân viên và cấu hình ma trận quyền truy cập theo từng phân hệ.
          </p>
        </div>
        <Link
          to="/users"
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary text-xs font-semibold text-primary transition-colors"
        >
          <Users className="w-4 h-4" />
          <span>Đi tới Quản lý Tài khoản</span>
        </Link>
      </div>

      <div className="flex items-center gap-2 border-b border-border-hairline pb-2">
        <button
          type="button"
          onClick={() => setActiveTab('assign')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-colors ${
            activeTab === 'assign'
              ? 'bg-primary text-white shadow-xs'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Phân quyền tài khoản</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('matrix')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-colors ${
            activeTab === 'matrix'
              ? 'bg-primary text-white shadow-xs'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface'
          }`}
        >
          <CheckCircle2 className="w-4 h-4" />
          <span>Ma trận phân quyền RBAC</span>
        </button>
      </div>

      {activeTab === 'assign' ? (
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Tổng nhân viên phân quyền</div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{roleSummary.total}</div>
            </div>
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Thủ kho (WarehouseManager)</div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{roleSummary.warehouseCount}</div>
            </div>
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Dược sĩ bán hàng (Pharmacist)</div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{roleSummary.pharmacistCount}</div>
            </div>
          </div>

          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap gap-3">
            <div className="relative flex-1 min-w-[220px]">
              <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={keyword}
                onChange={(e) => setKeyword(e.target.value)}
                placeholder="Tìm mã NV, username, họ tên..."
                className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
              />
            </div>
            <select
              value={roleFilter}
              onChange={(e) => setRoleFilter(e.target.value)}
              className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs"
            >
              <option value="">Tất cả vai trò nhân viên</option>
              <option value="WarehouseManager">Thủ kho (WarehouseManager)</option>
              <option value="Pharmacist">Dược sĩ bán hàng (Pharmacist)</option>
            </select>
          </div>

          <FormErrorBanner message={error} />

          <DataTable
            columns={columns}
            data={employees}
            rowKey={(u) => u.id}
            loading={isLoading}
          />
        </div>
      ) : (
        <div className="space-y-3">
          <FormErrorBanner message={matrixError} />

          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
            <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
              <div>
                <h3 className="font-headline text-sm font-bold text-on-surface">
                  Ma trận phân quyền RBAC theo vai trò
                </h3>
                <p className="text-[11px] text-on-surface-variant">
                  Admin có thể chỉnh sửa trực tiếp quyền truy cập từng chức năng. Thay đổi được đồng bộ với API Backend (RoleGuard) và điều hướng Frontend (RoleRouteGuard).
                </p>
                {matrixSnapshot?.lastUpdatedAt && (
                  <p className="text-[11px] text-outline mt-0.5">
                    Cập nhật gần nhất: {formatDateTime(matrixSnapshot.lastUpdatedAt)}
                    {matrixSnapshot.lastUpdatedByName ? ` bởi ${matrixSnapshot.lastUpdatedByName}` : ''}
                  </p>
                )}
              </div>

              <div className="flex flex-wrap items-center gap-2">
                {dirtyRowCount > 0 && (
                  <>
                    <span className="inline-flex items-center px-2.5 py-1 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold">
                      {dirtyRowCount} dòng chưa lưu
                    </span>
                    <button
                      type="button"
                      disabled={isMatrixBusy}
                      onClick={() => {
                        setMatrixDraft({});
                        setMatrixError(null);
                      }}
                      className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low text-xs font-semibold text-on-surface-variant cursor-pointer"
                    >
                      <Undo2 className="w-3.5 h-3.5" />
                      <span>Hủy thay đổi</span>
                    </button>
                  </>
                )}

                <button
                  type="button"
                  disabled={isMatrixBusy || isMatrixLoading}
                  onClick={handleResetMatrix}
                  className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-amber-400 hover:text-amber-700 disabled:opacity-50 text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
                >
                  <RotateCcw className="w-3.5 h-3.5" />
                  <span>{resetMatrixMutation.isPending ? 'Đang khôi phục...' : 'Khôi phục mặc định'}</span>
                </button>

                <button
                  type="button"
                  disabled={dirtyRowCount === 0 || isMatrixBusy || isMatrixLoading}
                  onClick={handleSaveMatrix}
                  className="inline-flex items-center gap-1.5 h-8 px-3.5 rounded-lg bg-primary hover:bg-primary-container disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-colors"
                >
                  <Save className="w-3.5 h-3.5" />
                  <span>{saveMatrixMutation.isPending ? 'Đang lưu...' : 'Lưu ma trận'}</span>
                </button>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse">
                <thead>
                  <tr className="border-b border-border-hairline bg-surface-low text-[11px] font-bold uppercase text-on-surface-variant">
                    <th className="py-2.5 px-4">Nhóm chức năng</th>
                    <th className="py-2.5 px-4">Chức năng / Màn hình</th>
                    <th className="py-2.5 px-4">Quản trị viên (Admin)</th>
                    <th className="py-2.5 px-4">Thủ kho (WarehouseManager)</th>
                    <th className="py-2.5 px-4">Dược sĩ (Pharmacist)</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border-hairline text-xs">
                  {isMatrixLoading ? (
                    <tr>
                      <td colSpan={5} className="py-8 text-center text-outline">
                        Đang tải ma trận phân quyền RBAC...
                      </td>
                    </tr>
                  ) : (
                    effectiveMatrixRows.map((row, idx) => {
                      const orig = matrixRows[idx];
                      return (
                        <tr key={row.featureKey} className="hover:bg-surface-low/40">
                          <td className="py-2.5 px-4 font-semibold text-on-surface-variant whitespace-nowrap">
                            {row.group}
                          </td>
                          <td className="py-2.5 px-4 font-medium text-on-surface">{row.featureName}</td>
                          <td className="py-2 px-4">
                            <MatrixEditableCell
                              value={row.adminAccess}
                              savedValue={orig?.adminAccess ?? null}
                              locked={row.isAdminLocked}
                              disabled={isMatrixBusy}
                              onChange={(val) => handleCellChange(row.featureKey, 'adminAccess', val)}
                            />
                          </td>
                          <td className="py-2 px-4">
                            <MatrixEditableCell
                              value={row.warehouseManagerAccess}
                              savedValue={orig?.warehouseManagerAccess ?? null}
                              disabled={isMatrixBusy}
                              onChange={(val) => handleCellChange(row.featureKey, 'warehouseManagerAccess', val)}
                            />
                          </td>
                          <td className="py-2 px-4">
                            <MatrixEditableCell
                              value={row.pharmacistAccess}
                              savedValue={orig?.pharmacistAccess ?? null}
                              disabled={isMatrixBusy}
                              onChange={(val) => handleCellChange(row.featureKey, 'pharmacistAccess', val)}
                            />
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
