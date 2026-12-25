import type { Dispatch, SetStateAction } from 'react';
import { Minus, Plus, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { dinhDangSo, dinhDangTienVnd } from '../../../thuVien/dinhDang';
import { dinhDangTonDaCap, type QuyDoiDonViThuocDto } from '../../khoThuoc/useQuyTacKho';
import type { DongGioHangPos, ThuocPosDto } from './kieuPos';

interface PosCartPanelProps {
  cart: DongGioHangPos[];
  setCart: Dispatch<SetStateAction<DongGioHangPos[]>>;
  onClearManualPromo: () => void;
  unitConversionsByDrug: Record<number, QuyDoiDonViThuocDto[]>;
  drugMap: Map<number, ThuocPosDto>;
}

export function BangGioHangPos({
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
                const conversions = unitConversionsByDrug[c.idThuoc] ?? [];
                const liveMaxStock = drugMap.get(c.idThuoc)?.tongTonKhaDung ?? c.tonToiDa;
                const maxQty = Math.max(1, Math.floor(liveMaxStock / (c.heSoQuyDoi ?? 1)));
                return (
                  <tr key={c.idThuoc}>
                    <td className="py-2.5 px-2.5">
                      <div className="font-semibold text-on-surface">{c.tenThuoc}</div>
                      <div className="text-[10px] text-outline">
                        {c.hoatChat} • Tồn:{' '}
                        {dinhDangTonDaCap(liveMaxStock, c.donViCoSo || c.donViTinh, conversions) ??
                          `${dinhDangSo(liveMaxStock)} ${c.donViCoSo || c.donViTinh}`}
                      </div>
                      {conversions.length > 0 && (
                        <div className="mt-1 flex items-center gap-1.5">
                          <span className="text-[10px] text-outline">ĐVT:</span>
                          <select
                            value={c.idQuyDoiDonVi ?? ''}
                            onChange={(e) => {
                              const selectedId = e.target.value ? Number(e.target.value) : null;
                              const oldRate = c.heSoQuyDoi ?? 1;
                              const currentBaseQty = c.soLuong * oldRate;
                              const drugBasePrice = c.giaCoSo ?? drugMap.get(c.idThuoc)?.giaNiemYet ?? c.donGia;
                              const drugBaseUnit = c.donViCoSo ?? drugMap.get(c.idThuoc)?.donViTinh ?? c.donViTinh;

                              if (selectedId === null) {
                                const nextQty = currentBaseQty <= c.tonToiDa ? currentBaseQty : 1;
                                setCart((p) =>
                                  p.map((x) =>
                                    x.idThuoc === c.idThuoc
                                      ? { ...x, donViTinh: drugBaseUnit, donViCoSo: drugBaseUnit, idQuyDoiDonVi: null, heSoQuyDoi: 1, donGia: drugBasePrice, soLuong: nextQty }
                                      : x
                                  )
                                );
                                return;
                              }

                              const conv = conversions.find((u) => u.id === selectedId);
                              if (!conv) return;
                              const newRate = Math.max(1, conv.heSoQuyDoi);
                              let nextQty = currentBaseQty % newRate === 0 ? currentBaseQty / newRate : 1;
                              if (nextQty * newRate > c.tonToiDa) {
                                if (newRate <= c.tonToiDa) nextQty = 1;
                                else {
                                  toast.warning(`Tồn kho (${c.tonToiDa} ${drugBaseUnit}) không đủ cho 1 ${conv.tenDonVi} (${newRate} ${drugBaseUnit}).`);
                                  return;
                                }
                              }

                              setCart((p) =>
                                p.map((x) =>
                                  x.idThuoc === c.idThuoc
                                    ? { ...x, donViTinh: conv.tenDonVi, donViCoSo: drugBaseUnit, idQuyDoiDonVi: conv.id, heSoQuyDoi: newRate, donGia: conv.giaBan, soLuong: nextQty }
                                    : x
                                )
                              );
                            }}
                            className="h-6 px-1.5 rounded border border-input-border bg-surface-lowest text-[11px] font-semibold text-primary cursor-pointer"
                          >
                            <option value="">
                              {c.donViCoSo || drugMap.get(c.idThuoc)?.donViTinh || c.donViTinh} (×1 — {dinhDangTienVnd(c.giaCoSo ?? drugMap.get(c.idThuoc)?.giaNiemYet ?? c.donGia)})
                            </option>
                            {conversions
                              .filter((u) => !u.laDonViCoSo && u.heSoQuyDoi > 1)
                              .map((u) => (
                                <option key={u.id} value={u.id}>
                                  {u.tenDonVi} (×{u.heSoQuyDoi} — {dinhDangTienVnd(u.giaBan)})
                                </option>
                              ))}
                          </select>
                        </div>
                      )}
                    </td>
                    <td className="py-2.5 px-2 text-right font-mono-data whitespace-nowrap">{dinhDangTienVnd(c.donGia)}</td>
                    <td className="py-2.5 px-2">
                      <div className="inline-flex items-center justify-center gap-1 w-full">
                        <button
                          type="button"
                          onClick={() => setCart((p) => p.map((x) => (x.idThuoc === c.idThuoc ? { ...x, soLuong: Math.max(1, x.soLuong - 1) } : x)))}
                          className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                        >
                          <Minus className="w-3 h-3" />
                        </button>
                        <input
                          type="number"
                          min={1}
                          max={maxQty}
                          value={c.soLuong}
                          onChange={(e) => {
                            const raw = Math.floor(Number(e.target.value) || 1);
                            const q = Math.max(1, Math.min(raw, maxQty));
                            if (raw > maxQty) {
                              toast.warning(`Thuốc "${c.tenThuoc}" chỉ còn tối đa ${maxQty} ${c.donViTinh} khả dụng.`);
                            }
                            setCart((p) => p.map((x) => (x.idThuoc === c.idThuoc ? { ...x, soLuong: q } : x)));
                          }}
                          className="w-10 h-6 text-center rounded border border-input-border font-mono-data font-bold"
                        />
                        <button
                          type="button"
                          onClick={() => {
                            if (c.soLuong >= maxQty) {
                              toast.warning(`Thuốc "${c.tenThuoc}" chỉ còn tối đa ${maxQty} ${c.donViTinh} khả dụng.`);
                              return;
                            }
                            setCart((p) => p.map((x) => (x.idThuoc === c.idThuoc ? { ...x, soLuong: Math.min(x.soLuong + 1, maxQty) } : x)));
                          }}
                          className="w-6 h-6 rounded border border-input-border flex items-center justify-center hover:bg-surface-low cursor-pointer shrink-0"
                        >
                          <Plus className="w-3 h-3" />
                        </button>
                      </div>
                    </td>
                    <td className="py-2.5 px-2.5 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                      {dinhDangTienVnd(c.soLuong * c.donGia)}
                    </td>
                    <td className="py-2.5 px-1.5 text-center">
                      <button
                        type="button"
                        onClick={() => setCart((p) => p.filter((x) => x.idThuoc !== c.idThuoc))}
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
