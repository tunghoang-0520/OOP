import { AlertTriangle, Building2, Lock, Mail, MapPin, Phone, Unlock, User } from 'lucide-react';
import { formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';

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
  contactPerson: string;
  onContactPersonChange: (v: string) => void;
  phoneNumber: string;
  onPhoneNumberChange: (v: string) => void;
  email: string;
  onEmailChange: (v: string) => void;
  address: string;
  onAddressChange: (v: string) => void;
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
    contactPerson,
    onContactPersonChange,
    phoneNumber,
    onPhoneNumberChange,
    email,
    onEmailChange,
    address,
    onAddressChange,
    isSaving,
    onSave,
    onToggleActive,
  } = props;

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={selectedId ? 'Cập nhật nhà cung cấp' : 'Thêm nhà cung cấp mới'}
      maxWidthClass="max-w-xl"
    >
      <div className="space-y-4">
        {/* Live Supplier Summary Header */}
        <div className="rounded-xl bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest border border-teal-200/70 p-3.5 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-start gap-2.5 min-w-0">
            <div className="w-9 h-9 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <Building2 className="w-4 h-4" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="font-mono-data text-xs font-bold text-primary bg-white px-2 py-0.5 rounded border border-teal-200/80">
                  {supplierCode.trim() || 'NCC MỚI'}
                </span>
                {selectedId !== null && (
                  <StatusBadge
                    label={selectedIsActive ? 'Đang hợp tác' : 'Ngừng hợp tác'}
                    tone={selectedIsActive ? 'safe' : 'neutral'}
                  />
                )}
              </div>
              <div className="text-sm font-bold text-on-surface truncate mt-1">
                {supplierName.trim() || 'Nhà cung cấp mới'}
              </div>
            </div>
          </div>
          {selectedId !== null && (
            <div className="text-right shrink-0">
              <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Công nợ hiện tại</div>
              <div
                className={
                  selectedDebt > 0
                    ? 'font-mono-data text-base font-bold text-error leading-tight'
                    : 'font-mono-data text-base font-bold text-emerald-700 leading-tight'
                }
              >
                {formatVnd(selectedDebt)}
              </div>
            </div>
          )}
        </div>

        <FormErrorBanner message={formError} />

        {selectedId && selectedDebt > 0 && (
          <div className="p-3 rounded-xl border text-xs flex items-start gap-2.5 bg-amber-50 border-amber-200 text-amber-900">
            <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5 text-amber-600" />
            <div>
              <span className="font-bold">Lưu ý công nợ:</span> Nhà cung cấp đang có dư nợ{' '}
              <strong className="font-mono-data">{formatVnd(selectedDebt)}</strong>. Không thể thay đổi dư nợ trực tiếp tại danh mục — vui lòng lập phiếu chi PCN.
            </div>
          </div>
        )}

        {/* Section 1: Legal & Identity */}
        <div className="p-3.5 rounded-xl bg-surface-low/60 border border-border-hairline space-y-3">
          <div className="text-[10.5px] font-bold uppercase tracking-wider text-outline">
            Thông tin định danh &amp; pháp lý
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Mã NCC *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={supplierCode}
                onChange={(e) => onSupplierCodeChange(e.target.value)}
                placeholder="VD: NCC001"
                className="w-full h-10 px-3 rounded-lg border border-input-border bg-white text-sm font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Mã số thuế</label>
              <input
                type="text"
                disabled={!canEdit}
                value={taxCode}
                onChange={(e) => onTaxCodeChange(e.target.value)}
                placeholder="Nhập MST..."
                className="w-full h-10 px-3 rounded-lg border border-input-border bg-white text-sm font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Tên nhà cung cấp *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={supplierName}
              onChange={(e) => onSupplierNameChange(e.target.value)}
              placeholder="Nhập tên công ty / nhà phân phối..."
              className="w-full h-10 px-3 rounded-lg border border-input-border bg-white text-sm disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>
        </div>

        {/* Section 2: Contact & Address */}
        <div className="p-3.5 rounded-xl bg-surface-low/60 border border-border-hairline space-y-3">
          <div className="text-[10.5px] font-bold uppercase tracking-wider text-outline">
            Thông tin liên hệ &amp; địa chỉ
          </div>

          <div>
            <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Người liên hệ</label>
            <div className="relative">
              <User className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input
                type="text"
                disabled={!canEdit}
                value={contactPerson}
                onChange={(e) => onContactPersonChange(e.target.value)}
                placeholder="Nhập tên người phụ trách giao dịch..."
                className="w-full h-10 pl-9 pr-3 rounded-lg border border-input-border bg-white text-sm disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Số điện thoại</label>
              <div className="relative">
                <Phone className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  type="tel"
                  disabled={!canEdit}
                  value={phoneNumber}
                  onChange={(e) => onPhoneNumberChange(e.target.value)}
                  placeholder="090xxxxxxx"
                  className="w-full h-10 pl-9 pr-3 rounded-lg border border-input-border bg-white text-sm font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>
            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Email</label>
              <div className="relative">
                <Mail className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  type="email"
                  disabled={!canEdit}
                  value={email}
                  onChange={(e) => onEmailChange(e.target.value)}
                  placeholder="email@domain.com"
                  className="w-full h-10 pl-9 pr-3 rounded-lg border border-input-border bg-white text-sm disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Địa chỉ kho / trụ sở</label>
            <div className="relative">
              <MapPin className="w-3.5 h-3.5 text-outline absolute left-3 top-3 pointer-events-none" />
              <textarea
                rows={2}
                disabled={!canEdit}
                value={address}
                onChange={(e) => onAddressChange(e.target.value)}
                placeholder="Nhập địa chỉ..."
                className="w-full pl-9 pr-3 py-2.5 rounded-lg border border-input-border bg-white text-sm disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>
        </div>

        {canEdit && (
          <div className="flex gap-2.5 pt-2 border-t border-surface-container">
            <button
              type="button"
              disabled={isSaving}
              onClick={onSave}
              className="btn-primary-gradient btn-shine flex-1 h-10 rounded-xl text-white text-sm font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98] shadow-sm"
            >
              {isSaving ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm nhà cung cấp'}
            </button>
            {selectedId && (
              <button
                type="button"
                onClick={onToggleActive}
                className="h-10 px-4 rounded-xl border border-input-border bg-surface-lowest hover:border-primary text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
              >
                {selectedIsActive ? (
                  <Lock className="w-4 h-4 text-error" />
                ) : (
                  <Unlock className="w-4 h-4 text-tertiary" />
                )}
                <span>{selectedIsActive ? 'Khóa' : 'Mở khóa'}</span>
              </button>
            )}
          </div>
        )}
      </div>
    </Modal>
  );
}
