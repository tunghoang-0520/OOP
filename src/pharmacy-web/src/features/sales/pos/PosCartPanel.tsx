import type { Dispatch, SetStateAction } from 'react';
import { Minus, Plus, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import { formatMultiLevelStock, type DrugUnitConversionDto } from '../../inventory/useInventoryRules';
import type { CartLine, DrugDto } from './posTypes';

interface PosCartPanelProps {
  cart: CartLine[];
  setCart: Dispatch<SetStateAction<CartLine[]>>;
  onClearManualPromo: () => void;
  unitConversionsByDrug: Record<number, DrugUnitConversionDto[]>;
  drugMap: Map<number, DrugDto>;
}

export function PosCartPanel({
  cart,
  setCart,
  onClearManualPromo,
  unitConversionsByDrug,
  drugMap,
}: PosCartPanelProps) {
  return (
    <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
      <div className="px-4 py-3 border-b border-surface-container flex flex-wrap items-center justify-between gap-2">
        <h3 className="font-headline text-base font-bold">Giỏ hàng ({cart.length})</h3>
        {cart.length > 0 && (
          <button
            type="button"
            onClick={() => {
              setCart([]);
              onClearManualPromo();
            }}
            className="text-xs text-error font-semibold hover:underline cursor-pointer"
          >
            Xóa giỏ
          </button>
        )}
      </div>
      <div className="overflow-x-auto max-h-72 overflow-y-auto">
        <table className="w-full text-left border-collapse text-xs">
          <thead>
            <tr className="bg-surface-low text-outline uppercase text-[10px] border-b border-border-hairline sticky top-0 z-10">
              <th className="py-2.5 px-2.5">Thuốc</th>
              <th className="py-2.5 px-2 text-right">Đơn giá</th>
              <th className="py-2.5 px-2 text-center">Số lượng</th>
              <th className="py-2.5 px-2.5 text-right">Thành tiền</th>
              <th className="py-2.5 px-1.5" />
            </tr>
          </thead>
          <tbody className="divide-y divide-surface-container">
            {cart.length === 0 ? (
              <tr>
                <td colSpan={5} className="py-10 text-center text-outline">
                  Chọn thuốc từ danh sách bên trái để thêm vào giỏ hàng.
                </td>
              </tr>
            ) : (
              cart.map((c) => {
                const conversions = unitConversionsByDrug[c.drugId] ?? [];
                const maxQty = Math.max(1, Math.floor(c.maxStock / (c.conversionRate ?? 1)));
                return (
                  <tr key={c.drugId}>
                    <td className="py-2.5 px-2.5">
                      <div className="font-semibold text-on-surface">{c.drugName}</div>
                      <div className="text-[10px] text-outline">
                        {c.activeIngredient} • Tồn:{' '}
                        {formatMultiLevelStock(c.maxStock, c.baseUnit || c.unit, conversions) ??
                          `${formatNumber(c.maxStock)} ${c.baseUnit || c.unit}`}
                      </div>
                      {conversions.length > 0 && (
                        <div className="mt-1 flex items-center gap-1.5">
                          <span className="text-[10px] text-outline">ĐVT:</span>
                          <select
                            value={c.unitConversionId ?? ''}
                            onChange={(e) => {
                              const selectedId = e.target.value ? Number(e.target.value) : null;
                              const oldRate = c.conversionRate ?? 1;
                              const currentBaseQty = c.quantity * oldRate;
                              const drugBasePrice = c.basePrice ?? drugMap.get(c.drugId)?.listPrice ?? c.unitPrice;
                              const drugBaseUnit = c.baseUnit ?? drugMap.get(c.drugId)?.unit ?? c.unit;

                              if (selectedId === null) {
                                const nextQty = currentBaseQty <= c.maxStock ? currentBaseQty : 1;
                                setCart((p) =>
                                  p.map((x) =>
                                    x.drugId === c.drugId
                                      ? { ...x, unit: drugBaseUnit, baseUnit: drugBaseUnit, unitConversionId: null, conversionRate: 1, unitPrice: drugBasePrice, quantity: nextQty }
                                      : x
                                  )
                                );
                                return;
                              }

                              const conv = conversions.find((u) => u.id === selectedId);
                              if (!conv) return;
                              const newRate = Math.max(1, conv.conversionFactor);
                              let nextQty = currentBaseQty % newRate === 0 ? currentBaseQty / newRate : 1;
                              if (nextQty * newRate > c.maxStock) {
                                if (newRate <= c.maxStock) nextQty = 1;
                                else {
                                  toast.warning(`Tồn kho (${c.maxStock} ${drugBaseUnit}) không đủ cho 1 ${conv.unitName} (${newRate} ${drugBaseUnit}).`);
                                  return;
                                }
                              }

                              setCart((p) =>
                                p.map((x) =>
                                  x.drugId === c.drugId
                                    ? { ...x, unit: conv.unitName, baseUnit: drugBaseUnit, unitConversionId: conv.id, conversionRate: newRate, unitPrice: conv.sellingPrice, quantity: nextQty }
                                    : x
                                )
                              );
                            }}
                            className="h-6 px-1.5 rounded border border-input-border bg-surface-lowest text-[11px] font-semibold text-primary cursor-pointer"
                          >
                            <option value="">
                              {c.baseUnit || drugMap.get(c.drugId)?.unit || c.unit} (×1 — {formatVnd(c.basePrice ?? drugMap.get(c.drugId)?.listPrice ?? c.unitPrice)})
                            </option>
                            {conversions
                              .filter((u) => !u.isBaseUnit && u.conversionFactor > 1)
                              .map((u) => (
                                <option key={u.id} value={u.id}>
                                  {u.unitName} (×{u.conversionFactor} — {formatVnd(u.sellingPrice)})
                                </option>
                              ))}
                          </select>
                        </div>
                      )}
                    </td>
                    <td className="py-2.5 px-2 text-right font-mono-data whitespace-nowrap">{formatVnd(c.unitPrice)}</td>
                    <td className="py-2.5 px-2">
                      <div className="inline-flex items-center justify-center gap-1 w-full">
                        <button
                          type="button"
                          onClick={() => setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: Math.max(1, x.quantity - 1) } : x)))}
                          className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                        >
                          <Minus className="w-3 h-3" />
                        </button>
                        <input
                          type="number"
                          min={1}
                          max={maxQty}
                          value={c.quantity}
                          onChange={(e) => {
                            const raw = Math.floor(Number(e.target.value) || 1);
                            const q = Math.max(1, Math.min(raw, maxQty));
                            if (raw > maxQty) {
                              toast.warning(`Thuốc "${c.drugName}" chỉ còn tối đa ${maxQty} ${c.unit} khả dụng.`);
                            }
                            setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: q } : x)));
                          }}
                          className="w-10 h-6 text-center rounded border border-input-border font-mono-data font-bold"
                        />
                        <button
                          type="button"
                          onClick={() => {
                            if (c.quantity >= maxQty) {
                              toast.warning(`Thuốc "${c.drugName}" chỉ còn tối đa ${maxQty} ${c.unit} khả dụng.`);
                              return;
                            }
                            setCart((p) => p.map((x) => (x.drugId === c.drugId ? { ...x, quantity: Math.min(x.quantity + 1, maxQty) } : x)));
                          }}
                          className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                        >
                          <Plus className="w-3 h-3" />
                        </button>
                      </div>
                    </td>
                    <td className="py-2.5 px-2.5 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                      {formatVnd(c.quantity * c.unitPrice)}
                    </td>
                    <td className="py-2.5 px-1.5 text-center">
                      <button
                        type="button"
                        onClick={() => setCart((p) => p.filter((x) => x.drugId !== c.drugId))}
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
    </div>
  );
}
