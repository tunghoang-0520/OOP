import { Printer } from 'lucide-react';
import { Modal } from '../../../components/ui/Modal';
import {
  PharmacyReceipt,
  printPharmacyReceipt,
  type PrintableReceiptPayload,
} from '../PharmacyReceipt';
import type { CompletedReceiptState, DrugDto, SalesPricingTaxRulesDto } from './posTypes';

interface PosReceiptModalProps {
  completedReceipt: CompletedReceiptState | null;
  onClose: () => void;
  pharmacyProfile: {
    pharmacyName: string;
    pharmacyAddress: string;
    pharmacyHotline: string;
    pharmacyTaxCode: string;
    gppCertificateNumber: string;
    chiefPharmacistName: string;
  };
  salesRules: SalesPricingTaxRulesDto | undefined;
  drugMap: Map<number, DrugDto>;
}

const POS_RECEIPT_ELEMENT_ID = 'pos-pharmacy-receipt';

export function PosReceiptModal({
  completedReceipt,
  onClose,
  pharmacyProfile,
  salesRules,
  drugMap,
}: PosReceiptModalProps) {
  return (
    <Modal
      open={Boolean(completedReceipt)}
      onClose={onClose}
      title="Hóa đơn Thanh toán Thành công"
      subtitle="Đã hoàn tất xuất kho FEFO"
      maxWidthClass="max-w-lg"
    >
      {completedReceipt && (() => {
        const inv = completedReceipt.result.invoice;
        const invSubtotal = inv.subtotal || 0;
        const ratio = invSubtotal > 0 ? inv.totalAmount / invSubtotal : 1;
        const drugVat = salesRules?.drugVatRatePercent ?? 5;
        const vatSum = inv.items.reduce((s, it) => {
          const linePayable = it.quantity * it.historicalUnitPrice * ratio;
          return s + (linePayable * drugVat) / (100 + drugVat);
        }, 0);

        const receiptPayload: PrintableReceiptPayload = {
          invoiceCode: inv.invoiceCode,
          documentDate: inv.documentDate,
          pharmacyName: pharmacyProfile.pharmacyName,
          pharmacyAddress: pharmacyProfile.pharmacyAddress,
          pharmacyHotline: pharmacyProfile.pharmacyHotline,
          pharmacyTaxCode: pharmacyProfile.pharmacyTaxCode,
          gppCertificateNumber: pharmacyProfile.gppCertificateNumber,
          chiefPharmacistName: pharmacyProfile.chiefPharmacistName,
          customerName: completedReceipt.customerName,
          customerPhone: completedReceipt.customerPhone,
          paymentMethod: inv.paymentMethod,
          subtotal: inv.subtotal,
          discountAmount: inv.discountAmount,
          vatAmount: vatSum,
          totalAmount: inv.totalAmount,
          items: inv.items.map((it) => {
            const drug = drugMap.get(it.drugId);
            return {
              drugName: drug?.drugName || `Thuốc #${it.drugId}`,
              batchInfo: `Lô #${it.batchId}`,
              unit: drug?.unit || '—',
              quantity: it.quantity,
              unitPrice: it.historicalUnitPrice,
              lineTotal: it.quantity * it.historicalUnitPrice,
            };
          }),
        };

        return (
          <div className="space-y-4">
            <PharmacyReceipt data={receiptPayload} elementId={POS_RECEIPT_ELEMENT_ID} />

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() =>
                  printPharmacyReceipt(POS_RECEIPT_ELEMENT_ID, `Hóa đơn ${inv.invoiceCode}`)
                }
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <Printer className="w-4 h-4" /> In hóa đơn
              </button>
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        );
      })()}
    </Modal>
  );
}
