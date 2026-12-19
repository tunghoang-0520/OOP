import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ClipboardList, PieChart, Pill, Wallet } from 'lucide-react';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatDate, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';

interface PrescriptionSalesRow {
  invoiceId: number;
  invoiceCode: string;
  documentDate: string;
  customerCode: string | null;
  customerName: string;
  staffCode: string;
  staffName: string;
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  batchNumber: string;
  isPrescriptionDrug: boolean;
  quantity: number;
  historicalUnitPrice: number;
  lineTotal: number;
}

interface PrescriptionSalesReportResult {
  fromDate: string;
  toDate: string;
  filterMode: string;
  totalInvoiceCount: number;
  prescriptionInvoiceCount: number;
  otcOnlyInvoiceCount: number;
  totalPrescriptionUnits: number;
  prescriptionRevenue: number;
  otcRevenue: number;
  prescriptionRevenueSharePercent: number;
  items: PrescriptionSalesRow[];
}

export function PrescriptionReportPage() {
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));
  const [rxFilter, setRxFilter] = useState<string>('RX');
  const [keyword, setKeyword] = useState('');

  const { data: bc04, isLoading, isError, error } = useQuery({
    queryKey: ['report-bc04', fromDate, toDate, rxFilter, keyword],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate, rxFilter });
      if (keyword.trim()) p.set('keyword', keyword.trim());
      return apiGet<PrescriptionSalesReportResult>(`/api/reports/bc04?${p.toString()}`);
    },
  });

  const cols: DataTableColumn<PrescriptionSalesRow>[] = [
    { key: 'date', header: 'Ngày bán', render: (r) => <span className="font-mono-data text-xs">{formatDate(r.documentDate)}</span> },
    { key: 'inv', header: 'Mã HĐ', render: (r) => <span className="font-mono-data font-bold text-primary">{r.invoiceCode}</span> },
    {
      key: 'customer',
      header: 'Khách hàng',
      render: (r) => (
        <div>
          <div className="font-medium">{r.customerName}</div>
          {r.customerCode && <div className="font-mono-data text-[11px] text-outline">{r.customerCode}</div>}
        </div>
      ),
    },
    {
      key: 'staff',
      header: 'Dược sĩ',
      render: (r) => (
        <div>
          <div className="font-medium">{r.staffName}</div>
          <div className="font-mono-data text-[11px] text-outline">{r.staffCode}</div>
        </div>
      ),
    },
    {
      key: 'drug',
      header: 'Thuốc & Hoạt chất',
      render: (r) => (
        <div className="space-y-0.5">
          <div className="font-semibold">{r.drugName}</div>
          <div className="text-[11px] text-outline">{r.drugCode} • {r.activeIngredient}</div>
          <StatusBadge label={r.isPrescriptionDrug ? 'Kê đơn (Rx)' : 'OTC'} tone={r.isPrescriptionDrug ? 'warning' : 'safe'} />
        </div>
      ),
    },
    { key: 'batch', header: 'Số lô', render: (r) => <span className="font-mono-data text-xs">{r.batchNumber}</span> },
    { key: 'qty', header: 'SL', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.quantity)} {r.unit}</span> },
    { key: 'total', header: 'Thành tiền', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.lineTotal)}</span> },
  ];

  const kpiCards = [
    {
      label: 'Đơn có thuốc Rx',
      value: `${formatNumber(bc04?.prescriptionInvoiceCount)} / ${formatNumber(bc04?.totalInvoiceCount)}`,
      unit: 'HĐ',
      icon: <ClipboardList className="w-3.5 h-3.5" />,
      badgeClass: 'bg-primary/10 text-primary',
      valueClass: 'text-on-surface',
      delay: '60ms',
    },
    {
      label: 'SL thuốc Rx đã bán',
      value: formatNumber(bc04?.totalPrescriptionUnits),
      unit: 'ĐVT',
      icon: <Pill className="w-3.5 h-3.5" />,
      badgeClass: 'bg-surface-low text-on-surface-variant',
      valueClass: 'text-on-surface',
      delay: '120ms',
    },
    {
      label: 'Doanh thu thuốc Rx',
      value: formatNumber(bc04?.prescriptionRevenue),
      unit: 'đ',
      icon: <Wallet className="w-3.5 h-3.5" />,
      badgeClass: 'bg-primary/10 text-primary',
      valueClass: 'text-primary',
      delay: '180ms',
    },
    {
      label: 'Tỷ trọng Rx / Tổng',
      value: `${bc04?.prescriptionRevenueSharePercent ?? 0}%`,
      unit: '',
      icon: <PieChart className="w-3.5 h-3.5" />,
      badgeClass: 'bg-tertiary/10 text-tertiary',
      valueClass: 'text-tertiary',
      delay: '240ms',
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Báo cáo Đơn thuốc</h2>
        <ExportFormatToolbar
          reportType="bc04"
          queryParams={{ fromDate, toDate, rxFilter, keyword: keyword.trim() || undefined }}
        />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal text-xs"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <span>đến</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <select value={rxFilter} onChange={(e) => setRxFilter(e.target.value)} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
          <option value="RX">Chỉ thuốc kê đơn (Rx)</option>
          <option value="ALL">Tất cả Rx &amp; OTC</option>
          <option value="OTC">Không kê đơn (OTC)</option>
        </select>
        <input
          type="text"
          value={keyword}
          onChange={(e) => setKeyword(e.target.value)}
          placeholder="Tìm mã HĐ, thuốc, hoạt chất, khách hàng..."
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs min-w-[240px] transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo đơn thuốc. Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            {kpiCards.map((card) => (
              <div
                key={card.label}
                className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
                style={{ '--stagger-delay': card.delay } as CSSProperties}
              >
                <div className="flex items-center justify-between">
                  <div className="text-[11px] font-semibold text-outline uppercase">{card.label}</div>
                  <div className={`w-7 h-7 rounded-lg ${card.badgeClass} flex items-center justify-center transition-transform duration-200 group-hover:scale-110`}>
                    {card.icon}
                  </div>
                </div>
                <div className={`font-mono-data text-2xl font-bold ${card.valueClass} mt-1`}>
                  {card.value}
                  {card.unit && <span className="font-sans text-xs font-medium text-outline ml-1">{card.unit}</span>}
                </div>
              </div>
            ))}
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '280ms' } as CSSProperties}>
            <DataTable
              columns={cols}
              data={bc04?.items ?? []}
              rowKey={(r) => `${r.invoiceId}-${r.drugId}-${r.batchNumber}`}
              loading={isLoading}
            />
          </div>
        </>
      )}
    </div>
  );
}
