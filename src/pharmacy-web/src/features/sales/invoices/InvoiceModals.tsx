import { Printer } from 'lucide-react';
import {
  formatDateTime,
  formatNumber,
  formatVnd,
  translateDocumentStatus,
  translatePaymentMethod,
} from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';
import type { PharmacyProfileDto } from '../../system/usePharmacyProfile';
import type { PrintPeripheralsConfigDto } from '../../system/usePrintSettings';
import { printPharmacyReceipt, type PrintableReceiptPayload } from '../printPharmacyReceipt';
import { KiotVietReceiptPreview } from '../KiotVietReceiptPreview';
import type {
  InvoiceManagementDetailDto,
  InvoiceManagementSummaryDto,
} from './invoiceTypes';

interface InvoiceModalsProps {
  detailInvoiceId: number | null;
  onCloseDetail: () => void;
  printInvoiceId: number | null;
  onClosePrint: () => void;
  onSwitchToPrint: (id: number) => void;
  invoiceDetail: InvoiceManagementDetailDto | undefined;
  loadingDetail: boolean;
  pharmacyProfile: PharmacyProfileDto;
  printSettings: PrintPeripheralsConfigDto;
  cancelTarget: InvoiceManagementSummaryDto | null;
  cancelReason: string;
  cancelError: string | null;
  isCancelling: boolean;
  onCancelReasonChange: (v: string) => void;
  onCloseCancel: () => void;
  onConfirmCancel: () => void;
}

export function InvoiceModals({
  detailInvoiceId,
  onCloseDetail,
  printInvoiceId,
  onClosePrint,
  onSwitchToPrint,
  invoiceDetail,
  loadingDetail,
  pharmacyProfile,
  printSettings,
  cancelTarget,
  cancelReason,
  cancelError,
  isCancelling,
  onCancelReasonChange,
  onCloseCancel,
  onConfirmCancel,
}: InvoiceModalsProps) {
  return (
    <>
      <Modal
        open={detailInvoiceId !== null}
        onClose={onCloseDetail}
        title={`Chi tiết Hóa đơn ${invoiceDetail?.header.invoiceCode ?? ''}`}
        maxWidthClass="max-w-3xl"
      >
        {loadingDetail || !invoiceDetail ? (
          <div className="py-6 text-xs text-outline">Đang tải chi tiết hóa đơn...</div>
        ) : (
          <div className="space-y-4 text-xs">
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 p-3 rounded-xl bg-surface-base border border-border-hairline">
              <div>
                <span className="text-outline block">Khách hàng</span>
                <strong className="text-on-surface">{invoiceDetail.header.customerName}</strong>
                {invoiceDetail.header.customerPhone && (
                  <div className="font-mono-data text-outline">
                    {invoiceDetail.header.customerPhone}
                  </div>
                )}
              </div>
              <div>
                <span className="text-outline block">Người bán &amp; Ca</span>
                <strong className="text-on-surface">
                  {invoiceDetail.header.createdByUserName}
                </strong>
                <div className="font-mono-data text-outline">
                  {invoiceDetail.header.shiftCode ?? 'Chưa gắn ca'} •{' '}
                  {formatDateTime(invoiceDetail.header.documentDate)}
                </div>
              </div>
              <div>
                <span className="text-outline block">Thanh toán &amp; Trạng thái</span>
                <div className="flex items-center gap-2 mt-0.5">
                  <span className="font-semibold">
                    {translatePaymentMethod(invoiceDetail.header.paymentMethod)}
                  </span>
                  <StatusBadge
                    label={translateDocumentStatus(invoiceDetail.header.status)}
                    tone={
                      invoiceDetail.header.status === 'Completed'
                        ? 'safe'
                        : invoiceDetail.header.status === 'Cancelled'
                          ? 'danger'
                          : 'mint'
                    }
                  />
                </div>
              </div>
            </div>

            {invoiceDetail.header.status === 'Cancelled' && (
              <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-900 space-y-1">
                <div>
                  <strong>Hóa đơn đã bị hủy</strong> bởi{' '}
                  {invoiceDetail.header.cancelledByUserName ?? 'Admin'} lúc{' '}
                  <span className="font-mono-data">
                    {invoiceDetail.header.cancelledAt
                      ? formatDateTime(invoiceDetail.header.cancelledAt)
                      : '—'}
                  </span>
                </div>
                <div>
                  <strong>Lý do hủy:</strong> {invoiceDetail.header.cancelReason ?? '—'}
                </div>
              </div>
            )}

            <div className="overflow-x-auto border border-border-hairline rounded-xl">
              <table className="w-full text-left border-collapse">
                <thead>
                  <tr className="bg-surface-low border-b border-border-hairline text-[11px] text-on-surface-variant">
                    <th className="py-2 px-3">Mã / Tên thuốc</th>
                    <th className="py-2 px-3">ĐVT</th>
                    <th className="py-2 px-3 text-right">Lô (#Id)</th>
                    <th className="py-2 px-3 text-right">SL</th>
                    <th className="py-2 px-3 text-right">Đơn giá</th>
                    <th className="py-2 px-3 text-right">Thành tiền</th>
                  </tr>
                </thead>
                <tbody>
                  {invoiceDetail.items.map((line, idx) => (
                    <tr
                      key={`${line.drugId}-${line.batchId}-${idx}`}
                      className="border-b border-border-hairline last:border-0"
                    >
                      <td className="py-2 px-3">
                        <div className="font-semibold text-on-surface">{line.drugName}</div>
                        <div className="font-mono-data text-[11px] text-outline">
                          {line.drugCode}
                        </div>
                      </td>
                      <td className="py-2 px-3">{line.unit}</td>
                      <td className="py-2 px-3 text-right font-mono-data">#{line.batchId}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-semibold">
                        {formatNumber(line.quantity)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data">
                        {formatVnd(line.historicalUnitPrice)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">
                        {formatVnd(line.lineTotal)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="p-3 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1">
              <div className="flex justify-between">
                <span>Tạm tính:</span>
                <span className="font-mono-data font-semibold">
                  {formatVnd(invoiceDetail.header.subtotal)}
                </span>
              </div>
              <div className="flex justify-between">
                <span>Chiết khấu / Giảm giá ({invoiceDetail.header.discountStrategyCode}):</span>
                <span className="font-mono-data text-emerald-700 font-semibold">
                  -{formatVnd(invoiceDetail.header.discountAmount)}
                </span>
              </div>
              <div className="flex justify-between text-sm font-bold pt-1 border-t border-emerald-200">
                <span>Tổng thanh toán:</span>
                <span className="font-mono-data text-primary">
                  {formatVnd(invoiceDetail.header.totalAmount)}
                </span>
              </div>
              {invoiceDetail.header.earnedPoints > 0 && (
                <div className="flex justify-between text-[11px] text-emerald-800">
                  <span>Điểm tích lũy cộng:</span>
                  <span className="font-mono-data font-semibold">
                    +{formatNumber(invoiceDetail.header.earnedPoints)} điểm
                  </span>
                </div>
              )}
            </div>

            {invoiceDetail.header.notes && (
              <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
                <strong>Ghi chú:</strong> {invoiceDetail.header.notes}
              </div>
            )}

            <div className="flex justify-end gap-2 pt-2">
              {detailInvoiceId !== null && (
                <button
                  type="button"
                  onClick={() => onSwitchToPrint(detailInvoiceId)}
                  className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
                >
                  <Printer className="w-3.5 h-3.5" /> In lại hóa đơn
                </button>
              )}
              <button
                type="button"
                onClick={onCloseDetail}
                className="px-4 py-2 rounded-lg btn-primary-gradient text-white text-xs font-bold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>

      <Modal
        open={printInvoiceId !== null}
        onClose={onClosePrint}
        title="In lại Hóa đơn Bán thuốc"
        subtitle={`Khổ in: ${printSettings.receiptPaperSize} (${printSettings.receiptPrinterPort})`}
        maxWidthClass={printSettings.receiptPaperSize === 'A5' ? 'max-w-2xl' : 'max-w-lg'}
      >
        {loadingDetail || !invoiceDetail ? (
          <div className="py-6 text-xs text-outline">Đang chuẩn bị bản in...</div>
        ) : (
          (() => {
            const reprintPayload: PrintableReceiptPayload = {
              invoiceCode: invoiceDetail.header.invoiceCode,
              documentDate: invoiceDetail.header.documentDate,
              isCopy: true,
              pharmacyName: pharmacyProfile.pharmacyName,
              pharmacyAddress: pharmacyProfile.pharmacyAddress,
              pharmacyHotline: pharmacyProfile.pharmacyHotline,
              pharmacyTaxCode: pharmacyProfile.pharmacyTaxCode,
              gppCertificateNumber: pharmacyProfile.gppCertificateNumber,
              chiefPharmacistName: pharmacyProfile.chiefPharmacistName,
              customerName: invoiceDetail.header.customerName || 'Khách lẻ',
              cashierName: invoiceDetail.header.createdByUserName,
              paymentMethod: invoiceDetail.header.paymentMethod,
              subtotal: invoiceDetail.header.subtotal,
              discountAmount: invoiceDetail.header.discountAmount,
              totalAmount: invoiceDetail.header.totalAmount,
              usageNote: printSettings.receiptUsageNote,
              greetingMessage: printSettings.receiptGreetingMessage,
              paperSize: printSettings.receiptPaperSize,
              items: invoiceDetail.items.map((line) => ({
                drugName: line.drugName,
                batchInfo: `Lô #${line.batchId}`,
                unit: line.unit || '—',
                quantity: line.quantity,
                unitPrice: line.historicalUnitPrice,
                lineTotal: line.lineTotal,
              })),
            };
            return (
              <div className="space-y-4">
                <KiotVietReceiptPreview data={reprintPayload} />

                <div className="flex justify-end gap-2">
                  <button
                    type="button"
                    onClick={() => printPharmacyReceipt(reprintPayload)}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
                  >
                    <Printer className="w-4 h-4" /> In hóa đơn
                  </button>
                  <button
                    type="button"
                    onClick={onClosePrint}
                    className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
                  >
                    Đóng
                  </button>
                </div>
              </div>
            );
          })()
        )}
      </Modal>

      <Modal
        open={cancelTarget !== null}
        onClose={onCloseCancel}
        title={`Hủy Hóa đơn ${cancelTarget?.invoiceCode ?? ''}`}
        maxWidthClass="max-w-md"
      >
        {cancelTarget && (
          <div className="space-y-4">
            {cancelError && <FormErrorBanner message={cancelError} />}
            <p className="text-xs text-on-surface-variant">
              Thao tác này chỉ áp dụng cho hóa đơn lập trong vòng <strong>24 giờ</strong>. Hệ thống
              sẽ tự động hoàn tồn kho FEFO và trừ lại điểm tích lũy (nếu có).
            </p>
            <div>
              <label className="block text-xs font-semibold mb-1">Lý do hủy hóa đơn *</label>
              <textarea
                rows={3}
                value={cancelReason}
                onChange={(e) => onCancelReasonChange(e.target.value)}
                className="w-full p-2.5 rounded-lg border border-input-border text-xs"
                placeholder="Nhập lý do hủy hóa đơn..."
              />
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={onCloseCancel}
                className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
              <button
                type="button"
                disabled={isCancelling}
                onClick={onConfirmCancel}
                className="px-4 py-2 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
              >
                {isCancelling ? 'Đang hủy...' : 'Xác nhận hủy hóa đơn'}
              </button>
            </div>
          </div>
        )}
      </Modal>
    </>
  );
}
