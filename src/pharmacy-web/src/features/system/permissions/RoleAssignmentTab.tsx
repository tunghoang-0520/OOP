import type { CSSProperties } from 'react';
import { Save, Search } from 'lucide-react';
import type { UserRole } from '../../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../../components/ui/DataTable';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import type { RoleSummary, UserPermissionDto } from './permissionTypes';
import { RoleSummaryCards } from './RoleSummaryCards';

interface RoleAssignmentTabProps {
  employees: UserPermissionDto[];
  roleSummary: RoleSummary;
  isLoading: boolean;
  keyword: string;
  onKeywordChange: (value: string) => void;
  roleFilter: string;
  onRoleFilterChange: (value: string) => void;
  draftRoles: Record<number, UserRole>;
  onDraftRoleChange: (userId: number, role: UserRole) => void;
  savingUserId: number | null;
  isSavingRole: boolean;
  onSaveRole: (userId: number, role: UserRole) => void;
  error: string | null;
}

/** Tab view for searching employees and updating their assigned roles. */
export function RoleAssignmentTab({
  employees,
  roleSummary,
  isLoading,
  keyword,
  onKeywordChange,
  roleFilter,
  onRoleFilterChange,
  draftRoles,
  onDraftRoleChange,
  savingUserId,
  isSavingRole,
  onSaveRole,
  error,
}: RoleAssignmentTabProps) {
  const columns: DataTableColumn<UserPermissionDto>[] = [
    {
      key: 'code',
      header: 'Mã NV',
      render: (u) => <span className="font-mono-data font-bold text-primary">{u.userCode}</span>,
    },
    {
      key: 'username',
      header: 'Tài khoản',
      render: (u) => <span className="font-mono-data text-xs text-on-surface-variant">@{u.username}</span>,
    },
    {
      key: 'fullName',
      header: 'Họ tên',
      render: (u) => <span className="font-semibold text-on-surface">{u.fullName}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (u) => <StatusBadge label={u.isActive ? 'Hoạt động' : 'Đã khóa'} tone={u.isActive ? 'safe' : 'danger'} />,
    },
    {
      key: 'assignRole',
      header: 'Vai trò',
      render: (u) => {
        const selectedRole = draftRoles[u.id] ?? u.role;
        const isDirty = selectedRole !== u.role;
        const isSaving = savingUserId === u.id && isSavingRole;

        return (
          <div className="flex items-center gap-2">
            <select
              value={selectedRole}
              disabled={isSaving}
              onChange={(e) => {
                const nextRole = e.target.value as UserRole;
                onDraftRoleChange(u.id, nextRole);
              }}
              className={`h-8 px-2.5 rounded border text-xs transition-all duration-150 cursor-pointer focus:outline-none focus:ring-2 focus:ring-primary/20 ${
                isDirty
                  ? 'border-amber-400 bg-amber-50/60 text-amber-900 ring-1 ring-amber-300'
                  : 'border-input-border bg-surface-lowest hover:border-primary/50'
              }`}
            >
              <option value="WarehouseManager">Thủ kho</option>
              <option value="Pharmacist">Dược sĩ bán hàng</option>
            </select>
            <button
              type="button"
              disabled={!isDirty || isSaving}
              onClick={() => onSaveRole(u.id, selectedRole)}
              className={`inline-flex items-center gap-1 h-8 px-3 rounded text-white text-xs font-semibold cursor-pointer transition-all duration-150 disabled:opacity-45 disabled:cursor-not-allowed active:scale-95 ${
                isDirty && !isSaving
                  ? 'btn-primary-gradient btn-shine animate-pulse-ring'
                  : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{isSaving ? 'Đang lưu...' : 'Lưu quyền'}</span>
            </button>
          </div>
        );
      },
    },
  ];

  return (
    <div className="space-y-4 animate-fade-slide-in">
      <RoleSummaryCards roleSummary={roleSummary} />

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '220ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2 transition-colors" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => onKeywordChange(e.target.value)}
            placeholder="Tìm mã NV, username, họ tên..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs transition-all duration-150 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={roleFilter}
          onChange={(e) => onRoleFilterChange(e.target.value)}
          className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả vai trò nhân viên</option>
          <option value="WarehouseManager">Thủ kho</option>
          <option value="Pharmacist">Dược sĩ bán hàng</option>
        </select>
      </div>

      <FormErrorBanner message={error} />

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '260ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={employees}
          rowKey={(u) => u.id}
          loading={isLoading}
        />
      </div>
    </div>
  );
}
