import { Layers, Lock, Sparkles, Unlock } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { generateEan13Barcode } from './catalogTypes';
import type { useDrugCatalog } from './useDrugCatalog';

type DrugCatalogState = ReturnType<typeof useDrugCatalog>;

export function DrugFormModal({ state }: { state: DrugCatalogState }) {
  const {
    canEdit, activeTab, setActiveTab, selectedId,
    drugCode, setDrugCode, drugName, setDrugName,
    barcode, setBarcode, drugGroupId, setDrugGroupId, activeIngredient, setActiveIngredient,
    unit, setUnit, listPrice, setListPrice, minimumStockLevel, setMinimumStockLevel,
    isReturnable, setIsReturnable, selectedIsActive,
    isPrescriptionDrug, setIsPrescriptionDrug,
    registrationNumber, setRegistrationNumber, dosageForm, setDosageForm,
    concentration, setConcentration, manufacturer, setManufacturer,
    storageCondition, setStorageCondition,
    formError, setFormError, formModalOpen, setFormModalOpen,
    setUnitModalOpen,
    activeCategories, saveMutation, toggleMutation,
  } = state;

  return (
    <Modal
      open={formModalOpen}
      onClose={() => setFormModalOpen(false)}
      title={selectedId ? 'Sửa thông tin thuốc' : 'Thêm thuốc mới'}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        <div className="grid grid-cols-2 gap-1 p-1 rounded-xl bg-surface-low border border-border-hairline">
          {(
            [
              { id: 'general', label: 'Thông tin chung' },
              { id: 'gpp', label: 'GPP & Quy đổi' },
            ] as const
          ).map((tab) => (
            <button
              key={tab.id}
              type="button"
              onClick={() => setActiveTab(tab.id)}
              className={cn(
                'h-9 px-3 rounded-lg text-sm font-semibold transition-all cursor-pointer truncate',
                activeTab === tab.id
                  ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                  : 'text-outline hover:text-on-surface'
              )}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <FormErrorBanner message={formError} />

        {activeTab === 'general' && (
          <div className="space-y-3.5">
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Mã thuốc *</label>
                <input
                  type="text"
                  disabled={Boolean(selectedId) || !canEdit}
                  value={drugCode}
                  onChange={(e) => setDrugCode(e.target.value)}
                  placeholder="TH015"
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">ĐVT cơ bản *</label>
                <input
                  type="text"
                  disabled={!canEdit}
                  value={unit}
                  onChange={(e) => setUnit(e.target.value)}
                  placeholder="Hộp / Chai / Viên"
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Tên thuốc *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={drugName}
                onChange={(e) => setDrugName(e.target.value)}
                placeholder="Nhập tên thuốc..."
                className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
              />
            </div>

            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã vạch</label>
              <div className="flex gap-1.5">
                <input
                  type="text"
                  disabled={!canEdit}
                  value={barcode}
                  onChange={(e) => setBarcode(e.target.value)}
                  placeholder="8934567890123"
                  className="flex-1 h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                />
                {canEdit && (
                  <button
                    type="button"
                    onClick={() => setBarcode(generateEan13Barcode())}
                    title="Tự sinh mã vạch EAN-13"
                    className="h-10 px-3 rounded-lg bg-secondary-fixed text-primary text-xs font-semibold inline-flex items-center gap-1 hover:opacity-90 cursor-pointer shrink-0"
                  >
                    <Sparkles className="w-3.5 h-3.5" />
                    <span>Tự sinh</span>
                  </button>
                )}
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Nhóm thuốc *</label>
              <select
                disabled={!canEdit}
                value={drugGroupId}
                onChange={(e) => setDrugGroupId(Number(e.target.value))}
                className="w-full h-10 px-3 rounded-lg border border-input-border text-sm bg-surface-lowest"
              >
                <option value={0}>-- Chọn nhóm thuốc --</option>
                {activeCategories.map((c) => (
                  <option key={c.id} value={c.id}>{c.groupName}</option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hoạt chất chính *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={activeIngredient}
                onChange={(e) => setActiveIngredient(e.target.value)}
                placeholder="Nhập hoạt chất chính..."
                className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
              />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Giá niêm yết *</label>
                <input
                  type="number"
                  min={0}
                  disabled={!canEdit}
                  value={listPrice}
                  onChange={(e) => setListPrice(e.target.value)}
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Tồn tối thiểu *</label>
                <input
                  type="number"
                  min={0}
                  disabled={!canEdit}
                  value={minimumStockLevel}
                  onChange={(e) => setMinimumStockLevel(e.target.value)}
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                />
              </div>
            </div>

            {selectedId !== null && (
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Trạng thái</label>
                <div className="h-10 flex items-center">
                  <StatusBadge
                    label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'}
                    tone={selectedIsActive ? 'safe' : 'neutral'}
                  />
                </div>
              </div>
            )}

            <label className="inline-flex items-center gap-2 text-sm text-on-surface cursor-pointer pt-1">
              <input
                type="checkbox"
                disabled={!canEdit}
                checked={isReturnable}
                onChange={(e) => setIsReturnable(e.target.checked)}
              />
              <span>Cho phép đổi trả</span>
            </label>
          </div>
        )}

        {activeTab === 'gpp' && (
          <div className="space-y-3.5">
            <div className="p-3 rounded-lg bg-surface-low border border-border-hairline">
              <label className="inline-flex items-center gap-2 text-sm font-medium text-on-surface cursor-pointer">
                <input
                  type="checkbox"
                  disabled={!canEdit}
                  checked={isPrescriptionDrug}
                  onChange={(e) => setIsPrescriptionDrug(e.target.checked)}
                />
                <span>Thuốc kê đơn</span>
              </label>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Số đăng ký</label>
                <input type="text" disabled={!canEdit} value={registrationNumber} onChange={(e) => setRegistrationNumber(e.target.value)} placeholder="VD: VD-12345-21" className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data" />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Dạng bào chế</label>
                <input type="text" disabled={!canEdit} value={dosageForm} onChange={(e) => setDosageForm(e.target.value)} placeholder="Viên nén, Hỗn dịch..." className="w-full h-10 px-3 rounded-lg border border-input-border text-sm" />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hàm lượng</label>
                <input type="text" disabled={!canEdit} value={concentration} onChange={(e) => setConcentration(e.target.value)} placeholder="500mg, 250mg/5ml..." className="w-full h-10 px-3 rounded-lg border border-input-border text-sm" />
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hãng sản xuất</label>
                <input type="text" disabled={!canEdit} value={manufacturer} onChange={(e) => setManufacturer(e.target.value)} placeholder="DHG Pharma, Sanofi..." className="w-full h-10 px-3 rounded-lg border border-input-border text-sm" />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Điều kiện bảo quản</label>
              <input type="text" disabled={!canEdit} value={storageCondition} onChange={(e) => setStorageCondition(e.target.value)} placeholder="Nơi khô mát, dưới 30°C" className="w-full h-10 px-3 rounded-lg border border-input-border text-sm" />
            </div>

            <div className="border-t border-surface-container pt-3 space-y-2.5">
              <div className="flex items-center justify-between">
                <h4 className="text-xs font-bold text-on-surface">Quy đổi đơn vị tính đa cấp</h4>
                {selectedId !== null && <span className="text-xs text-outline">ĐVT gốc: {unit || '—'}</span>}
              </div>

              {selectedId === null ? (
                <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline text-sm text-outline">
                  Vui lòng lưu thuốc mới trước để cấu hình bảng đơn vị quy đổi.
                </div>
              ) : (
                <button
                  type="button"
                  onClick={() => setUnitModalOpen(true)}
                  className="w-full h-11 px-4 rounded-xl border border-primary/40 bg-secondary-fixed/50 text-primary text-base font-semibold inline-flex items-center justify-center gap-2 hover:bg-secondary-fixed active:scale-[0.99] transition-all cursor-pointer"
                >
                  <Layers className="w-4 h-4" />
                  <span>Mở bảng quy đổi đơn vị</span>
                </button>
              )}
            </div>
          </div>
        )}

        {canEdit && (
          <div className="flex gap-2.5 pt-2 border-t border-surface-container">
            <button
              type="button"
              disabled={saveMutation.isPending}
              onClick={() => {
                setFormError(null);
                saveMutation.mutate();
              }}
              className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
            >
              {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm thuốc'}
            </button>
            {selectedId && (
              <button
                type="button"
                onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
              >
                {selectedIsActive ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
                <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
              </button>
            )}
          </div>
        )}
      </div>
    </Modal>
  );
}
