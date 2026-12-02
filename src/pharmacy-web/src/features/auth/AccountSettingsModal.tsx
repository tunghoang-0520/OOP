import React, { useEffect, useRef, useState } from 'react';
import { Camera, KeyRound, LogOut, Trash2, User as UserIcon } from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../../context/AuthContext';
import { ApiError } from '../../lib/apiClient';
import { translateRole } from '../../lib/formatters';
import { cn } from '../../lib/cn';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { ForgotPasswordModal } from './ForgotPasswordModal';

export type AccountSettingsTab = 'profile' | 'password';

interface AccountSettingsModalProps {
  open: boolean;
  initialTab: AccountSettingsTab;
  onClose: () => void;
  onLogout?: () => Promise<void> | void;
}

export function AccountSettingsModal({ open, initialTab, onClose, onLogout }: AccountSettingsModalProps) {
  const { user, profile, avatarUrl, getOwnProfile, updateOwnProfile, updateAvatar, changeOwnPassword } = useAuth();
  const [activeTab, setActiveTab] = useState<AccountSettingsTab>(initialTab);
  const fileInputRef = useRef<HTMLInputElement>(null);

  // Profile tab state
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [profileLoading, setProfileLoading] = useState(false);
  const [profileSaving, setProfileSaving] = useState(false);
  const [profileError, setProfileError] = useState<string | null>(null);

  // Password tab state
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [pwSaving, setPwSaving] = useState(false);
  const [pwError, setPwError] = useState<string | null>(null);
  const [forgotOpen, setForgotOpen] = useState(false);

  useEffect(() => {
    if (!open) return;
    setActiveTab(initialTab);
    setProfileError(null);
    setPwError(null);
    setCurrentPassword('');
    setNewPassword('');
    setConfirmPassword('');

    const hasCachedProfile = Boolean(profile && user && profile.userId === user.userId);
    if (hasCachedProfile && profile) {
      setFullName(profile.fullName ?? '');
      setPhoneNumber(profile.phoneNumber ?? '');
      setEmail(profile.email ?? '');
      setAddress(profile.address ?? '');
    }

    let cancelled = false;
    setProfileLoading(!hasCachedProfile);
    getOwnProfile()
      .then((loaded) => {
        if (cancelled) return;
        setFullName(loaded.fullName ?? '');
        setPhoneNumber(loaded.phoneNumber ?? '');
        setEmail(loaded.email ?? '');
        setAddress(loaded.address ?? '');
      })
      .catch((err) => {
        if (cancelled) return;
        setProfileError(err instanceof ApiError ? err.message : 'Không thể tải thông tin tài khoản.');
      })
      .finally(() => {
        if (!cancelled) setProfileLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [open, initialTab, getOwnProfile]);

  const handleSaveProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    setProfileError(null);

    if (!fullName.trim()) {
      setProfileError('Vui lòng nhập họ và tên.');
      return;
    }

    setProfileSaving(true);
    try {
      await updateOwnProfile({
        fullName: fullName.trim(),
        phoneNumber: phoneNumber.trim() || null,
        email: email.trim() || null,
        address: address.trim() || null,
      });
      toast.success('Đã cập nhật thông tin tài khoản.');
      onClose();
    } catch (err) {
      setProfileError(err instanceof ApiError ? err.message : 'Không thể cập nhật thông tin tài khoản.');
    } finally {
      setProfileSaving(false);
    }
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    setPwError(null);

    if (!currentPassword) {
      setPwError('Vui lòng nhập mật khẩu hiện tại.');
      return;
    }
    if (newPassword.length < 6) {
      setPwError('Mật khẩu mới phải có ít nhất 6 ký tự.');
      return;
    }
    if (newPassword !== confirmPassword) {
      setPwError('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    setPwSaving(true);
    try {
      await changeOwnPassword(currentPassword, newPassword);
      toast.success('Đổi mật khẩu cá nhân thành công.');
      onClose();
    } catch (err) {
      setPwError(err instanceof ApiError ? err.message : 'Không thể đổi mật khẩu.');
    } finally {
      setPwSaving(false);
    }
  };

  const handleAvatarChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (!file.type.startsWith('image/')) {
      toast.error('Vui lòng chọn tệp hình ảnh hợp lệ.');
      return;
    }
    if (file.size > 2 * 1024 * 1024) {
      toast.error('Ảnh đại diện phải nhỏ hơn 2MB.');
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        updateAvatar(reader.result);
        toast.success('Đã cập nhật ảnh đại diện.');
      }
    };
    reader.readAsDataURL(file);
    e.target.value = '';
  };

  return (
    <>
    <Modal
      open={open}
      onClose={onClose}
      title="Tài khoản cá nhân"
      maxWidthClass="max-w-lg"
    >
      {/* Tabs */}
      <div className="flex gap-1 p-1 rounded-lg bg-surface-low border border-border-hairline mb-4">
        <button
          type="button"
          onClick={() => {
            setActiveTab('profile');
            setProfileError(null);
          }}
          className={cn(
            'flex-1 flex items-center justify-center gap-1.5 h-8 rounded-md text-xs font-semibold transition-all cursor-pointer',
            activeTab === 'profile'
              ? 'bg-surface-lowest text-primary shadow-xs'
              : 'text-on-surface-variant hover:text-on-surface'
          )}
        >
          <UserIcon className="w-3.5 h-3.5" />
          <span>Thông tin cá nhân</span>
        </button>
        <button
          type="button"
          onClick={() => {
            setActiveTab('password');
            setPwError(null);
          }}
          className={cn(
            'flex-1 flex items-center justify-center gap-1.5 h-8 rounded-md text-xs font-semibold transition-all cursor-pointer',
            activeTab === 'password'
              ? 'bg-surface-lowest text-primary shadow-xs'
              : 'text-on-surface-variant hover:text-on-surface'
          )}
        >
          <KeyRound className="w-3.5 h-3.5" />
          <span>Đổi mật khẩu</span>
        </button>
      </div>

      {activeTab === 'profile' ? (
        <form onSubmit={handleSaveProfile} className="space-y-4">
          <FormErrorBanner message={profileError} />

          <div className="flex items-center gap-4 p-3 rounded-lg bg-surface-low/60 border border-border-hairline">
            <div className="w-14 h-14 rounded-full bg-surface-low border-2 border-primary/25 flex items-center justify-center text-base font-bold text-primary overflow-hidden shrink-0">
              {avatarUrl ? (
                <img src={avatarUrl} alt={user?.fullName ?? 'Avatar'} className="w-full h-full object-cover" />
              ) : (
                (user?.fullName ?? 'U')
                  .split(' ')
                  .filter(Boolean)
                  .slice(-2)
                  .map((p) => p[0]?.toUpperCase())
                  .join('') || 'U'
              )}
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <input
                ref={fileInputRef}
                type="file"
                accept="image/*"
                onChange={handleAvatarChange}
                className="hidden"
              />
              <button
                type="button"
                onClick={() => fileInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low cursor-pointer"
              >
                <Camera className="w-3.5 h-3.5 text-primary" />
                <span>Đổi ảnh đại diện</span>
              </button>
              {avatarUrl && (
                <button
                  type="button"
                  onClick={() => {
                    updateAvatar(null);
                    toast.success('Đã xóa ảnh đại diện.');
                  }}
                  className="inline-flex items-center gap-1 h-8 px-2.5 rounded-md text-xs font-medium text-error hover:bg-rose-50 cursor-pointer"
                >
                  <Trash2 className="w-3.5 h-3.5" />
                  <span>Xóa ảnh</span>
                </button>
              )}
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 p-3 rounded-lg bg-surface-low/60 border border-border-hairline text-xs">
            <div>
              <div className="text-[10px] font-semibold uppercase text-outline">Tên đăng nhập</div>
              <div className="font-mono-data font-semibold text-on-surface mt-0.5">{user?.username ?? '—'}</div>
            </div>
            <div>
              <div className="text-[10px] font-semibold uppercase text-outline">Vai trò</div>
              <div className="font-semibold text-primary mt-0.5">{translateRole(user?.role)}</div>
            </div>
          </div>

          {profileLoading ? (
            <div className="py-6 text-center text-xs text-outline">Đang tải thông tin tài khoản...</div>
          ) : (
            <>
              <div>
                <label className="block text-xs font-semibold text-on-surface-variant mb-1">
                  Họ và tên <span className="text-error">*</span>
                </label>
                <input
                  type="text"
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
                />
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-on-surface-variant mb-1">Số điện thoại</label>
                  <input
                    type="text"
                    value={phoneNumber}
                    onChange={(e) => setPhoneNumber(e.target.value)}
                    placeholder="VD: 0901234567"
                    className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-on-surface-variant mb-1">Email</label>
                  <input
                    type="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    placeholder="VD: email@nhathuoc.vn"
                    className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-on-surface-variant mb-1">Địa chỉ</label>
                <input
                  type="text"
                  value={address}
                  onChange={(e) => setAddress(e.target.value)}
                  placeholder="Nhập địa chỉ liên hệ..."
                  className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
                />
              </div>
            </>
          )}

          <div className="flex items-center justify-between gap-2 pt-2">
            {onLogout ? (
              <button
                type="button"
                onClick={() => {
                  onClose();
                  void onLogout();
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-rose-200 text-xs font-semibold text-error hover:bg-rose-50 cursor-pointer"
              >
                <LogOut className="w-3.5 h-3.5" />
                <span>Đăng xuất</span>
              </button>
            ) : (
              <span />
            )}
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold text-on-surface-variant hover:bg-surface-low cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="submit"
                disabled={profileLoading || profileSaving}
                className="h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {profileSaving ? 'Đang lưu...' : 'Lưu thông tin'}
              </button>
            </div>
          </div>
        </form>
      ) : (
        <form onSubmit={handleChangePassword} className="space-y-4">
          <FormErrorBanner message={pwError} />

          <div>
            <div className="flex items-center justify-between mb-1">
              <label className="block text-xs font-semibold text-on-surface-variant">Mật khẩu hiện tại</label>
              <button
                type="button"
                onClick={() => setForgotOpen(true)}
                className="text-xs font-semibold text-primary hover:underline cursor-pointer"
              >
                Quên mật khẩu?
              </button>
            </div>
            <input
              type="password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1">Mật khẩu mới (≥ 6 ký tự)</label>
            <input
              type="password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1">Nhập lại mật khẩu mới</label>
            <input
              type="password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              className="w-full h-9 px-3 rounded-md border border-input-border text-sm outline-none focus:border-primary"
            />
          </div>

          <div className="flex items-center justify-between gap-2 pt-2">
            {onLogout ? (
              <button
                type="button"
                onClick={() => {
                  onClose();
                  void onLogout();
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-rose-200 text-xs font-semibold text-error hover:bg-rose-50 cursor-pointer"
              >
                <LogOut className="w-3.5 h-3.5" />
                <span>Đăng xuất</span>
              </button>
            ) : (
              <span />
            )}
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold text-on-surface-variant hover:bg-surface-low cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="submit"
                disabled={pwSaving}
                className="h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {pwSaving ? 'Đang lưu...' : 'Cập nhật mật khẩu'}
              </button>
            </div>
          </div>
        </form>
      )}
    </Modal>

    <ForgotPasswordModal
      open={forgotOpen}
      initialUsername={user?.username ?? ''}
      onClose={() => setForgotOpen(false)}
    />
    </>
  );
}
