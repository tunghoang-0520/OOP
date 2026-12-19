import type { CSSProperties } from 'react';
import {
  Ban,
  CheckCircle2,
  Eye,
  FileText,
  Printer,
  RotateCcw,
  Search,
  Wallet,
  XCircle,
} from 'lucide-react';
import {
  formatDateTime,
  formatNumber,
  formatVnd,
  translateDocumentStatus,
  translatePaymentMethod,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { InvoiceModals } from './invoices/InvoiceModals';
import { useInvoiceManagement } from './invoices/useInvoiceManagement';
import type { InvoiceManagementSummaryDto } from './invoices/invoiceTypes';

export function InvoiceManagementPage() {
  const im = useInvoiceManagement();

  const columns: DataTableColumn<InvoiceManagementSummaryDto>[] = [
    {
      key: 'code',
      header: 'Mã Hóa đơn',
      render: (i) => <span className="font-mono-data font-bold text-primary">{i.invoiceCode}</span>,
    },
    {
      key: 'date',
      header: 'Ngày lập',
      render: (i) => <span className="font-mono-data text-xs">{formatDateTime(i.documentDate)}</span>,
    },
    {
      key: 'customer',
      header: 'Khách hàng',
      render: (i) => (
        <div className="text-xs">
          <div className="font-semibold text-on-surface">{i.customerName}</div>
          {i.customerPhone && <div className="text-outline font-mono-data">{i.customerPhone}</div>}
        </div>
      ),
    },
    {
      key: 'shift',
      header: 'Ca & Người bán',
      render: (i) => (
        <div className="text-xs">
          <div className="font-medium text-on-surface">{i.createdByUserName}</div>
          <div className="text-outline font-mono-data">{i.shiftCode ?? 'Chưa gắn ca'}</div>
        </div>
      ),
    },
    {
      key: 'payment',
      header: 'Thanh toán',
      render: (i) => <span className="text-xs">{translatePaymentMethod(i.paymentMethod)}</span>,
    },
    {
      key: 'total',
      header: 'Tổng tiền',
      align: 'right',
      render: (i) => (
        <div className="text-right">
          <div className="font-mono-data font-bold text-xs">{formatVnd(i.totalAmount)}</div>
          {i.discountAmount > 0 && (
            <div className="text-[11px] text-emerald-700 font-mono-data">
              -{formatVnd(i.discountAmount)}
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (i) => (
        <StatusBadge
          label={translateDocumentStatus(i.status)}
          tone={i.status === 'Completed' ? 'safe' : i.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Thao tác',
      align: 'center',
      render: (i) => (
        <div className="inline-flex items-center gap-1">
          <button
            type="button"
            title="Xem chi tiết"
            onClick={() => im.setDetailInvoiceId(i.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 transition-colors cursor-pointer"
          >
            <Eye className="w-3.5 h-3.5" /> Chi tiết
          </button>
          <button
            type="button"
            title="In lại hóa đơn"
            onClick={() => im.setPrintInvoiceId(i.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-surface-low text-on-surface text-xs font-semibold hover:bg-surface-high transition-colors cursor-pointer"
          >
            <Printer className="w-3.5 h-3.5" />
          </button>
          {i.status === 'Completed' && (
            <button
              type="button"
              title="Lập phiếu Đổi / Trả"
              onClick={() => im.navigate('/returns', { state: { originalInvoiceId: i.id } })}
              className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-sky-50 text-sky-700 text-xs font-semibold hover:bg-sky-100 transition-colors cursor-pointer"
            >
              <RotateCcw className="w-3.5 h-3.5" /> Đổi trả
            </button>
          )}
          {im.isAdmin && i.status === 'Completed' && (
            <button
              type="button"
              title="Hủy hóa đơn (≤ 24h)"
              onClick={() => im.openCancelModal(i)}
              className="inline-flex items-center gap-1 px-2 py-1 rounded-md bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 transition-colors cursor-pointer"
            >
              <Ban className="w-3.5 h-3.5" /> Hủy
            </button>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Quản lý Hóa đơn Bán thuốc
          </h2>
          <p className="text-xs text-on-surface-variant">
            Tra cứu chứng từ bán lẻ, kiểm tra chi tiết xuất kho FEFO, in lại hóa đơn, đổi trả và hủy hóa đơn trong 24h
          </p>
        </div>
        <button
          type="button"
          onClick={() => im.navigate('/pos')}
          className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
        >
          <FileText className="w-4 h-4" /> Lập hóa đơn POS mới
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Tổng hóa đơn</div>
            <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <FileText className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">
            {formatNumber(im.kpis.totalCount)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Theo bộ lọc hiện tại</div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '120ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Đã hoàn tất</div>
            <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <CheckCircle2 className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">
            {formatNumber(im.kpis.completedCount)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Hóa đơn hợp lệ</div>
        </div>

        <div
          className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
          style={{ '--stagger-delay': '180ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Doanh thu thực thu</div>
            <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
              <Wallet className="w-3.5 h-3.5" />
            </div>
          </div>
          <div className="font-mono-data text-2xl font-bold text-primary mt-1">
            {formatVnd(im.kpis.totalRevenue)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Tổng thanh toán Completed</div>
        </div>

        <div
          className={`group card-elevated p-3.5 hover:-translate-y-0.5 hover:shadow-md animate-intro-reveal ${
            im.kpis.cancelledCount > 0 ? 'hover:border-error/40' : 'hover:border-primary/40'
          }`}
          style={{ '--stagger-delay': '240ms' } as CSSProperties}
        >
          <div className="flex items-center justify-between">
            <div className="text-[11px] font-semibold text-outline uppercase">Đã hủy</div>
            <div
              className={`w-7 h-7 rounded-lg flex items-center justify-center transition-transform duration-200 group-hover:scale-110 ${
                im.kpis.cancelledCount > 0 ? 'bg-error/10 text-error' : 'bg-primary/10 text-primary'
              }`}
            >
              <XCircle className="w-3.5 h-3.5" />
            </div>
          </div>
          <div
            className={`font-mono-data text-2xl font-bold mt-1 ${
              im.kpis.cancelledCount > 0 ? 'text-error' : 'text-on-surface'
            }`}
          >
            {formatNumber(im.kpis.cancelledCount)}
          </div>
          <div className="text-[11px] text-outline mt-0.5">Hoàn tồn kho FEFO</div>
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '260ms' } as CSSProperties}
      >
        <DateInputVi
          value={im.fromDate}
          onChange={im.setFromDate}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <span className="text-xs text-outline">đến</span>
        <DateInputVi
          value={im.toDate}
          onChange={im.setToDate}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
        <select
          value={im.statusFilter}
          onChange={(e) => im.setStatusFilter(e.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="Completed">Hoàn tất</option>
          <option value="Cancelled">Đã hủy</option>
          <option value="Draft">Nháp</option>
        </select>
        <select
          value={im.paymentFilter}
          onChange={(e) => im.setPaymentFilter(e.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả PTTT</option>
          <option value="Cash">Tiền mặt</option>
          <option value="BankTransfer">Chuyển khoản</option>
        </select>
        <div className="relative flex-1 min-w-[200px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={im.keyword}
            onChange={(e) => im.setKeyword(e.target.value)}
            placeholder="Tìm mã hóa đơn, tên hoặc SĐT khách hàng..."
            className="w-full h-9 pl-8 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '300ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={im.invoices}
          rowKey={(i) => i.id}
          loading={im.isLoading}
          emptyText="Không tìm thấy hóa đơn nào phù hợp với bộ lọc."
        />
      </div>

      <InvoiceModals
        detailInvoiceId={im.detailInvoiceId}
        onCloseDetail={() => im.setDetailInvoiceId(null)}
        printInvoiceId={im.printInvoiceId}
        onClosePrint={() => im.setPrintInvoiceId(null)}
        onSwitchToPrint={(id) => {
          im.setDetailInvoiceId(null);
          im.setPrintInvoiceId(id);
        }}
        invoiceDetail={im.invoiceDetail}
        loadingDetail={im.loadingDetail}
        pharmacyProfile={im.pharmacyProfile}
        printSettings={im.printSettings}
        cancelTarget={im.cancelTarget}
        cancelReason={im.cancelReason}
        cancelError={im.cancelError}
        isCancelling={im.cancelMutation.isPending}
        onCancelReasonChange={im.setCancelReason}
        onCloseCancel={() => im.setCancelTarget(null)}
        onConfirmCancel={im.confirmCancel}
      />
    </div>
  );
}
