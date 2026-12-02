import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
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
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDateTime,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateDocumentStatus,
  translatePaymentMethod,
  type DocumentStatus,
  type PaymentMethod,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { usePharmacyProfile } from '../system/usePharmacyProfile';
import { usePrintSettings } from '../system/usePrintSettings';

interface InvoiceManagementSummaryDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  customerName: string;
  customerPhone: string | null;
  shiftId: number | null;
  shiftCode: string | null;
  createdByUserId: number;
  createdByUserName: string;
  paymentMethod: PaymentMethod;
  discountStrategyCode: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  earnedPoints: number;
  status: DocumentStatus;
  cancelReason: string | null;
  cancelledByUserName: string | null;
  cancelledAt: string | null;
  notes: string | null;
  itemCount: number;
}

interface InvoiceManagementLineDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
  batchId: number;
  quantity: number;
  historicalUnitPrice: number;
  historicalCostPrice: number;
  lineTotal: number;
}

interface InvoiceManagementDetailDto {
  header: InvoiceManagementSummaryDto;
  items: InvoiceManagementLineDto[];
}

export function InvoiceManagementPage() {
  const { hasRole } = useAuth();
  const { refreshNow } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { settings: printSettings } = usePrintSettings();
  const navigate = useNavigate();
  const qc = useQueryClient();

  const isAdmin = hasRole('Admin');

  const [fromDate, setFromDate] = useState(() => toIsoDateInput(addDays(new Date(), -30)));
  const [toDate, setToDate] = useState(() => toIsoDateInput(new Date()));
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [paymentFilter, setPaymentFilter] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const [detailInvoiceId, setDetailInvoiceId] = useState<number | null>(null);
  const [printInvoiceId, setPrintInvoiceId] = useState<number | null>(null);
  const [cancelTarget, setCancelTarget] = useState<InvoiceManagementSummaryDto | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [cancelError, setCancelError] = useState<string | null>(null);

  const { data: invoices = [], isLoading } = useQuery({
    queryKey: ['invoices-management', fromDate, toDate, statusFilter, paymentFilter, keyword],
    queryFn: () => {
      const qs = new URLSearchParams();
      if (fromDate) qs.set('fromDate', fromDate);
      if (toDate) qs.set('toDate', toDate);
      if (statusFilter) qs.set('status', statusFilter);
      if (paymentFilter) qs.set('paymentMethod', paymentFilter);
      if (keyword.trim()) qs.set('keyword', keyword.trim());
      return apiGet<InvoiceManagementSummaryDto[]>(`/api/sales/invoices/management?${qs.toString()}`);
    },
  });

  const activeDetailId = detailInvoiceId ?? printInvoiceId;
  const { data: invoiceDetail, isLoading: loadingDetail } = useQuery({
    queryKey: ['invoice-management-detail', activeDetailId],
    enabled: activeDetailId !== null,
    queryFn: () => apiGet<InvoiceManagementDetailDto>(`/api/sales/invoices/${activeDetailId}/detail`),
  });

  const cancelMutation = useMutation({
    mutationFn: () => {
      if (!cancelTarget) throw new Error('Không tìm thấy hóa đơn cần hủy.');
      return apiPost(`/api/sales/invoices/${cancelTarget.id}/cancel`, {
        reason: cancelReason.trim(),
      });
    },
    onSuccess: () => {
      toast.success('Đã hủy hóa đơn và hoàn tồn kho FEFO.');
      setCancelTarget(null);
      setCancelReason('');
      setCancelError(null);
      qc.invalidateQueries({ queryKey: ['invoices-management'] });
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      refreshNow();
    },
    onError: (e) => {
      setCancelError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy hóa đơn.');
    },
  });

  const kpis = useMemo(() => {
    const completed = invoices.filter((i) => i.status === 'Completed');
    const cancelled = invoices.filter((i) => i.status === 'Cancelled');
    const revenue = completed.reduce((acc, i) => acc + i.totalAmount, 0);
    return {
      totalCount: invoices.length,
      completedCount: completed.length,
      cancelledCount: cancelled.length,
      totalRevenue: revenue,
    };
  }, [invoices]);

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
            <div className="text-[11px] text-emerald-700 font-mono-data">-{formatVnd(i.discountAmount)}</div>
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
            onClick={() => setDetailInvoiceId(i.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 cursor-pointer"
          >
            <Eye className="w-3.5 h-3.5" /> Chi tiết
          </button>
          <button
            type="button"
            title="In lại hóa đơn"
            onClick={() => setPrintInvoiceId(i.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded bg-surface-low text-on-surface text-xs font-semibold hover:bg-surface-high cursor-pointer"
          >
            <Printer className="w-3.5 h-3.5" />
          </button>
          {i.status === 'Completed' && (
            <button
              type="button"
              title="Lập phiếu Đổi / Trả"
              onClick={() => navigate('/returns', { state: { originalInvoiceId: i.id } })}
              className="inline-flex items-center gap-1 px-2 py-1 rounded bg-sky-50 text-sky-700 text-xs font-semibold hover:bg-sky-100 cursor-pointer"
            >
              <RotateCcw className="w-3.5 h-3.5" /> Đổi trả
            </button>
          )}
          {isAdmin && i.status === 'Completed' && (
            <button
              type="button"
              title="Hủy hóa đơn (≤ 24h)"
              onClick={() => {
                setCancelError(null);
                setCancelReason('');
                setCancelTarget(i);
              }}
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
          onClick={() => navigate('/pos')}
          className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer"
        >
          <FileText className="w-4 h-4" /> Lập hóa đơn POS mới
        </button>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <KpiCard
          title="Tổng hóa đơn"
          valueText={formatNumber(kpis.totalCount)}
          subText="Theo bộ lọc hiện tại"
          icon={<FileText className="w-4 h-4" />}
        />
        <KpiCard
          title="Đã hoàn tất"
          valueText={formatNumber(kpis.completedCount)}
          subText="Hóa đơn hợp lệ"
          icon={<CheckCircle2 className="w-4 h-4" />}
          tone="success"
        />
        <KpiCard
          title="Doanh thu thực thu"
          valueText={formatVnd(kpis.totalRevenue)}
          subText="Tổng thanh toán Completed"
          icon={<Wallet className="w-4 h-4" />}
          tone="primary"
        />
        <KpiCard
          title="Đã hủy"
          valueText={formatNumber(kpis.cancelledCount)}
          subText="Hoàn tồn kho FEFO"
          icon={<XCircle className="w-4 h-4" />}
          tone={kpis.cancelledCount > 0 ? 'danger' : 'primary'}
        />
      </div>

      {/* Filter Bar & Table */}
      <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-4 space-y-3">
        <div className="flex flex-wrap items-center gap-2">
          <input
            type="date"
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <span className="text-xs text-outline">đến</span>
          <input
            type="date"
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          >
            <option value="">Tất cả trạng thái</option>
            <option value="Completed">Hoàn tất</option>
            <option value="Cancelled">Đã hủy</option>
            <option value="Draft">Nháp</option>
          </select>
          <select
            value={paymentFilter}
            onChange={(e) => setPaymentFilter(e.target.value)}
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
              value={keyword}
              onChange={(e) => setKeyword(e.target.value)}
              placeholder="Tìm mã hóa đơn, tên hoặc SĐT khách hàng..."
              className="w-full h-9 pl-8 pr-3 rounded-lg border border-input-border text-xs bg-surface-lowest"
            />
          </div>
        </div>

        <DataTable
          columns={columns}
          data={invoices}
          rowKey={(i) => i.id}
          loading={isLoading}
          emptyText="Không tìm thấy hóa đơn nào phù hợp với bộ lọc."
        />
      </div>

      {/* Modal Chi tiết Hóa đơn */}
      <Modal
        open={detailInvoiceId !== null}
        onClose={() => setDetailInvoiceId(null)}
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
                  <div className="font-mono-data text-outline">{invoiceDetail.header.customerPhone}</div>
                )}
              </div>
              <div>
                <span className="text-outline block">Người bán &amp; Ca</span>
                <strong className="text-on-surface">{invoiceDetail.header.createdByUserName}</strong>
                <div className="font-mono-data text-outline">
                  {invoiceDetail.header.shiftCode ?? 'Chưa gắn ca'} • {formatDateTime(invoiceDetail.header.documentDate)}
                </div>
              </div>
              <div>
                <span className="text-outline block">Thanh toán &amp; Trạng thái</span>
                <div className="flex items-center gap-2 mt-0.5">
                  <span className="font-semibold">{translatePaymentMethod(invoiceDetail.header.paymentMethod)}</span>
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
                  <strong>Hóa đơn đã bị hủy</strong> bởi {invoiceDetail.header.cancelledByUserName ?? 'Admin'} lúc{' '}
                  <span className="font-mono-data">
                    {invoiceDetail.header.cancelledAt ? formatDateTime(invoiceDetail.header.cancelledAt) : '—'}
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
                    <tr key={`${line.drugId}-${line.batchId}-${idx}`} className="border-b border-border-hairline last:border-0">
                      <td className="py-2 px-3">
                        <div className="font-semibold text-on-surface">{line.drugName}</div>
                        <div className="font-mono-data text-[11px] text-outline">{line.drugCode}</div>
                      </td>
                      <td className="py-2 px-3">{line.unit}</td>
                      <td className="py-2 px-3 text-right font-mono-data">#{line.batchId}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-semibold">{formatNumber(line.quantity)}</td>
                      <td className="py-2 px-3 text-right font-mono-data">{formatVnd(line.historicalUnitPrice)}</td>
                      <td className="py-2 px-3 text-right font-mono-data font-bold">{formatVnd(line.lineTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="p-3 rounded-xl bg-emerald-50/70 border border-emerald-200 space-y-1">
              <div className="flex justify-between">
                <span>Tạm tính:</span>
                <span className="font-mono-data font-semibold">{formatVnd(invoiceDetail.header.subtotal)}</span>
              </div>
              <div className="flex justify-between">
                <span>Chiết khấu / Giảm giá ({invoiceDetail.header.discountStrategyCode}):</span>
                <span className="font-mono-data text-emerald-700 font-semibold">
                  -{formatVnd(invoiceDetail.header.discountAmount)}
                </span>
              </div>
              <div className="flex justify-between text-sm font-bold pt-1 border-t border-emerald-200">
                <span>Tổng thanh toán:</span>
                <span className="font-mono-data text-primary">{formatVnd(invoiceDetail.header.totalAmount)}</span>
              </div>
              {invoiceDetail.header.earnedPoints > 0 && (
                <div className="flex justify-between text-[11px] text-emerald-800">
                  <span>Điểm tích lũy cộng:</span>
                  <span className="font-mono-data font-semibold">+{formatNumber(invoiceDetail.header.earnedPoints)} điểm</span>
                </div>
              )}
            </div>

            {invoiceDetail.header.notes && (
              <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
                <strong>Ghi chú:</strong> {invoiceDetail.header.notes}
              </div>
            )}

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => {
                  const id = detailInvoiceId;
                  setDetailInvoiceId(null);
                  setPrintInvoiceId(id);
                }}
                className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
              >
                <Printer className="w-3.5 h-3.5" /> In lại hóa đơn
              </button>
              <button
                type="button"
                onClick={() => setDetailInvoiceId(null)}
                className="px-4 py-2 rounded-lg btn-primary-gradient text-white text-xs font-bold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>

      {/* Modal In lại Hóa đơn */}
      <Modal
        open={printInvoiceId !== null}
        onClose={() => setPrintInvoiceId(null)}
        title="In lại Hóa đơn Bán thuốc"
        subtitle={`Khổ in: ${printSettings.receiptPaperSize} (${printSettings.receiptPrinterPort})`}
        maxWidthClass={printSettings.receiptPaperSize === 'A5' ? 'max-w-2xl' : 'max-w-lg'}
      >
        {loadingDetail || !invoiceDetail ? (
          <div className="py-6 text-xs text-outline">Đang chuẩn bị bản in...</div>
        ) : (
          <div className="space-y-4">
            <div
              className={`p-4 border border-border-hairline rounded-lg space-y-3 bg-white ${
                printSettings.receiptPaperSize === 'K58'
                  ? 'max-w-[260px] mx-auto text-[11px]'
                  : printSettings.receiptPaperSize === 'K80'
                    ? 'max-w-[340px] mx-auto text-xs'
                    : 'w-full text-xs'
              }`}
            >
              <div className="text-center border-b border-dashed border-border-hairline pb-2">
                <div className="font-bold uppercase text-sm">{pharmacyProfile.pharmacyName}</div>
                {pharmacyProfile.pharmacyAddress && <div className="text-[11px] text-outline">{pharmacyProfile.pharmacyAddress}</div>}
                {pharmacyProfile.pharmacyHotline && <div className="text-[11px] text-outline">ĐT: {pharmacyProfile.pharmacyHotline}</div>}
                <div className="font-bold mt-2">HÓA ĐƠN BÁN LẺ (BẢN SAO)</div>
                <div className="font-mono-data text-[11px]">Số: {invoiceDetail.header.invoiceCode}</div>
                <div className="font-mono-data text-[11px] text-outline">
                  {formatDateTime(invoiceDetail.header.documentDate)}
                </div>
              </div>

              <div className="space-y-0.5 text-[11px]">
                <div>Khách hàng: <strong>{invoiceDetail.header.customerName}</strong></div>
                <div>Thu ngân: {invoiceDetail.header.createdByUserName}</div>
              </div>

              <table className="w-full border-t border-b border-dashed border-border-hairline py-1 text-[11px]">
                <thead>
                  <tr className="border-b border-border-hairline">
                    <th className="text-left py-1">Thuốc</th>
                    <th className="text-right py-1">SL</th>
                    <th className="text-right py-1">T.Tiền</th>
                  </tr>
                </thead>
                <tbody>
                  {invoiceDetail.items.map((line, idx) => (
                    <tr key={`${line.drugId}-${line.batchId}-${idx}`}>
                      <td className="py-1 pr-2">{line.drugName}</td>
                      <td className="py-1 text-right font-mono-data">{line.quantity}</td>
                      <td className="py-1 text-right font-mono-data">{formatVnd(line.lineTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>

              <div className="space-y-1 text-[11px]">
                <div className="flex justify-between">
                  <span>Tạm tính:</span>
                  <span className="font-mono-data">{formatVnd(invoiceDetail.header.subtotal)}</span>
                </div>
                {invoiceDetail.header.discountAmount > 0 && (
                  <div className="flex justify-between">
                    <span>Giảm giá:</span>
                    <span className="font-mono-data">-{formatVnd(invoiceDetail.header.discountAmount)}</span>
                  </div>
                )}
                <div className="flex justify-between font-bold text-xs pt-1 border-t border-dashed border-border-hairline">
                  <span>Tổng cộng:</span>
                  <span className="font-mono-data">{formatVnd(invoiceDetail.header.totalAmount)}</span>
                </div>
              </div>

              <div className="text-center text-[11px] text-outline pt-2 border-t border-dashed border-border-hairline">
                Cảm ơn quý khách!
              </div>
            </div>

            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => window.print()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <Printer className="w-4 h-4" /> In hóa đơn
              </button>
              <button
                type="button"
                onClick={() => setPrintInvoiceId(null)}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
            </div>
          </div>
        )}
      </Modal>

      {/* Modal Hủy Hóa đơn 24h (Admin) */}
      <Modal
        open={cancelTarget !== null}
        onClose={() => setCancelTarget(null)}
        title={`Hủy Hóa đơn ${cancelTarget?.invoiceCode ?? ''}`}
        maxWidthClass="max-w-md"
      >
        {cancelTarget && (
          <div className="space-y-4">
            {cancelError && <FormErrorBanner message={cancelError} />}
            <p className="text-xs text-on-surface-variant">
              Thao tác này chỉ áp dụng cho hóa đơn lập trong vòng <strong>24 giờ</strong>. Hệ thống sẽ tự động hoàn tồn kho FEFO và trừ lại điểm tích lũy (nếu có).
            </p>
            <div>
              <label className="block text-xs font-semibold mb-1">Lý do hủy hóa đơn *</label>
              <textarea
                rows={3}
                value={cancelReason}
                onChange={(e) => setCancelReason(e.target.value)}
                className="w-full p-2.5 rounded-lg border border-input-border text-xs"
                placeholder="Nhập lý do hủy hóa đơn..."
              />
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setCancelTarget(null)}
                className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
              <button
                type="button"
                disabled={cancelMutation.isPending}
                onClick={() => {
                  if (!cancelReason.trim()) {
                    setCancelError('Vui lòng nhập lý do hủy hóa đơn.');
                    return;
                  }
                  setCancelError(null);
                  cancelMutation.mutate();
                }}
                className="px-4 py-2 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
              >
                {cancelMutation.isPending ? 'Đang hủy...' : 'Xác nhận hủy hóa đơn'}
              </button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
