import {
  AlertTriangle,
  ArrowUpCircle,
  Barcode,
  Boxes,
  CheckCircle2,
  Edit3,
  Factory,
  FileBadge2,
  FlaskConical,
  Layers,
  MapPin,
  PackageCheck,
  Pill,
  RotateCcw,
  ShieldAlert,
  ThermometerSnowflake,
} from 'lucide-react';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { cn } from '../../../lib/cn';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { formatMultiLevelStock, type DrugUnitConversionDto } from '../useInventoryRules';
import type { DrugSummaryDto } from '../catalog/catalogTypes';

export interface DrugDetailModalProps {
  open: boolean;
  onClose: () => void;
  drug: DrugSummaryDto | null;
  conversions: DrugUnitConversionDto[];
  canEdit: boolean;
  onEdit: (drug: DrugSummaryDto) => void;
  onOpenUnitModal: (drug: DrugSummaryDto) => void;
  onNavigateBatches: () => void;
}

interface InfoFieldProps {
  label: string;
  value: string;
  icon: React.ReactNode;
  mono?: boolean;
}

function InfoField({ label, value, icon, mono = false }: InfoFieldProps) {
  return (
    <div className="rounded-lg border border-border-hairline bg-surface-lowest px-3 py-2.5 flex items-start gap-2.5">
      <div className="w-7 h-7 rounded-md bg-teal-50 text-primary flex items-center justify-center shrink-0 mt-0.5">
        {icon}
      </div>
      <div className="min-w-0">
        <div className="text-[10.5px] font-semibold uppercase tracking-wide text-outline">{label}</div>
        <div className={cn('text-xs font-semibold text-on-surface mt-0.5 break-words', mono && 'font-mono-data')}>
          {value}
        </div>
      </div>
    </div>
  );
}

/**
 * Read-only clinical GPP detail modal for inspecting a drug's stock health, profile, and unit hierarchy.
 */
export function DrugDetailModal({
  open,
  onClose,
  drug,
  conversions,
  canEdit,
  onEdit,
  onOpenUnitModal,
  onNavigateBatches,
}: DrugDetailModalProps) {
  if (!drug) return null;

  const isOut = drug.totalAvailableStock <= 0;
  const isBelowMin = drug.totalAvailableStock <= drug.minimumStockLevel;
  const hasMax = drug.maximumStockLevel != null && drug.maximumStockLevel > 0;
  const isOverMax = !isBelowMin && hasMax && drug.totalAvailableStock > (drug.maximumStockLevel ?? 0);

  const gaugeMax = hasMax
    ? Math.max(drug.maximumStockLevel as number, drug.totalAvailableStock, 1)
    : Math.max(drug.minimumStockLevel * 3, drug.totalAvailableStock, 100);
  const stockPercent = Math.min(100, Math.max(0, (drug.totalAvailableStock / gaugeMax) * 100));
  const minMarkerPercent = Math.min(95, Math.max(4, (drug.minimumStockLevel / gaugeMax) * 100));

  const sortedConversions = [...conversions]
    .filter((u) => u.unitName.trim().length > 0 && u.conversionFactor >= 1)
    .sort((a, b) => b.conversionFactor - a.conversionFactor);

  const multiLevelText = formatMultiLevelStock(drug.totalAvailableStock, drug.unit, conversions);

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={`Hồ sơ thuốc ${drug.drugCode}`}
      maxWidthClass="max-w-3xl"
    >
      <div className="space-y-4">
        {/* Clinical header banner */}
        <div className="rounded-xl border border-teal-200/80 bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest p-4 flex flex-wrap items-start justify-between gap-4">
          <div className="flex items-start gap-3 min-w-0 flex-1">
            <div className="w-11 h-11 rounded-xl bg-primary text-white flex items-center justify-center shrink-0 shadow-sm">
              <Pill className="w-5 h-5" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono-data text-sm font-bold text-primary">{drug.drugCode}</span>
                <span
                  className={cn(
                    'inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[11px] font-bold border',
                    drug.isPrescriptionDrug
                      ? 'bg-rose-50 text-rose-700 border-rose-200'
                      : 'bg-sky-50 text-sky-700 border-sky-200',
                  )}
                >
                  {drug.isPrescriptionDrug ? (
                    <>
                      <ShieldAlert className="w-3 h-3" /> Rx (Kê đơn)
                    </>
                  ) : (
                    'OTC (Không kê đơn)'
                  )}
                </span>
                <StatusBadge
                  label={drug.isActive ? 'Đang kinh doanh' : 'Đã khóa'}
                  tone={drug.isActive ? 'safe' : 'neutral'}
                  dot
                />
              </div>
              <h3 className="text-base font-bold text-on-surface mt-1 leading-snug">{drug.drugName}</h3>
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-on-surface-variant mt-1">
                <span>Hoạt chất: <strong>{drug.activeIngredient}</strong></span>
                {drug.barcode && (
                  <span className="inline-flex items-center gap-1 font-mono-data text-[11px] text-outline">
                    <Barcode className="w-3.5 h-3.5" /> {drug.barcode}
                  </span>
                )}
              </div>
            </div>
          </div>

          <div className="text-right shrink-0">
            <div className="text-[10.5px] font-bold uppercase tracking-wider text-outline">Giá bán niêm yết</div>
            <div className="font-mono-data text-xl font-bold text-primary leading-tight">
              {formatVnd(drug.listPrice)}
            </div>
            <div className="text-[11px] text-outline">Đơn vị cơ bản: <strong>{drug.unit}</strong></div>
          </div>
        </div>

        {/* Stock health gauge */}
        <div className="rounded-xl border border-border-hairline bg-surface-low p-4 space-y-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <div className="text-[11px] font-bold uppercase tracking-wider text-outline">
                Định mức tồn kho khả dụng
              </div>
              <div className="flex flex-wrap items-baseline gap-2 mt-0.5">
                <span
                  className={cn(
                    'font-mono-data text-lg font-bold',
                    isBelowMin ? 'text-error' : isOverMax ? 'text-amber-700' : 'text-emerald-700',
                  )}
                >
                  {formatNumber(drug.totalAvailableStock)} {drug.unit}
                </span>
                {multiLevelText && (
                  <span className="text-xs font-medium text-on-surface-variant">({multiLevelText})</span>
                )}
              </div>
            </div>
            <div>
              {isBelowMin ? (
                <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-rose-50 border border-rose-200 text-rose-700 text-xs font-bold">
                  <AlertTriangle className="w-3.5 h-3.5" /> {isOut ? 'Hết tồn kho' : 'Dưới định mức Min'}
                </span>
              ) : isOverMax ? (
                <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-amber-50 border border-amber-200 text-amber-800 text-xs font-bold">
                  <ArrowUpCircle className="w-3.5 h-3.5" /> Vượt định mức Max
                </span>
              ) : (
                <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-emerald-50 border border-emerald-200 text-emerald-700 text-xs font-bold">
                  <PackageCheck className="w-3.5 h-3.5" /> Trong ngưỡng an toàn
                </span>
              )}
            </div>
          </div>

          <div className="relative h-3 rounded-full bg-surface-container overflow-hidden">
            <div
              className={cn(
                'h-full rounded-full transition-all duration-300',
                isBelowMin ? 'bg-rose-500' : isOverMax ? 'bg-amber-500' : 'bg-emerald-500',
              )}
              style={{ width: `${stockPercent}%` }}
            />
            {drug.minimumStockLevel > 0 && (
              <div
                title={`Định mức tối thiểu: ${formatNumber(drug.minimumStockLevel)} ${drug.unit}`}
                className="absolute top-0 bottom-0 w-0.5 bg-slate-800/70"
                style={{ left: `${minMarkerPercent}%` }}
              />
            )}
          </div>

          <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] font-mono-data text-outline">
            <span>Min: <strong className="text-on-surface">{formatNumber(drug.minimumStockLevel)}</strong> {drug.unit}</span>
            <span>
              Max:{' '}
              <strong className="text-on-surface">
                {hasMax ? `${formatNumber(drug.maximumStockLevel as number)} ${drug.unit}` : 'Không giới hạn'}
              </strong>
            </span>
          </div>
        </div>

        {/* GPP clinical profile grid */}
        <div className="space-y-2">
          <div className="text-[11px] font-bold uppercase tracking-wider text-outline">
            Thông tin lâm sàng &amp; Bảo quản GPP
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2.5">
            <InfoField
              label="Hoạt chất chính"
              value={drug.activeIngredient}
              icon={<FlaskConical className="w-3.5 h-3.5" />}
            />
            <InfoField
              label="Dạng bào chế / Hàm lượng"
              value={[drug.dosageForm, drug.concentration].filter(Boolean).join(' • ') || 'Chưa cập nhật'}
              icon={<Pill className="w-3.5 h-3.5" />}
            />
            <InfoField
              label="Số đăng ký (SĐK)"
              value={drug.registrationNumber || 'Chưa cập nhật'}
              icon={<FileBadge2 className="w-3.5 h-3.5" />}
              mono
            />
            <InfoField
              label="Nhà sản xuất"
              value={drug.manufacturer || 'Chưa cập nhật'}
              icon={<Factory className="w-3.5 h-3.5" />}
            />
            <InfoField
              label="Điều kiện bảo quản"
              value={drug.storageCondition || 'Nhiệt độ phòng (15–30°C)'}
              icon={<ThermometerSnowflake className="w-3.5 h-3.5" />}
            />
            <InfoField
              label="Vị trí tủ / Kệ kho"
              value={drug.storageLocation || 'Chưa phân vị trí'}
              icon={<MapPin className="w-3.5 h-3.5" />}
            />
          </div>
          <div className="rounded-lg border border-border-hairline bg-surface-lowest px-3 py-2 flex items-center justify-between text-xs">
            <span className="inline-flex items-center gap-1.5 text-on-surface-variant font-medium">
              <RotateCcw className="w-3.5 h-3.5 text-primary" /> Chính sách đổi trả thuốc
            </span>
            <span
              className={cn(
                'inline-flex items-center gap-1 text-xs font-bold',
                drug.isReturnable !== false ? 'text-emerald-700' : 'text-error',
              )}
            >
              <CheckCircle2 className="w-3.5 h-3.5" />
              {drug.isReturnable !== false ? 'Cho phép khách đổi trả' : 'Không áp dụng đổi trả'}
            </span>
          </div>
        </div>

        {/* Visual unit conversion ladder */}
        <div className="space-y-2">
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wider text-outline inline-flex items-center gap-1.5">
              <Layers className="w-3.5 h-3.5 text-primary" /> Hệ thống quy đổi đơn vị tính
            </span>
            <button
              type="button"
              onClick={() => {
                onClose();
                onOpenUnitModal(drug);
              }}
              className="text-xs font-semibold text-primary hover:underline cursor-pointer"
            >
              {canEdit ? 'Cấu hình quy đổi' : 'Xem bảng quy đổi'}
            </button>
          </div>
          {sortedConversions.length > 0 ? (
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2.5">
              {sortedConversions.map((u, idx) => (
                <div
                  key={`${u.unitName}-${u.conversionFactor}`}
                  className={cn(
                    'rounded-lg border px-3 py-2.5 flex items-center justify-between gap-2',
                    u.isBaseUnit
                      ? 'border-teal-200 bg-teal-50/60'
                      : 'border-border-hairline bg-surface-lowest',
                  )}
                >
                  <div>
                    <div className="flex items-center gap-1.5">
                      <span className="w-5 h-5 rounded-full bg-primary/10 text-primary font-mono-data text-[10px] font-bold flex items-center justify-center">
                        {idx + 1}
                      </span>
                      <span className="text-xs font-bold text-on-surface">{u.unitName}</span>
                      {u.isBaseUnit && (
                        <span className="px-1.5 py-0.5 rounded bg-primary text-white text-[9.5px] font-bold">
                          Cơ bản
                        </span>
                      )}
                    </div>
                    <div className="text-[11px] text-outline font-mono-data mt-1">
                      = {formatNumber(u.conversionFactor)} {drug.unit}
                    </div>
                  </div>
                  <div className="text-right">
                    <div className="font-mono-data text-xs font-bold text-primary">
                      {formatVnd(u.sellingPrice)}
                    </div>
                    <div className="text-[10px] text-outline">/ {u.unitName}</div>
                  </div>
                </div>
              ))}
            </div>
          ) : (
            <div className="rounded-lg border border-dashed border-border-hairline bg-surface-low px-4 py-3 text-xs text-outline">
              Chưa thiết lập quy đổi đa cấp. Thuốc đang giao dịch theo đơn vị cơ bản{' '}
              <strong className="text-on-surface">{drug.unit}</strong> ({formatVnd(drug.listPrice)}).
            </div>
          )}
        </div>

        {/* Footer actions */}
        <div className="flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-border-hairline">
          <button
            type="button"
            onClick={() => {
              onClose();
              onNavigateBatches();
            }}
            className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface hover:border-primary hover:text-primary transition-colors cursor-pointer"
          >
            <Boxes className="w-3.5 h-3.5" /> Tra cứu Lô FEFO
          </button>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={onClose}
              className="h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface-variant hover:bg-surface-low transition-colors cursor-pointer"
            >
              Đóng
            </button>
            {canEdit && (
              <button
                type="button"
                onClick={() => {
                  onClose();
                  onEdit(drug);
                }}
                className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer shadow-sm"
              >
                <Edit3 className="w-3.5 h-3.5" /> Chỉnh sửa thông tin
              </button>
            )}
          </div>
        </div>
      </div>
    </Modal>
  );
}
