import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiDelete, apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../../lib/apiClient';
import type { UserRole } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import { toDateInputValue, type UserDto } from './userTypes';

export function useUserManagement() {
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
      const msg =
        e instanceof ApiError || e instanceof Error ? e.message : 'Không thể tải ảnh lên.';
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
    onError: (e) =>
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu tài khoản.'),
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
    onError: (e) =>
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi đặt lại mật khẩu.'),
  });

  const deleteMutation = useMutation({
    mutationFn: (u: UserDto) => apiDelete(`/api/users/${u.id}`),
    onSuccess: (_data, u) => {
      toast.success(`Đã xóa tài khoản ${u.username}.`);
      qc.invalidateQueries({ queryKey: ['users'] });
      if (selectedId === u.id) setSelectedId(null);
      setDeleteTarget(null);
    },
    onError: (e) => {
      setDeleteTarget(null);
      toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể xóa tài khoản.');
    },
  });

  return {
    currentUser,
    keyword,
    setKeyword,
    selectedId,
    isCreating,
    username,
    setUsername,
    password,
    setPassword,
    showPassword,
    setShowPassword,
    role,
    setRole,
    fullName,
    setFullName,
    phoneNumber,
    setPhoneNumber,
    email,
    setEmail,
    degree,
    setDegree,
    degreeNumber,
    setDegreeNumber,
    degreeIssuedBy,
    setDegreeIssuedBy,
    degreeIssuedDate,
    setDegreeIssuedDate,
    degreeImageUrl,
    setDegreeImageUrl,
    previewImage,
    setPreviewImage,
    error,
    setError,
    degreeFileInputRef,
    resetTarget,
    setResetTarget,
    newResetPw,
    setNewResetPw,
    deleteTarget,
    setDeleteTarget,
    users,
    isLoading,
    uploadDegreeImageMutation,
    saveMutation,
    toggleLockMutation,
    resetPwMutation,
    deleteMutation,
    closePanel,
    startNew,
    selectUser,
    handleDegreeFileChange,
  };
}
