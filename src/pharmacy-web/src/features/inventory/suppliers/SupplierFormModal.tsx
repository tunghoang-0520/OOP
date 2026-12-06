import { AlertTriangle, Lock, Unlock } from 'lucide-react';
import { formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { cn } from '../../../lib/cn';
import { HIGH_DEBT_THRESHOLD, type SupplierGroupDto } from './supplierTypes';

interface SupplierFormModalProps {
  open: boolean;
  onClose: () => void;
  canEdit: boolean;
  selectedId: number | null;
  formError: string | null;
  selectedDebt: number;
  selectedIsActive: boolean;
  supplierCode: string;
  onSupplierCodeChange: (v: string) => void;
  taxCode: string;
  onTaxCodeChange: (v: string) => void;
  supplierName: string;
  onSupplierNameChange: (v: string) => void;
  supplierGroupId: string;
  onSupplierGroupIdChange: (v: string) => void;
  paymentTermDays: string;
  onPaymentTermDaysChange: (v: string) => void;
  contactPerson: string;
  onContactPersonChange: (v: string) => void;
  phoneNumber: string;
  onPhoneNumberChange: (v: string) => void;
  email: string;
  onEmailChange: (v: string) => void;
  address: string;
  onAddressChange: (v: string) => void;
  activeGroups: SupplierGroupDto[];
  isSaving: boolean;
  onSave: () => void;
  onToggleActive: () => void;
}

export function SupplierFormModal(props: SupplierFormModalProps) {
  const {
    open,
    onClose,
    canEdit,
    selectedId,
    formError,
    selectedDebt,
    selectedIsActive,
    supplierCode,
    onSupplierCodeChange,
    taxCode,
    onTaxCodeChange,
    supplierName,
    onSupplierNameChange,
    supplierGroupId,
    onSupplierGroupIdChange,
    paymentTermDays,
    onPaymentTermDaysChange,
    contactPerson,
    onContactPersonChange,
    phoneNumber,
    onPhoneNumberChange,
    email,
    onEmailChange,
    address,
    onAddressChange,
    activeGroups,
    isSaving,
    onSave,
    onToggleActive,
  } = props;

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={selectedId ? 'Sửa nhà cung cấp' : 'Thêm nhà cung cấp'}
      maxWidthClass="max-w-xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={formError} />

        {selectedId && selectedDebt > 0 && (
          <div
            className={cn(
              'p-3 rounded-xl border text-sm flex items-start gap-2.5',
              selectedDebt >= HIGH_DEBT_THRESHOLD || Number(paymentTermDays || 30) <= 15
                ? 'bg-rose-50 border-rose-200 text-error'
                : 'bg-amber-50 border-amber-200 text-amber-800'
            )}
          >
            <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
            <div>
              <div className="font-semibold">
                Công nợ hiện tại: {formatVnd(selectedDebt)} · Hạn thanh toán:{' '}
                {Number(paymentTermDays || 30)} ngày
              </div>
              {(selectedDebt >= HIGH_DEBT_THRESHOLD || Number(paymentTermDays || 30) <= 15) && (
                <div className="text-xs opacity-90 mt-0.5">
                  Lưu ý đối chiếu công nợ trước khi lập phiếu nhập mới.
                </div>
              )}
            </div>
          </div>
        )}

        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã NCC *</label>
            <input
              type="text"
              disabled={Boolean(selectedId) || !canEdit}
              value={supplierCode}
              onChange={(e) => onSupplierCodeChange(e.target.value)}
              placeholder="NCC001"
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã số thuế</label>
            <input
              type="text"
              disabled={!canEdit}
              value={taxCode}
              onChange={(e) => onTaxCodeChange(e.target.value)}
              placeholder="Nhập MST..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
        </div>

        <div>
          <label className="block text-sm font-semibold mb-1.5 text-on-surface">Tên nhà cung cấp *</label>
          <input
            type="text"
            disabled={!canEdit}
            value={supplierName}
            onChange={(e) => onSupplierNameChange(e.target.value)}
            placeholder="Nhập tên nhà cung cấp..."
            className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>

        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Nhóm NCC</label>
            <select
              disabled={!canEdit}
              value={supplierGroupId}
              onChange={(e) => onSupplierGroupIdChange(e.target.value)}
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base bg-surface-lowest disabled:bg-surface-low focus:border-primary outline-none transition-all"
            >
              <option value="">-- Chưa phân nhóm --</option>
              {activeGroups.map((g) => (
                <option key={g.id} value={g.id}>
                  {g.groupName}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Hạn thanh toán</label>
            <input
              type="number"
              min={0}
              disabled={!canEdit}
              value={paymentTermDays}
              onChange={(e) => onPaymentTermDaysChange(e.target.value)}
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
        </div>

        <div>
          <label className="block text-sm font-semibold mb-1.5 text-on-surface">Người liên hệ</label>
          <input
            type="text"
            disabled={!canEdit}
            value={contactPerson}
            onChange={(e) => onContactPersonChange(e.target.value)}
            placeholder="Nhập tên người liên hệ..."
            className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>

        <div className="grid grid-cols-2 gap-3">
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Số điện thoại</label>
            <input
              type="tel"
              disabled={!canEdit}
              value={phoneNumber}
              onChange={(e) => onPhoneNumberChange(e.target.value)}
              placeholder="Nhập SĐT..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Email</label>
            <input
              type="email"
              disabled={!canEdit}
              value={email}
              onChange={(e) => onEmailChange(e.target.value)}
              placeholder="email@domain.com"
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
        </div>

        <div>
          <label className="block text-sm font-semibold mb-1.5 text-on-surface">Địa chỉ</label>
          <textarea
            rows={2}
            disabled={!canEdit}
            value={address}
            onChange={(e) => onAddressChange(e.target.value)}
            placeholder="Nhập địa chỉ..."
            className="w-full p-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>

        {selectedId && (
          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Công nợ</label>
              <input
                type="text"
                disabled
                value={formatVnd(selectedDebt)}
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Trạng thái</label>
              <div className="h-11 flex items-center">
                <StatusBadge
                  label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'}
                  tone={selectedIsActive ? 'safe' : 'neutral'}
                />
              </div>
            </div>
          </div>
        )}

        {canEdit && (
          <div className="flex gap-2.5 pt-2 border-t border-surface-container">
            <button
              type="button"
              disabled={isSaving}
              onClick={onSave}
              className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
            >
              {isSaving ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm nhà cung cấp'}
            </button>
            {selectedId && (
              <button
                type="button"
                onClick={onToggleActive}
                className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
              >
                {selectedIsActive ? (
                  <Lock className="w-4 h-4 text-error" />
                ) : (
                  <Unlock className="w-4 h-4 text-tertiary" />
                )}
                <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
              </button>
            )}
          </div>
        )}
      </div>
    </Modal>
  );
}
