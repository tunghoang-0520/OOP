import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPut, ApiError } from '../../../lib/apiClient';
import { Modal } from '../../../components/ui/Modal';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import type { DrugUnitConversionDto } from '../useInventoryRules';

interface EditableUnitRow {
  unitName: string;
  conversionFactor: string;
  sellingPrice: string;
  barcode: string;
  isBaseUnit: boolean;
}

export function UnitConversionModal({
  open,
  onClose,
  drugId,
  drugName,
  baseUnit,
  basePrice,
  standardUnits,
  canEdit,
}: {
  open: boolean;
  onClose: () => void;
  drugId: number;
  drugName: string;
  baseUnit: string;
  basePrice: number;
  standardUnits: string[];
  canEdit: boolean;
}) {
  const qc = useQueryClient();
  const [rows, setRows] = useState<EditableUnitRow[]>([]);
  const [err, setErr] = useState<string | null>(null);

  const { data: existing, isLoading } = useQuery({
    queryKey: ['drug-unit-conversions', drugId],
    queryFn: () => apiGet<DrugUnitConversionDto[]>(`/api/catalog/drugs/${drugId}/units`),
    enabled: open && drugId > 0,
  });

  useEffect(() => {
    if (!open || isLoading) return;
    setErr(null);
    if (existing && existing.length > 0) {
      setRows(
        existing.map((x) => ({
          unitName: x.unitName,
          conversionFactor: String(x.conversionFactor),
          sellingPrice: String(x.sellingPrice),
          barcode: x.barcode ?? '',
          isBaseUnit: x.isBaseUnit,
        }))
      );
    } else {
      setRows([
        {
          unitName: baseUnit || 'Viên',
          conversionFactor: '1',
          sellingPrice: String(basePrice > 0 ? basePrice : 1000),
          barcode: '',
          isBaseUnit: true,
        },
      ]);
    }
  }, [open, isLoading, existing, baseUnit, basePrice]);

  const saveMutation = useMutation({
    mutationFn: () => {
      const payload = rows.map((r) => {
        const factor = Number(r.conversionFactor);
        const price = Number(r.sellingPrice);
        if (!r.unitName.trim()) throw new Error('Tên đơn vị không được để trống.');
        if (!Number.isInteger(factor) || factor < 1) throw new Error(`Hệ số quy đổi của "${r.unitName}" phải >= 1.`);
        if (Number.isNaN(price) || price <= 0) throw new Error(`Giá bán của "${r.unitName}" phải > 0.`);
        return {
          unitName: r.unitName.trim(),
          conversionFactor: r.isBaseUnit ? 1 : factor,
          sellingPrice: price,
          barcode: r.barcode.trim() || null,
          isBaseUnit: r.isBaseUnit,
        };
      });

      return apiPut<DrugUnitConversionDto[]>(`/api/catalog/drugs/${drugId}/units`, { items: payload });
    },
    onSuccess: () => {
      setErr(null);
      toast.success('Đã lưu bảng quy đổi đơn vị tính.');
      qc.invalidateQueries({ queryKey: ['drug-unit-conversions', drugId] });
      qc.invalidateQueries({ queryKey: ['all-drug-unit-conversions'] });
      onClose();
    },
    onError: (e) => {
      setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể lưu quy đổi đơn vị.');
    },
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quy đổi Đơn vị tính đa cấp"
      subtitle={`${drugName} • Đơn vị cơ bản: ${baseUnit}`}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-3">
        <FormErrorBanner message={err} />
        {(() => {
          const normalizedBase = (baseUnit || '').trim().toLowerCase();
          const isPackageBase = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(normalizedBase);
          const exampleText = isPackageBase
            ? `VD: 1 Lốc = 5 ${baseUnit}, 1 Thùng = 20 ${baseUnit}`
            : `VD: 1 Vỉ = 10 ${baseUnit || 'Viên'}, 1 Hộp = 100 ${baseUnit || 'Viên'}`;
          return (
            <p className="text-xs text-outline">
              Thiết lập các đơn vị đóng gói lớn hơn đơn vị cơ bản <strong>{baseUnit || 'ĐVT'}</strong> ({exampleText}) kèm giá bán và mã vạch riêng.
              {isPackageBase && (
                <span className="block mt-0.5 text-[11px] text-amber-700">
                  Lưu ý: Đơn vị cơ bản hiện tại là &ldquo;{baseUnit}&rdquo; (hệ số 1). Nếu muốn quy đổi từ Viên/Vỉ lên Hộp, hãy đổi Đơn vị cơ bản của thuốc về &ldquo;Viên&rdquo;.
                </span>
              )}
            </p>
          );
        })()}

        {isLoading ? (
          <div className="py-6 text-center text-xs text-outline">Đang tải quy đổi đơn vị...</div>
        ) : (
          <div className="space-y-2 max-h-80 overflow-y-auto">
            {rows.map((row, idx) => (
              <div
                key={idx}
                className="grid grid-cols-12 gap-2 items-center p-2.5 rounded-lg border border-border-hairline bg-surface-base text-xs"
              >
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Đơn vị</label>
                  <input
                    type="text"
                    list="modal-standard-units"
                    disabled={!canEdit}
                    value={row.unitName}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, unitName: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs"
                  />
                </div>
                <div className="col-span-2">
                  <label className="block text-xs text-outline mb-0.5">Quy đổi</label>
                  <input
                    type="number"
                    min={1}
                    disabled={!canEdit || row.isBaseUnit}
                    value={row.isBaseUnit ? '1' : row.conversionFactor}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, conversionFactor: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data disabled:bg-surface-low"
                  />
                </div>
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Giá bán (đ)</label>
                  <input
                    type="number"
                    min={1}
                    disabled={!canEdit}
                    value={row.sellingPrice}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, sellingPrice: e.target.value };
                      setRows(next);
                    }}
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data"
                  />
                </div>
                <div className="col-span-3">
                  <label className="block text-[10px] text-outline mb-0.5">Mã vạch riêng</label>
                  <input
                    type="text"
                    disabled={!canEdit}
                    value={row.barcode}
                    onChange={(e) => {
                      const next = [...rows];
                      next[idx] = { ...row, barcode: e.target.value };
                      setRows(next);
                    }}
                    placeholder="Tùy chọn"
                    className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data"
                  />
                </div>
                <div className="col-span-1 flex justify-end pt-4">
                  {canEdit && !row.isBaseUnit && (
                    <button
                      type="button"
                      onClick={() => setRows(rows.filter((_, i) => i !== idx))}
                      className="p-1.5 text-error hover:bg-rose-50 rounded cursor-pointer"
                      title="Xóa đơn vị"
                    >
                      <Trash2 className="w-3.5 h-3.5" />
                    </button>
                  )}
                </div>
              </div>
            ))}
            <datalist id="modal-standard-units">
              {standardUnits.map((u) => (
                <option key={u} value={u} />
              ))}
            </datalist>
          </div>
        )}

        {canEdit && (
          <div className="flex items-center justify-between pt-2 border-t border-surface-container">
            <button
              type="button"
              onClick={() => {
                const normalizedBase = (baseUnit || '').trim().toLowerCase();
                const isPackageBase = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(normalizedBase);
                const preferredOrder = isPackageBase
                  ? ['Lốc', 'Thùng', 'Kiện', ...standardUnits]
                  : ['Vỉ', 'Hộp', 'Thùng', ...standardUnits];
                const nextUnit =
                  preferredOrder.find(
                    (u) =>
                      u.trim().toLowerCase() !== normalizedBase &&
                      !rows.some((r) => r.unitName.trim().toLowerCase() === u.trim().toLowerCase())
                  ) ?? 'Thùng';
                setRows([
                  ...rows,
                  {
                    unitName: nextUnit,
                    conversionFactor: '10',
                    sellingPrice: String((basePrice || 1000) * 10),
                    barcode: '',
                    isBaseUnit: false,
                  },
                ]);
              }}
              className="h-8 px-3 rounded-md border border-border-hairline text-xs font-semibold hover:bg-surface-container cursor-pointer inline-flex items-center gap-1"
            >
              <Plus className="w-3.5 h-3.5" /> Thêm đơn vị quy đổi
            </button>

            <div className="flex gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-8 px-3 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="h-8 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {saveMutation.isPending ? 'Đang lưu...' : 'Lưu quy đổi'}
              </button>
            </div>
          </div>
        )}
      </div>
    </Modal>
  );
}
