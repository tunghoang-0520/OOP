import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Award, Eye, EyeOff, Image as ImageIcon, KeyRound, Lock, Plus, Search, ShieldCheck, Trash2, Unlock, Upload, User, X } from 'lucide-react';
import { toast } from 'sonner';
import { apiDelete, apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../lib/apiClient';
import { translateRole, type UserRole } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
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
  degree: string | null;
  degreeNumber: string | null;
  degreeIssuedBy: string | null;
  degreeIssuedDate: string | null;
  degreeImageUrl: string | null;
  isActive: boolean;
}

function toDateInputValue(isoOrDate: string | null | undefined): string {
  if (!isoOrDate) return '';
  return isoOrDate.slice(0, 10);
}

function formatDegreeDate(isoOrDate: string | null | undefined): string {
  if (!isoOrDate) return '';
  const datePart = isoOrDate.slice(0, 10);
  const parts = datePart.split('-');
  if (parts.length !== 3) return datePart;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}

export function UserManagementPage() {
  const { user: currentUser } = useAuth();
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [isCreating, setIsCreating] = useState(false);
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [role, setRole] = useState<UserRole>('Pharmacist');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [degree, setDegree] = useState('');
  const [degreeNumber, setDegreeNumber] = useState('');
  const [degreeIssuedBy, setDegreeIssuedBy] = useState('');
  const [degreeIssuedDate, setDegreeIssuedDate] = useState('');
  const [degreeImageUrl, setDegreeImageUrl] = useState<string | null>(null);
  const [previewImage, setPreviewImage] = useState<{ url: string; title: string } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const degreeFileInputRef = useRef<HTMLInputElement>(null);

  const [resetTarget, setResetTarget] = useState<UserDto | null>(null);
  const [newResetPw, setNewResetPw] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<UserDto | null>(null);

  const { data: users = [], isLoading } = useQuery({
    queryKey: ['users', keyword],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      return apiGet<UserDto[]>(`/api/users?${p.toString()}`);
    },
  });

  const closePanel = () => {
    setIsCreating(false);
    setSelectedId(null);
    setError(null);
  };

  const startNew = () => {
    setIsCreating(true);
    setSelectedId(null);
    setUsername('');
    setPassword('');
    setShowPassword(false);
    setRole('Pharmacist');
    setFullName('');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setDegree('');
    setDegreeNumber('');
    setDegreeIssuedBy('');
    setDegreeIssuedDate('');
    setDegreeImageUrl(null);
    setError(null);
  };

  const selectUser = (u: UserDto) => {
    setIsCreating(false);
    setSelectedId(u.id);
    setUsername(u.username);
    setPassword('');
    setShowPassword(false);
    setRole(u.role);
    setFullName(u.fullName);
    setPhoneNumber(u.phoneNumber || '');
    setEmail(u.email || '');
    setAddress(u.address || '');
    setDegree(u.degree || '');
    setDegreeNumber(u.degreeNumber || '');
    setDegreeIssuedBy(u.degreeIssuedBy || '');
    setDegreeIssuedDate(toDateInputValue(u.degreeIssuedDate));
    setDegreeImageUrl(u.degreeImageUrl || null);
    setError(null);
  };

  const uploadDegreeImageMutation = useMutation({
    mutationFn: (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<{ imageUrl: string }>('/api/users/degree-image', formData);
    },
    onSuccess: (res) => {
      setDegreeImageUrl(res.imageUrl);
      toast.success('Đã tải ảnh bằng cấp / chứng chỉ lên.');
    },
    onError: (e) => {
      const msg = e instanceof ApiError || errMsg(e) ? (e as Error).message : 'Không thể tải ảnh lên.';
      setError(msg);
      toast.error(msg);
    },
  });

  const handleDegreeFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;
    if (!file.type.startsWith('image/')) {
      toast.error('Vui lòng chọn tệp hình ảnh (PNG, JPG, JPEG, WEBP).');
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      toast.error('Kích thước ảnh không được vượt quá 5 MB.');
      return;
    }
    setError(null);
    uploadDegreeImageMutation.mutate(file);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!fullName.trim()) throw new Error('Họ tên không được để trống.');
      const payloadDegree = {
        degree: degree.trim() || null,
        degreeNumber: degreeNumber.trim() || null,
        degreeIssuedBy: degreeIssuedBy.trim() || null,
        degreeIssuedDate: degreeIssuedDate || null,
        degreeImageUrl: degreeImageUrl || null,
      };
      if (selectedId) {
        await apiPut(`/api/users/${selectedId}`, {
          fullName: fullName.trim(),
          role: role !== 'Admin' ? role : undefined,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
          ...payloadDegree,
        });
      } else {
        if (!username.trim() || password.length < 6) {
          throw new Error('Username và Mật khẩu (≥ 6 ký tự) là bắt buộc.');
        }
        await apiPost('/api/users', {
          username: username.trim(),
          password,
          fullName: fullName.trim(),
          role,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
          ...payloadDegree,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật tài khoản thành công.' : 'Tạo tài khoản mới thành công.');
      qc.invalidateQueries({ queryKey: ['users'] });
      if (!selectedId) closePanel();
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

  const deleteMutation = useMutation({
    mutationFn: (u: UserDto) => apiDelete(`/api/users/${u.id}`),
    onSuccess: (_data, u) => {
      toast.success(`Đã xóa tài khoản ${u.username}.`);
      qc.invalidateQueries({ queryKey: ['users'] });
      if (selectedId === u.id) {
        setSelectedId(null);
      }
      setDeleteTarget(null);
    },
    onError: (e) => {
      setDeleteTarget(null);
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể xóa tài khoản.');
    },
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
                  setPreviewImage({
                    url: u.degreeImageUrl!,
                    title: `${u.fullName}${u.degree ? ` — ${u.degree}` : ''}`,
                  });
                }}
                title="Xem ảnh bằng cấp / chứng chỉ"
                className="w-8 h-8 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
              >
                <img src={u.degreeImageUrl} alt={u.degree || 'Bằng cấp'} className="w-full h-full object-cover" />
              </button>
            )}
            <div className="min-w-0">
              <div className="text-xs font-medium text-on-surface truncate">{u.degree || 'Đã có thông tin chứng chỉ'}</div>
              {(u.degreeNumber || u.degreeIssuedBy || u.degreeIssuedDate) && (
                <div className="text-[11px] text-outline truncate">
                  {[u.degreeNumber ? `Số: ${u.degreeNumber}` : null, u.degreeIssuedBy, u.degreeIssuedDate ? formatDegreeDate(u.degreeIssuedDate) : null]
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
            <>
              <button
                type="button"
                onClick={() => toggleLockMutation.mutate(u)}
                title={u.isActive ? 'Khóa tài khoản' : 'Mở khóa'}
                className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer"
              >
                {u.isActive ? <Lock className="w-3.5 h-3.5" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
              </button>
              <button
                type="button"
                onClick={() => setDeleteTarget(u)}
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
            onClick={startNew}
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
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã NV, username, họ tên..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className={isCreating || selectedId !== null ? 'lg:col-span-8' : 'lg:col-span-12'}>
          <DataTable
            columns={columns}
            data={users.filter((u) => u.role !== 'Admin')}
            rowKey={(u) => u.id}
            loading={isLoading}
            onRowClick={selectUser}
            rowClassName={(u) => (selectedId === u.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        {(isCreating || selectedId !== null) && (
        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3 animate-fade-slide-in">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa tài khoản #${selectedId}` : 'Tạo tài khoản mới'}</h3>
            <button
              type="button"
              onClick={closePanel}
              title="Đóng"
              className="p-1 rounded-md text-outline hover:text-on-surface hover:bg-surface-container transition-colors cursor-pointer"
            >
              <X className="w-4 h-4" />
            </button>
          </div>

          <FormErrorBanner message={error} />

          <div className="rounded-lg border border-border-hairline bg-surface-low/40 p-3 space-y-2.5">
            <div className="flex items-center gap-1.5 text-xs font-semibold text-on-surface">
              <User className="w-3.5 h-3.5 text-primary" />
              <span>Thông tin cá nhân</span>
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Username *</label>
              <input type="text" disabled={Boolean(selectedId)} value={username} onChange={(e) => setUsername(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low" />
            </div>

            {!selectedId && (
              <div>
                <label className="block text-[11px] font-semibold mb-1">Mật khẩu khởi tạo (≥ 6 ký tự) *</label>
                <div className="relative">
                  <input
                    type={showPassword ? 'text' : 'password'}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="w-full h-9 pl-2.5 pr-9 rounded border border-input-border bg-surface-lowest text-xs"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    title={showPassword ? 'Ẩn mật khẩu' : 'Xem mật khẩu'}
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface cursor-pointer"
                  >
                    {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                </div>
              </div>
            )}

            <div>
              <label className="block text-[11px] font-semibold mb-1">Họ tên *</label>
              <input type="text" value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs" />
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Vai trò *</label>
              <select
                value={role}
                disabled={role === 'Admin'}
                onChange={(e) => setRole(e.target.value as UserRole)}
                className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs disabled:bg-surface-low"
              >
                {role === 'Admin' && <option value="Admin">Admin</option>}
                <option value="Pharmacist">Dược sĩ bán hàng</option>
                <option value="WarehouseManager">Thủ kho GPP</option>
              </select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Số điện thoại</label>
                <input type="text" value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs" />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Email</label>
                <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs" />
              </div>
            </div>
          </div>

          <div className="rounded-lg border border-border-hairline bg-surface-low/40 p-3 space-y-2.5">
            <div className="flex items-center gap-1.5 text-xs font-semibold text-on-surface">
              <Award className="w-3.5 h-3.5 text-primary" />
              <span>Bằng cấp / Chứng chỉ chuyên môn</span>
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Tên bằng cấp / Chứng chỉ</label>
              <input
                type="text"
                list="degree-suggestions"
                value={degree}
                onChange={(e) => setDegree(e.target.value)}
                placeholder="VD: Dược sĩ Đại học, Chứng chỉ hành nghề Dược..."
                className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
              />
              <datalist id="degree-suggestions">
                <option value="Dược sĩ Đại học" />
                <option value="Dược sĩ Cao đẳng" />
                <option value="Dược sĩ Trung cấp" />
                <option value="Thạc sĩ Dược" />
                <option value="Chứng chỉ hành nghề Dược" />
                <option value="Cử nhân Kinh tế / Kế toán" />
              </datalist>
            </div>

            <div className="grid grid-cols-2 gap-2.5">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Số hiệu / Số chứng chỉ</label>
                <input
                  type="text"
                  value={degreeNumber}
                  onChange={(e) => setDegreeNumber(e.target.value)}
                  placeholder="VD: CCHN-012345"
                  className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Ngày cấp</label>
                <DateInputVi
                  value={degreeIssuedDate}
                  onChange={(v) => setDegreeIssuedDate(v)}
                  className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
                />
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Nơi cấp</label>
              <input
                type="text"
                value={degreeIssuedBy}
                onChange={(e) => setDegreeIssuedBy(e.target.value)}
                placeholder="VD: Sở Y tế Hà Nội"
                className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
              />
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1">Ảnh bằng cấp / Chứng chỉ</label>
              <input
                ref={degreeFileInputRef}
                type="file"
                accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
                onChange={handleDegreeFileChange}
                className="hidden"
              />
              {degreeImageUrl ? (
                <div className="flex items-center gap-3 p-2 rounded-md border border-border-hairline bg-surface-lowest">
                  <button
                    type="button"
                    onClick={() => setPreviewImage({ url: degreeImageUrl, title: degree || 'Ảnh bằng cấp / chứng chỉ' })}
                    className="w-14 h-14 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
                    title="Nhấn để phóng to"
                  >
                    <img src={degreeImageUrl} alt="Ảnh bằng cấp" className="w-full h-full object-cover" />
                  </button>
                  <div className="flex-1 min-w-0 space-y-1.5">
                    <div className="text-[11px] text-on-surface-variant truncate">Đã đính kèm ảnh chứng chỉ</div>
                    <div className="flex flex-wrap items-center gap-1.5">
                      <button
                        type="button"
                        disabled={uploadDegreeImageMutation.isPending}
                        onClick={() => degreeFileInputRef.current?.click()}
                        className="inline-flex items-center gap-1 h-7 px-2 rounded border border-input-border bg-surface-low hover:border-primary text-[11px] font-semibold cursor-pointer"
                      >
                        <Upload className="w-3 h-3 text-primary" />
                        <span>{uploadDegreeImageMutation.isPending ? 'Đang tải...' : 'Đổi ảnh'}</span>
                      </button>
                      <button
                        type="button"
                        onClick={() => setDegreeImageUrl(null)}
                        className="inline-flex items-center gap-1 h-7 px-2 rounded text-[11px] font-medium text-error hover:bg-rose-50 cursor-pointer"
                      >
                        <Trash2 className="w-3 h-3" />
                        <span>Xóa</span>
                      </button>
                    </div>
                  </div>
                </div>
              ) : (
                <button
                  type="button"
                  disabled={uploadDegreeImageMutation.isPending}
                  onClick={() => degreeFileInputRef.current?.click()}
                  className="w-full h-16 rounded-md border border-dashed border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 flex flex-col items-center justify-center gap-1 text-xs text-on-surface-variant cursor-pointer transition-colors"
                >
                  <div className="inline-flex items-center gap-1.5 font-semibold text-primary">
                    <ImageIcon className="w-3.5 h-3.5" />
                    <span>{uploadDegreeImageMutation.isPending ? 'Đang tải ảnh lên...' : 'Tải ảnh bằng cấp / chứng chỉ lên'}</span>
                  </div>
                  <span className="text-[10px] text-outline">PNG, JPG, JPEG hoặc WEBP (tối đa 5 MB)</span>
                </button>
              )}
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
        )}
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

      <Modal
        open={Boolean(deleteTarget)}
        onClose={() => setDeleteTarget(null)}
        title={`Xóa tài khoản: ${deleteTarget?.username}`}
        maxWidthClass="max-w-sm"
      >
        <div className="space-y-3">
          <p className="text-xs text-on-surface-variant">
            Bạn có chắc chắn muốn xóa tài khoản <span className="font-semibold text-on-surface">{deleteTarget?.fullName}</span> (@{deleteTarget?.username})? Hành động này không thể hoàn tác.
          </p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setDeleteTarget(null)}
              className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={deleteMutation.isPending}
              onClick={() => deleteTarget && deleteMutation.mutate(deleteTarget)}
              className="h-8 px-4 rounded bg-error text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
            >
              {deleteMutation.isPending ? 'Đang xóa...' : 'Xác nhận Xóa'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        open={Boolean(previewImage)}
        onClose={() => setPreviewImage(null)}
        title={previewImage?.title || 'Ảnh bằng cấp / chứng chỉ'}
        maxWidthClass="max-w-2xl"
      >
        {previewImage && (
          <div className="flex flex-col items-center gap-3">
            <div className="w-full max-h-[70vh] overflow-auto rounded-lg border border-border-hairline bg-surface-low flex items-center justify-center p-2">
              <img src={previewImage.url} alt={previewImage.title} className="max-w-full max-h-[65vh] object-contain rounded" />
            </div>
            <div className="w-full flex justify-end">
              <button
                type="button"
                onClick={() => setPreviewImage(null)}
                className="h-8 px-4 rounded border border-input-border text-xs font-medium cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}

function errMsg(e: unknown): e is Error {
  return e instanceof Error;
}
