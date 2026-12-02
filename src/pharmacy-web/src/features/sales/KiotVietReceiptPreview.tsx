import { QRCodeSVG } from 'qrcode.react';
import { formatDateTime, formatNumber, formatVnd, translatePaymentMethod } from '../../lib/formatters';
import { type PrintableReceiptPayload } from './printPharmacyReceipt';

export function KiotVietReceiptPreview({ data }: { data: PrintableReceiptPayload }) {
  const isThermal = data.paperSize === 'K58' || data.paperSize === 'K80';
  const totalQty = data.items.reduce((s, x) => s + x.quantity, 0);
  const legalParts = [
    data.pharmacyTaxCode ? `MST: ${data.pharmacyTaxCode}` : '',
    data.gppCertificateNumber ? `GPP: ${data.gppCertificateNumber}` : '',
  ]
    .filter(Boolean)
    .join(' • ');

  return (
    <div
      id="pos-print-receipt"
      className={`p-4 border border-border-hairline rounded-lg space-y-2.5 bg-white text-slate-900 ${
        data.paperSize === 'K58'
          ? 'max-w-[260px] mx-auto text-[11px]'
          : data.paperSize === 'A5'
            ? 'w-full text-xs'
            : 'max-w-[360px] mx-auto text-xs'
      }`}
    >
      {/* Header */}
      <div className="text-center border-b border-dashed border-slate-400 pb-2 space-y-0.5">
        <div className="font-extrabold uppercase text-sm tracking-wide">
          {data.pharmacyName || 'NHÀ THUỐC GPP'}
        </div>
        {data.pharmacyAddress && <div className="text-[11px] text-slate-600">Đ/c: {data.pharmacyAddress}</div>}
        {data.pharmacyHotline && <div className="text-[11px] text-slate-600">ĐT: {data.pharmacyHotline}</div>}
        {legalParts && <div className="text-[10px] text-slate-500">{legalParts}</div>}
      </div>

      {/* Title */}
      <div className="text-center">
        <div className="font-extrabold text-sm uppercase tracking-wide">
          HÓA ĐƠN BÁN HÀNG{data.isCopy ? ' (IN LẠI)' : ''}
        </div>
        <div className="text-[11px] text-slate-600">
          Số HĐ: <strong className="font-mono-data text-slate-900">{data.invoiceCode}</strong> |{' '}
          {formatDateTime(data.documentDate)}
        </div>
      </div>

      {/* Meta */}
      <div
        className={`border-y border-dashed border-slate-300 py-1.5 text-[11px] grid gap-y-0.5 gap-x-3 ${
          isThermal ? 'grid-cols-1' : 'grid-cols-2'
        }`}
      >
        <div>
          <strong>Khách hàng:</strong> {data.customerName || 'Khách lẻ'}
          {data.customerPhone ? ` (${data.customerPhone})` : ''}
        </div>
        <div>
          <strong>Thu ngân:</strong> {data.cashierName || data.chiefPharmacistName || 'Dược sĩ quầy'}
        </div>
      </div>

      {/* Items */}
      <table className="w-full border-collapse text-[11px]">
        <thead>
          {isThermal ? (
            <tr className="border-y border-slate-900 text-slate-800">
              <th className="py-1 text-left font-bold">Đơn giá</th>
              <th className="py-1 text-center font-bold">SL</th>
              <th className="py-1 text-right font-bold">Thành tiền</th>
            </tr>
          ) : (
            <tr className="border-y border-slate-900 bg-slate-50 text-slate-800">
              <th className="py-1 px-1 text-center font-bold w-8">STT</th>
              <th className="py-1 px-1 text-left font-bold">Tên thuốc &amp; Cách dùng</th>
              <th className="py-1 px-1 text-center font-bold w-12">ĐVT</th>
              <th className="py-1 px-1 text-right font-bold w-12">SL</th>
              <th className="py-1 px-1 text-right font-bold w-20">Đơn giá</th>
              <th className="py-1 px-1 text-right font-bold w-24">Thành tiền</th>
            </tr>
          )}
        </thead>
        <tbody>
          {isThermal
            ? data.items.map((item, idx) => (
                <tr key={idx} className="border-b border-dashed border-slate-300">
                  <td colSpan={3} className="py-1.5">
                    <div className="font-semibold">
                      {idx + 1}. {item.drugName}
                    </div>
                    <div className="text-[10px] text-slate-500">
                      Cách dùng: {item.usageTiming || 'Sáng .... | Trưa .... | Chiều .... | Tối .... (Trước/Sau ăn)'}
                    </div>
                    <div className="flex justify-between font-mono-data text-[10.5px] mt-0.5">
                      <span>{formatVnd(item.unitPrice)}</span>
                      <span>
                        {formatNumber(item.quantity)} {item.unit || ''}
                      </span>
                      <span className="font-bold">{formatVnd(item.lineTotal)}</span>
                    </div>
                  </td>
                </tr>
              ))
            : data.items.map((item, idx) => (
                <tr key={idx} className="border-b border-dashed border-slate-300">
                  <td className="py-1.5 px-1 text-center">{idx + 1}</td>
                  <td className="py-1.5 px-1">
                    <div className="font-semibold">{item.drugName}</div>
                    <div className="text-[10px] text-slate-500">
                      Cách dùng: {item.usageTiming || 'Sáng ...... | Trưa ...... | Chiều ...... | Tối ...... (Trước/Sau ăn)'}
                    </div>
                  </td>
                  <td className="py-1.5 px-1 text-center">{item.unit || '—'}</td>
                  <td className="py-1.5 px-1 text-right font-mono-data">{formatNumber(item.quantity)}</td>
                  <td className="py-1.5 px-1 text-right font-mono-data">{formatVnd(item.unitPrice)}</td>
                  <td className="py-1.5 px-1 text-right font-mono-data font-bold">{formatVnd(item.lineTotal)}</td>
                </tr>
              ))}
        </tbody>
      </table>

      {/* Totals */}
      <div className="border-t border-slate-900 pt-1.5 space-y-1 text-[11px]">
        <div className="flex justify-between">
          <span>Tổng số lượng ({data.items.length} mặt hàng):</span>
          <span className="font-mono-data">{formatNumber(totalQty)}</span>
        </div>
        <div className="flex justify-between">
          <span>Tổng tiền hàng:</span>
          <span className="font-mono-data">{formatVnd(data.subtotal)}</span>
        </div>
        {data.discountAmount > 0 && (
          <div className="flex justify-between text-emerald-700">
            <span>Chiết khấu:</span>
            <span className="font-mono-data">-{formatVnd(data.discountAmount)}</span>
          </div>
        )}
        {data.vatAmount !== undefined && data.vatAmount > 0 && (
          <div className="flex justify-between text-slate-500">
            <span>Thuế GTGT (đã gồm):</span>
            <span className="font-mono-data">{formatVnd(Math.round(data.vatAmount))}</span>
          </div>
        )}
        <div className="flex justify-between font-extrabold text-sm pt-1 border-t border-dashed border-slate-400">
          <span>Tổng thanh toán:</span>
          <span className="font-mono-data text-primary">{formatVnd(data.totalAmount)}</span>
        </div>
        <div className="flex justify-between text-[11px] text-slate-600">
          <span>Thanh toán:</span>
          <span className="font-semibold text-slate-900">
            {data.paymentMethod !== undefined ? translatePaymentMethod(data.paymentMethod as never) : 'Tiền mặt'}
          </span>
        </div>
      </div>

      {/* Usage Note */}
      <div className="p-2 rounded border border-dashed border-slate-400 bg-slate-50 text-[10.5px] leading-snug">
        <strong>Lưu ý HDSD:</strong>{' '}
        {data.usageNote?.trim() || 'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.'}
      </div>

      {/* QR & Signatures */}
      <div
        className={`pt-2 border-t border-dashed border-slate-300 flex items-center gap-3 ${
          isThermal ? 'flex-col justify-center' : 'justify-between'
        }`}
      >
        <div className="text-center">
          <QRCodeSVG
            value={`PHARMACY|${data.invoiceCode}|${Math.round(data.totalAmount)}`}
            size={data.paperSize === 'K58' ? 68 : 76}
            level="M"
          />
          <div className="text-[10px] text-slate-500 mt-0.5">Quét QR đối chiếu ({data.invoiceCode})</div>
        </div>
        {!isThermal && (
          <div className="flex-1 flex justify-around text-center text-[11px]">
            <div>
              <div className="font-bold">Người mua hàng</div>
              <div className="h-7" />
              <div className="text-[10px] text-slate-500">(Ký, ghi rõ họ tên)</div>
            </div>
            <div>
              <div className="font-bold">Dược sĩ bán hàng</div>
              <div className="h-7" />
              <div className="text-[10px] text-slate-500">(Ký, ghi rõ họ tên)</div>
            </div>
          </div>
        )}
      </div>

      <div className="text-center text-[11px] italic text-slate-600">
        {data.greetingMessage?.trim() || 'Cảm ơn quý khách và hẹn gặp lại!'}
      </div>
    </div>
  );
}
