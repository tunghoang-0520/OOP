import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { KeyRound, Lock, Plus, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { translateRole, type UserRole } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface UserDto {
  id: number;
  userCode: string;
  username: string;
  fullName: string;
  role: UserRole;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  isActive: boolean;
}

export function UserManagementPage() {
  const { user: currentUser } = useAuth();
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [userCode, setUserCode] = useState('');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [fullName, setFullName] = useState('');
  const [role, setRole] = useState<UserRole>('Pharmacist');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [error, setError] = useState<string | null>(null);

  const [resetTarget, setResetTarget] = useState<UserDto | null>(null);
  const [newResetPw, setNewResetPw] = useState('');

  const { data: users = [], isLoading } = useQuery({
    queryKey: ['users', keyword, roleFilter],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (roleFilter) p.set('role', roleFilter);
      return apiGet<UserDto[]>(`/api/users?${p.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setUserCode('');
    setUsername('');
    setPassword('');
    setFullName('');
    setRole('Pharmacist');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setError(null);
  };

  const selectUser = (u: UserDto) => {
    setSelectedId(u.id);
    setUserCode(u.userCode);
    setUsername(u.username);
    setPassword('');
    setFullName(u.fullName);
    setRole(u.role);
    setPhoneNumber(u.phoneNumber || '');
    setEmail(u.email || '');
    setAddress(u.address || '');
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!fullName.trim()) throw new Error('Họ tên không được để trống.');
      if (selectedId) {
        await apiPut(`/api/users/${selectedId}`, {
          fullName: fullName.trim(),
          role,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
        });
      } else {
        if (!userCode.trim() || !username.trim() || password.length < 6) {
          throw new Error('Mã NV, Tên đăng nhập và Mật khẩu (≥ 6 ký tự) là bắt buộc.');
        }
        await apiPost('/api/users', {
          userCode: userCode.trim(),
          username: username.trim(),
          password,
          fullName: fullName.trim(),
          role,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật tài khoản thành công.' : 'Tạo tài khoản mới thành công.');
      qc.invalidateQueries({ queryKey: ['users'] });
      if (!selectedId) startNew();
    },
    onError: (e) => setError(e instanceof ApiError || errMsg(e) ? (e as Error).message : 'Lỗi lưu tài khoản.'),
  });

  const toggleLockMutation = useMutation({
    mutationFn: (u: UserDto) => apiPost(`/api/users/${u.id}/${u.isActive ? 'lock' : 'unlock'}`),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái tài khoản.');
      qc.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể khóa/mở tài khoản.'),
  });

  const resetPwMutation = useMutation({
    mutationFn: () => {
      if (!resetTarget) throw new Error('Không có tài khoản.');
      if (newResetPw.length < 6) throw new Error('Mật khẩu mới phải ≥ 6 ký tự.');
      return apiPost(`/api/users/${resetTarget.id}/reset-password`, { newPassword: newResetPw });
    },
    onSuccess: () => {
      toast.success(`Đã đặt lại mật khẩu cho ${resetTarget?.username}.`);
      setResetTarget(null);
      setNewResetPw('');
    },
    onError: (e) => toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi đặt lại mật khẩu.'),
  });

  const columns: DataTableColumn<UserDto>[] = [
    { key: 'code', header: 'Mã NV', render: (u) => <span className="font-mono-data font-bold text-primary">{u.userCode}</span> },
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
      key: 'status',
      header: 'Trạng thái',
      render: (u) => <StatusBadge label={u.isActive ? 'Hoạt động' : 'Đã khóa'} tone={u.isActive ? 'safe' : 'danger'} />,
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
              setResetTarget(u);
              setNewResetPw('');
            }}
            title="Reset mật khẩu"
            className="p-1.5 rounded bg-surface-low hover:bg-surface-container text-primary cursor-pointer"
          >
            <KeyRound className="w-3.5 h-3.5" />
          </button>
          {currentUser?.userId !== u.id && (
            <button
              type="button"
              onClick={() => toggleLockMutation.mutate(u)}
              title={u.isActive ? 'Khóa tài khoản' : 'Mở khóa'}
              className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer"
            >
              {u.isActive ? <Lock className="w-3.5 h-3.5" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
            </button>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Tài khoản &amp; Phân quyền RBAC</h2>
        <p className="text-xs text-outline">Quản trị người dùng 3 vai trò (Admin, WarehouseManager, Pharmacist) với băm PBKDF2-SHA256 (BFD 1.1)</p>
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
          <option value="">Tất cả vai trò</option>
          <option value="Admin">Admin</option>
          <option value="WarehouseManager">WarehouseManager</option>
          <option value="Pharmacist">Pharmacist</option>
        </select>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={users}
            rowKey={(u) => u.id}
            loading={isLoading}
            onRowClick={selectUser}
            rowClassName={(u) => (selectedId === u.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa tài khoản #${selectedId}` : 'Tạo tài khoản mới'}</h3>
            <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
              <Plus className="w-3.5 h-3.5" /> Mới
            </button>
          </div>

          <FormErrorBanner message={error} />

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã NV *</label>
              <input type="text" disabled={Boolean(selectedId)} value={userCode} onChange={(e) => setUserCode(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Username *</label>
              <input type="text" disabled={Boolean(selectedId)} value={username} onChange={(e) => setUsername(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
          </div>

          {!selectedId && (
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mật khẩu khởi tạo (≥ 6 ký tự) *</label>
              <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold mb-1">Họ tên *</label>
            <input type="text" value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Vai trò RBAC *</label>
            <select value={role} onChange={(e) => setRole(e.target.value as UserRole)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest">
              <option value="Admin">Quản trị viên (Admin)</option>
              <option value="WarehouseManager">Thủ kho (WarehouseManager)</option>
              <option value="Pharmacist">Dược sĩ bán hàng (Pharmacist)</option>
            </select>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số điện thoại</label>
              <input type="text" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Email</label>
              <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
          </div>

          <button
            type="button"
            disabled={saveMutation.isPending}
            onClick={() => {
              setError(null);
              saveMutation.mutate();
            }}
            className="w-full h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
          >
            {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Cập nhật tài khoản' : 'Tạo tài khoản'}
          </button>
        </div>
      </div>

      <Modal open={Boolean(resetTarget)} onClose={() => setResetTarget(null)} title={`Reset mật khẩu: ${resetTarget?.username}`} maxWidthClass="max-w-sm">
        <div className="space-y-3">
          <input
            type="password"
            value={newResetPw}
            onChange={(e) => setNewResetPw(e.target.value)}
            placeholder="Nhập mật khẩu mới (≥ 6 ký tự)..."
            className="w-full h-9 px-3 rounded border border-input-border text-xs"
          />
          <div className="flex justify-end gap-2">
            <button type="button" onClick={() => setResetTarget(null)} className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer">
              Hủy
            </button>
            <button type="button" onClick={() => resetPwMutation.mutate()} className="h-8 px-4 rounded bg-primary text-white text-xs font-semibold cursor-pointer">
              Xác nhận Reset
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}

function errMsg(e: unknown): e is Error {
  return e instanceof Error;
}
