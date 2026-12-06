import { Printer } from 'lucide-react';
import { Modal } from '../../../components/ui/Modal';
import { KiotVietReceiptPreview } from '../KiotVietReceiptPreview';
import { printPharmacyReceipt, type PrintableReceiptPayload } from '../printPharmacyReceipt';
import type { CompleteSaleResultDto, CustomerDto, DrugDto, SalesPricingTaxRulesDto } from './posTypes';

interface PosReceiptModalProps {
  completedReceipt: CompleteSaleResultDto | null;
  onClose: () => void;
  printSettings: {
    receiptPaperSize: string;
    receiptPrinterPort: string;
    receiptUsageNote: string;
    receiptGreetingMessage: string;
  };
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
  medicalSupplyCategoryIds: Set<number>;
  matchedCustomer: CustomerDto | null;
}

export function PosReceiptModal({
  completedReceipt,
  onClose,
  printSettings,
  pharmacyProfile,
  salesRules,
  drugMap,
  medicalSupplyCategoryIds,
  matchedCustomer,
}: PosReceiptModalProps) {
  return (
    <Modal
      open={Boolean(completedReceipt)}
      onClose={onClose}
      title="Hóa đơn Thanh toán Thành công"
      subtitle={`Đã hoàn tất xuất kho FEFO • Khổ in: ${printSettings.receiptPaperSize} (${printSettings.receiptPrinterPort})`}
      maxWidthClass={printSettings.receiptPaperSize === 'A5' ? 'max-w-2xl' : 'max-w-lg'}
    >
      {completedReceipt && (() => {
        const inv = completedReceipt.invoice;
        const invSubtotal = inv.subtotal || 0;
        const ratio = invSubtotal > 0 ? inv.totalAmount / invSubtotal : 1;
        const drugVat = salesRules?.drugVatRatePercent ?? 5;
        const supplyVat = salesRules?.medicalSupplyCosmeticVatRatePercent ?? 8;
        const vatSum = inv.items.reduce((s, it) => {
          const d = drugMap.get(it.drugId);
          const rate = d?.drugGroupId && medicalSupplyCategoryIds.has(d.drugGroupId) ? supplyVat : drugVat;
          const linePayable = it.quantity * it.historicalUnitPrice * ratio;
          return s + (linePayable * rate) / (100 + rate);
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
          customerName: matchedCustomer?.fullName || 'Khách lẻ',
          customerPhone: matchedCustomer?.phoneNumber || undefined,
          paymentMethod: inv.paymentMethod,
          subtotal: inv.subtotal,
          discountAmount: inv.discountAmount,
          vatAmount: vatSum,
          totalAmount: inv.totalAmount,
          usageNote: printSettings.receiptUsageNote,
          greetingMessage: printSettings.receiptGreetingMessage,
          paperSize: printSettings.receiptPaperSize,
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
            <KiotVietReceiptPreview data={receiptPayload} />

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => printPharmacyReceipt(receiptPayload)}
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
