import { Layers, Lock, Pill, ShieldCheck, Sparkles, Unlock } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { generateEan13Barcode } from './catalogTypes';
import type { useDrugCatalog } from './useDrugCatalog';

type DrugCatalogState = ReturnType<typeof useDrugCatalog>;

const STORAGE_PRESETS = [
  'Nơi khô mát, dưới 30°C',
  'Bảo quản lạnh 2–8°C',
  'Tránh ánh sáng trực tiếp',
];

export function DrugFormModal({ state }: { state: DrugCatalogState }) {
  const {
    canEdit, activeTab, setActiveTab, selectedId,
    drugCode, setDrugCode, drugName, setDrugName,
    barcode, setBarcode, activeIngredient, setActiveIngredient,
    unit, setUnit, listPrice, setListPrice, minimumStockLevel, setMinimumStockLevel,
    isReturnable, setIsReturnable, selectedIsActive,
    isPrescriptionDrug, setIsPrescriptionDrug,
    registrationNumber, setRegistrationNumber, dosageForm, setDosageForm,
    concentration, setConcentration, manufacturer, setManufacturer,
    storageCondition, setStorageCondition,
    formError, setFormError, formModalOpen, setFormModalOpen,
    setUnitModalOpen,
    saveMutation, toggleMutation,
  } = state;

  const numericPrice = Number(listPrice);
  const priceDisplay = !Number.isNaN(numericPrice) && numericPrice > 0 ? formatVnd(numericPrice) : 'Chưa đặt giá';

  return (
    <Modal
      open={formModalOpen}
      onClose={() => setFormModalOpen(false)}
      title={selectedId ? 'Cập nhật thông tin thuốc' : 'Thêm thuốc mới vào danh mục'}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        {/* Live Clinical Header Summary Banner */}
        <div className="rounded-xl bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest border border-teal-200/70 p-3.5 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-start gap-2.5 min-w-0">
            <div className="w-9 h-9 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <Pill className="w-4 h-4" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="font-mono-data text-xs font-bold text-primary bg-white px-2 py-0.5 rounded border border-teal-200/80">
                  {drugCode.trim() || 'MÃ MỚI'}
                </span>
                <span
                  className={cn(
                    'inline-flex items-center px-2 py-0.5 rounded-full text-[10.5px] font-bold border',
                    isPrescriptionDrug
                      ? 'bg-rose-50 text-rose-700 border-rose-200'
                      : 'bg-sky-50 text-sky-700 border-sky-200'
                  )}
                >
                  {isPrescriptionDrug ? 'Rx (Kê đơn)' : 'OTC'}
                </span>
                {selectedId !== null && (
                  <StatusBadge
                    label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'}
                    tone={selectedIsActive ? 'safe' : 'neutral'}
                  />
                )}
              </div>
              <div className="text-sm font-bold text-on-surface truncate mt-1">
                {drugName.trim() || 'Thuốc mới'}
              </div>
            </div>
          </div>
          <div className="text-right shrink-0">
            <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Giá niêm yết</div>
            <div className="font-mono-data text-base font-bold text-primary leading-tight">
              {priceDisplay}
              {unit.trim() && !Number.isNaN(numericPrice) && numericPrice > 0 && (
                <span className="font-sans text-[11px] font-medium text-outline ml-0.5">/ {unit.trim()}</span>
              )}
            </div>
          </div>
        </div>

        {/* Tab Switcher */}
        <div className="grid grid-cols-2 gap-1.5 p-1 rounded-xl bg-surface-low border border-border-hairline">
          <button
            type="button"
            onClick={() => setActiveTab('general')}
            className={cn(
              'h-9 px-3 rounded-lg text-xs font-semibold transition-all cursor-pointer inline-flex items-center justify-center gap-1.5 truncate',
              activeTab === 'general'
                ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                : 'text-outline hover:text-on-surface'
            )}
          >
            <Pill className="w-3.5 h-3.5 shrink-0" />
            <span>Thông tin chung</span>
          </button>
          <button
            type="button"
            onClick={() => setActiveTab('gpp')}
            className={cn(
              'h-9 px-3 rounded-lg text-xs font-semibold transition-all cursor-pointer inline-flex items-center justify-center gap-1.5 truncate',
              activeTab === 'gpp'
                ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                : 'text-outline hover:text-on-surface'
            )}
          >
            <ShieldCheck className="w-3.5 h-3.5 shrink-0" />
            <span>Thông tin GPP &amp; ĐVT</span>
          </button>
        </div>

        <FormErrorBanner message={formError} />

        {activeTab === 'general' && (
          <div className="space-y-3.5">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Mã thuốc *</label>
                <input
                  type="text"
                  disabled={Boolean(selectedId) || !canEdit}
                  value={drugCode}
                  onChange={(e) => setDrugCode(e.target.value)}
                  placeholder="VD: TH015"
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm font-mono-data disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">ĐVT cơ bản *</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={unit}
                  onChange={(e) => setUnit(e.target.value)}
                  placeholder="Viên / Hộp / Chai"
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Tên thuốc *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={drugName}
                onChange={(e) => setDrugName(e.target.value)}
                placeholder="Nhập tên biệt dược đầy đủ..."
                className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Mã vạch EAN-13</label>
              <div className="flex gap-2">
                <input
                  type="text"
                  disabled={!canEdit}
                  value={barcode}
                  onChange={(e) => setBarcode(e.target.value)}
                  placeholder="8934567890123"
                  className="flex-1 h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm font-mono-data disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
                {canEdit && (
                  <button
                    type="button"
                    onClick={() => setBarcode(generateEan13Barcode())}
                    title="Tự sinh mã vạch EAN-13 hợp lệ"
                    className="h-10 px-3.5 rounded-lg bg-teal-50 border border-teal-200 text-primary text-xs font-semibold inline-flex items-center gap-1.5 hover:bg-teal-100/80 cursor-pointer shrink-0 transition-colors"
                  >
                    <Sparkles className="w-3.5 h-3.5" />
                    <span>Tự sinh</span>
                  </button>
                )}
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Hoạt chất chính *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={activeIngredient}
                onChange={(e) => setActiveIngredient(e.target.value)}
                placeholder="VD: Paracetamol, Amoxicillin..."
                className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <div className="flex items-center justify-between mb-1.5">
                  <label className="text-xs font-semibold text-on-surface-variant">Giá niêm yết (đ) *</label>
                  {!Number.isNaN(numericPrice) && numericPrice > 0 && (
                    <span className="font-mono-data text-[10.5px] font-semibold text-primary">
                      {formatVnd(numericPrice)}
                    </span>
                  )}
                </div>
                <input
                  type="number"
                  min={0}
                  disabled={!canEdit}
                  value={listPrice}
                  onChange={(e) => setListPrice(e.target.value)}
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm font-mono-data disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
              <div>
                <div className="flex items-center justify-between mb-1.5">
                  <label className="text-xs font-semibold text-on-surface-variant">Tồn tối thiểu (Min) *</label>
                  <span className="text-[10.5px] text-outline">{unit.trim() || 'ĐVT gốc'}</span>
                </div>
                <input
                  type="number"
                  min={0}
                  disabled={!canEdit}
                  value={minimumStockLevel}
                  onChange={(e) => setMinimumStockLevel(e.target.value)}
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm font-mono-data disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>

            <label className="flex items-start gap-2.5 p-3 rounded-xl bg-surface-low border border-border-hairline cursor-pointer hover:border-primary/40 transition-colors">
              <input
                type="checkbox"
                disabled={!canEdit}
                checked={isReturnable}
                onChange={(e) => setIsReturnable(e.target.checked)}
                className="mt-0.5 accent-primary"
              />
              <div>
                <div className="text-xs font-semibold text-on-surface">Cho phép đổi / trả hàng</div>
                <div className="text-[11px] text-outline mt-0.5">
                  Áp dụng quy trình kiểm tra nguyên seal và hạn dùng tại phân hệ Đổi trả (BR05).
                </div>
              </div>
            </label>
          </div>
        )}

        {activeTab === 'gpp' && (
          <div className="space-y-3.5">
            <label
              className={cn(
                'flex items-start gap-2.5 p-3.5 rounded-xl border cursor-pointer transition-colors',
                isPrescriptionDrug
                  ? 'bg-rose-50/75 border-rose-200'
                  : 'bg-sky-50/60 border-sky-200/80'
              )}
            >
              <input
                type="checkbox"
                disabled={!canEdit}
                checked={isPrescriptionDrug}
                onChange={(e) => setIsPrescriptionDrug(e.target.checked)}
                className="mt-0.5 accent-rose-600"
              />
              <div>
                <div className="text-xs font-bold text-on-surface">
                  Thuốc kê đơn — Rx (cần kiểm soát đơn thuốc)
                </div>
                <div className="text-[11px] text-on-surface-variant mt-0.5">
                  Khi bật, POS và Báo cáo BC04 sẽ đánh dấu nhóm thuốc kê đơn Rx bắt buộc theo quy chuẩn GPP.
                </div>
              </div>
            </label>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Số đăng ký (SĐK)</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={registrationNumber}
                  onChange={(e) => setRegistrationNumber(e.target.value)}
                  placeholder="VD: VD-12345-21"
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm font-mono-data disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Dạng bào chế</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={dosageForm}
                  onChange={(e) => setDosageForm(e.target.value)}
                  placeholder="Viên nén, Hỗn dịch..."
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Hàm lượng</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={concentration}
                  onChange={(e) => setConcentration(e.target.value)}
                  placeholder="500mg, 250mg/5ml..."
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface-variant">Hãng sản xuất</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={manufacturer}
                  onChange={(e) => setManufacturer(e.target.value)}
                  placeholder="DHG Pharma, Sanofi..."
                  className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
              </div>
            </div>

            <div className="space-y-2">
              <label className="block text-xs font-semibold text-on-surface-variant">Điều kiện bảo quản (GSP)</label>
              <input
                type="text"
                disabled={!canEdit}
                value={storageCondition}
                onChange={(e) => setStorageCondition(e.target.value)}
                placeholder="Nơi khô mát, dưới 30°C"
                className="w-full h-10 px-3 rounded-lg border border-input-border bg-surface-low/40 text-sm disabled:bg-surface-low focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
              {canEdit && (
                <div className="flex flex-wrap gap-1.5">
                  {STORAGE_PRESETS.map((preset) => (
                    <button
                      key={preset}
                      type="button"
                      onClick={() => setStorageCondition(preset)}
                      className={cn(
                        'px-2.5 py-1 rounded-full text-[11px] font-medium border transition-colors cursor-pointer',
                        storageCondition === preset
                          ? 'bg-teal-50 border-teal-300 text-primary font-semibold'
                          : 'bg-surface-low border-border-hairline text-on-surface-variant hover:border-primary/40'
                      )}
                    >
                      {preset}
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className="border-t border-surface-container pt-3.5 space-y-2.5">
              <div className="flex items-center justify-between">
                <h4 className="text-xs font-bold text-on-surface">Quy đổi đơn vị tính đa cấp</h4>
                {selectedId !== null && <span className="text-[11px] text-outline">ĐVT gốc: {unit || '—'}</span>}
              </div>

              {selectedId === null ? (
                <div className="p-3.5 rounded-xl bg-surface-low border border-dashed border-border-hairline text-xs text-outline">
                  Vui lòng lưu thuốc mới trước để cấu hình bảng quy đổi (Hộp / Vỉ / Viên).
                </div>
              ) : (
                <button
                  type="button"
                  onClick={() => {
                    setFormModalOpen(false);
                    setUnitModalOpen(true);
                  }}
                  className="w-full h-10 px-4 rounded-xl border border-teal-300 bg-teal-50/70 text-primary text-xs font-bold inline-flex items-center justify-center gap-2 hover:bg-teal-100/70 active:scale-[0.99] transition-all cursor-pointer"
                >
                  <Layers className="w-4 h-4" />
                  <span>Mở bảng quy đổi đơn vị tính</span>
                </button>
              )}
            </div>
          </div>
        )}

        {canEdit && (
          <div className="flex flex-wrap gap-2.5 pt-3 border-t border-surface-container">
            <button
              type="button"
              disabled={saveMutation.isPending}
              onClick={() => {
                setFormError(null);
                saveMutation.mutate();
              }}
              className="btn-primary-gradient btn-shine flex-1 h-10 rounded-xl text-white text-sm font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98] shadow-sm"
            >
              {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm thuốc'}
            </button>
            {selectedId && (
              <button
                type="button"
                onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                className="h-10 px-4 rounded-xl border border-input-border bg-surface-lowest hover:border-primary text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
              >
                {selectedIsActive ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
                <span>{selectedIsActive ? 'Khóa' : 'Mở khóa'}</span>
              </button>
            )}
          </div>
        )}
      </div>
    </Modal>
  );
}
