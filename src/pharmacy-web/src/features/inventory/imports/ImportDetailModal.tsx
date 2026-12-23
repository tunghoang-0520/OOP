import { AlertTriangle, CheckCircle, Copy, FileSpreadsheet, Package, Printer, Save, Trash2, XCircle } from 'lucide-react';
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
    detailModalOpen, setDetailModalOpen,
    selectedId, currentStatus, receiptCode, setReceiptCode, documentDate, setDocumentDate,
    supplierId, setSupplierId,
    notes, setNotes, discountAmount, setDiscountAmount, vatPercent, setVatPercent,
    lines, setLines, error,
    lineDrugId, setLineDrugId, lineConversionFactor, setLineConversionFactor,
    lineBatchNo, setLineBatchNo, lineMfgDate, setLineMfgDate, lineExpDate, setLineExpDate,
    lineQty, setLineQty, linePrice, setLinePrice,
    drugs, lineUnitConversions, suppliers, drugMap,
    isEditable, subtotal, effectiveDiscount, effectiveVatPercent, effectivePaid, vatAmount, totalImportAmount, debtAdded, shelfLifeWarning,
    handleCopyReceipt, handlePrintReceipt, addLine,
    saveDraftMutation, approveMutation, cancelMutation,
  } = state;

  const totalBaseUnits = lines.reduce((sum, l) => sum + l.quantity, 0);

  return (
    <Modal open={detailModalOpen} onClose={() => setDetailModalOpen(false)} title={selectedId ? `Chi tiết Phiếu nhập ${receiptCode}` : 'Soạn Phiếu nhập kho mới'} maxWidthClass="max-w-5xl">
      <div className="space-y-4">
        <div className="rounded-xl bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest border border-teal-200/70 p-3.5 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-start gap-2.5">
            <div className="w-9 h-9 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <FileSpreadsheet className="w-4 h-4" />
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="font-headline text-sm font-bold text-on-surface">
                  {selectedId ? `Phiếu nhập #${selectedId}` : 'Soạn phiếu nhập mới'}
                </h3>
                <span className="font-mono-data text-xs font-semibold text-primary bg-white px-2 py-0.5 rounded border border-teal-200/80">
                  {receiptCode || 'Chưa đặt mã'}
                </span>
                <StatusBadge label={translateDocumentStatus(currentStatus)} tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'} />
              </div>
              <div className="flex flex-wrap items-center gap-3 mt-1 text-[11px] text-outline">
                <span className="inline-flex items-center gap-1">
                  <Package className="w-3.5 h-3.5 text-primary/80" />
                  <strong className="font-mono-data text-on-surface">{lines.length}</strong> dòng hàng
                </span>
                <span>•</span>
                <span>
                  Tổng SL cơ bản: <strong className="font-mono-data text-on-surface">{formatNumber(totalBaseUnits)}</strong>
                </span>
              </div>
            </div>
          </div>
          <div className="text-right">
            <div className="text-[10px] font-bold uppercase tracking-wider text-outline">Tổng thanh toán</div>
            <div className="font-mono-data text-lg font-bold text-primary leading-tight">{formatVnd(totalImportAmount)}</div>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button type="button" disabled={!selectedId} onClick={handleCopyReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low hover:border-primary/40 cursor-pointer transition-colors disabled:opacity-50 disabled:cursor-not-allowed">
            <Copy className="w-3.5 h-3.5 text-primary" /><span>Sao chép phiếu</span>
          </button>
          <button type="button" disabled={lines.length === 0} onClick={handlePrintReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low hover:border-primary/40 cursor-pointer transition-colors disabled:opacity-50 disabled:cursor-not-allowed">
            <Printer className="w-3.5 h-3.5 text-primary" /><span>In phiếu nhập kho</span>
          </button>
        </div>

        <FormErrorBanner message={error} />

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu nhập *</label>
            <input type="text" disabled={!isEditable} value={receiptCode} onChange={(e) => setReceiptCode(e.target.value)} className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày nhập *</label>
            <DateInputVi value={documentDate} onChange={setDocumentDate} disabled={!isEditable} />
          </div>
          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhà cung cấp *</label>
            <select disabled={!isEditable} value={supplierId} onChange={(e) => setSupplierId(Number(e.target.value))} className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
              <option value={0}>-- Chọn NCC --</option>
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.supplierName}</option>)}
            </select>
          </div>
        </div>

        {isEditable && (
          <div className="p-3.5 rounded-xl bg-teal-50/40 border border-teal-200/70 space-y-2.5">
            <div className="text-[11px] font-bold uppercase tracking-wider text-primary">Thêm dòng lô nhập</div>
            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2">
              <select value={lineDrugId} onChange={(e) => { setLineDrugId(Number(e.target.value)); setLineConversionFactor(1); }} className="sm:col-span-5 h-8 px-2 rounded-md border border-input-border bg-surface-lowest text-xs focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
                <option value={0}>-- Chọn thuốc --</option>
                {drugs.map((d) => <option key={d.drugId} value={d.drugId}>{d.drugCode} - {d.drugName} ({d.unit})</option>)}
              </select>
              <input type="text" value={lineBatchNo} onChange={(e) => setLineBatchNo(e.target.value)} placeholder="Số lô (VD: LO-2026)" className="sm:col-span-3 h-8 px-2 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              <NumberInput min={1} fallbackValue={1} value={lineQty} onValueChange={setLineQty} placeholder="SL" className="sm:col-span-2 h-8 px-2 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              <NumberInput min={1} value={linePrice} onValueChange={setLinePrice} placeholder="Giá nhập" className="sm:col-span-2 h-8 px-2 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
            </div>

            {lineDrugId > 0 && lineUnitConversions.some((u) => !u.isBaseUnit && u.conversionFactor > 1) && (
              <div className="flex flex-wrap items-center gap-2 text-xs">
                <span className="text-outline font-medium">Đơn vị nhập:</span>
                <select aria-label="Đơn vị quy đổi nhập kho" value={lineConversionFactor} onChange={(e) => setLineConversionFactor(Number(e.target.value))} className="h-7 px-2 rounded-md border border-input-border bg-surface-lowest text-xs font-medium">
                  <option value={1}>{drugMap.get(lineDrugId)?.unit || 'Đơn vị gốc'} (×1)</option>
                  {lineUnitConversions.filter((u) => !u.isBaseUnit && u.conversionFactor > 1).map((u) => (
                    <option key={u.id} value={u.conversionFactor}>{u.unitName} (×{u.conversionFactor})</option>
                  ))}
                </select>
                {lineConversionFactor > 1 && (
                  <span className="text-[11px] text-primary font-semibold bg-white/80 px-2 py-0.5 rounded border border-teal-200/70">
                    → Quy đổi: {formatNumber(lineQty * lineConversionFactor)} {drugMap.get(lineDrugId)?.unit} • Giá gốc: {formatVnd(Math.round((linePrice / lineConversionFactor) * 100) / 100)}/{drugMap.get(lineDrugId)?.unit}
                  </span>
                )}
              </div>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
              <div className="sm:col-span-4 flex items-center gap-1.5 text-xs">
                <span className="text-outline font-medium shrink-0">NSX:</span>
                <DateInputVi value={lineMfgDate} onChange={setLineMfgDate} className="flex-1 h-8 px-2 rounded-md" />
              </div>
              <div className="sm:col-span-5 flex items-center gap-1.5 text-xs">
                <span className="text-outline font-medium shrink-0">HSD:</span>
                <DateInputVi value={lineExpDate} onChange={setLineExpDate} className="flex-1 h-8 px-2 rounded-md" />
              </div>
              <div className="sm:col-span-3">
                <button type="button" onClick={addLine} className="btn-primary-gradient w-full h-8 rounded-md text-white text-xs font-semibold cursor-pointer active:scale-[0.98] transition-all">+ Thêm vào phiếu</button>
              </div>
            </div>

            {shelfLifeWarning && (
              <div className="flex items-center gap-1.5 text-[11px] font-semibold text-warning-text bg-warning-soft border border-warning-border px-2.5 py-1.5 rounded-lg">
                <AlertTriangle className="w-3.5 h-3.5 shrink-0" /><span>{shelfLifeWarning}</span>
              </div>
            )}
          </div>
        )}

        <div className="border border-border-hairline rounded-xl overflow-hidden shadow-xs">
          <div className="max-h-64 overflow-auto custom-scroll">
            <table className="w-full text-left border-collapse text-xs">
              <thead className="sticky top-0 z-10 bg-surface-low border-b border-border-hairline">
                <tr className="text-outline uppercase text-[10px] font-bold tracking-wider">
                  <th className="py-2.5 px-3">Thuốc</th><th className="py-2.5 px-3">Số lô</th><th className="py-2.5 px-3">NSX / HSD</th>
                  <th className="py-2.5 px-3 text-right">SL</th><th className="py-2.5 px-3 text-right">Đơn giá</th><th className="py-2.5 px-3 text-right">Thành tiền</th>
                  {isEditable && <th className="py-2.5 px-2 w-10" />}
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {lines.length === 0 ? (
                  <tr><td colSpan={7} className="py-8 text-center text-outline">Chưa có dòng thuốc nào trong phiếu nhập.</td></tr>
                ) : (
                  lines.map((l, idx) => {
                    const drug = drugMap.get(l.drugId);
                    return (
                      <tr key={`${l.drugId}-${l.batchNumber}-${idx}`} className="hover:bg-teal-50/30 transition-colors odd:bg-white even:bg-slate-50/40">
                        <td className="py-2.5 px-3 font-medium text-on-surface">{drug ? drug.drugName : `Thuốc #${l.drugId}`}</td>
                        <td className="py-2.5 px-3 font-mono-data font-bold text-primary whitespace-nowrap">{l.batchNumber}</td>
                        <td className="py-2.5 px-3 font-mono-data text-[11px] text-on-surface-variant whitespace-nowrap">{formatDate(l.manufactureDate)} → {formatDate(l.expiryDate)}</td>
                        <td className="py-2.5 px-3 text-right font-mono-data font-bold whitespace-nowrap">{formatNumber(l.quantity)}</td>
                        <td className="py-2.5 px-3 text-right font-mono-data whitespace-nowrap">{formatVnd(l.unitImportPrice)}</td>
                        <td className="py-2.5 px-3 text-right font-mono-data font-bold text-on-surface whitespace-nowrap">{formatVnd(l.quantity * l.unitImportPrice)}</td>
                        {isEditable && (
                          <td className="py-2.5 px-2 text-center">
                            <button type="button" onClick={() => setLines((p) => p.filter((_, i) => i !== idx))} className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer transition-colors"><Trash2 className="w-3.5 h-3.5" /></button>
                          </td>
                        )}
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-12 gap-4 items-start">
          <div className="md:col-span-7 space-y-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ghi chú phiếu nhập</label>
              <input type="text" disabled={!isEditable} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="Ghi chú chứng từ, hóa đơn GTGT..." className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Chiết khấu (VNĐ)</label>
                <NumberInput min={0} disabled={!isEditable} value={discountAmount} onValueChange={(val) => setDiscountAmount(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              </div>
              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">VAT (%)</label>
                <NumberInput min={0} max={100} step="0.5" disabled={!isEditable} value={vatPercent} onValueChange={(val) => setVatPercent(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-lg border border-input-border text-xs font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              </div>
            </div>
          </div>

          <div className="md:col-span-5 rounded-xl bg-surface-lowest border border-teal-200/80 border-t-4 border-t-primary p-4 shadow-clinical space-y-2 text-xs">
            <div className="text-[10px] font-bold uppercase tracking-wider text-outline mb-1">Tóm tắt tài chính</div>
            <div className="flex items-center justify-between">
              <span className="text-on-surface-variant">Tạm tính:</span>
              <span className="font-mono-data font-semibold text-on-surface">{formatVnd(subtotal)}</span>
            </div>
            <div className="flex items-center justify-between">
              <span className="text-on-surface-variant">Chiết khấu:</span>
              <span className={effectiveDiscount > 0 ? 'font-mono-data font-semibold text-emerald-700' : 'font-mono-data text-outline'}>
                {effectiveDiscount > 0 ? `-${formatVnd(effectiveDiscount)}` : formatVnd(0)}
              </span>
            </div>
            <div className="flex items-center justify-between">
              <span className="text-on-surface-variant">VAT ({effectiveVatPercent}%):</span>
              <span className="font-mono-data font-semibold text-on-surface">{formatVnd(vatAmount)}</span>
            </div>
            <div className="flex items-center justify-between border-t border-dashed border-border-hairline pt-2 mt-1">
              <span className="font-bold text-on-surface">Tổng thanh toán:</span>
              <span className="font-mono-data font-bold text-primary text-base">{formatVnd(totalImportAmount)}</span>
            </div>
            <div className="flex items-center justify-between">
              <span className="text-on-surface-variant">Đã trả ngay:</span>
              <span className="font-mono-data font-semibold text-emerald-700">{formatVnd(effectivePaid)}</span>
            </div>
            <div className="flex items-center justify-between rounded-lg px-2.5 py-2 bg-amber-50 border border-amber-200/80">
              <span className="font-semibold text-amber-900">Công nợ NCC tăng:</span>
              <span className={debtAdded > 0 ? 'font-mono-data font-bold text-rose-700 text-sm' : 'font-mono-data font-bold text-emerald-700 text-sm'}>
                {formatVnd(debtAdded)}
              </span>
            </div>
            <p className="text-[11px] text-outline pt-1 border-t border-surface-container">
              Thanh toán công nợ cho NCC được lập tại mục Thanh toán công nợ (PCN).
            </p>
          </div>
        </div>

        <div className="flex flex-wrap gap-2 pt-2 border-t border-surface-container">
          {isEditable && (
            <>
              <button type="button" disabled={saveDraftMutation.isPending} onClick={() => saveDraftMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low hover:border-primary/40 cursor-pointer transition-colors">
                <Save className="w-3.5 h-3.5 text-primary" /><span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
              </button>
              {selectedId && (
                <>
                  <button type="button" disabled={approveMutation.isPending} onClick={() => approveMutation.mutate()} className="btn-primary-gradient inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-white text-xs font-semibold cursor-pointer shadow-sm active:scale-[0.98] transition-all">
                    <CheckCircle className="w-3.5 h-3.5" /><span>Duyệt nhập kho</span>
                  </button>
                  <button type="button" disabled={cancelMutation.isPending} onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50 transition-colors">
                    <XCircle className="w-3.5 h-3.5" /><span>Hủy nháp</span>
                  </button>
                </>
              )}
            </>
          )}
          {currentStatus === 'Completed' && selectedId && (
            <button type="button" disabled={cancelMutation.isPending} onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50 transition-colors">
              <XCircle className="w-3.5 h-3.5" /><span>Hủy phiếu (chưa xuất lô)</span>
            </button>
          )}
          <button type="button" onClick={() => setDetailModalOpen(false)} className="ml-auto h-9 px-4 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer transition-colors">Đóng</button>
        </div>
      </div>
    </Modal>
  );
}
