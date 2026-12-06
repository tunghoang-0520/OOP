import { AlertTriangle, CheckCircle, ClipboardList, Copy, FileSpreadsheet, Printer, Save, Trash2, X, XCircle } from 'lucide-react';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { NumberInput } from '../../../components/ui/NumberInput';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import type { useImportReceipt } from './useImportReceipt';

type ImportState = ReturnType<typeof useImportReceipt>;

export function ImportDetailModal({ state }: { state: ImportState }) {
  const {
    excelInputRef, detailModalOpen, setDetailModalOpen,
    selectedId, currentStatus, receiptCode, setReceiptCode, documentDate, setDocumentDate,
    supplierId, setSupplierId, purchaseOrderId, setPurchaseOrderId, linkedOrderCode, setLinkedOrderCode,
    notes, setNotes, discountAmount, setDiscountAmount, vatPercent, setVatPercent, paidAmount, setPaidAmount,
    lines, setLines, error,
    lineDrugId, setLineDrugId, lineConversionFactor, setLineConversionFactor,
    lineBatchNo, setLineBatchNo, lineMfgDate, setLineMfgDate, lineExpDate, setLineExpDate,
    lineQty, setLineQty, linePrice, setLinePrice,
    drugs, lineUnitConversions, suppliers, drugMap,
    isEditable, subtotal, effectiveVatPercent, vatAmount, totalImportAmount, debtAdded, shelfLifeWarning,
    handleCopyReceipt, handlePrintReceipt, addLine,
    saveDraftMutation, approveMutation, cancelMutation, excelImportMutation,
  } = state;

  return (
    <Modal open={detailModalOpen} onClose={() => setDetailModalOpen(false)} title={selectedId ? `Chi tiết Phiếu nhập ${receiptCode}` : 'Soạn Phiếu nhập kho mới'} maxWidthClass="max-w-5xl">
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-surface-container pb-3">
          <div className="flex items-center gap-2">
            <h3 className="font-headline text-sm font-bold text-on-surface">{selectedId ? `Phiếu nhập #${selectedId}` : 'Soạn phiếu nhập mới'}</h3>
            <StatusBadge label={translateDocumentStatus(currentStatus)} tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'} />
          </div>
          <div className="font-mono-data text-base font-bold text-primary">Tổng: {formatVnd(totalImportAmount)}</div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <input ref={excelInputRef} type="file" accept=".xlsx,.csv" className="hidden" onChange={(e) => { const f = e.target.files?.[0]; if (f) excelImportMutation.mutate(f); e.target.value = ''; }} />
          {isEditable && (
            <button type="button" disabled={excelImportMutation.isPending} onClick={() => excelInputRef.current?.click()} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-low text-xs font-semibold hover:bg-surface-container cursor-pointer disabled:opacity-50">
              <FileSpreadsheet className="w-3.5 h-3.5 text-primary" />
              <span>{excelImportMutation.isPending ? 'Đang nhập file...' : 'Nhập từ Excel/CSV'}</span>
            </button>
          )}
          <button type="button" disabled={!selectedId} onClick={handleCopyReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
            <Copy className="w-3.5 h-3.5 text-primary" /><span>Sao chép phiếu</span>
          </button>
          <button type="button" disabled={lines.length === 0} onClick={handlePrintReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
            <Printer className="w-3.5 h-3.5 text-primary" /><span>In phiếu nhập kho</span>
          </button>
        </div>

        <FormErrorBanner message={error} />

        {purchaseOrderId && (
          <div className="flex items-center justify-between gap-2 px-3 py-2 rounded-lg bg-secondary-fixed/40 border border-teal-200 text-xs">
            <div className="flex items-center gap-2 text-on-secondary-fixed">
              <ClipboardList className="w-4 h-4 text-primary shrink-0" />
              <span>Đang liên kết với Đơn đặt hàng: <strong className="font-mono-data">{linkedOrderCode || `#${purchaseOrderId}`}</strong></span>
            </div>
            {isEditable && (
              <button type="button" onClick={() => { setPurchaseOrderId(null); setLinkedOrderCode(null); }} className="inline-flex items-center gap-1 px-2 py-0.5 rounded bg-surface-lowest border border-input-border text-[11px] font-medium text-outline hover:text-error cursor-pointer">
                <X className="w-3 h-3" /> Gỡ liên kết
              </button>
            )}
          </div>
        )}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label className="block text-[11px] font-semibold mb-1">Mã phiếu nhập *</label>
            <input type="text" disabled={!isEditable} value={receiptCode} onChange={(e) => setReceiptCode(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Ngày nhập *</label>
            <DateInputVi value={documentDate} onChange={setDocumentDate} disabled={!isEditable} />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Nhà cung cấp *</label>
            <select disabled={!isEditable} value={supplierId} onChange={(e) => setSupplierId(Number(e.target.value))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low">
              <option value={0}>-- Chọn NCC --</option>
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.supplierName}</option>)}
            </select>
          </div>
        </div>

        {isEditable && (
          <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline space-y-2.5">
            <div className="text-[11px] font-bold uppercase text-primary">Thêm dòng lô nhập</div>
            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2">
              <select value={lineDrugId} onChange={(e) => { setLineDrugId(Number(e.target.value)); setLineConversionFactor(1); }} className="sm:col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs">
                <option value={0}>-- Chọn thuốc --</option>
                {drugs.map((d) => <option key={d.drugId} value={d.drugId}>{d.drugCode} - {d.drugName} ({d.unit})</option>)}
              </select>
              <input type="text" value={lineBatchNo} onChange={(e) => setLineBatchNo(e.target.value)} placeholder="Số lô (VD: LO-2026)" className="sm:col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
              <NumberInput min={1} fallbackValue={1} value={lineQty} onValueChange={setLineQty} placeholder="SL" className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
              <NumberInput min={1} value={linePrice} onValueChange={setLinePrice} placeholder="Giá nhập" className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
            </div>

            {lineDrugId > 0 && lineUnitConversions.some((u) => !u.isBaseUnit && u.conversionFactor > 1) && (
              <div className="flex flex-wrap items-center gap-2 text-xs">
                <span className="text-outline font-medium">Đơn vị nhập:</span>
                <select aria-label="Đơn vị quy đổi nhập kho" value={lineConversionFactor} onChange={(e) => setLineConversionFactor(Number(e.target.value))} className="h-7 px-2 rounded border border-input-border bg-surface-lowest text-xs font-medium">
                  <option value={1}>{drugMap.get(lineDrugId)?.unit || 'Đơn vị gốc'} (×1)</option>
                  {lineUnitConversions.filter((u) => !u.isBaseUnit && u.conversionFactor > 1).map((u) => (
                    <option key={u.id} value={u.conversionFactor}>{u.unitName} (×{u.conversionFactor})</option>
                  ))}
                </select>
                {lineConversionFactor > 1 && (
                  <span className="text-[11px] text-primary font-medium">
                    → Quy đổi: {formatNumber(lineQty * lineConversionFactor)} {drugMap.get(lineDrugId)?.unit} • Giá gốc: {formatVnd(Math.round((linePrice / lineConversionFactor) * 100) / 100)}/{drugMap.get(lineDrugId)?.unit}
                  </span>
                )}
              </div>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
              <div className="sm:col-span-4 flex items-center gap-1.5 text-xs">
                <span className="text-outline shrink-0">NSX:</span>
                <DateInputVi value={lineMfgDate} onChange={setLineMfgDate} className="flex-1 h-8 px-2 rounded" />
              </div>
              <div className="sm:col-span-5 flex items-center gap-1.5 text-xs">
                <span className="text-outline shrink-0">HSD:</span>
                <DateInputVi value={lineExpDate} onChange={setLineExpDate} className="flex-1 h-8 px-2 rounded" />
              </div>
              <div className="sm:col-span-3">
                <button type="button" onClick={addLine} className="w-full h-8 rounded bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer">+ Thêm vào phiếu</button>
              </div>
            </div>

            {shelfLifeWarning && (
              <div className="flex items-center gap-1.5 text-[11px] font-semibold text-warning-text">
                <AlertTriangle className="w-3.5 h-3.5 shrink-0" /><span>{shelfLifeWarning}</span>
              </div>
            )}
          </div>
        )}

        <div className="border border-border-hairline rounded-lg overflow-hidden">
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="bg-surface-low text-outline uppercase text-[10px]">
                <th className="py-2 px-3">Thuốc</th><th className="py-2 px-3">Số lô</th><th className="py-2 px-3">NSX / HSD</th>
                <th className="py-2 px-3 text-right">SL</th><th className="py-2 px-3 text-right">Đơn giá</th><th className="py-2 px-3 text-right">Thành tiền</th>
                {isEditable && <th className="py-2 px-2" />}
              </tr>
            </thead>
            <tbody className="divide-y divide-surface-container">
              {lines.length === 0 ? (
                <tr><td colSpan={7} className="py-6 text-center text-outline">Chưa có dòng thuốc nào trong phiếu nhập.</td></tr>
              ) : (
                lines.map((l, idx) => {
                  const drug = drugMap.get(l.drugId);
                  return (
                    <tr key={`${l.drugId}-${l.batchNumber}-${idx}`}>
                      <td className="py-2 px-3 font-medium">{drug ? drug.drugName : `Thuốc #${l.drugId}`}</td>
                      <td className="py-2 px-3 font-mono-data font-bold text-primary whitespace-nowrap">{l.batchNumber}</td>
                      <td className="py-2 px-3 font-mono-data text-[11px] whitespace-nowrap">{formatDate(l.manufactureDate)} → {formatDate(l.expiryDate)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">{formatNumber(l.quantity)}</td>
                      <td className="py-2 px-3 text-right font-mono-data whitespace-nowrap">{formatVnd(l.unitImportPrice)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">{formatVnd(l.quantity * l.unitImportPrice)}</td>
                      {isEditable && (
                        <td className="py-2 px-2 text-center">
                          <button type="button" onClick={() => setLines((p) => p.filter((_, i) => i !== idx))} className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"><Trash2 className="w-3.5 h-3.5" /></button>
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
          <label className="block text-[11px] font-semibold mb-1">Ghi chú phiếu nhập</label>
          <input type="text" disabled={!isEditable} value={notes} onChange={(e) => setNotes(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low" />
        </div>

        <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-start">
          <div className="md:col-span-7 grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Chiết khấu (VNĐ)</label>
              <NumberInput min={0} disabled={!isEditable} value={discountAmount} onValueChange={(val) => setDiscountAmount(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">VAT (%)</label>
              <NumberInput min={0} max={100} step="0.5" disabled={!isEditable} value={vatPercent} onValueChange={(val) => setVatPercent(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Tiền trả ngay NCC (VNĐ)</label>
              <NumberInput min={0} disabled={!isEditable} value={paidAmount} onValueChange={(val) => setPaidAmount(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
          </div>

          <div className="md:col-span-5 rounded-xl bg-surface-low border border-border-hairline p-3 space-y-1.5 text-xs">
            <div className="flex items-center justify-between"><span className="text-outline">Tạm tính:</span><span className="font-mono-data font-medium">{formatVnd(subtotal)}</span></div>
            <div className="flex items-center justify-between"><span className="text-outline">Tiền VAT ({effectiveVatPercent}%):</span><span className="font-mono-data font-medium">{formatVnd(vatAmount)}</span></div>
            <div className="flex items-center justify-between border-t border-surface-container pt-1.5">
              <span className="font-semibold text-on-surface">Tổng thanh toán:</span>
              <span className="font-mono-data font-bold text-primary text-sm">{formatVnd(totalImportAmount)}</span>
            </div>
            <div className="flex items-center justify-between"><span className="text-outline">Cộng vào công nợ NCC:</span><span className="font-mono-data font-bold text-warning-text">{formatVnd(debtAdded)}</span></div>
          </div>
        </div>

        <div className="flex flex-wrap gap-2 pt-1">
          {isEditable && (
            <>
              <button type="button" disabled={saveDraftMutation.isPending} onClick={() => saveDraftMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer">
                <Save className="w-3.5 h-3.5 text-primary" /><span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
              </button>
              {selectedId && (
                <>
                  <button type="button" disabled={approveMutation.isPending} onClick={() => approveMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer">
                    <CheckCircle className="w-3.5 h-3.5" /><span>Duyệt nhập kho (ACID)</span>
                  </button>
                  <button type="button" onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer">
                    <XCircle className="w-3.5 h-3.5" /><span>Hủy nháp</span>
                  </button>
                </>
              )}
            </>
          )}
          <button type="button" onClick={() => setDetailModalOpen(false)} className="ml-auto h-9 px-4 rounded-md border border-input-border text-xs font-semibold hover:bg-surface-low cursor-pointer">Đóng</button>
        </div>
      </div>
    </Modal>
  );
}
