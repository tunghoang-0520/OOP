import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowRight, Layers, Plus, Sparkles, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPut, ApiError } from '../../../lib/apiClient';
import { cn } from '../../../lib/cn';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import type { DrugUnitConversionDto } from '../useInventoryRules';

interface EditableUnitRow {
  unitName: string;
  conversionFactor: string;
  sellingPrice: string;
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
          isBaseUnit: x.isBaseUnit,
        }))
      );
    } else {
      setRows([
        {
          unitName: baseUnit || 'Viên',
          conversionFactor: '1',
          sellingPrice: String(basePrice > 0 ? basePrice : 1000),
          isBaseUnit: true,
        },
      ]);
    }
  }, [open, isLoading, existing, baseUnit, basePrice]);

  // Live visual chain sorted from largest packaging tier down to the base unit
  const visualTiers = useMemo(() => {
    const parsed = rows
      .map((r) => ({
        unitName: r.unitName.trim(),
        factor: r.isBaseUnit ? 1 : Number(r.conversionFactor),
        price: Number(r.sellingPrice),
        isBaseUnit: r.isBaseUnit,
      }))
      .filter((x) => x.unitName && Number.isInteger(x.factor) && x.factor >= 1 && !Number.isNaN(x.price) && x.price > 0)
      .sort((a, b) => b.factor - a.factor);

    const largestFactor = parsed[0]?.factor ?? 1;
    return parsed.map((tier, idx) => ({
      ...tier,
      stepLabel:
        idx === 0
          ? `1 ${tier.unitName}`
          : largestFactor % tier.factor === 0
            ? `${formatNumber(largestFactor / tier.factor)} ${tier.unitName}`
            : `1 ${tier.unitName} = ${formatNumber(tier.factor)} ${baseUnit || 'ĐVT'}`,
      impliedBasePrice: Math.round(tier.price / tier.factor),
    }));
  }, [rows, baseUnit]);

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
      <div className="space-y-4">
        <FormErrorBanner message={err} />

        {/* Visual step chain preview */}
        {!isLoading && visualTiers.length > 0 && (
          <div className="rounded-xl bg-gradient-to-br from-teal-50/90 via-surface-low to-surface-lowest border border-teal-200/80 p-3.5 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="inline-flex items-center gap-1.5 text-[11px] font-bold uppercase tracking-wider text-primary">
                <Sparkles className="w-3.5 h-3.5" /> Chuỗi quy đổi trực quan
              </div>
              <span className="text-[11px] text-outline font-medium">
                {visualTiers.length} cấp đơn vị
              </span>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              {visualTiers.map((tier, idx) => (
                <div key={`${tier.unitName}-${idx}`} className="inline-flex items-center gap-2">
                  <span
                    className={cn(
                      'inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg border text-xs font-bold shadow-xs',
                      tier.isBaseUnit
                        ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
                        : 'bg-white border-teal-200 text-primary'
                    )}
                  >
                    <Layers className="w-3.5 h-3.5 opacity-75" />
                    <span className="font-mono-data">{idx === 0 ? tier.stepLabel : `= ${tier.stepLabel}`}</span>
                  </span>
                  {idx < visualTiers.length - 1 && (
                    <ArrowRight className="w-3.5 h-3.5 text-teal-500 shrink-0" />
                  )}
                </div>
              ))}
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2 pt-1">
              {visualTiers.map((tier, idx) => (
                <div
                  key={`card-${tier.unitName}-${idx}`}
                  className={cn(
                    'rounded-lg border p-2.5 bg-white/95',
                    tier.isBaseUnit ? 'border-emerald-200' : 'border-border-hairline'
                  )}
                >
                  <div className="flex items-center justify-between gap-1">
                    <span className="text-xs font-bold text-on-surface">{tier.unitName}</span>
                    {tier.isBaseUnit ? (
                      <span className="px-1.5 py-0.5 rounded bg-emerald-50 text-emerald-700 text-[10px] font-bold">
                        Đơn vị gốc
                      </span>
                    ) : (
                      <span className="font-mono-data text-[10px] font-semibold text-primary bg-teal-50 px-1.5 py-0.5 rounded">
                        ×{formatNumber(tier.factor)}
                      </span>
                    )}
                  </div>
                  <div className="font-mono-data text-sm font-bold text-primary mt-1">
                    {formatVnd(tier.price)}
                  </div>
                  <div className="text-[10.5px] text-outline font-mono-data mt-0.5">
                    {tier.isBaseUnit
                      ? `Hệ số 1 ${baseUnit || 'ĐVT'}`
                      : `≈ ${formatVnd(tier.impliedBasePrice)} / ${baseUnit || 'ĐVT'}`}
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}

        {(() => {
          const normalizedBase = (baseUnit || '').trim().toLowerCase();
          const isPackageBase = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(normalizedBase);
          const exampleText = isPackageBase
            ? `VD: 1 Lốc = 5 ${baseUnit}, 1 Thùng = 20 ${baseUnit}`
            : `VD: 1 Vỉ = 10 ${baseUnit || 'Viên'}, 1 Hộp = 100 ${baseUnit || 'Viên'}`;
          return (
            <p className="text-xs text-outline">
              Thiết lập các đơn vị đóng gói lớn hơn đơn vị cơ bản <strong>{baseUnit || 'ĐVT'}</strong> ({exampleText}) kèm giá bán.
              {isPackageBase && (
                <span className="block mt-1 text-[11px] text-amber-800 bg-amber-50 border border-amber-200/80 rounded-lg px-2.5 py-1.5">
                  Lưu ý: Đơn vị cơ bản hiện tại là &ldquo;{baseUnit}&rdquo; (hệ số 1). Nếu muốn quy đổi từ Viên/Vỉ lên Hộp, hãy đổi Đơn vị cơ bản của thuốc về &ldquo;Viên&rdquo;.
                </span>
              )}
            </p>
          );
        })()}

        {isLoading ? (
          <div className="py-6 text-center text-xs text-outline">Đang tải quy đổi đơn vị...</div>
        ) : (
          <div className="space-y-2 max-h-72 overflow-y-auto custom-scroll pr-0.5">
            {rows.map((row, idx) => (
              <div
                key={idx}
                className={cn(
                  'grid grid-cols-12 gap-2.5 items-center p-3 rounded-xl border text-xs transition-colors',
                  row.isBaseUnit
                    ? 'border-emerald-200 bg-emerald-50/40'
                    : 'border-border-hairline bg-surface-lowest hover:border-primary/40'
                )}
              >
                <div className="col-span-4">
                  <div className="flex items-center justify-between mb-1">
                    <label className="text-[10.5px] font-semibold text-on-surface-variant">Đơn vị</label>
                    {row.isBaseUnit && (
                      <span className="text-[9.5px] font-bold text-emerald-700 bg-emerald-100/80 px-1.5 py-0.5 rounded">
                        Gốc (×1)
                      </span>
                    )}
                  </div>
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
                    className="w-full h-8 px-2.5 rounded-md border border-input-border bg-white text-xs font-medium focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                  />
                </div>
                <div className="col-span-3">
                  <label className="block text-[10.5px] font-semibold text-on-surface-variant mb-1">Quy đổi</label>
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
                    className="w-full h-8 px-2.5 rounded-md border border-input-border bg-white text-xs font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                  />
                </div>
                <div className="col-span-4">
                  <label className="block text-[10.5px] font-semibold text-on-surface-variant mb-1">Giá bán (đ)</label>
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
                    className="w-full h-8 px-2.5 rounded-md border border-input-border bg-white text-xs font-mono-data font-semibold text-primary focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                  />
                </div>
                <div className="col-span-1 flex justify-end pt-5">
                  {canEdit && !row.isBaseUnit && (
                    <button
                      type="button"
                      onClick={() => setRows(rows.filter((_, i) => i !== idx))}
                      className="p-1.5 text-error hover:bg-rose-50 rounded-md cursor-pointer transition-colors"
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
          <div className="flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-surface-container">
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
                    isBaseUnit: false,
                  },
                ]);
              }}
              className="h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold hover:bg-surface-low hover:border-primary/40 cursor-pointer inline-flex items-center gap-1.5 transition-colors"
            >
              <Plus className="w-3.5 h-3.5 text-primary" /> Thêm đơn vị quy đổi
            </button>

            <div className="flex gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-3.5 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer transition-colors"
              >
                Đóng
              </button>
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="btn-primary-gradient h-9 px-4 rounded-lg text-white text-xs font-semibold cursor-pointer disabled:opacity-60 shadow-sm active:scale-[0.98] transition-all"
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
