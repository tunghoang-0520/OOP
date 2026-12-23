import { AlertTriangle, Boxes, Calendar, FileBarChart2, FileSpreadsheet, Lock, Trash2, Truck } from 'lucide-react';
import { cn } from '../../../lib/cn';
import { formatDate, formatNumber, formatVnd, translateBatchStatus, type BatchStatus } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge, type BadgeTone } from '../../../components/ui/StatusBadge';

export interface BatchDetailItem {
  row: {
    batchId: number;
    drugId: number;
    drugCode: string;
    drugName: string;
    activeIngredient: string;
    unit: string;
    importReceiptId: number;
    importReceiptCode: string;
    importDate: string;
    supplierCode: string;
    supplierName: string;
    batchNumber: string;
    manufactureDate: string;
    expiryDate: string;
    initialQuantity: number;
    quantityOnHand: number;
    historicalCostPrice: number;
    listPrice: number;
    status: BatchStatus;
    minimumStockLevel: number;
  };
  daysRemaining: number;
  soldOrUsedQuantity: number;
  isNearExpiry: boolean;
  isExpired: boolean;
  stockValue: number;
  isLockedForSale?: boolean;
}

interface BatchFefoDetailModalProps {
  open: boolean;
  onClose: () => void;
  item: BatchDetailItem | null;
  warningDays: number;
  canDispose: boolean;
  onGoToDisposal: () => void;
  onGoToBc01: () => void;
}

export function BatchFefoDetailModal({
  open,
  onClose,
  item,
  warningDays,
  canDispose,
  onGoToDisposal,
  onGoToBc01,
}: BatchFefoDetailModalProps) {
  if (!item) return null;

  const { row } = item;
  const stockPct = row.initialQuantity > 0
    ? Math.max(0, Math.min(100, Math.round((row.quantityOnHand / row.initialQuantity) * 100)))
    : 0;
  const usedPct = 100 - stockPct;

  // Compute shelf-life elapsed progress between manufactureDate and expiryDate
  const mfgMs = new Date(row.manufactureDate).getTime();
  const expMs = new Date(row.expiryDate).getTime();
  const totalLifeDays = Math.max(1, Math.round((expMs - mfgMs) / 86_400_000));
  const elapsedPct = item.isExpired
    ? 100
    : Math.max(0, Math.min(100, Math.round(((totalLifeDays - Math.max(0, item.daysRemaining)) / totalLifeDays) * 100)));

  const statusTone: BadgeTone =
    row.status === 'Disposed'
      ? 'neutral'
      : item.isExpired
        ? 'danger'
        : item.isNearExpiry
          ? 'warning'
          : row.status === 'Depleted'
            ? 'neutral'
            : 'safe';

  const countdownLabel = item.isExpired
    ? `Đã quá hạn ${formatNumber(Math.abs(item.daysRemaining))} ngày`
    : `Còn ${formatNumber(Math.max(0, item.daysRemaining))} ngày đến HSD`;

  const shelfBarColor = item.isExpired
    ? 'bg-rose-500'
    : item.isNearExpiry
      ? 'bg-amber-500'
      : 'bg-emerald-500';

  const stockBarColor = stockPct <= 15
    ? 'bg-rose-500'
    : stockPct <= 40
      ? 'bg-amber-500'
      : 'bg-primary';

  const potentialMargin = row.listPrice - row.historicalCostPrice;
  const marginPct = row.listPrice > 0 ? Math.round((potentialMargin / row.listPrice) * 100) : 0;

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={`Chi tiết Lô thuốc ${row.batchNumber}`}
      subtitle={`${row.drugCode} • ${row.drugName}`}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        {/* Header Summary Banner */}
        <div
          className={cn(
            'rounded-xl border p-4 flex flex-wrap items-start justify-between gap-3',
            item.isExpired
              ? 'bg-rose-50/80 border-rose-200'
              : item.isNearExpiry
                ? 'bg-amber-50/80 border-amber-200'
                : 'bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest border-teal-200/70'
          )}
        >
          <div className="flex items-start gap-3 min-w-0">
            <div
              className={cn(
                'w-10 h-10 rounded-xl flex items-center justify-center shrink-0',
                item.isExpired
                  ? 'bg-rose-100 text-error'
                  : item.isNearExpiry
                    ? 'bg-amber-100 text-amber-800'
                    : 'bg-primary/10 text-primary'
              )}
            >
              <Boxes className="w-5 h-5" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono-data text-sm font-bold text-primary bg-white px-2 py-0.5 rounded border border-border-hairline">
                  {row.batchNumber}
                </span>
                <StatusBadge label={translateBatchStatus(row.status)} tone={statusTone} />
                {item.isLockedForSale && (
                  <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-rose-100 border border-rose-200 text-rose-800 text-[10.5px] font-bold">
                    <Lock className="w-3 h-3" /> Khóa bán FEFO
                  </span>
                )}
              </div>
              <div className="text-sm font-bold text-on-surface mt-1.5">{row.drugName}</div>
              <div className="text-xs text-outline mt-0.5">
                Hoạt chất: <span className="text-on-surface-variant font-medium">{row.activeIngredient || '—'}</span>
              </div>
            </div>
          </div>

          <div className="text-right shrink-0">
            <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Giá trị tồn vốn</div>
            <div className="font-mono-data text-lg font-bold text-primary leading-tight">
              {formatVnd(item.stockValue)}
            </div>
          </div>
        </div>

        {/* Shelf-Life Timeline */}
        <div className="p-4 rounded-xl bg-surface-lowest border border-border-hairline space-y-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span className="inline-flex items-center gap-1.5 text-xs font-bold text-on-surface">
              <Calendar className="w-4 h-4 text-primary" /> Vòng đời hạn sử dụng (FEFO)
            </span>
            <span
              className={cn(
                'inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-[11px] font-bold border',
                item.isExpired
                  ? 'bg-rose-50 text-rose-700 border-rose-200'
                  : item.isNearExpiry
                    ? 'bg-amber-50 text-amber-800 border-amber-200'
                    : 'bg-emerald-50 text-emerald-700 border-emerald-200'
              )}
            >
              {(item.isExpired || item.isNearExpiry) && <AlertTriangle className="w-3 h-3" />}
              {countdownLabel}
            </span>
          </div>

          <div className="w-full h-2.5 rounded-full bg-surface-container overflow-hidden">
            <div
              className={cn('h-full rounded-full transition-all duration-300', shelfBarColor)}
              style={{ width: `${elapsedPct}%` }}
            />
          </div>

          <div className="flex items-center justify-between text-[11px] text-outline font-mono-data">
            <span>NSX: <strong className="text-on-surface">{formatDate(row.manufactureDate)}</strong></span>
            <span>Ngưỡng cảnh báo: <strong className="text-on-surface">{warningDays} ngày</strong></span>
            <span>HSD: <strong className={item.isExpired ? 'text-error' : 'text-on-surface'}>{formatDate(row.expiryDate)}</strong></span>
          </div>
        </div>

        {/* Stock Consumption Progress */}
        <div className="p-4 rounded-xl bg-surface-lowest border border-border-hairline space-y-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span className="text-xs font-bold text-on-surface">Tỷ lệ tồn kho lô hàng</span>
            <span className="font-mono-data text-xs font-bold text-primary">
              {formatNumber(row.quantityOnHand)} / {formatNumber(row.initialQuantity)} {row.unit} ({stockPct}%)
            </span>
          </div>
          <div className="w-full h-2.5 rounded-full bg-surface-container overflow-hidden">
            <div
              className={cn('h-full rounded-full transition-all duration-300', stockBarColor)}
              style={{ width: `${stockPct}%` }}
            />
          </div>
          <div className="grid grid-cols-3 gap-2 pt-1 text-xs">
            <div className="rounded-lg bg-surface-low p-2.5 border border-border-hairline">
              <div className="text-[10.5px] text-outline">SL nhập ban đầu</div>
              <div className="font-mono-data font-bold text-on-surface mt-0.5">{formatNumber(row.initialQuantity)} {row.unit}</div>
            </div>
            <div className="rounded-lg bg-surface-low p-2.5 border border-border-hairline">
              <div className="text-[10.5px] text-outline">Đã xuất / bán ({usedPct}%)</div>
              <div className="font-mono-data font-bold text-on-surface mt-0.5">{formatNumber(item.soldOrUsedQuantity)} {row.unit}</div>
            </div>
            <div className="rounded-lg bg-teal-50/70 p-2.5 border border-teal-200/70">
              <div className="text-[10.5px] text-teal-800">Tồn khả dụng</div>
              <div className="font-mono-data font-bold text-primary mt-0.5">{formatNumber(row.quantityOnHand)} {row.unit}</div>
            </div>
          </div>
        </div>

        {/* Financial & Traceability Grid */}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
          <div className="rounded-xl bg-surface-low p-3.5 border border-border-hairline space-y-2">
            <div className="inline-flex items-center gap-1.5 text-[10.5px] font-bold uppercase tracking-wider text-outline">
              <FileSpreadsheet className="w-3.5 h-3.5 text-primary" /> Nguồn gốc nhập kho
            </div>
            <div className="flex justify-between gap-2">
              <span className="text-outline">Phiếu nhập gốc:</span>
              <span className="font-mono-data font-bold text-primary">{row.importReceiptCode}</span>
            </div>
            <div className="flex justify-between gap-2">
              <span className="text-outline">Ngày nhập kho:</span>
              <span className="font-mono-data font-semibold text-on-surface">{formatDate(row.importDate)}</span>
            </div>
            <div className="flex items-start justify-between gap-2 pt-1 border-t border-surface-container">
              <span className="inline-flex items-center gap-1 text-outline shrink-0">
                <Truck className="w-3 h-3" /> NCC:
              </span>
              <span className="text-right font-semibold text-on-surface">
                {row.supplierName} <span className="font-mono-data text-outline">({row.supplierCode})</span>
              </span>
            </div>
          </div>

          <div className="rounded-xl bg-surface-low p-3.5 border border-border-hairline space-y-2">
            <div className="text-[10.5px] font-bold uppercase tracking-wider text-outline">
              Chỉ số giá &amp; biên lợi nhuận dự kiến
            </div>
            <div className="flex justify-between gap-2">
              <span className="text-outline">Giá vốn lịch sử:</span>
              <span className="font-mono-data font-semibold text-on-surface">{formatVnd(row.historicalCostPrice)}</span>
            </div>
            <div className="flex justify-between gap-2">
              <span className="text-outline">Giá niêm yết bán:</span>
              <span className="font-mono-data font-semibold text-primary">{formatVnd(row.listPrice)}</span>
            </div>
            <div className="flex justify-between gap-2 pt-1 border-t border-surface-container">
              <span className="text-outline">Biên gộp / {row.unit}:</span>
              <span className={cn('font-mono-data font-bold', potentialMargin >= 0 ? 'text-emerald-700' : 'text-error')}>
                {formatVnd(potentialMargin)} ({marginPct}%)
              </span>
            </div>
          </div>
        </div>

        {/* Footer Actions */}
        <div className="flex flex-wrap items-center gap-2 pt-2 border-t border-surface-container">
          {canDispose && (item.isExpired || item.isNearExpiry) && row.status !== 'Disposed' && (
            <button
              type="button"
              onClick={() => {
                onClose();
                onGoToDisposal();
              }}
              className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer transition-colors"
            >
              <Trash2 className="w-3.5 h-3.5" />
              <span>Lập biên bản xuất hủy</span>
            </button>
          )}
          <button
            type="button"
            onClick={() => {
              onClose();
              onGoToBc01();
            }}
            className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary/40 hover:text-primary text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
          >
            <FileBarChart2 className="w-3.5 h-3.5" />
            <span>Mở báo cáo BC01</span>
          </button>
          <button
            type="button"
            onClick={onClose}
            className="ml-auto h-9 px-4 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer transition-colors"
          >
            Đóng
          </button>
        </div>
      </div>
    </Modal>
  );
}
