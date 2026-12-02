import { useQuery } from '@tanstack/react-query';
import { apiGet } from '../../lib/apiClient';

export interface PrintPeripheralsConfigDto {
  receiptPaperSize: 'K80' | 'K58' | 'A5' | string;
  receiptGreetingMessage: string;
  receiptUsageNote: string;
  showPaymentQrOnReceipt: boolean;
  barcodeLabelSize: '35x22' | '40x30' | '50x30' | '30x20' | string;
  barcodeShowDrugName: boolean;
  barcodeShowCode: boolean;
  barcodeShowPrice: boolean;
  barcodeShowExpiryDate: boolean;
  receiptPrinterPort: string;
  barcodePrinterPort: string;
  barcodeScannerPort: string;
  cashDrawerPort: string;
}

export const DEFAULT_PRINT_PERIPHERALS: PrintPeripheralsConfigDto = {
  receiptPaperSize: 'K80',
  receiptGreetingMessage: 'Cảm ơn Quý khách đã tin tưởng Nhà thuốc! Chúc Quý khách mau khỏe.',
  receiptUsageNote: 'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.',
  showPaymentQrOnReceipt: true,
  barcodeLabelSize: '35x22',
  barcodeShowDrugName: true,
  barcodeShowCode: true,
  barcodeShowPrice: true,
  barcodeShowExpiryDate: true,
  receiptPrinterPort: 'USB001',
  barcodePrinterPort: 'USB002',
  barcodeScannerPort: 'HID_KEYBOARD',
  cashDrawerPort: 'RJ11_PRINTER',
};

export function usePrintSettings() {
  const query = useQuery({
    queryKey: ['print-peripherals'],
    queryFn: () => apiGet<PrintPeripheralsConfigDto>('/api/system-settings/print-peripherals'),
    staleTime: 5 * 60_000,
    retry: 1,
  });

  return {
    ...query,
    settings: query.data ?? DEFAULT_PRINT_PERIPHERALS,
  };
}
