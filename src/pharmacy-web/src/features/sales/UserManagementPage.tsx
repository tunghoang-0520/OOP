import { Link } from 'react-router-dom';
import { KeyRound, Lock, Plus, Search, ShieldCheck, Trash2, Unlock } from 'lucide-react';
import { translateRole } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { UserFormPanel } from './users/UserFormPanel';
import { UserModals } from './users/UserModals';
import { useUserManagement } from './users/useUserManagement';
import { formatDegreeDate, type UserDto } from './users/userTypes';

export function UserManagementPage() {
  const um = useUserManagement();

  const columns: DataTableColumn<UserDto>[] = [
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
      key: 'role',
      header: 'Vai trò',
      render: (u) => (
        <StatusBadge
          label={translateRole(u.role)}
          tone={u.role === 'Admin' ? 'primary' : u.role === 'WarehouseManager' ? 'mint' : 'safe'}
        />
      ),
    },
    {
      key: 'degree',
      header: 'Bằng cấp / Chứng chỉ',
      render: (u) => {
        if (!u.degree && !u.degreeNumber && !u.degreeIssuedBy && !u.degreeImageUrl) {
          return <span className="text-xs text-outline">—</span>;
        }
        return (
          <div className="flex items-center gap-2">
            {u.degreeImageUrl && (
              <button
                type="button"
                onClick={(e) => {
                  e.stopPropagation();
                  um.setPreviewImage({
                    url: u.degreeImageUrl!,
                    title: `${u.fullName}${u.degree ? ` — ${u.degree}` : ''}`,
                  });
                }}
                title="Xem ảnh bằng cấp / chứng chỉ"
                className="w-8 h-8 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
              >
                <img
                  src={u.degreeImageUrl}
                  alt={u.degree || 'Bằng cấp'}
                  className="w-full h-full object-cover"
                />
              </button>
            )}
            <div className="min-w-0">
              <div className="text-xs font-medium text-on-surface truncate">
                {u.degree || 'Đã có thông tin chứng chỉ'}
              </div>
              {(u.degreeNumber || u.degreeIssuedBy || u.degreeIssuedDate) && (
                <div className="text-[11px] text-outline truncate">
                  {[
                    u.degreeNumber ? `Số: ${u.degreeNumber}` : null,
                    u.degreeIssuedBy,
                    u.degreeIssuedDate ? formatDegreeDate(u.degreeIssuedDate) : null,
                  ]
                    .filter(Boolean)
                    .join(' · ')}
                </div>
              )}
            </div>
          </div>
        );
      },
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (u) => (
        <StatusBadge
          label={u.isActive ? 'Hoạt động' : 'Đã khóa'}
          tone={u.isActive ? 'safe' : 'danger'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (u) => (
        <div className="inline-flex items-center gap-1.5" onClick={(e) => e.stopPropagation()}>
          <button
            type="button"
            onClick={() => {
              um.setResetTarget(u);
              um.setNewResetPw('');
            }}
            title="Reset mật khẩu"
            className="p-1.5 rounded bg-surface-low hover:bg-surface-container text-primary cursor-pointer"
          >
            <KeyRound className="w-3.5 h-3.5" />
          </button>
          {um.currentUser?.userId !== u.id && (
            <>
              <button
                type="button"
                onClick={() => um.toggleLockMutation.mutate(u)}
                title={u.isActive ? 'Khóa tài khoản' : 'Mở khóa'}
                className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer"
              >
                {u.isActive ? (
                  <Lock className="w-3.5 h-3.5" />
                ) : (
                  <Unlock className="w-3.5 h-3.5 text-tertiary" />
                )}
              </button>
              <button
                type="button"
                onClick={() => um.setDeleteTarget(u)}
                title="Xóa tài khoản"
                className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer"
              >
                <Trash2 className="w-3.5 h-3.5" />
              </button>
            </>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Tài khoản</h2>
        </div>
        <div className="flex items-center gap-2.5">
          <button
            type="button"
            onClick={um.startNew}
            className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white hover:bg-primary/90 text-xs font-semibold shadow-sm transition-all duration-150 hover:-translate-y-0.5 active:scale-95 cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>Thêm mới</span>
          </button>
          <Link
            to="/permissions"
            className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary text-xs font-semibold text-primary transition-colors"
          >
            <ShieldCheck className="w-4 h-4" />
            <span>Đi tới Phân quyền</span>
          </Link>
        </div>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap gap-3">
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={um.keyword}
            onChange={(e) => um.setKeyword(e.target.value)}
            placeholder="Tìm mã NV, username, họ tên..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className={um.isCreating || um.selectedId !== null ? 'lg:col-span-8' : 'lg:col-span-12'}>
          <DataTable
            columns={columns}
            data={um.users.filter((u) => u.role !== 'Admin')}
            rowKey={(u) => u.id}
            loading={um.isLoading}
            onRowClick={um.selectUser}
            rowClassName={(u) => (um.selectedId === u.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        {(um.isCreating || um.selectedId !== null) && (
          <UserFormPanel
            selectedId={um.selectedId}
            error={um.error}
            username={um.username}
            onUsernameChange={um.setUsername}
            password={um.password}
            onPasswordChange={um.setPassword}
            showPassword={um.showPassword}
            onToggleShowPassword={() => um.setShowPassword((prev) => !prev)}
            fullName={um.fullName}
            onFullNameChange={um.setFullName}
            role={um.role}
            onRoleChange={um.setRole}
            phoneNumber={um.phoneNumber}
            onPhoneNumberChange={um.setPhoneNumber}
            email={um.email}
            onEmailChange={um.setEmail}
            degree={um.degree}
            onDegreeChange={um.setDegree}
            degreeNumber={um.degreeNumber}
            onDegreeNumberChange={um.setDegreeNumber}
            degreeIssuedDate={um.degreeIssuedDate}
            onDegreeIssuedDateChange={um.setDegreeIssuedDate}
            degreeIssuedBy={um.degreeIssuedBy}
            onDegreeIssuedByChange={um.setDegreeIssuedBy}
            degreeImageUrl={um.degreeImageUrl}
            onClearDegreeImage={() => um.setDegreeImageUrl(null)}
            onPreviewDegreeImage={um.setPreviewImage}
            degreeFileInputRef={um.degreeFileInputRef}
            onDegreeFileChange={um.handleDegreeFileChange}
            isUploadingDegree={um.uploadDegreeImageMutation.isPending}
            isSaving={um.saveMutation.isPending}
            onClose={um.closePanel}
            onSave={() => {
              um.setError(null);
              um.saveMutation.mutate();
            }}
          />
        )}
      </div>

      <UserModals
        resetTarget={um.resetTarget}
        newResetPw={um.newResetPw}
        onNewResetPwChange={um.setNewResetPw}
        onCloseReset={() => um.setResetTarget(null)}
        onConfirmReset={() => um.resetPwMutation.mutate()}
        deleteTarget={um.deleteTarget}
        isDeleting={um.deleteMutation.isPending}
        onCloseDelete={() => um.setDeleteTarget(null)}
        onConfirmDelete={(u) => um.deleteMutation.mutate(u)}
        previewImage={um.previewImage}
        onClosePreview={() => um.setPreviewImage(null)}
      />
    </div>
  );
}
