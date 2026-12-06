import type { ChangeEvent, RefObject } from 'react';
import {
  Award,
  Eye,
  EyeOff,
  Image as ImageIcon,
  Trash2,
  Upload,
  User,
  X,
} from 'lucide-react';
import type { UserRole } from '../../../lib/formatters';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';

interface UserFormPanelProps {
  selectedId: number | null;
  error: string | null;
  username: string;
  onUsernameChange: (v: string) => void;
  password: string;
  onPasswordChange: (v: string) => void;
  showPassword: boolean;
  onToggleShowPassword: () => void;
  fullName: string;
  onFullNameChange: (v: string) => void;
  role: UserRole;
  onRoleChange: (v: UserRole) => void;
  phoneNumber: string;
  onPhoneNumberChange: (v: string) => void;
  email: string;
  onEmailChange: (v: string) => void;
  degree: string;
  onDegreeChange: (v: string) => void;
  degreeNumber: string;
  onDegreeNumberChange: (v: string) => void;
  degreeIssuedDate: string;
  onDegreeIssuedDateChange: (v: string) => void;
  degreeIssuedBy: string;
  onDegreeIssuedByChange: (v: string) => void;
  degreeImageUrl: string | null;
  onClearDegreeImage: () => void;
  onPreviewDegreeImage: (img: { url: string; title: string }) => void;
  degreeFileInputRef: RefObject<HTMLInputElement | null>;
  onDegreeFileChange: (e: ChangeEvent<HTMLInputElement>) => void;
  isUploadingDegree: boolean;
  isSaving: boolean;
  onClose: () => void;
  onSave: () => void;
}

export function UserFormPanel(props: UserFormPanelProps) {
  const {
    selectedId,
    error,
    username,
    onUsernameChange,
    password,
    onPasswordChange,
    showPassword,
    onToggleShowPassword,
    fullName,
    onFullNameChange,
    role,
    onRoleChange,
    phoneNumber,
    onPhoneNumberChange,
    email,
    onEmailChange,
    degree,
    onDegreeChange,
    degreeNumber,
    onDegreeNumberChange,
    degreeIssuedDate,
    onDegreeIssuedDateChange,
    degreeIssuedBy,
    onDegreeIssuedByChange,
    degreeImageUrl,
    onClearDegreeImage,
    onPreviewDegreeImage,
    degreeFileInputRef,
    onDegreeFileChange,
    isUploadingDegree,
    isSaving,
    onClose,
    onSave,
  } = props;

  return (
    <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3 animate-fade-slide-in">
      <div className="flex items-center justify-between border-b border-surface-container pb-3">
        <h3 className="font-headline text-sm font-bold">
          {selectedId ? `Sửa tài khoản #${selectedId}` : 'Tạo tài khoản mới'}
        </h3>
        <button
          type="button"
          onClick={onClose}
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
          <input
            type="text"
            disabled={Boolean(selectedId)}
            value={username}
            onChange={(e) => onUsernameChange(e.target.value)}
            className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low"
          />
        </div>

        {!selectedId && (
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Mật khẩu khởi tạo (≥ 6 ký tự) *
            </label>
            <div className="relative">
              <input
                type={showPassword ? 'text' : 'password'}
                value={password}
                onChange={(e) => onPasswordChange(e.target.value)}
                className="w-full h-9 pl-2.5 pr-9 rounded border border-input-border bg-surface-lowest text-xs"
              />
              <button
                type="button"
                onClick={onToggleShowPassword}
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
          <input
            type="text"
            value={fullName}
            onChange={(e) => onFullNameChange(e.target.value)}
            className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
          />
        </div>

        <div>
          <label className="block text-[11px] font-semibold mb-1">Vai trò *</label>
          <select
            value={role}
            disabled={role === 'Admin'}
            onChange={(e) => onRoleChange(e.target.value as UserRole)}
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
            <input
              type="text"
              value={phoneNumber}
              onChange={(e) => onPhoneNumberChange(e.target.value)}
              className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
            />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Email</label>
            <input
              type="email"
              value={email}
              onChange={(e) => onEmailChange(e.target.value)}
              className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
            />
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
            onChange={(e) => onDegreeChange(e.target.value)}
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
              onChange={(e) => onDegreeNumberChange(e.target.value)}
              placeholder="VD: CCHN-012345"
              className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
            />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Ngày cấp</label>
            <DateInputVi
              value={degreeIssuedDate}
              onChange={onDegreeIssuedDateChange}
              className="w-full h-9 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
            />
          </div>
        </div>

        <div>
          <label className="block text-[11px] font-semibold mb-1">Nơi cấp</label>
          <input
            type="text"
            value={degreeIssuedBy}
            onChange={(e) => onDegreeIssuedByChange(e.target.value)}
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
            onChange={onDegreeFileChange}
            className="hidden"
          />
          {degreeImageUrl ? (
            <div className="flex items-center gap-3 p-2 rounded-md border border-border-hairline bg-surface-lowest">
              <button
                type="button"
                onClick={() =>
                  onPreviewDegreeImage({
                    url: degreeImageUrl,
                    title: degree || 'Ảnh bằng cấp / chứng chỉ',
                  })
                }
                className="w-14 h-14 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
                title="Nhấn để phóng to"
              >
                <img src={degreeImageUrl} alt="Ảnh bằng cấp" className="w-full h-full object-cover" />
              </button>
              <div className="flex-1 min-w-0 space-y-1.5">
                <div className="text-[11px] text-on-surface-variant truncate">
                  Đã đính kèm ảnh chứng chỉ
                </div>
                <div className="flex flex-wrap items-center gap-1.5">
                  <button
                    type="button"
                    disabled={isUploadingDegree}
                    onClick={() => degreeFileInputRef.current?.click()}
                    className="inline-flex items-center gap-1 h-7 px-2 rounded border border-input-border bg-surface-low hover:border-primary text-[11px] font-semibold cursor-pointer"
                  >
                    <Upload className="w-3 h-3 text-primary" />
                    <span>{isUploadingDegree ? 'Đang tải...' : 'Đổi ảnh'}</span>
                  </button>
                  <button
                    type="button"
                    onClick={onClearDegreeImage}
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
              disabled={isUploadingDegree}
              onClick={() => degreeFileInputRef.current?.click()}
              className="w-full h-16 rounded-md border border-dashed border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 flex flex-col items-center justify-center gap-1 text-xs text-on-surface-variant cursor-pointer transition-colors"
            >
              <div className="inline-flex items-center gap-1.5 font-semibold text-primary">
                <ImageIcon className="w-3.5 h-3.5" />
                <span>
                  {isUploadingDegree ? 'Đang tải ảnh lên...' : 'Tải ảnh bằng cấp / chứng chỉ lên'}
                </span>
              </div>
              <span className="text-[10px] text-outline">
                PNG, JPG, JPEG hoặc WEBP (tối đa 5 MB)
              </span>
            </button>
          )}
        </div>
      </div>

      <button
        type="button"
        disabled={isSaving}
        onClick={onSave}
        className="w-full h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
      >
        {isSaving ? 'Đang lưu...' : selectedId ? 'Cập nhật tài khoản' : 'Tạo tài khoản'}
      </button>
    </div>
  );
}
