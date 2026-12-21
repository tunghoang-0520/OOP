import { Check, Copy, Lock, Sparkles, Tag, Trash2, Unlock } from 'lucide-react';
import { formatDate, formatVnd, type PromotionDiscountType } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { cn } from '../../../lib/cn';
import { PresetDropdownInput, UsageProgress } from './PromotionInputs';
import {
  FIXED_AMOUNT_PRESETS,
  formatMoneyInput,
  MAX_DISCOUNT_PRESETS,
  MIN_ORDER_PRESETS,
  parseMoneyDigits,
  PERCENT_PRESETS,
  USAGE_LIMIT_PRESETS,
  type PromotionDto,
} from './promotionTypes';

interface PromotionFormModalProps {
  open: boolean;
  onClose: () => void;
  deleteModalOpen: boolean;
  onOpenDeleteModal: () => void;
  onCloseDeleteModal: () => void;
  isAdmin: boolean;
  selectedId: number | null;
  selectedPromo: PromotionDto | null;
  copiedCode: string | null;
  promotionCode: string;
  onPromotionCodeChange: (v: string) => void;
  programName: string;
  onProgramNameChange: (v: string) => void;
  discountType: PromotionDiscountType;
  onDiscountTypeChange: (v: PromotionDiscountType) => void;
  discountValue: string;
  onDiscountValueChange: (v: string) => void;
  maxDiscountAmount: string;
  onMaxDiscountAmountChange: (v: string) => void;
  minOrderAmount: string;
  onMinOrderAmountChange: (v: string) => void;
  startDate: string;
  onStartDateChange: (v: string) => void;
  endDate: string;
  onEndDateChange: (v: string) => void;
  description: string;
  onDescriptionChange: (v: string) => void;
  usageLimit: string;
  onUsageLimitChange: (v: string) => void;
  selectedIsActive: boolean;
  error: string | null;
  isSaving: boolean;
  isDeleting: boolean;
  onCopyPromoCode: (code: string) => void;
  onGeneratePromoCode: () => void;
  onSave: () => void;
  onToggleActive: () => void;
  onConfirmDelete: () => void;
}

export function PromotionFormModal(props: PromotionFormModalProps) {
  const {
    open,
    onClose,
    deleteModalOpen,
    onOpenDeleteModal,
    onCloseDeleteModal,
    isAdmin,
    selectedId,
    selectedPromo,
    copiedCode,
    promotionCode,
    onPromotionCodeChange,
    programName,
    onProgramNameChange,
    discountType,
    onDiscountTypeChange,
    discountValue,
    onDiscountValueChange,
    maxDiscountAmount,
    onMaxDiscountAmountChange,
    minOrderAmount,
    onMinOrderAmountChange,
    startDate,
    onStartDateChange,
    endDate,
    onEndDateChange,
    description,
    onDescriptionChange,
    usageLimit,
    onUsageLimitChange,
    selectedIsActive,
    error,
    isSaving,
    isDeleting,
    onCopyPromoCode,
    onGeneratePromoCode,
    onSave,
    onToggleActive,
    onConfirmDelete,
  } = props;

  return (
    <>
      <Modal
        open={open}
        onClose={onClose}
        title={selectedId ? 'Sửa khuyến mãi' : 'Thêm khuyến mãi'}
        maxWidthClass="max-w-xl"
      >
        <div className="space-y-4">
          <FormErrorBanner message={error} />

          {/* Thẻ xem trước Voucher */}
          <div className="relative overflow-hidden rounded-xl border border-primary/20 bg-gradient-to-br from-primary/10 via-secondary-fixed/35 to-surface-lowest p-4 transition-all duration-300">
            <div className="flex items-start justify-between gap-2">
              <div className="min-w-0 space-y-0.5">
                <div className="flex items-center gap-1.5">
                  <Tag className="w-4 h-4 text-primary shrink-0" />
                  <span className="font-mono-data text-sm font-bold text-primary tracking-wide truncate">
                    {promotionCode.trim() || 'MA-KHUYEN-MAI'}
                  </span>
                  {promotionCode.trim() && (
                    <button
                      type="button"
                      onClick={() => onCopyPromoCode(promotionCode)}
                      title="Sao chép mã"
                      className="p-0.5 rounded hover:bg-white/70 text-primary/80 hover:text-primary transition-colors cursor-pointer"
                    >
                      {copiedCode === promotionCode.trim() ? (
                        <Check className="w-3.5 h-3.5 text-emerald-600" />
                      ) : (
                        <Copy className="w-3.5 h-3.5" />
                      )}
                    </button>
                  )}
                </div>
                <div className="text-base font-bold text-on-surface truncate">
                  {programName.trim() || 'Tên chương trình khuyến mãi'}
                </div>
              </div>
              <div className="shrink-0 text-right">
                <div className="inline-flex items-center px-3 py-1 rounded-lg bg-primary text-white font-mono-data text-base font-bold shadow-sm transition-all duration-200">
                  {discountType === 'Percentage'
                    ? `-${Number(discountValue || 0)}%`
                    : `-${formatVnd(Number(discountValue || 0))}`}
                </div>
              </div>
            </div>

            <div className="my-2.5 border-t border-dashed border-primary/25" />

            <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-on-surface-variant">
              <div className="flex items-center gap-1.5">
                <span
                  className={cn(
                    'inline-block w-2 h-2 rounded-full',
                    selectedIsActive ? 'bg-emerald-500 animate-pulse' : 'bg-outline'
                  )}
                />
                <span className="font-semibold">
                  {selectedIsActive ? 'Đang chạy' : 'Tạm ngưng'}
                </span>
                {Number(minOrderAmount || 0) > 0 && (
                  <span>• Đơn ≥ {formatVnd(Number(minOrderAmount))}</span>
                )}
              </div>
              <span className="font-mono-data font-medium">
                {startDate ? formatDate(startDate) : '—'} → {endDate ? formatDate(endDate) : '—'}
              </span>
            </div>

            {selectedPromo && (
              <div className="mt-2 pt-2 border-t border-primary/15 flex items-center justify-between gap-2 text-xs">
                <span className="text-on-surface-variant font-medium">Lượt đã dùng:</span>
                <UsageProgress
                  usedCount={selectedPromo.usedCount ?? 0}
                  usageLimit={selectedPromo.usageLimit}
                />
              </div>
            )}
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">
              Mã khuyến mãi *
            </label>
            <div className="flex gap-1.5">
              <input
                type="text"
                disabled={Boolean(selectedId) || !isAdmin}
                value={promotionCode}
                onChange={(e) => onPromotionCodeChange(e.target.value.toUpperCase())}
                placeholder="KM-HE2026"
                className="flex-1 h-11 px-3 rounded-lg border border-input-border text-base font-mono-data uppercase disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
              {!selectedId && isAdmin && (
                <button
                  type="button"
                  onClick={onGeneratePromoCode}
                  title="Tự sinh mã khuyến mãi"
                  className="h-11 px-3.5 rounded-lg bg-secondary-fixed text-primary text-sm font-semibold inline-flex items-center gap-1.5 hover:opacity-90 active:scale-[0.97] transition-all cursor-pointer shrink-0"
                >
                  <Sparkles className="w-4 h-4" />
                  <span>Tự sinh</span>
                </button>
              )}
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">
              Tên chương trình *
            </label>
            <input
              type="text"
              disabled={!isAdmin}
              value={programName}
              onChange={(e) => onProgramNameChange(e.target.value)}
              placeholder="Nhập tên chương trình khuyến mãi..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Loại giảm</label>
              <div className="grid grid-cols-2 gap-1 p-1 rounded-lg bg-surface-low border border-border-hairline h-11">
                <button
                  type="button"
                  disabled={!isAdmin}
                  onClick={() => {
                    onDiscountTypeChange('Percentage');
                    const num = Number(discountValue);
                    if (!discountValue || Number.isNaN(num) || num <= 0 || num > 100) {
                      onDiscountValueChange('10');
                    }
                  }}
                  className={cn(
                    'rounded-md text-sm font-semibold transition-all duration-200 cursor-pointer',
                    discountType === 'Percentage'
                      ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                      : 'text-outline hover:text-on-surface'
                  )}
                >
                  Theo %
                </button>
                <button
                  type="button"
                  disabled={!isAdmin}
                  onClick={() => {
                    onDiscountTypeChange('FixedAmount');
                    onMaxDiscountAmountChange('');
                    const num = Number(discountValue);
                    if (!discountValue || Number.isNaN(num) || num <= 100) {
                      onDiscountValueChange('20000');
                    }
                  }}
                  className={cn(
                    'rounded-md text-sm font-semibold transition-all duration-200 cursor-pointer',
                    discountType === 'FixedAmount'
                      ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                      : 'text-outline hover:text-on-surface'
                  )}
                >
                  Tiền mặt
                </button>
              </div>
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                {discountType === 'Percentage' ? 'Phần trăm giảm *' : 'Số tiền giảm *'}
              </label>
              <PresetDropdownInput
                type={discountType === 'Percentage' ? 'number' : 'text'}
                min={discountType === 'Percentage' ? 1 : undefined}
                max={discountType === 'Percentage' ? 100 : undefined}
                disabled={!isAdmin}
                value={discountValue}
                displayValue={
                  discountType === 'FixedAmount' ? formatMoneyInput(discountValue) : discountValue
                }
                onChange={(val) =>
                  onDiscountValueChange(
                    discountType === 'FixedAmount' ? parseMoneyDigits(val) : val
                  )
                }
                presets={discountType === 'Percentage' ? PERCENT_PRESETS : FIXED_AMOUNT_PRESETS}
                placeholder={discountType === 'FixedAmount' ? '50.000' : '10'}
              />
            </div>
          </div>

          {discountType === 'Percentage' ? (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                  Giảm tối đa
                </label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={maxDiscountAmount}
                  displayValue={formatMoneyInput(maxDiscountAmount)}
                  onChange={(val) => onMaxDiscountAmountChange(parseMoneyDigits(val))}
                  presets={MAX_DISCOUNT_PRESETS}
                  placeholder="Không giới hạn"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                  Đơn tối thiểu
                </label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={minOrderAmount}
                  displayValue={formatMoneyInput(minOrderAmount)}
                  onChange={(val) => onMinOrderAmountChange(parseMoneyDigits(val))}
                  presets={MIN_ORDER_PRESETS}
                  placeholder="0"
                />
              </div>
            </div>
          ) : (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                  Đơn tối thiểu
                </label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={minOrderAmount}
                  displayValue={formatMoneyInput(minOrderAmount)}
                  onChange={(val) => onMinOrderAmountChange(parseMoneyDigits(val))}
                  presets={MIN_ORDER_PRESETS}
                  placeholder="0"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                  Giới hạn lượt dùng
                </label>
                <PresetDropdownInput
                  disabled={!isAdmin}
                  value={usageLimit}
                  displayValue={formatMoneyInput(usageLimit)}
                  onChange={(val) => onUsageLimitChange(parseMoneyDigits(val))}
                  presets={USAGE_LIMIT_PRESETS}
                  placeholder="Không giới hạn"
                />
              </div>
            </div>
          )}

          {discountType === 'Percentage' && (
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">
                Giới hạn lượt dùng
              </label>
              <PresetDropdownInput
                disabled={!isAdmin}
                value={usageLimit}
                displayValue={formatMoneyInput(usageLimit)}
                onChange={(val) => onUsageLimitChange(parseMoneyDigits(val))}
                presets={USAGE_LIMIT_PRESETS}
                placeholder="Để trống = không giới hạn"
              />
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Từ ngày</label>
              <DateInputVi
                disabled={!isAdmin}
                value={startDate}
                onChange={onStartDateChange}
                className="w-full h-11 px-3 rounded-lg text-base"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Đến ngày</label>
              <DateInputVi
                disabled={!isAdmin}
                min={startDate}
                value={endDate}
                onChange={onEndDateChange}
                className="w-full h-11 px-3 rounded-lg text-base"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mô tả</label>
            <textarea
              rows={2}
              disabled={!isAdmin}
              value={description}
              onChange={(e) => onDescriptionChange(e.target.value)}
              placeholder="Ghi chú điều kiện hoặc nội dung chương trình..."
              className="w-full p-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          {isAdmin && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={isSaving}
                onClick={onSave}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {isSaving ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khuyến mãi'}
              </button>
              {selectedId && (
                <>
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
                    <span>{selectedIsActive ? 'Tạm ngưng' : 'Kích hoạt'}</span>
                  </button>
                  <button
                    type="button"
                    title="Xóa chương trình khuyến mãi"
                    onClick={onOpenDeleteModal}
                    className="h-11 px-3.5 rounded-xl border border-input-border hover:border-error hover:bg-rose-50 text-error text-sm font-semibold inline-flex items-center justify-center cursor-pointer active:scale-[0.98] transition-all"
                  >
                    <Trash2 className="w-4 h-4" />
                  </button>
                </>
              )}
            </div>
          )}
        </div>
      </Modal>

      <Modal
        open={deleteModalOpen}
        onClose={onCloseDeleteModal}
        title="Xác nhận xóa khuyến mãi"
        subtitle={
          selectedPromo ? `${selectedPromo.promotionCode} — ${selectedPromo.programName}` : undefined
        }
        maxWidthClass="max-w-md"
      >
        <div className="space-y-4">
          <p className="text-sm text-on-surface-variant">
            Bạn có chắc chắn muốn xóa chương trình khuyến mãi này? Hành động này không thể hoàn tác.
          </p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={onCloseDeleteModal}
              className="h-9 px-4 rounded-lg border border-input-border text-sm font-semibold cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={isDeleting || !selectedId}
              onClick={onConfirmDelete}
              className="h-9 px-4 rounded-lg bg-error hover:opacity-90 text-white text-sm font-semibold cursor-pointer disabled:opacity-60"
            >
              {isDeleting ? 'Đang xóa...' : 'Xóa khuyến mãi'}
            </button>
          </div>
        </div>
      </Modal>
    </>
  );
}
