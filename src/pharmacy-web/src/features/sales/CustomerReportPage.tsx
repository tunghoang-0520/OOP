import { useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { apiGet, ApiError } from '../../lib/apiClient';
import { addDays, formatNumber, formatVnd, toIsoDateInput, type CustomerTier } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ExportFormatToolbar } from '../../components/ui/ExportFormatToolbar';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';

interface CustomerPrescriptionRow {
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  memberTier: CustomerTier;
  loyaltyPoints: number;
  completedInvoices: number;
  totalSpent: number;
}

export function CustomerReportPage() {
  const [fromDate, setFromDate] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [toDate, setToDate] = useState(toIsoDateInput(new Date()));
  const [tier, setTier] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const { data: bc04 = [], isLoading, isError, error } = useQuery({
    queryKey: ['report-bc04', fromDate, toDate, tier, keyword],
    queryFn: () => {
      const p = new URLSearchParams({ fromDate, toDate });
      if (tier) p.set('tier', tier);
      if (keyword.trim()) p.set('keyword', keyword.trim());
      return apiGet<CustomerPrescriptionRow[]>(`/api/reports/bc04?${p.toString()}`);
    },
  });

  const cols: DataTableColumn<CustomerPrescriptionRow>[] = [
    { key: 'code', header: 'Mã KH', render: (r) => <span className="font-mono-data font-bold text-primary">{r.customerCode}</span> },
    { key: 'name', header: 'Khách hàng', render: (r) => <span className="font-semibold">{r.fullName}</span> },
    { key: 'tier', header: 'Hạng / Điểm', render: (r) => <StatusBadge label={`${r.memberTier} (${r.loyaltyPoints})`} tone="mint" /> },
    { key: 'inv', header: 'Số HĐ', align: 'right', render: (r) => <span className="font-mono-data">{formatNumber(r.completedInvoices)}</span> },
    { key: 'spent', header: 'Tổng chi tiêu', align: 'right', render: (r) => <span className="font-mono-data font-bold text-primary">{formatVnd(r.totalSpent)}</span> },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Thống kê Khách hàng &amp; Đơn Rx (BC04)
        </h2>
        <ExportFormatToolbar
          reportType="bc04"
          queryParams={{ fromDate, toDate, tier: tier || undefined, keyword: keyword || undefined }}
        />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal text-xs"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <DateInputVi value={fromDate} onChange={setFromDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <span>đến</span>
        <DateInputVi value={toDate} onChange={setToDate} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest font-mono-data text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
        <select value={tier} onChange={(e) => setTier(e.target.value)} className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
          <option value="">Tất cả hạng</option>
          <option value="Standard">Standard</option>
          <option value="Silver">Silver</option>
          <option value="Gold">Gold</option>
          <option value="VIP">VIP</option>
        </select>
        <input
          type="text"
          value={keyword}
          onChange={(e) => setKeyword(e.target.value)}
          placeholder="Tìm khách hàng..."
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        />
      </div>

      {isError ? (
        <FormErrorBanner
          message={error instanceof ApiError ? error.message : 'Không thể tải báo cáo thống kê khách hàng (BC04). Vui lòng thử lại sau.'}
        />
      ) : (
        <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
          <DataTable columns={cols} data={bc04} rowKey={(r) => r.customerCode} loading={isLoading} />
        </div>
      )}
    </div>
  );
}
