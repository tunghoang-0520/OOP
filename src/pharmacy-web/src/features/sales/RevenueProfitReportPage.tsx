import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { BarChart3, ShieldCheck, TrendingUp, Users, Wallet } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatNumber, formatVnd, toIsoDateInput, type CustomerTier } from '../../lib/formatters';
import { KpiCard } from '../../components/ui/KpiCard';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { useAuth } from '../../context/AuthContext';
import { useAlertStream } from '../../context/AlertStreamContext';
import { cn } from '../../lib/cn';
import { toast } from 'sonner';

interface RevenueReportRow {
  date: string;
  createdByUserId: number;
  userCode: string;
  staffName: string;
  isPrescriptionSale: boolean;
  invoiceCount: number;
  totalSubtotal: number;
  totalDiscount: number;
  totalReturnRefund: number;
  netRevenue: number;
  totalCogs: number;
  grossProfit: number;
}

interface CustomerPrescriptionRow {
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  memberTier: CustomerTier;
  loyaltyPoints: number;
  allergyHistory: string | null;
  totalPrescriptions: number;
  fulfilledPrescriptions: number;
  pendingPrescriptions: number;
  expiredPrescriptions: number;
  completedInvoices: number;
  totalSpent: number;
}

interface ConsolidatedProfitDto {
  fromDate: string;
  toDate: string;
  completedInvoiceCount: number;
  cancelledInvoiceCount: number;
  totalSubtotal: number;
  totalDiscount: number;
  totalReturnRefund: number;
  netRevenue: number;
  totalCogs: number;
  totalDisposalLoss: number;
  totalImportValue: number;
  grossProfit: number;
  grossProfitMarginPercent: number;
  drugDetails: {
    drugId: number;
    drugCode: string;
    drugName: string;
    unit: string;
    isPrescriptionOnly: boolean;
    totalImportedQuantity: number;
    totalImportValue: number;
    totalSoldQuantity: number;
    totalGrossSales: number;
    totalSalesCogs: number;
    totalDisposedQuantity: number;
    totalDisposalLoss: number;
    currentStockQuantity: number;
  }[];
}

interface DocumentAuditReportDto {
  totalDocumentCount: number;
  completedCount: number;
  draftCount: number;
  cancelledCount: number;
  completedTotalAmount: number;
  breakdownByType: { documentTypeCode: string; count: number; totalAmount: number }[];
}

export function RevenueProfitReportPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const { metrics } = useAlertStream();

  const [tab, setTab] = useState<'bc03' | 'bc04' | 'bc05'>('bc03');
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));
  const [channel, setChannel] = useState<string>('');
  const [tier, setTier] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const [auditModalOpen, setAuditModalOpen] = useState(false);
  const [auditReport, setAuditReport] = useState<DocumentAuditReportDto | null>(null);
  const [auditing, setAuditing] = useState(false);

  const { data: bc03 = [], isLoading: l3 } = useQuery({
    queryKey: ['report-bc03', fromDate, toDate, channel],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      if (channel) p.set('isPrescriptionOnly', channel);
      return apiGet<RevenueReportRow[]>(`/api/reports/bc03?${p.toString()}`);
    },
  });

  const { data: bc04 = [], isLoading: l4 } = useQuery({
    queryKey: ['report-bc04', fromDate, toDate, tier, keyword],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      if (tier) p.set('tier', tier);
      if (keyword.trim()) p.set('keyword', keyword.trim());
      return apiGet<CustomerPrescriptionRow[]>(`/api/reports/bc04?${p.toString()}`);
    },
  });

  const { data: bc05, isLoading: l5 } = useQuery({
    queryKey: ['report-bc05', fromDate, toDate],
    enabled: isAdmin,
    queryFn: () => apiGet<ConsolidatedProfitDto>(`/api/reports/bc05?fromDate=${fromDate}&toDate=${toDate}`),
  });

  const runLspAudit = async () => {
    setAuditing(true);
    try {
      const res = await apiGet<DocumentAuditReportDto>(`/api/reports/audit-documents?fromDate=${fromDate}&toDate=${toDate}`);
      setAuditReport(res);
      setAuditModalOpen(true);
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'Không thể đối soát chứng từ LSP.');
    } finally {
      setAuditing(false);
    }
  };

  const bc03ChartData = bc03.slice(0, 12).map((r) => ({
    name: `${formatDate(r.date)} (${r.isPrescriptionSale ? 'Rx' : 'OTC'})`,
    netRevenue: r.netRevenue,
    grossProfit: r.grossProfit,
  }));

  const bc03Cols: DataTableColumn<RevenueReportRow>[] = [
    { key: 'date', header: 'Ngày', render: (r) => <span className="font-mono-data text-xs">{formatDate(r.date)}</span> },
    { key: 'staff', header: 'Nhân viên', render: (r) => <span className="font-medium">{r.staffName} ({r.userCode})</span> },
    {
      key: 'chan',
      header: 'Kênh',
      render: (r) => <StatusBadge label={r.isPrescriptionSale ? 'Rx' : 'OTC'} tone={r.isPrescriptionSale ? 'warning' : 'safe'} />,
    },
    { key: 'cnt', header: 'Số HĐ', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.invoiceCount)}</span> },
    { key: 'ret', header: 'Hoàn trả', align: 'right', render: (r) => <span className="font-mono-data text-error">{formatVnd(r.totalReturnRefund)}</span> },
    { key: 'net', header: 'Doanh thu thuần', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.netRevenue)}</span> },
    { key: 'prof', header: 'Lợi nhuận gộp', align: 'right', render: (r) => <span className="font-mono-data font-bold text-tertiary">{formatVnd(r.grossProfit)}</span> },
  ];

  const bc04Cols: DataTableColumn<CustomerPrescriptionRow>[] = [
    { key: 'code', header: 'Mã KH', render: (r) => <span className="font-mono-data font-bold text-primary">{r.customerCode}</span> },
    { key: 'name', header: 'Khách hàng', render: (r) => <span className="font-semibold">{r.fullName}</span> },
    { key: 'tier', header: 'Hạng / Điểm', render: (r) => <StatusBadge label={`${r.memberTier} (${r.loyaltyPoints})`} tone="mint" /> },
    { key: 'rx', header: 'Đơn Rx (Fulfilled/Total)', align: 'right', render: (r) => <span className="font-mono-data">{r.fulfilledPrescriptions} / {r.totalPrescriptions}</span> },
    { key: 'inv', header: 'Số HĐ', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.completedInvoices)}</span> },
    { key: 'spent', header: 'Tổng chi tiêu', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.totalSpent)}</span> },
  ];

  const bc05Cols: DataTableColumn<ConsolidatedProfitDto['drugDetails'][number]>[] = [
    { key: 'code', header: 'Mã', render: (r) => <span className="font-mono-data font-bold text-primary">{r.drugCode}</span> },
    { key: 'name', header: 'Tên thuốc', render: (r) => <span className="font-semibold">{r.drugName}</span> },
    { key: 'imp', header: 'SL Nhập', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.totalImportedQuantity)}</span> },
    { key: 'sold', header: 'SL Bán', align: 'right', render: (r) => <span className="font-mono-data font-bold">{formatNumber(r.totalSoldQuantity)}</span> },
    { key: 'sales', header: 'Doanh thu', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.totalGrossSales)}</span> },
    { key: 'cogs', header: 'Giá vốn', align: 'right', render: (r) => <span className="font-mono-data">{formatVnd(r.totalSalesCogs)}</span> },
    { key: 'loss', header: 'Hủy', align: 'right', render: (r) => <span className="font-mono-data text-error">{formatVnd(r.totalDisposalLoss)}</span> },
    { key: 'stock', header: 'Tồn hiện tại', align: 'right', render: (r) => <span className="font-mono-data font-bold">{formatNumber(r.currentStockQuantity)}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Doanh thu, Khách hàng &amp; Lợi nhuận (BC03–BC05)</h2>
          <p className="text-xs text-outline">Liên thông dữ liệu Kho (TV1) ↔ Bán hàng &amp; Đổi trả (TV2) + Đối soát đa hình BaseDocument LSP (BFD 5.1)</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {isAdmin && (
            <button
              type="button"
              disabled={auditing}
              onClick={runLspAudit}
              className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-secondary-container text-on-secondary-fixed text-xs font-bold hover:bg-secondary hover:text-white cursor-pointer"
            >
              <ShieldCheck className="w-4 h-4" />
              <span>{auditing ? 'Đang đối soát...' : 'Đối soát Sổ chứng từ (LSP)'}</span>
            </button>
          )}
          <ExportFormatToolbar
            reportType={tab}
            queryParams={{ fromDate, toDate, isPrescriptionOnly: channel || undefined, tier: tier || undefined, keyword: keyword || undefined }}
          />
        </div>
      </div>

      {/* Live Observer Metrics Banner */}
      {metrics && (
        <div className="p-3 rounded-xl bg-surface-low border border-border-hairline flex flex-wrap items-center justify-between gap-3 text-xs">
          <span className="font-semibold text-primary">Phiên Observer thời gian thực (DashboardMetricsObserver):</span>
          <div className="flex flex-wrap gap-4 font-mono-data">
            <span>HĐ hoàn tất: <strong>{metrics.completedInvoiceCount}</strong></span>
            <span>HĐ hủy: <strong className="text-error">{metrics.cancelledInvoiceCount}</strong></span>
            <span>Doanh thu phiên: <strong className="text-primary">{formatVnd(metrics.netSessionRevenue)}</strong></span>
          </div>
        </div>
      )}

      {/* Filter Bar */}
      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
        <input type="date" value={fromDate} onChange={(e) => setFromDate(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
        <span>đến</span>
        <input type="date" value={toDate} onChange={(e) => setToDate(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
        {tab === 'bc03' && (
          <select value={channel} onChange={(e) => setChannel(e.target.value)} className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest">
            <option value="">Tất cả kênh (OTC &amp; Rx)</option>
            <option value="false">Bán lẻ OTC</option>
            <option value="true">Bán theo đơn Rx</option>
          </select>
        )}
        {tab === 'bc04' && (
          <>
            <select value={tier} onChange={(e) => setTier(e.target.value)} className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest">
              <option value="">Tất cả hạng</option>
              <option value="Standard">Standard</option>
              <option value="Silver">Silver</option>
              <option value="Gold">Gold</option>
              <option value="VIP">VIP</option>
            </select>
            <input type="text" value={keyword} onChange={(e) => setKeyword(e.target.value)} placeholder="Tìm khách hàng..." className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest" />
          </>
        )}
      </div>

      {/* Tabs */}
      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button type="button" onClick={() => setTab('bc03')} className={cn('px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer', tab === 'bc03' ? 'bg-primary text-white' : 'text-on-surface-variant')}>
          BC03 — Doanh thu theo ca &amp; Kênh
        </button>
        <button type="button" onClick={() => setTab('bc04')} className={cn('px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer', tab === 'bc04' ? 'bg-primary text-white' : 'text-on-surface-variant')}>
          BC04 — Khách hàng &amp; Đơn Rx
        </button>
        {isAdmin && (
          <button type="button" onClick={() => setTab('bc05')} className={cn('px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer', tab === 'bc05' ? 'bg-primary text-white' : 'text-on-surface-variant')}>
            BC05 — Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận
          </button>
        )}
      </div>

      {tab === 'bc03' && (
        <div className="space-y-4">
          {bc03ChartData.length > 0 && (
            <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-4 h-64">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={bc03ChartData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#e5eeff" />
                  <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                  <YAxis tick={{ fontSize: 11 }} />
                  <Tooltip formatter={(v: number) => formatVnd(v)} />
                  <Legend wrapperStyle={{ fontSize: 12 }} />
                  <Bar dataKey="netRevenue" name="Doanh thu thuần" fill="#00685f" radius={[4, 4, 0, 0]} />
                  <Bar dataKey="grossProfit" name="Lợi nhuận gộp" fill="#008378" radius={[4, 4, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
          <DataTable columns={bc03Cols} data={bc03} rowKey={(r, i) => `${r.date}-${r.userCode}-${r.isPrescriptionSale}-${i}`} loading={l3} />
        </div>
      )}

      {tab === 'bc04' && (
        <DataTable columns={bc04Cols} data={bc04} rowKey={(r) => r.customerCode} loading={l4} />
      )}

      {tab === 'bc05' && isAdmin && (
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
            <KpiCard title="Doanh thu thuần" valueText={formatNumber(bc05?.netRevenue)} unitText="đ" tone="primary" icon={<Wallet className="w-4 h-4" />} />
            <KpiCard title="Giá vốn bán" valueText={formatNumber(bc05?.totalCogs)} unitText="đ" tone="primaryDark" icon={<BarChart3 className="w-4 h-4" />} />
            <KpiCard title="Thiệt hại hủy" valueText={formatNumber(bc05?.totalDisposalLoss)} unitText="đ" tone="danger" icon={<Users className="w-4 h-4" />} />
            <KpiCard title="Lợi nhuận gộp" valueText={formatNumber(bc05?.grossProfit)} unitText="đ" tone="success" icon={<TrendingUp className="w-4 h-4" />} />
            <KpiCard title="Biên lợi nhuận" valueText={`${bc05?.grossProfitMarginPercent ?? 0}%`} tone="primary" icon={<TrendingUp className="w-4 h-4" />} />
          </div>
          <DataTable columns={bc05Cols} data={bc05?.drugDetails ?? []} rowKey={(r) => r.drugCode} loading={l5} />
        </div>
      )}

      <Modal
        open={auditModalOpen}
        onClose={() => setAuditModalOpen(false)}
        title="Kết quả Đối soát Sổ chứng từ Đa hình (Cross-Module LSP)"
        subtitle="DocumentAuditEngine duyệt 6 lớp con BaseDocument với 0 cast."
        maxWidthClass="max-w-xl"
      >
        {auditReport && (
          <div className="space-y-4 text-xs">
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
              <div className="p-2.5 rounded-lg bg-surface-low">Tổng CT: <strong className="font-mono-data">{auditReport.totalDocumentCount}</strong></div>
              <div className="p-2.5 rounded-lg bg-emerald-50">Hoàn tất: <strong className="font-mono-data text-tertiary">{auditReport.completedCount}</strong></div>
              <div className="p-2.5 rounded-lg bg-warning-soft">Nháp: <strong className="font-mono-data">{auditReport.draftCount}</strong></div>
              <div className="p-2.5 rounded-lg bg-rose-50">Đã hủy: <strong className="font-mono-data text-error">{auditReport.cancelledCount}</strong></div>
            </div>
            <table className="w-full text-left border border-border-hairline rounded-lg overflow-hidden">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[10px]">
                  <th className="py-2 px-3">Loại chứng từ (DocumentTypeCode)</th>
                  <th className="py-2 px-3 text-right">Số lượng</th>
                  <th className="py-2 px-3 text-right">Tổng giá trị</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {auditReport.breakdownByType.map((b) => (
                  <tr key={b.documentTypeCode}>
                    <td className="py-2 px-3 font-mono-data font-bold text-primary">{b.documentTypeCode}</td>
                    <td className="py-2 px-3 text-right font-mono-data">{formatNumber(b.count)}</td>
                    <td className="py-2 px-3 text-right font-mono-data font-bold">{formatVnd(b.totalAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Modal>
    </div>
  );
}
