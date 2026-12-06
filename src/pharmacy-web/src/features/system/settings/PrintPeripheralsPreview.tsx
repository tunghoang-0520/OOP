import { QrCode } from 'lucide-react';
import type { ConfigFormState } from './settingsMetadata';

export function PrintPeripheralsPreview({ formValues }: { formValues: ConfigFormState }) {
  const paperSize = formValues['ReceiptPaperSize'] || 'K80';
  const labelSize = formValues['BarcodeLabelSize'] || '35x22';

  return (
    <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
      <div className="flex items-center justify-between border-b border-border-hairline pb-3">
        <div>
          <h4 className="font-headline text-[15px] font-bold text-on-surface">
            Xem trước trực tiếp Mẫu hóa đơn &amp; Tem nhãn mã vạch
          </h4>
        </div>
        <span className="text-xs font-mono font-semibold px-3 py-1 rounded-lg bg-primary/10 text-primary">
          {paperSize} • Tem {labelSize}mm
        </span>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-5 items-start">
        <div className="bg-surface-base rounded-lg border border-border-hairline p-4 flex flex-col items-center">
          <div className="text-[11px] font-semibold text-outline mb-2 self-start">
            Mẫu hóa đơn ({paperSize})
          </div>
          <div
            className={`bg-white border border-dashed border-outline-variant rounded-md p-3 text-[11px] text-on-surface shadow-sm space-y-2 transition-all ${
              paperSize === 'K58'
                ? 'w-[220px]'
                : paperSize === 'A5'
                  ? 'w-full max-w-[380px]'
                  : 'w-[290px]'
            }`}
          >
            <div className="text-center border-b border-dashed border-outline-variant pb-1.5">
              <div className="font-bold text-primary uppercase text-xs">
                {formValues['PharmacyName'] || 'PharmCare Pro — Nhà thuốc GPP'}
              </div>
              <div className="text-[10px] text-outline">HÓA ĐƠN BÁN LẺ • HD-DEMO-001</div>
            </div>
            <div className="space-y-1 text-[10px]">
              <div className="flex justify-between">
                <span>Panadol Extra (Hộp) × 1</span>
                <span className="font-mono font-semibold">35.000đ</span>
              </div>
              <div className="flex justify-between font-bold border-t border-surface-container pt-1">
                <span>TỔNG CỘNG:</span>
                <span className="font-mono text-primary">35.000đ</span>
              </div>
            </div>
            {formValues['ShowPaymentQrOnReceipt'] !== 'false' && (
              <div className="border-t border-dashed border-outline-variant pt-2 flex flex-col items-center gap-1">
                <div className="w-14 h-14 rounded border border-border-hairline bg-surface-base flex items-center justify-center">
                  <QrCode className="w-10 h-10 text-on-surface" />
                </div>
                <span className="text-[9px] text-outline">Quét mã VietQR để thanh toán</span>
              </div>
            )}
            {(formValues['ReceiptUsageNote'] ?? '').trim() && (
              <div className="border-t border-dashed border-outline-variant pt-1.5 text-[9.5px] text-amber-800 bg-amber-50/70 rounded px-2 py-1 leading-snug">
                <strong>Lưu ý HDSD:</strong> {formValues['ReceiptUsageNote']}
              </div>
            )}
            {(formValues['ReceiptGreetingMessage'] ?? '').trim() && (
              <div className="text-center text-[10px] italic text-outline pt-0.5">
                {formValues['ReceiptGreetingMessage']}
              </div>
            )}
          </div>
        </div>

        <div className="space-y-4">
          <div className="bg-surface-base rounded-lg border border-border-hairline p-4 flex flex-col items-center">
            <div className="text-[11px] font-semibold text-outline mb-2 self-start">
              Tem nhãn mã vạch ({labelSize} mm)
            </div>
            <div
              className={`bg-white border border-border-hairline rounded p-2.5 shadow-sm flex flex-col justify-between text-on-surface transition-all ${
                labelSize === '50x30'
                  ? 'w-[250px] min-h-[120px]'
                  : labelSize === '40x30'
                    ? 'w-[215px] min-h-[115px]'
                    : labelSize === '30x20'
                      ? 'w-[175px] min-h-[90px]'
                      : 'w-[195px] min-h-[100px]'
              }`}
            >
              {formValues['BarcodeShowDrugName'] !== 'false' && (
                <div className="font-bold text-[11px] leading-tight truncate">
                  Paracetamol 500mg (Hộp 10 vỉ)
                </div>
              )}
              {formValues['BarcodeShowCode'] !== 'false' && (
                <div className="my-1.5 flex flex-col items-center">
                  <div className="flex items-stretch gap-[1.5px] h-7">
                    {[2, 1, 3, 1, 2, 1, 1, 3, 2, 1, 2, 1, 3, 1, 2, 2, 1, 3, 1, 2].map((w, idx) => (
                      <span
                        key={idx}
                        className="bg-on-surface inline-block"
                        style={{ width: `${w}px` }}
                      />
                    ))}
                  </div>
                  <span className="font-mono text-[9px] tracking-widest mt-0.5">8934567890123</span>
                </div>
              )}
              <div className="flex items-center justify-between text-[10px] gap-2 pt-0.5 border-t border-surface-container">
                {formValues['BarcodeShowPrice'] !== 'false' ? (
                  <span className="font-mono font-bold text-primary">45.000đ</span>
                ) : (
                  <span />
                )}
                {formValues['BarcodeShowExpiryDate'] !== 'false' && (
                  <span className="font-mono text-[9px] text-outline">HSD: 12/2027</span>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
