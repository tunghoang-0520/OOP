import type { Dispatch, SetStateAction } from 'react';
import { AlertTriangle, CheckCircle2, RotateCcw } from 'lucide-react';
import { formatVnd } from '../../../lib/formatters';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import {
  convertQtyForDrug,
  PRESCRIPTION_UNIT_OPTIONS,
  type CatalogDrugOption,
  type EditableScanRow,
  type PrescriptionScanResultDto,
} from './scannerTypes';

interface ScannerReviewStepProps {
  scanResult: PrescriptionScanResultDto | null;
  imagePreviewUrl: string | null;
  rows: EditableScanRow[];
  setRows: Dispatch<SetStateAction<EditableScanRow[]>>;
  drugs: CatalogDrugOption[];
  drugMap: Map<number, CatalogDrugOption>;
  onRescan: () => void;
  onClose: () => void;
  onApply: () => void;
}

export function ScannerReviewStep({
  scanResult,
  imagePreviewUrl,
  rows,
  setRows,
  drugs,
  drugMap,
  onRescan,
  onClose,
  onApply,
}: ScannerReviewStepProps) {
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2 bg-surface-low px-3 py-2 rounded-lg border border-border-hairline">
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <StatusBadge
            label={
              scanResult?.isDemoFallback
                ? 'Chế độ Demo Fallback'
                : scanResult?.sourceMode === 'QrCode'
                  ? 'Nhận diện từ Mã QR'
                  : 'Gemini Vision AI'
            }
            tone={scanResult?.isDemoFallback ? 'warning' : 'safe'}
          />
          {scanResult?.prescribingDoctor && (
            <span>
              Bác sĩ: <strong>{scanResult.prescribingDoctor}</strong>
            </span>
          )}
          {scanResult?.medicalFacility && (
            <span>
              CSYT: <strong>{scanResult.medicalFacility}</strong>
            </span>
          )}
          {scanResult?.diagnosis && (
            <span>
              Chẩn đoán: <strong>{scanResult.diagnosis}</strong>
            </span>
          )}
        </div>
        <button
          type="button"
          onClick={onRescan}
          className="inline-flex items-center gap-1 h-7 px-2.5 rounded border border-border-hairline bg-surface-lowest text-xs font-semibold cursor-pointer"
        >
          <RotateCcw className="w-3.5 h-3.5" />
          <span>Quét lại</span>
        </button>
      </div>

      {scanResult?.warningMessage && (
        <div className="p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs flex items-start gap-2">
          <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
          <span>{scanResult.warningMessage}</span>
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        {imagePreviewUrl && (
          <div className="lg:col-span-4 rounded-xl border border-border-hairline bg-surface-low p-2">
            <div className="text-[11px] font-semibold text-outline mb-1.5">Ảnh đơn thuốc gốc</div>
            <img
              src={imagePreviewUrl}
              alt="Ảnh đơn thuốc đã quét"
              className="w-full max-h-[340px] object-contain rounded-lg bg-white"
            />
          </div>
        )}

        <div
          className={`${imagePreviewUrl ? 'lg:col-span-8' : 'lg:col-span-12'} border border-border-hairline rounded-lg overflow-x-auto`}
        >
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="bg-surface-low text-outline uppercase text-[10px]">
                <th className="py-2 px-2 text-center">Chọn</th>
                <th className="py-2 px-3">Đọc từ đơn</th>
                <th className="py-2 px-3">Khớp thuốc trong kho</th>
                <th className="py-2 px-2 text-center">SL</th>
                <th className="py-2 px-2 text-center">Độ khớp</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-surface-container">
              {rows.map((row, idx) => {
                const chosenDrug = drugMap.get(row.selectedDrugId);
                return (
                  <tr key={row.key} className={!row.selected ? 'opacity-50' : ''}>
                    <td className="py-2 px-2 text-center">
                      <input
                        type="checkbox"
                        checked={row.selected}
                        onChange={(e) =>
                          setRows((prev) =>
                            prev.map((r, i) => (i === idx ? { ...r, selected: e.target.checked } : r))
                          )
                        }
                      />
                    </td>
                    <td className="py-2 px-3 space-y-1">
                      <div className="font-semibold text-on-surface">{row.extractedName}</div>
                      <div className="text-[11px] text-outline">
                        {[row.extractedDosage, row.usageInstructions].filter(Boolean).join(' • ') || '—'}
                      </div>
                      <div className="flex items-center gap-1.5 pt-0.5">
                        <span className="text-[10px] text-outline">Kê trên đơn:</span>
                        <input
                          type="number"
                          min={1}
                          value={row.extractedQuantity}
                          onChange={(e) => {
                            const nextExtractedQty = Math.max(1, Number(e.target.value) || 1);
                            const conv = convertQtyForDrug(nextExtractedQty, row.extractedUnit, chosenDrug);
                            setRows((prev) =>
                              prev.map((r, i) =>
                                i === idx
                                  ? {
                                      ...r,
                                      extractedQuantity: nextExtractedQty,
                                      quantity: conv.quantity,
                                      conversionNote: conv.conversionNote,
                                    }
                                  : r
                              )
                            );
                          }}
                          className="w-12 h-6 px-1 rounded border border-input-border bg-surface-lowest text-center font-mono-data text-[11px]"
                        />
                        <select
                          value={row.extractedUnit ?? ''}
                          onChange={(e) => {
                            const nextUnit = e.target.value || null;
                            const conv = convertQtyForDrug(row.extractedQuantity, nextUnit, chosenDrug);
                            setRows((prev) =>
                              prev.map((r, i) =>
                                i === idx
                                  ? {
                                      ...r,
                                      extractedUnit: nextUnit,
                                      quantity: conv.quantity,
                                      conversionNote: conv.conversionNote,
                                    }
                                  : r
                              )
                            );
                          }}
                          className="h-6 px-1 rounded border border-input-border bg-surface-lowest text-[11px]"
                        >
                          <option value="">-- ĐV --</option>
                          {PRESCRIPTION_UNIT_OPTIONS.map((u) => (
                            <option key={u} value={u}>
                              {u}
                            </option>
                          ))}
                          {row.extractedUnit &&
                            !PRESCRIPTION_UNIT_OPTIONS.some(
                              (u) => u.toLowerCase() === row.extractedUnit?.toLowerCase()
                            ) && <option value={row.extractedUnit}>{row.extractedUnit}</option>}
                        </select>
                      </div>
                    </td>
                    <td className="py-2 px-3">
                      <select
                        value={row.selectedDrugId}
                        onChange={(e) => {
                          const nextId = Number(e.target.value);
                          const nextDrug = nextId > 0 ? drugMap.get(nextId) : undefined;
                          const conv = convertQtyForDrug(row.extractedQuantity, row.extractedUnit, nextDrug);
                          setRows((prev) =>
                            prev.map((r, i) =>
                              i === idx
                                ? {
                                    ...r,
                                    selectedDrugId: nextId,
                                    selected: Boolean(nextDrug && nextDrug.totalAvailableStock > 0),
                                    quantity: conv.quantity,
                                    conversionNote: conv.conversionNote,
                                  }
                                : r
                            )
                          );
                        }}
                        className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                      >
                        <option value={0}>-- Chưa khớp (chọn thủ công) --</option>
                        {drugs.map((d) => (
                          <option key={d.drugId} value={d.drugId} disabled={d.totalAvailableStock <= 0}>
                            {d.drugCode} - {d.drugName} ({formatVnd(d.listPrice)} | Tồn: {d.totalAvailableStock}{' '}
                            {d.unit})
                          </option>
                        ))}
                      </select>
                      {row.conversionNote && (
                        <div className="text-[11px] text-primary font-medium mt-0.5">{row.conversionNote}</div>
                      )}
                      {chosenDrug && chosenDrug.totalAvailableStock <= 0 ? (
                        <div className="text-[11px] text-error mt-0.5">Thuốc đã hết tồn kho</div>
                      ) : chosenDrug && row.quantity > chosenDrug.totalAvailableStock ? (
                        <div className="text-[11px] text-amber-700 mt-0.5">
                          Vượt tồn kho (còn {chosenDrug.totalAvailableStock} {chosenDrug.unit} — sẽ nạp tối đa{' '}
                          {chosenDrug.totalAvailableStock})
                        </div>
                      ) : row.matchReason ? (
                        <div className="text-[11px] text-outline mt-0.5">{row.matchReason}</div>
                      ) : null}
                    </td>
                    <td className="py-2 px-2 text-center">
                      <div className="inline-flex items-center gap-1">
                        <input
                          type="number"
                          min={1}
                          max={chosenDrug?.totalAvailableStock || 999}
                          value={row.quantity}
                          onChange={(e) => {
                            const val = Math.max(1, Number(e.target.value) || 1);
                            setRows((prev) => prev.map((r, i) => (i === idx ? { ...r, quantity: val } : r)));
                          }}
                          className="w-16 h-8 px-2 rounded border border-input-border text-center font-mono-data"
                        />
                        {chosenDrug?.unit && (
                          <span className="text-[11px] font-semibold text-on-surface-variant whitespace-nowrap">
                            {chosenDrug.unit}
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="py-2 px-2 text-center">
                      <StatusBadge
                        label={
                          row.matchConfidence === 'Exact' || row.matchConfidence === 'High'
                            ? 'Khớp cao'
                            : row.matchConfidence === 'Medium'
                              ? 'Gợi ý'
                              : 'Chưa khớp'
                        }
                        tone={
                          row.matchConfidence === 'Exact' || row.matchConfidence === 'High'
                            ? 'safe'
                            : row.matchConfidence === 'Medium'
                              ? 'warning'
                              : 'danger'
                        }
                      />
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      <div className="flex justify-end gap-2 pt-2 border-t border-border-hairline">
        <button
          type="button"
          onClick={onClose}
          className="h-9 px-4 rounded-md border border-border-hairline bg-surface-low text-xs font-semibold cursor-pointer"
        >
          Đóng
        </button>
        <button
          type="button"
          onClick={onApply}
          className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold cursor-pointer"
        >
          <CheckCircle2 className="w-4 h-4" />
          <span>Nạp vào giỏ hàng POS</span>
        </button>
      </div>
    </div>
  );
}
