import {
  ArrowRightCircle,
  CheckCircle,
  Printer,
  Save,
  Trash2,
  XCircle,
} from 'lucide-react';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { NumberInput } from '../../../components/ui/NumberInput';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { cn } from '../../../lib/cn';
import {
  getStatusMeta,
  type DrugDto,
  type PurchaseOrderStatus,
  type SupplierDto,
  type WorkingPurchaseOrderLine,
} from './purchaseOrderTypes';

interface PurchaseOrderDetailModalProps {
  open: boolean;
  onClose: () => void;
  selectedId: number | null;
  currentStatus: PurchaseOrderStatus;
  orderCode: string;
  onOrderCodeChange: (v: string) => void;
  documentDate: string;
  onDocumentDateChange: (v: string) => void;
  expectedDeliveryDate: string;
  onExpectedDeliveryDateChange: (v: string) => void;
  supplierId: number;
  onSupplierIdChange: (v: number) => void;
  notes: string;
  onNotesChange: (v: string) => void;
  lines: WorkingPurchaseOrderLine[];
  error: string | null;
  isEditable: boolean;
  totalEstimatedAmount: number;
  drugs: DrugDto[];
  suppliers: SupplierDto[];
  drugMap: Map<number, DrugDto>;
  lineDrugId: number;
  onSelectLineDrug: (drugId: number) => void;
  lineQty: number;
  onLineQtyChange: (v: number) => void;
  linePrice: number;
  onLinePriceChange: (v: number) => void;
  selectedPriceHint: string | null;
  onAddLine: () => void;
  onUpdateLineField: (
    idx: number,
    field: 'orderedQuantity' | 'estimatedUnitPrice',
    value: number
  ) => void;
  onRemoveLine: (idx: number) => void;
  canCreateImport: boolean;
  canCancel: boolean;
  isSaving: boolean;
  isApproving: boolean;
  isCancelling: boolean;
  onSaveDraft: () => void;
  onApprove: () => void;
  onCancelOrder: () => void;
  onCreateImportFromPo: () => void;
  onPrintOrder: () => void;
}

export function PurchaseOrderDetailModal(props: PurchaseOrderDetailModalProps) {
  const {
    open,
    onClose,
    selectedId,
    currentStatus,
    orderCode,
    onOrderCodeChange,
    documentDate,
    onDocumentDateChange,
    expectedDeliveryDate,
    onExpectedDeliveryDateChange,
    supplierId,
    onSupplierIdChange,
    notes,
    onNotesChange,
    lines,
    error,
    isEditable,
    totalEstimatedAmount,
    drugs,
    suppliers,
    drugMap,
    lineDrugId,
    onSelectLineDrug,
    lineQty,
    onLineQtyChange,
    linePrice,
    onLinePriceChange,
    selectedPriceHint,
    onAddLine,
    onUpdateLineField,
    onRemoveLine,
    canCreateImport,
    canCancel,
    isSaving,
    isApproving,
    isCancelling,
    onSaveDraft,
    onApprove,
    onCancelOrder,
    onCreateImportFromPo,
    onPrintOrder,
  } = props;

  const currentStatusMeta = getStatusMeta(currentStatus);

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={selectedId ? `Chi tiết Đơn đặt hàng ${orderCode}` : 'Soạn Đơn đặt hàng mới'}
      maxWidthClass="max-w-5xl"
    >
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-surface-container pb-3">
          <div className="flex items-center gap-2">
            <h3 className="font-headline text-sm font-bold text-on-surface">
              {selectedId ? `Đơn đặt hàng #${selectedId}` : 'Soạn đơn đặt hàng mới'}
            </h3>
            <StatusBadge
              label={currentStatusMeta.label}
              tone={currentStatusMeta.tone}
            />
          </div>
          <div className="font-mono-data text-base font-bold text-primary">
            Tổng dự kiến: {formatVnd(totalEstimatedAmount)}
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={lines.length === 0}
            onClick={onPrintOrder}
            className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <Printer className="w-3.5 h-3.5 text-primary" />
            <span>In đơn đặt hàng</span>
          </button>

          {canCreateImport && (
            <button
              type="button"
              onClick={onCreateImportFromPo}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-emerald-600 text-white text-xs font-semibold hover:bg-emerald-700 cursor-pointer"
            >
              <ArrowRightCircle className="w-3.5 h-3.5" />
              <span>Tạo phiếu nhập từ đơn đặt</span>
            </button>
          )}
        </div>

        <FormErrorBanner message={error} />

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Mã đơn đặt *
            </label>
            <input
              type="text"
              disabled={!isEditable}
              value={orderCode}
              onChange={(e) => onOrderCodeChange(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
            />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Ngày lập đơn *
            </label>
            <DateInputVi
              disabled={!isEditable}
              value={documentDate}
              onChange={onDocumentDateChange}
              className="w-full"
            />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Ngày giao dự kiến
            </label>
            <DateInputVi
              disabled={!isEditable}
              value={expectedDeliveryDate}
              onChange={onExpectedDeliveryDateChange}
              className="w-full"
            />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Nhà cung cấp *
            </label>
            <select
              disabled={!isEditable}
              value={supplierId}
              onChange={(e) => onSupplierIdChange(Number(e.target.value))}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
            >
              <option value={0}>-- Chọn NCC --</option>
              {suppliers.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.supplierName}
                </option>
              ))}
            </select>
          </div>
        </div>

        {isEditable && (
          <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline space-y-2.5">
            <div className="text-[11px] font-bold uppercase text-primary">
              Thêm dòng thuốc đặt hàng
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
              <select
                value={lineDrugId}
                onChange={(e) => onSelectLineDrug(Number(e.target.value))}
                className="sm:col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
              >
                <option value={0}>-- Chọn thuốc --</option>
                {drugs.map((d) => (
                  <option key={d.drugId} value={d.drugId}>
                    {d.drugCode} - {d.drugName} ({d.unit})
                  </option>
                ))}
              </select>
              <NumberInput
                min={1}
                fallbackValue={1}
                value={lineQty}
                onValueChange={onLineQtyChange}
                placeholder="SL đặt"
                className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
              />
              <NumberInput
                min={0}
                value={linePrice}
                onValueChange={onLinePriceChange}
                placeholder="Đơn giá dự kiến"
                className="sm:col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
              />
              <button
                type="button"
                onClick={onAddLine}
                className="sm:col-span-2 h-8 rounded bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
              >
                + Thêm
              </button>
            </div>
            {selectedPriceHint && (
              <div className="text-[11px] text-outline">
                Đơn giá dự kiến:{' '}
                <span className="font-medium text-primary">{selectedPriceHint}</span>
              </div>
            )}
          </div>
        )}

        <div className="border border-border-hairline rounded-lg overflow-x-auto">
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="bg-surface-low text-outline uppercase text-[10px]">
                <th className="py-2 px-3">Thuốc</th>
                <th className="py-2 px-3 text-right">SL đặt</th>
                <th className="py-2 px-3 text-right">Đã nhận</th>
                <th className="py-2 px-3 text-right">Còn lại</th>
                <th className="py-2 px-3 text-right">Đơn giá dự kiến</th>
                <th className="py-2 px-3 text-right">Thành tiền</th>
                {isEditable && <th className="py-2 px-2" />}
              </tr>
            </thead>
            <tbody className="divide-y divide-surface-container">
              {lines.length === 0 ? (
                <tr>
                  <td
                    colSpan={isEditable ? 7 : 6}
                    className="py-6 text-center text-outline"
                  >
                    Chưa có dòng thuốc nào trong đơn đặt hàng.
                  </td>
                </tr>
              ) : (
                lines.map((l, idx) => {
                  const drug = drugMap.get(l.drugId);
                  const remaining = Math.max(
                    0,
                    l.orderedQuantity - l.receivedQuantity
                  );
                  const lineTotal = l.orderedQuantity * l.estimatedUnitPrice;
                  return (
                    <tr key={`${l.drugId}-${idx}`}>
                      <td className="py-2 px-3 font-medium">
                        {drug
                          ? `${drug.drugCode} - ${drug.drugName}`
                          : `Thuốc #${l.drugId}`}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">
                        {isEditable ? (
                          <NumberInput
                            min={1}
                            fallbackValue={1}
                            value={l.orderedQuantity}
                            onValueChange={(val) =>
                              onUpdateLineField(idx, 'orderedQuantity', Math.max(1, val))
                            }
                            className="w-20 h-7 px-1.5 text-right rounded border border-input-border bg-surface-lowest font-mono-data text-xs"
                          />
                        ) : (
                          formatNumber(l.orderedQuantity)
                        )}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data text-emerald-700">
                        {formatNumber(l.receivedQuantity)}
                      </td>
                      <td
                        className={cn(
                          'py-2 px-3 text-right font-mono-data font-semibold',
                          remaining > 0 ? 'text-amber-700' : 'text-outline'
                        )}
                      >
                        {formatNumber(remaining)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data">
                        {isEditable ? (
                          <NumberInput
                            min={0}
                            value={l.estimatedUnitPrice}
                            onValueChange={(val) =>
                              onUpdateLineField(idx, 'estimatedUnitPrice', Math.max(0, val))
                            }
                            className="w-28 h-7 px-1.5 text-right rounded border border-input-border bg-surface-lowest font-mono-data text-xs"
                          />
                        ) : (
                          formatVnd(l.estimatedUnitPrice)
                        )}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">
                        {formatVnd(lineTotal)}
                      </td>
                      {isEditable && (
                        <td className="py-2 px-2 text-center">
                          <button
                            type="button"
                            onClick={() => onRemoveLine(idx)}
                            className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                          >
                            <Trash2 className="w-3.5 h-3.5" />
                          </button>
                        </td>
                      )}
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <div>
          <label className="block text-[11px] font-semibold mb-1">
            Ghi chú đơn đặt hàng
          </label>
          <input
            type="text"
            disabled={!isEditable}
            value={notes}
            onChange={(e) => onNotesChange(e.target.value)}
            className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
          />
        </div>

        <div className="flex flex-wrap gap-2 pt-1">
          {isEditable && (
            <>
              <button
                type="button"
                disabled={isSaving}
                onClick={onSaveDraft}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50"
              >
                <Save className="w-3.5 h-3.5 text-primary" />
                <span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
              </button>
              {selectedId && (
                <button
                  type="button"
                  disabled={isApproving}
                  onClick={onApprove}
                  className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
                >
                  <CheckCircle className="w-3.5 h-3.5" />
                  <span>Duyệt đơn đặt</span>
                </button>
              )}
            </>
          )}

          {canCancel && (
            <button
              type="button"
              disabled={isCancelling}
              onClick={onCancelOrder}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50"
            >
              <XCircle className="w-3.5 h-3.5" />
              <span>Hủy đơn</span>
            </button>
          )}
        </div>
      </div>
    </Modal>
  );
}
