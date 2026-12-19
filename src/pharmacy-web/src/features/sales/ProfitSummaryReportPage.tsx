import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { BarChart3, ShieldCheck, TrendingUp, Users, Wallet } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';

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

export function ProfitSummaryReportPage() {
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));

  const [auditModalOpen, setAuditModalOpen] = useState(false);
  const [auditReport, setAuditReport] = useState<DocumentAuditReportDto | null>(null);
  const [auditing, setAuditing] = useState(false);

  const { data: bc05, isLoading, isError, error } = useQuery({
    queryKey: ['report-bc05', fromDate, toDate],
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

  const cols: DataTableColumn<ConsolidatedProfitDto['drugDetails'][number]>[] = [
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
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận (BC05)
        </h2>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={auditing}
            onClick={runLspAudit}
            className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200 cursor-pointer disabled:opacity-45"
          >
            <ShieldCheck className="w-4 h-4" />
            <span>{auditing ? 'Đang đối soát...' : 'Đối soát Sổ chứng từ (LSP)'}</span>
          </button>
          <ExportFormatToolbar reportType="bc05" queryParams={{ fromDate, toDate }} />
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal text-xs"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <span>đến</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo tổng hợp lợi nhuận (BC05). Vui lòng thử lại sau.'}
        />
      ) : (
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
            {[
              {
                label: 'Doanh thu thuần',
                value: `${formatNumber(bc05?.netRevenue)} đ`,
                valueClass: 'text-primary',
                badgeClass: 'bg-primary/10 text-primary',
                icon: <Wallet className="w-3.5 h-3.5" />,
                delay: '60ms',
              },
              {
                label: 'Giá vốn bán',
                value: `${formatNumber(bc05?.totalCogs)} đ`,
                valueClass: 'text-on-surface',
                badgeClass: 'bg-primary/10 text-primary',
                icon: <BarChart3 className="w-3.5 h-3.5" />,
                delay: '120ms',
              },
              {
                label: 'Thiệt hại hủy',
                value: `${formatNumber(bc05?.totalDisposalLoss)} đ`,
                valueClass: 'text-error',
                badgeClass: 'bg-error/10 text-error',
                icon: <Users className="w-3.5 h-3.5" />,
                delay: '180ms',
              },
              {
                label: 'Lợi nhuận gộp',
                value: `${formatNumber(bc05?.grossProfit)} đ`,
                valueClass: 'text-tertiary',
                badgeClass: 'bg-tertiary/10 text-tertiary',
                icon: <TrendingUp className="w-3.5 h-3.5" />,
                delay: '240ms',
              },
              {
                label: 'Biên lợi nhuận',
                value: `${bc05?.grossProfitMarginPercent ?? 0}%`,
                valueClass: 'text-primary',
                badgeClass: 'bg-primary/10 text-primary',
                icon: <TrendingUp className="w-3.5 h-3.5" />,
                delay: '300ms',
              },
            ].map((card) => (
              <div
                key={card.label}
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': card.delay } as CSSProperties}
              >
                <div className="flex items-center justify-between gap-2 mb-2">
                  <span className="text-[11px] font-semibold text-outline uppercase">{card.label}</span>
                  <div className={`w-7 h-7 rounded-lg ${card.badgeClass} flex items-center justify-center transition-transform duration-200 group-hover:scale-110`}>
                    {card.icon}
                  </div>
                </div>
                <div className={`font-mono-data text-base font-bold ${card.valueClass}`}>{card.value}</div>
              </div>
            ))}
          </div>
          <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
            <DataTable columns={cols} data={bc05?.drugDetails ?? []} rowKey={(r) => r.drugCode} loading={isLoading} />
          </div>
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
