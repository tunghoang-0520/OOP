import { AlertTriangle, Ban, CheckCircle2, PlayCircle, Wallet } from 'lucide-react';
import { formatDateTime, formatVnd, translateDocumentStatus, translatePaymentMethod } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { VietQrPaymentModal } from './VietQrPaymentModal';
import { OpenShiftModal } from './OpenShiftModal';
import { PosReceiptModal } from './pos/PosReceiptModal';
import { PosDrugSearchPanel } from './pos/PosDrugSearchPanel';
import { PosCartPanel } from './pos/PosCartPanel';
import { PosCustomerPromoPanel } from './pos/PosCustomerPromoPanel';
import { PosPaymentPanel } from './pos/PosPaymentPanel';
import { usePosCheckout } from './pos/usePosCheckout';
import type { InvoiceDto } from './pos/posTypes';

export function PosCheckoutPage() {
  const state = usePosCheckout();
  const {
    isAdmin, pharmacyProfile, printSettings, navigate,
    tab, addMode, setAddMode, drugSearch, setDrugSearch, invoiceCode,
    matchedCustomer, setManualPromoOverride,
    cart, setCart, error, qrModalOpen, setQrModalOpen,
    completedReceipt, setCompletedReceipt, quickOpenShiftModal, setQuickOpenShiftModal,
    loadingShift, hasOpenShift, activeShift, drugs, unitConversionsByDrug, salesRules,
    invoices, loadingInvoices, drugMap, filteredDrugs, cartQuantities,
    finalTotal, medicalSupplyCategoryIds,
    addDrugToCart, checkoutMutation, cancelInvoiceMutation,
  } = state;

  const historyCols: DataTableColumn<InvoiceDto>[] = [
    { key: 'code', header: 'Mã Hóa Đơn', render: (i) => <span className="font-mono-data font-bold text-primary">{i.invoiceCode}</span> },
    { key: 'date', header: 'Thời gian', render: (i) => <span className="font-mono-data text-xs">{formatDateTime(i.documentDate)}</span> },
    { key: 'pay', header: 'Thanh toán', render: (i) => <span className="text-xs">{translatePaymentMethod(i.paymentMethod)}</span> },
    { key: 'total', header: 'Tổng tiền', align: 'right', render: (i) => <span className="font-mono-data font-bold">{formatVnd(i.totalAmount)}</span> },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (i) => <StatusBadge label={translateDocumentStatus(i.status)} tone={i.status === 'Completed' ? 'safe' : i.status === 'Cancelled' ? 'danger' : 'mint'} />,
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (i) =>
        isAdmin && i.status === 'Completed' ? (
          <button type="button" onClick={() => cancelInvoiceMutation.mutate(i.id)} className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer">
            <Ban className="w-3.5 h-3.5" /> Hủy 24h
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Bán thuốc</h2>
      </div>

      {!loadingShift && (
        hasOpenShift && activeShift ? (
          <div className="flex flex-wrap items-center justify-between gap-4 px-4 py-3 rounded-xl bg-emerald-50/80 border border-emerald-200 shadow-clinical text-sm text-emerald-950 animate-intro-reveal">
            <div className="flex flex-wrap items-center gap-4 sm:gap-6">
              <div className="flex items-center gap-2 font-bold text-emerald-800">
                <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                <span>Ca đang mở</span>
              </div>
              <div className="flex flex-wrap items-center gap-4 sm:gap-6 text-xs sm:text-sm">
                <div><span className="text-emerald-700">Mã ca: </span><strong className="font-mono-data">{activeShift.shiftCode}</strong></div>
                <div><span className="text-emerald-700">Người mở: </span><strong>{activeShift.openedByUserName}</strong></div>
                <div><span className="text-emerald-700">Giờ mở: </span><strong className="font-mono-data">{formatDateTime(activeShift.openedAt)}</strong></div>
              </div>
            </div>
            <button type="button" onClick={() => navigate('/shifts')} className="group inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-surface-lowest border border-emerald-200 hover:border-emerald-400 hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-emerald-800 transition-all duration-200 cursor-pointer">
              <Wallet className="w-3.5 h-3.5 transition-transform duration-200 group-hover:scale-110" /> Quản lý &amp; Giao ca
            </button>
          </div>
        ) : (
          <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-2.5 rounded-xl bg-amber-50 border border-amber-300 shadow-clinical text-xs text-amber-900 animate-intro-reveal">
            <div className="flex items-center gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
              <span><strong>Chưa có ca làm việc đang mở.</strong> Vui lòng mở ca thu ngân trước khi thanh toán hóa đơn POS.</span>
            </div>
            <button type="button" onClick={() => setQuickOpenShiftModal(true)} className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold transition-all duration-150 active:scale-[0.98] cursor-pointer">
              <PlayCircle className="w-3.5 h-3.5" /> Mở ca ngay
            </button>
          </div>
        )
      )}

      {tab === 'pos' ? (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          <PosDrugSearchPanel
            addMode={addMode}
            onAddModeChange={setAddMode}
            drugSearch={drugSearch}
            onDrugSearchChange={setDrugSearch}
            drugs={drugs}
            filteredDrugs={filteredDrugs}
            cartQuantities={cartQuantities}
            unitConversionsByDrug={unitConversionsByDrug}
            onAddDrug={addDrugToCart}
          />
          <div className="lg:col-span-5 space-y-4">
            <PosCartPanel
              cart={cart}
              setCart={setCart}
              onClearManualPromo={() => setManualPromoOverride(false)}
              unitConversionsByDrug={unitConversionsByDrug}
              drugMap={drugMap}
            />
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5 lg:sticky lg:top-20">
              <FormErrorBanner message={error} />
              <PosCustomerPromoPanel state={state} />
              <PosPaymentPanel state={state} />
            </div>
          </div>
        </div>
      ) : (
        <div className="space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-3 bg-surface-lowest border border-border-hairline rounded-xl px-4 py-3 shadow-clinical">
            <span className="text-xs text-on-surface-variant">
              Hiển thị nhanh hóa đơn 90 ngày gần nhất. Cần lọc nâng cao, xem chi tiết lô FEFO hoặc in lại?
            </span>
            <button type="button" onClick={() => navigate('/invoices')} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98]">
              Mở Quản lý Hóa đơn đầy đủ →
            </button>
          </div>
          <DataTable columns={historyCols} data={invoices} rowKey={(i) => i.id} loading={loadingInvoices} />
        </div>
      )}

      <PosReceiptModal
        completedReceipt={completedReceipt}
        onClose={() => setCompletedReceipt(null)}
        printSettings={printSettings}
        pharmacyProfile={pharmacyProfile}
        salesRules={salesRules}
        drugMap={drugMap}
        medicalSupplyCategoryIds={medicalSupplyCategoryIds}
        matchedCustomer={matchedCustomer}
      />
      <VietQrPaymentModal
        open={qrModalOpen}
        onClose={() => setQrModalOpen(false)}
        invoiceCode={invoiceCode}
        amount={finalTotal}
        isAdmin={isAdmin}
        isSubmitting={checkoutMutation.isPending}
        submitError={error}
        onConfirmPaid={() => checkoutMutation.mutate()}
      />
      <OpenShiftModal open={quickOpenShiftModal} onClose={() => setQuickOpenShiftModal(false)} />
    </div>
  );
}
