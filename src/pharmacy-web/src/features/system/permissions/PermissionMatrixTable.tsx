import { Fragment, useMemo, useState } from 'react';
import { ChevronDown, ChevronsDownUp, ChevronsUpDown, Lock, RotateCcw, Save, Undo2 } from 'lucide-react';
import { formatDateTime } from '../../../lib/formatters';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import type { RbacMatrixEntryDto, RbacMatrixSnapshotDto } from '../useRbacMatrix';
import {
  ACCESS_LEVEL_OPTIONS,
  formatMatrixFeatureName,
  getMatrixCellSelectClassName,
  isMatrixRowDirty,
  toSimpleAccessOption,
  type MatrixRoleField,
} from './permissionTypes';

interface MatrixEditableCellProps {
  value: string | null;
  savedValue: string | null;
  locked?: boolean;
  disabled?: boolean;
  onChange: (nextValue: string | null) => void;
}

function MatrixEditableCell({
  value,
  savedValue,
  locked,
  disabled,
  onChange,
}: MatrixEditableCellProps) {
  const normalizedValue = value?.trim() || '';
  const normalizedSaved = savedValue?.trim() || '';
  const isChanged = normalizedValue !== normalizedSaved;

  if (locked) {
    return (
      <span
        title="Quyền Quản trị viên được khóa để tránh tự khóa tài khoản quản trị."
        className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md bg-emerald-50 text-emerald-700 border border-emerald-200 text-[11px] font-semibold"
      >
        <Lock className="w-3 h-3 shrink-0" />
        <span>{normalizedValue || 'Toàn quyền'}</span>
      </span>
    );
  }

  const selectValue = toSimpleAccessOption(normalizedValue);

  return (
    <select
      value={selectValue}
      disabled={disabled}
      onChange={(e) => {
        const next = e.target.value.trim();
        onChange(next.length > 0 ? next : null);
      }}
      className={getMatrixCellSelectClassName(isChanged, normalizedValue)}
    >
      <option value="">Không</option>
      {ACCESS_LEVEL_OPTIONS.map((opt) => (
        <option key={opt} value={opt}>
          {opt}
        </option>
      ))}
    </select>
  );
}

interface PermissionMatrixTableProps {
  matrixSnapshot: RbacMatrixSnapshotDto | undefined;
  matrixRows: RbacMatrixEntryDto[];
  effectiveMatrixRows: RbacMatrixEntryDto[];
  dirtyRowCount: number;
  isLoading: boolean;
  isBusy: boolean;
  isSaving: boolean;
  isResetting: boolean;
  error: string | null;
  onCellChange: (featureKey: string, field: MatrixRoleField, nextValue: string | null) => void;
  onDiscardDraft: () => void;
  onReset: () => void;
  onSave: () => void;
}

/** Interactive RBAC matrix table with dirty-row tracking, discard, reset, and save controls. */
export function PermissionMatrixTable({
  matrixSnapshot,
  matrixRows,
  effectiveMatrixRows,
  dirtyRowCount,
  isLoading,
  isBusy,
  isSaving,
  isResetting,
  error,
  onCellChange,
  onDiscardDraft,
  onReset,
  onSave,
}: PermissionMatrixTableProps) {
  const [collapsedGroups, setCollapsedGroups] = useState<Record<string, boolean>>({});

  const origByFeatureKey = useMemo(() => {
    const map = new Map<string, RbacMatrixEntryDto>();
    for (const row of matrixRows) {
      map.set(row.featureKey, row);
    }
    return map;
  }, [matrixRows]);

  const groupedRows = useMemo(() => {
    const groups = new Map<string, RbacMatrixEntryDto[]>();
    for (const row of effectiveMatrixRows) {
      const list = groups.get(row.group);
      if (list) {
        list.push(row);
      } else {
        groups.set(row.group, [row]);
      }
    }
    return Array.from(groups.entries()).map(([group, rows]) => ({ group, rows }));
  }, [effectiveMatrixRows]);

  const allCollapsed =
    groupedRows.length > 0 && groupedRows.every(({ group }) => Boolean(collapsedGroups[group]));

  const toggleGroup = (group: string) => {
    setCollapsedGroups((prev) => ({
      ...prev,
      [group]: !prev[group],
    }));
  };

  const toggleAllGroups = () => {
    if (allCollapsed) {
      setCollapsedGroups({});
      return;
    }
    const next: Record<string, boolean> = {};
    for (const { group } of groupedRows) {
      next[group] = true;
    }
    setCollapsedGroups(next);
  };

  return (
    <div className="space-y-3 animate-fade-slide-in">
      <FormErrorBanner message={error} />

      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
        <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="font-headline text-sm font-bold text-on-surface">
              Ma trận phân quyền theo vai trò
            </h3>
            {matrixSnapshot?.lastUpdatedAt && (
              <p className="text-[11px] text-outline mt-0.5">
                Cập nhật gần nhất: {formatDateTime(matrixSnapshot.lastUpdatedAt)}
                {matrixSnapshot.lastUpdatedByName ? ` bởi ${matrixSnapshot.lastUpdatedByName}` : ''}
              </p>
            )}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {groupedRows.length > 0 && !isLoading && (
              <button
                type="button"
                onClick={toggleAllGroups}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
              >
                {allCollapsed ? (
                  <ChevronsUpDown className="w-3.5 h-3.5" />
                ) : (
                  <ChevronsDownUp className="w-3.5 h-3.5" />
                )}
                <span>{allCollapsed ? 'Mở rộng tất cả' : 'Thu gọn tất cả'}</span>
              </button>
            )}

            {dirtyRowCount > 0 && (
              <>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold animate-fade-slide-in">
                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                  {dirtyRowCount} dòng chưa lưu
                </span>
                <button
                  type="button"
                  disabled={isBusy}
                  onClick={onDiscardDraft}
                  className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low active:scale-95 text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150"
                >
                  <Undo2 className="w-3.5 h-3.5" />
                  <span>Hủy thay đổi</span>
                </button>
              </>
            )}

            <button
              type="button"
              disabled={isBusy || isLoading}
              onClick={onReset}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-amber-400 hover:text-amber-700 disabled:opacity-50 text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              <span>{isResetting ? 'Đang khôi phục...' : 'Khôi phục mặc định'}</span>
            </button>

            <button
              type="button"
              disabled={dirtyRowCount === 0 || isBusy || isLoading}
              onClick={onSave}
              className={`inline-flex items-center gap-1.5 h-8 px-3.5 rounded-lg disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-95 ${
                dirtyRowCount > 0 && !isBusy && !isLoading
                  ? 'btn-primary-gradient btn-shine'
                  : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{isSaving ? 'Đang lưu...' : 'Lưu ma trận'}</span>
            </button>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="border-b border-border-hairline bg-surface-low text-[11px] font-bold uppercase text-on-surface-variant">
                <th className="py-2.5 px-4">Nhóm chức năng</th>
                <th className="py-2.5 px-4">Chức năng</th>
                <th className="py-2.5 px-4">Quản trị viên</th>
                <th className="py-2.5 px-4">Thủ kho</th>
                <th className="py-2.5 px-4">Dược sĩ</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border-hairline text-xs">
              {isLoading ? (
                <tr>
                  <td colSpan={5} className="py-8 text-center text-outline">
                    Đang tải ma trận phân quyền...
                  </td>
                </tr>
              ) : (
                groupedRows.map(({ group, rows }) => {
                  const isCollapsed = Boolean(collapsedGroups[group]);
                  const dirtyInGroupCount = rows.reduce((count, row) => {
                    const orig = origByFeatureKey.get(row.featureKey);
                    return isMatrixRowDirty(row, orig) ? count + 1 : count;
                  }, 0);

                  return (
                    <Fragment key={group}>
                      <tr className="bg-surface-low/80 hover:bg-surface-low transition-colors">
                        <td colSpan={5} className="p-0">
                          <button
                            type="button"
                            aria-expanded={!isCollapsed}
                            onClick={() => toggleGroup(group)}
                            className="w-full flex items-center justify-between gap-3 py-2.5 px-4 text-left cursor-pointer focus:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary/40"
                          >
                            <div className="flex items-center gap-2.5">
                              <ChevronDown
                                className={`w-4 h-4 text-on-surface-variant transition-transform duration-150 ${
                                  isCollapsed ? '-rotate-90' : ''
                                }`}
                              />
                              <span className="font-semibold text-on-surface">{group}</span>
                              <span className="inline-flex items-center px-2 py-0.5 rounded-full bg-surface-container text-[11px] font-medium text-on-surface-variant">
                                {rows.length} chức năng
                              </span>
                              {dirtyInGroupCount > 0 && (
                                <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold">
                                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500" />
                                  {dirtyInGroupCount} thay đổi
                                </span>
                              )}
                            </div>
                          </button>
                        </td>
                      </tr>

                      {!isCollapsed &&
                        rows.map((row) => {
                          const orig = origByFeatureKey.get(row.featureKey);
                          const isRowDirty = isMatrixRowDirty(row, orig);
                          return (
                            <tr
                              key={row.featureKey}
                              className={`transition-colors duration-150 ${
                                isRowDirty
                                  ? 'bg-amber-50/40 hover:bg-amber-50/60'
                                  : 'hover:bg-surface-low/60'
                              }`}
                            >
                              <td className="py-2.5 px-4 text-outline/50 select-none">
                                <span className="inline-block w-3 border-l border-b border-border-hairline h-3 -mt-1.5 ml-1.5 rounded-bl-xs" />
                              </td>
                              <td className="py-2.5 px-4 font-medium text-on-surface">
                                {formatMatrixFeatureName(row.featureName)}
                              </td>
                              <td className="py-2 px-4">
                                <MatrixEditableCell
                                  value={row.adminAccess}
                                  savedValue={orig?.adminAccess ?? null}
                                  locked={row.isAdminLocked}
                                  disabled={isBusy}
                                  onChange={(val) =>
                                    onCellChange(row.featureKey, 'adminAccess', val)
                                  }
                                />
                              </td>
                              <td className="py-2 px-4">
                                <MatrixEditableCell
                                  value={row.warehouseManagerAccess}
                                  savedValue={orig?.warehouseManagerAccess ?? null}
                                  disabled={isBusy}
                                  onChange={(val) =>
                                    onCellChange(row.featureKey, 'warehouseManagerAccess', val)
                                  }
                                />
                              </td>
                              <td className="py-2 px-4">
                                <MatrixEditableCell
                                  value={row.pharmacistAccess}
                                  savedValue={orig?.pharmacistAccess ?? null}
                                  disabled={isBusy}
                                  onChange={(val) =>
                                    onCellChange(row.featureKey, 'pharmacistAccess', val)
                                  }
                                />
                              </td>
                            </tr>
                          );
                        })}
                    </Fragment>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
