import type { CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { CheckCircle2, ShieldCheck, Users } from 'lucide-react';
import { usePermissionManagement } from './permissions/usePermissionManagement';
import { RoleAssignmentTab } from './permissions/RoleAssignmentTab';
import { PermissionMatrixTable } from './permissions/PermissionMatrixTable';

/** Orchestrates user role assignment and RBAC permission matrix management tabs. */
export function PermissionManagementPage() {
  const pm = usePermissionManagement();

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Phân quyền</h2>
        </div>
        <Link
          to="/users"
          className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200"
        >
          <Users className="w-4 h-4 transition-transform duration-200 group-hover:scale-110" />
          <span>Đi tới Quản lý Tài khoản</span>
        </Link>
      </div>

      <div
        className="flex items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => pm.setActiveTab('assign')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            pm.activeTab === 'assign'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Phân quyền tài khoản</span>
        </button>
        <button
          type="button"
          onClick={() => pm.setActiveTab('matrix')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            pm.activeTab === 'matrix'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <CheckCircle2 className="w-4 h-4" />
          <span>Ma trận phân quyền</span>
        </button>
      </div>

      {pm.activeTab === 'assign' ? (
        <RoleAssignmentTab
          key="tab-assign"
          employees={pm.employees}
          roleSummary={pm.roleSummary}
          isLoading={pm.isLoading}
          keyword={pm.keyword}
          onKeywordChange={pm.setKeyword}
          roleFilter={pm.roleFilter}
          onRoleFilterChange={pm.setRoleFilter}
          draftRoles={pm.draftRoles}
          onDraftRoleChange={pm.handleDraftRoleChange}
          savingUserId={pm.savingUserId}
          isSavingRole={pm.isChangingRole}
          onSaveRole={pm.handleSaveUserRole}
          error={pm.error}
        />
      ) : (
        <PermissionMatrixTable
          key="tab-matrix"
          matrixSnapshot={pm.matrixSnapshot}
          matrixRows={pm.matrixRows}
          effectiveMatrixRows={pm.effectiveMatrixRows}
          dirtyRowCount={pm.dirtyRowCount}
          isLoading={pm.isMatrixLoading}
          isBusy={pm.isMatrixBusy}
          isSaving={pm.isSavingMatrix}
          isResetting={pm.isResettingMatrix}
          error={pm.matrixError}
          onCellChange={pm.handleCellChange}
          onDiscardDraft={pm.handleDiscardMatrixDraft}
          onReset={pm.handleResetMatrix}
          onSave={pm.handleSaveMatrix}
        />
      )}
    </div>
  );
}
