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
import { KpiCard } from '../../components/ui/KpiCard';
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
            className="inline-flex items-center gap-1 px-2 py-1 rounded bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 cursor-pointer"
          >
            <Eye className="w-3.5 h-3.5" /> Chi tiết
          </button>
          <button
            type="button"
            title="In lại hóa đơn"
            onClick={() => im.setPrintInvoiceId(i.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded bg-surface-low text-on-surface text-xs font-semibold hover:bg-surface-high cursor-pointer"
          >
            <Printer className="w-3.5 h-3.5" />
          </button>
          {i.status === 'Completed' && (
            <button
              type="button"
              title="Lập phiếu Đổi / Trả"
              onClick={() => im.navigate('/returns', { state: { originalInvoiceId: i.id } })}
              className="inline-flex items-center gap-1 px-2 py-1 rounded bg-sky-50 text-sky-700 text-xs font-semibold hover:bg-sky-100 cursor-pointer"
            >
              <RotateCcw className="w-3.5 h-3.5" /> Đổi trả
            </button>
          )}
          {im.isAdmin && i.status === 'Completed' && (
            <button
              type="button"
              title="Hủy hóa đơn (≤ 24h)"
              onClick={() => im.openCancelModal(i)}
              className="inline-flex items-center gap-1 px-2 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer"
            >
              <Ban className="w-3.5 h-3.5" /> Hủy
            </button>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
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
          className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer"
        >
          <FileText className="w-4 h-4" /> Lập hóa đơn POS mới
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <KpiCard
          title="Tổng hóa đơn"
          valueText={formatNumber(im.kpis.totalCount)}
          subText="Theo bộ lọc hiện tại"
          icon={<FileText className="w-4 h-4" />}
        />
        <KpiCard
          title="Đã hoàn tất"
          valueText={formatNumber(im.kpis.completedCount)}
          subText="Hóa đơn hợp lệ"
          icon={<CheckCircle2 className="w-4 h-4" />}
          tone="success"
        />
        <KpiCard
          title="Doanh thu thực thu"
          valueText={formatVnd(im.kpis.totalRevenue)}
          subText="Tổng thanh toán Completed"
          icon={<Wallet className="w-4 h-4" />}
          tone="primary"
        />
        <KpiCard
          title="Đã hủy"
          valueText={formatNumber(im.kpis.cancelledCount)}
          subText="Hoàn tồn kho FEFO"
          icon={<XCircle className="w-4 h-4" />}
          tone={im.kpis.cancelledCount > 0 ? 'danger' : 'primary'}
        />
      </div>

      <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-4 space-y-3">
        <div className="flex flex-wrap items-center gap-2">
          <DateInputVi
            value={im.fromDate}
            onChange={im.setFromDate}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <span className="text-xs text-outline">đến</span>
          <DateInputVi
            value={im.toDate}
            onChange={im.setToDate}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <select
            value={im.statusFilter}
            onChange={(e) => im.setStatusFilter(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          >
            <option value="">Tất cả trạng thái</option>
            <option value="Completed">Hoàn tất</option>
            <option value="Cancelled">Đã hủy</option>
            <option value="Draft">Nháp</option>
          </select>
          <select
            value={im.paymentFilter}
            onChange={(e) => im.setPaymentFilter(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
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
              className="w-full h-9 pl-8 pr-3 rounded-lg border border-input-border text-xs bg-surface-lowest"
            />
          </div>
        </div>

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
