import { AlertTriangle, CheckCircle, Copy, Printer, Save, Trash2, XCircle } from 'lucide-react';
import { dinhDangNgay, dinhDangSo, dinhDangTienVnd, dichTrangThaiChungTu } from '../../../thuVien/dinhDang';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import { ONhapSo } from '../../../thanhPhan/giaoDien/ONhapSo';
import { NhanTrangThai } from '../../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../../thanhPhan/giaoDien/OChonNgayVi';
import type { usePhieuNhapKho } from './usePhieuNhapKho';

type ImportState = ReturnType<typeof usePhieuNhapKho>;

export function HopThoaiChiTietPhieuNhap({ state }: { state: ImportState }) {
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
    isEditable, hasUnsavedChanges, subtotal, effectiveDiscount, effectiveVatPercent, effectivePaid, vatAmount, totalImportAmount, debtAdded, shelfLifeWarning,
    handleCopyReceipt, handlePrintReceipt, addLine,
    saveDraftMutation, approveMutation, cancelMutation,
  } = state;

  return (
    <HopThoai
      dangMo={detailModalOpen}
      khiDong={() => setDetailModalOpen(false)}
      tieuDe={selectedId ? `Chi tiết Phiếu nhập ${receiptCode}` : 'Soạn Phiếu nhập kho mới'}
      lopChieuRongToiDa="max-w-5xl"
      noiDung={(
      <div className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-surface-container pb-3">
          <div className="flex items-center gap-2">
            <h3 className="font-headline text-sm font-bold text-on-surface">{selectedId ? `Phiếu nhập #${selectedId}` : 'Soạn phiếu nhập mới'}</h3>
            <NhanTrangThai nhan={dichTrangThaiChungTu(currentStatus)} sacThai={currentStatus === 'HoanTat' ? 'safe' : currentStatus === 'DaHuy' ? 'danger' : 'mint'} />
          </div>
          <div className="font-mono-data text-base font-bold text-primary">Tổng: {dinhDangTienVnd(totalImportAmount)}</div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button type="button" disabled={!selectedId} onClick={handleCopyReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
            <Copy className="w-3.5 h-3.5 text-primary" /><span>Sao chép phiếu</span>
          </button>
          <button type="button" disabled={lines.length === 0} onClick={handlePrintReceipt} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
            <Printer className="w-3.5 h-3.5 text-primary" /><span>In phiếu nhập kho</span>
          </button>
        </div>

        <BieuNguLoiBieuMau thongBao={error} />

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label className="block text-[11px] font-semibold mb-1">Mã phiếu nhập *</label>
            <input type="text" disabled={!isEditable} value={receiptCode} onChange={(e) => setReceiptCode(e.target.value)} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Ngày nhập *</label>
            <OChonNgayVi giaTri={documentDate} khiThayDoi={setDocumentDate} voHieuHoa={!isEditable} />
          </div>
          <div>
            <label className="block text-[11px] font-semibold mb-1">Nhà cung cấp *</label>
            <select disabled={!isEditable} value={supplierId} onChange={(e) => setSupplierId(Number(e.target.value))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low">
              <option value={0}>-- Chọn NCC --</option>
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.tenNhaCungCap}</option>)}
            </select>
          </div>
        </div>

        {isEditable && (
          <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline space-y-2.5">
            <div className="text-[11px] font-bold uppercase text-primary">Thêm dòng lô nhập</div>
            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2">
              <select value={lineDrugId} onChange={(e) => { setLineDrugId(Number(e.target.value)); setLineConversionFactor(1); }} className="sm:col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs">
                <option value={0}>-- Chọn thuốc --</option>
                {drugs.map((d) => <option key={d.idThuoc} value={d.idThuoc}>{d.maThuoc} - {d.tenThuoc} ({d.donViTinh})</option>)}
              </select>
              <input type="text" value={lineBatchNo} onChange={(e) => setLineBatchNo(e.target.value)} placeholder="Số lô (VD: LO-2026)" className="sm:col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
              <ONhapSo min={1} giaTriDuPhong={1} giaTri={lineQty} khiThayDoiGiaTri={setLineQty} placeholder="SL" className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
              <ONhapSo min={1} giaTri={linePrice} khiThayDoiGiaTri={setLinePrice} placeholder="Giá nhập" className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
            </div>

            {lineDrugId > 0 && lineUnitConversions.some((u) => !u.laDonViCoSo && u.heSoQuyDoi > 1) && (
              <div className="flex flex-wrap items-center gap-2 text-xs">
                <span className="text-outline font-medium">Đơn vị nhập:</span>
                <select aria-label="Đơn vị quy đổi nhập kho" value={lineConversionFactor} onChange={(e) => setLineConversionFactor(Number(e.target.value))} className="h-7 px-2 rounded border border-input-border bg-surface-lowest text-xs font-medium">
                  <option value={1}>{drugMap.get(lineDrugId)?.donViTinh || 'Đơn vị gốc'} (×1)</option>
                  {lineUnitConversions.filter((u) => !u.laDonViCoSo && u.heSoQuyDoi > 1).map((u) => (
                    <option key={u.id} value={u.heSoQuyDoi}>{u.tenDonVi} (×{u.heSoQuyDoi})</option>
                  ))}
                </select>
                {lineConversionFactor > 1 && (
                  <span className="text-[11px] text-primary font-medium">
                    → Quy đổi: {dinhDangSo(lineQty * lineConversionFactor)} {drugMap.get(lineDrugId)?.donViTinh} • Giá gốc: {dinhDangTienVnd(Math.round((linePrice / lineConversionFactor) * 100) / 100)}/{drugMap.get(lineDrugId)?.donViTinh}
                  </span>
                )}
              </div>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
              <div className="sm:col-span-4 flex items-center gap-1.5 text-xs">
                <span className="text-outline shrink-0">NSX:</span>
                <OChonNgayVi giaTri={lineMfgDate} khiThayDoi={setLineMfgDate} lopCss="flex-1 h-8 px-2 rounded" />
              </div>
              <div className="sm:col-span-5 flex items-center gap-1.5 text-xs">
                <span className="text-outline shrink-0">HSD:</span>
                <OChonNgayVi giaTri={lineExpDate} khiThayDoi={setLineExpDate} lopCss="flex-1 h-8 px-2 rounded" />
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
                  const drug = drugMap.get(l.idThuoc);
                  return (
                    <tr key={`${l.idThuoc}-${l.soLo}-${idx}`}>
                      <td className="py-2 px-3 font-medium">{drug ? drug.tenThuoc : `Thuốc #${l.idThuoc}`}</td>
                      <td className="py-2 px-3 font-mono-data font-bold text-primary whitespace-nowrap">{l.soLo}</td>
                      <td className="py-2 px-3 font-mono-data text-[11px] whitespace-nowrap">{dinhDangNgay(l.ngaySanXuat)} → {dinhDangNgay(l.hanSuDung)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">{dinhDangSo(l.soLuong)}</td>
                      <td className="py-2 px-3 text-right font-mono-data whitespace-nowrap">{dinhDangTienVnd(l.donGiaNhap)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">{dinhDangTienVnd(l.soLuong * l.donGiaNhap)}</td>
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
          <div className="md:col-span-7 grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Chiết khấu (VNĐ)</label>
              <ONhapSo min={0} disabled={!isEditable} giaTri={discountAmount} khiThayDoiGiaTri={(val) => setDiscountAmount(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">VAT (%)</label>
              <ONhapSo min={0} max={100} step="0.5" disabled={!isEditable} giaTri={vatPercent} khiThayDoiGiaTri={(val) => setVatPercent(Math.max(0, val))} className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
          </div>

          <div className="md:col-span-5 rounded-xl bg-surface-low border border-border-hairline p-3 space-y-1.5 text-xs">
            <div className="flex items-center justify-between"><span className="text-outline">Tạm tính:</span><span className="font-mono-data font-medium">{dinhDangTienVnd(subtotal)}</span></div>
            {effectiveDiscount > 0 && (
              <div className="flex items-center justify-between"><span className="text-outline">Chiết khấu:</span><span className="font-mono-data font-medium text-tertiary">-{dinhDangTienVnd(effectiveDiscount)}</span></div>
            )}
            <div className="flex items-center justify-between"><span className="text-outline">Tiền VAT ({effectiveVatPercent}%):</span><span className="font-mono-data font-medium">{dinhDangTienVnd(vatAmount)}</span></div>
            <div className="flex items-center justify-between border-t border-surface-container pt-1.5">
              <span className="font-semibold text-on-surface">Tổng thanh toán:</span>
              <span className="font-mono-data font-bold text-primary text-sm">{dinhDangTienVnd(totalImportAmount)}</span>
            </div>
            {effectivePaid > 0 && (
              <div className="flex items-center justify-between"><span className="text-outline">Đã trả ngay:</span><span className="font-mono-data font-medium text-tertiary">{dinhDangTienVnd(effectivePaid)}</span></div>
            )}
            <div className="flex items-center justify-between"><span className="text-outline">Cộng vào công nợ NCC:</span><span className="font-mono-data font-bold text-warning-text">{dinhDangTienVnd(debtAdded)}</span></div>
            <p className="text-[11px] text-outline pt-1 border-t border-surface-container">
              Thanh toán công nợ cho NCC được lập tại mục Thanh toán công nợ (PCN).
            </p>
          </div>
        </div>

        {isEditable && selectedId && hasUnsavedChanges && (
          <div className="flex items-center gap-2 p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs font-medium">
            <AlertTriangle className="w-4 h-4 shrink-0" />
            <span>Có thay đổi chưa lưu. Vui lòng bấm <strong>Cập nhật nháp</strong> trước khi duyệt nhập kho.</span>
          </div>
        )}

        <div className="flex flex-wrap gap-2 pt-1">
          {isEditable && (
            <>
              <button type="button" disabled={saveDraftMutation.isPending} onClick={() => saveDraftMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
                <Save className="w-3.5 h-3.5 text-primary" /><span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
              </button>
              {selectedId && (
                <>
                  <button type="button" disabled={approveMutation.isPending || hasUnsavedChanges} onClick={() => approveMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed">
                    <CheckCircle className="w-3.5 h-3.5" /><span>Duyệt nhập kho</span>
                  </button>
                  <button type="button" disabled={cancelMutation.isPending} onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50">
                    <XCircle className="w-3.5 h-3.5" /><span>Hủy nháp</span>
                  </button>
                </>
              )}
            </>
          )}
          {currentStatus === 'HoanTat' && selectedId && (
            <button type="button" disabled={cancelMutation.isPending} onClick={() => cancelMutation.mutate()} className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50">
              <XCircle className="w-3.5 h-3.5" /><span>Hủy phiếu (chưa xuất lô)</span>
            </button>
          )}
          <button type="button" onClick={() => setDetailModalOpen(false)} className="ml-auto h-9 px-4 rounded-md border border-input-border text-xs font-semibold hover:bg-surface-low cursor-pointer">Đóng</button>
        </div>
      </div>
    )} />
  );
}
