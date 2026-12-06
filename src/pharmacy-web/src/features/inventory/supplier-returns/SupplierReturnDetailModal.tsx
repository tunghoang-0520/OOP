import { Ban, CheckCircle, Printer, RotateCcw, Send, Trash2 } from 'lucide-react';
import {
  formatDate,
  formatNumber,
  formatVnd,
  translateDocumentStatus,
} from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { NumberInput } from '../../../components/ui/NumberInput';
import type {
  BatchManagementItemDto,
  BatchRowDto,
  ReturnLineDraft,
  SupplierDto,
  SupplierReturnReceiptDto,
} from './supplierReturnTypes';

interface SupplierReturnDetailModalProps {
  open: boolean;
  onClose: () => void;
  isAdmin: boolean;
  selectedReceipt: SupplierReturnReceiptDto | null;
  error: string | null;
  suppliers: SupplierDto[];
  supplierMap: Map<number, SupplierDto>;
  batchMap: Map<number, BatchRowDto>;
  selectedSupplier: SupplierDto | null;
  supplierBatches: BatchManagementItemDto[];
  returnCode: string;
  onReturnCodeChange: (v: string) => void;
  documentDate: string;
  onDocumentDateChange: (v: string) => void;
  supplierId: number;
  onSupplierChange: (id: number) => void;
  reason: string;
  onReasonChange: (v: string) => void;
  notes: string;
  onNotesChange: (v: string) => void;
  addBatchId: number;
  onSelectBatchToAdd: (id: number) => void;
  addQty: number;
  onAddQtyChange: (v: number) => void;
  addUnitPrice: number;
  onAddUnitPriceChange: (v: number) => void;
  lines: ReturnLineDraft[];
  draftTotalAmount: number;
  onAddLine: () => void;
  onRemoveLine: (idx: number) => void;
  isCreating: boolean;
  isCompleting: boolean;
  isCancelling: boolean;
  onCreate: () => void;
  onComplete: (id: number) => void;
  onCancel: (id: number) => void;
  onPrint: (receipt: SupplierReturnReceiptDto) => void;
}

export function SupplierReturnDetailModal(props: SupplierReturnDetailModalProps) {
  const {
    open,
    onClose,
    isAdmin,
    selectedReceipt,
    error,
    suppliers,
    supplierMap,
    batchMap,
    selectedSupplier,
    supplierBatches,
    returnCode,
    onReturnCodeChange,
    documentDate,
    onDocumentDateChange,
    supplierId,
    onSupplierChange,
    reason,
    onReasonChange,
    notes,
    onNotesChange,
    addBatchId,
    onSelectBatchToAdd,
    addQty,
    onAddQtyChange,
    addUnitPrice,
    onAddUnitPriceChange,
    lines,
    draftTotalAmount,
    onAddLine,
    onRemoveLine,
    isCreating,
    isCompleting,
    isCancelling,
    onCreate,
    onComplete,
    onCancel,
    onPrint,
  } = props;

  const isViewMode = selectedReceipt !== null;

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={isViewMode ? `Chi tiết phiếu: ${selectedReceipt.returnCode}` : 'Lập phiếu xuất trả NCC'}
      maxWidthClass="max-w-4xl"
    >
      <div className="space-y-4">
        <div className="flex items-center justify-between border-b border-surface-container pb-3">
          <div className="flex items-center gap-2">
            <RotateCcw className="w-4 h-4 text-primary" />
            <h3 className="font-headline text-sm font-bold text-on-surface">
              {isViewMode ? `Chi tiết phiếu: ${selectedReceipt.returnCode}` : 'Lập phiếu xuất trả NCC'}
            </h3>
          </div>
          {isViewMode && (
            <StatusBadge
              label={translateDocumentStatus(selectedReceipt.status)}
              tone={
                selectedReceipt.status === 'Completed'
                  ? 'safe'
                  : selectedReceipt.status === 'Cancelled'
                    ? 'danger'
                    : 'mint'
              }
            />
          )}
        </div>

        <FormErrorBanner message={error} />

        {isViewMode ? (
          <div className="space-y-4">
            <div className="grid grid-cols-2 gap-3 text-xs bg-surface-low p-3.5 rounded-lg border border-border-hairline">
              <div>
                <span className="text-on-surface-variant block text-[11px]">Mã phiếu trả</span>
                <span className="font-mono-data font-bold text-primary">{selectedReceipt.returnCode}</span>
              </div>
              <div>
                <span className="text-on-surface-variant block text-[11px]">Ngày chứng từ</span>
                <span className="font-mono-data font-semibold">{formatDate(selectedReceipt.documentDate)}</span>
              </div>
              <div className="col-span-2">
                <span className="text-on-surface-variant block text-[11px]">Nhà cung cấp</span>
                <span className="font-semibold">
                  {supplierMap.get(selectedReceipt.supplierId)?.supplierName ||
                    selectedReceipt.supplierName ||
                    `NCC #${selectedReceipt.supplierId}`}
                </span>
              </div>
              <div className="col-span-2">
                <span className="text-on-surface-variant block text-[11px]">Lý do xuất trả</span>
                <span>{selectedReceipt.reason}</span>
              </div>
              {selectedReceipt.notes && (
                <div className="col-span-2">
                  <span className="text-on-surface-variant block text-[11px]">Ghi chú</span>
                  <span>{selectedReceipt.notes}</span>
                </div>
              )}
            </div>

            <div className="border border-border-hairline rounded-lg overflow-hidden">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px]">
                    <th className="py-2 px-3">Lô thuốc</th>
                    <th className="py-2 px-3 text-right">SL Trả</th>
                    <th className="py-2 px-3 text-right">Đơn giá trả</th>
                    <th className="py-2 px-3 text-right">Thành tiền</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {selectedReceipt.items.map((item, idx) => {
                    const resolvedBatchId = item.drugBatchId ?? item.batchId ?? 0;
                    const b = batchMap.get(resolvedBatchId);
                    const batchNo = item.batchNumber || b?.batchNumber || `#${resolvedBatchId}`;
                    const drugName = item.drugName || b?.drugName || '';
                    const lineTotal = item.lineTotal ?? item.quantity * item.unitReturnPrice;
                    return (
                      <tr key={`${resolvedBatchId}-${idx}`}>
                        <td className="py-2 px-3">
                          <span className="font-mono-data font-bold text-primary mr-1.5">{batchNo}</span>
                          <span>{drugName}</span>
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">
                          {formatNumber(item.quantity)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data">
                          {formatVnd(item.unitReturnPrice)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold text-on-surface">
                          {formatVnd(lineTotal)}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            <div className="flex items-center justify-between p-3 rounded-lg bg-surface-low border border-border-hairline">
              <span className="text-xs font-semibold text-on-surface-variant">Tổng tiền xuất trả:</span>
              <span className="font-mono-data text-base font-bold text-primary">
                {formatVnd(selectedReceipt.totalReturnAmount)}
              </span>
            </div>

            {(selectedReceipt.status === 'Draft' || selectedReceipt.status === 'Completed') && (
              <div className="flex flex-wrap gap-2 pt-1">
                {selectedReceipt.status === 'Draft' && (
                  <button
                    type="button"
                    disabled={isCompleting}
                    onClick={() => onComplete(selectedReceipt.id)}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
                  >
                    <CheckCircle className="w-3.5 h-3.5" />
                    <span>{isCompleting ? 'Đang hoàn tất...' : 'Hoàn tất xuất trả'}</span>
                  </button>
                )}
                <button
                  type="button"
                  onClick={() => onPrint(selectedReceipt)}
                  className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer"
                >
                  <Printer className="w-3.5 h-3.5 text-primary" />
                  <span>In phiếu trả NCC</span>
                </button>
                {isAdmin && (
                  <button
                    type="button"
                    disabled={isCancelling}
                    onClick={() => onCancel(selectedReceipt.id)}
                    className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50"
                  >
                    <Ban className="w-3.5 h-3.5" />
                    <span>Hủy phiếu (Admin, 24h)</span>
                  </button>
                )}
              </div>
            )}
          </div>
        ) : (
          <div className="space-y-3.5">
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                  Mã phiếu trả *
                </label>
                <input
                  type="text"
                  value={returnCode}
                  onChange={(e) => onReturnCodeChange(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                  Ngày chứng từ
                </label>
                <DateInputVi value={documentDate} onChange={onDocumentDateChange} className="w-full" />
              </div>
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                Nhà cung cấp *
              </label>
              <select
                value={supplierId}
                onChange={(e) => onSupplierChange(Number(e.target.value))}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
              >
                <option value={0}>-- Chọn nhà cung cấp --</option>
                {suppliers.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.supplierName} (Nợ: {formatVnd(s.currentDebt)})
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                Lý do xuất trả *
              </label>
              <input
                type="text"
                value={reason}
                onChange={(e) => onReasonChange(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
              />
            </div>

            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">
                Ghi chú
              </label>
              <input
                type="text"
                value={notes}
                onChange={(e) => onNotesChange(e.target.value)}
                placeholder="Ghi chú thêm (tùy chọn)..."
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
              />
            </div>

            <div className="p-3 rounded-lg bg-surface-low border border-border-hairline space-y-2">
              <div className="text-[11px] font-semibold text-on-surface-variant">
                Thêm lô thuốc xuất trả{' '}
                {selectedSupplier ? `của ${selectedSupplier.supplierName}` : '(chọn NCC trước)'}
              </div>
              <select
                disabled={supplierId === 0}
                value={addBatchId}
                onChange={(e) => onSelectBatchToAdd(Number(e.target.value))}
                className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs disabled:bg-surface-container/60 disabled:text-outline"
              >
                <option value={0}>
                  {supplierId === 0
                    ? '-- Vui lòng chọn Nhà cung cấp trước --'
                    : supplierBatches.length === 0
                      ? '-- Nhà cung cấp này chưa có lô thuốc còn tồn --'
                      : '-- Chọn lô thuốc thuộc NCC đã chọn --'}
                </option>
                {supplierBatches.map((b) => (
                  <option key={b.row.batchId} value={b.row.batchId}>
                    {b.row.batchNumber} — {b.row.drugName} (Tồn: {b.row.quantityOnHand} | HSD:{' '}
                    {formatDate(b.row.expiryDate)})
                  </option>
                ))}
              </select>
              <div className="grid grid-cols-12 gap-2 items-end">
                <div className="col-span-4">
                  <label className="block text-[10px] font-semibold text-on-surface-variant mb-0.5">
                    Số lượng trả
                  </label>
                  <NumberInput
                    min={1}
                    fallbackValue={1}
                    value={addQty}
                    onValueChange={(val) => onAddQtyChange(Math.max(1, val))}
                    className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                  />
                </div>
                <div className="col-span-5">
                  <label className="block text-[10px] font-semibold text-on-surface-variant mb-0.5">
                    Đơn giá trả (đ)
                  </label>
                  <NumberInput
                    min={0}
                    value={addUnitPrice}
                    onValueChange={(val) => onAddUnitPriceChange(Math.max(0, val))}
                    className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                  />
                </div>
                <button
                  type="button"
                  onClick={onAddLine}
                  className="col-span-3 h-8 rounded bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
                >
                  + Thêm lô
                </button>
              </div>
            </div>

            <div className="border border-border-hairline rounded-lg overflow-hidden">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px]">
                    <th className="py-2 px-3">Lô thuốc</th>
                    <th className="py-2 px-3 text-right">SL</th>
                    <th className="py-2 px-3 text-right">Đơn giá</th>
                    <th className="py-2 px-3 text-right">Thành tiền</th>
                    <th className="py-2 px-2" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {lines.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="py-5 text-center text-outline">
                        Chưa có lô thuốc nào được chọn.
                      </td>
                    </tr>
                  ) : (
                    lines.map((l, idx) => {
                      const b = batchMap.get(l.batchId);
                      return (
                        <tr key={`${l.batchId}-${idx}`}>
                          <td className="py-2 px-3">
                            <span className="font-mono-data font-bold text-primary mr-1.5">
                              {b?.batchNumber || `#${l.batchId}`}
                            </span>
                            <span>{b?.drugName}</span>
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold">
                            {formatNumber(l.quantity)}
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data">
                            {formatVnd(l.unitReturnPrice)}
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold text-on-surface">
                            {formatVnd(l.quantity * l.unitReturnPrice)}
                          </td>
                          <td className="py-2 px-2 text-center">
                            <button
                              type="button"
                              onClick={() => onRemoveLine(idx)}
                              className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>

            <div className="flex items-center justify-between p-3 rounded-lg bg-surface-low border border-border-hairline">
              <span className="text-xs font-semibold text-on-surface-variant">Tổng giá trị xuất trả:</span>
              <span className="font-mono-data text-base font-bold text-primary">
                {formatVnd(draftTotalAmount)}
              </span>
            </div>

            <button
              type="button"
              disabled={isCreating}
              onClick={onCreate}
              className="w-full h-10 rounded-lg bg-primary hover:bg-primary-container text-white text-xs font-semibold inline-flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50"
            >
              <Send className="w-4 h-4" />
              <span>{isCreating ? 'Đang xử lý...' : 'Xác nhận Xuất trả NCC'}</span>
            </button>
          </div>
        )}
      </div>
    </Modal>
  );
}
