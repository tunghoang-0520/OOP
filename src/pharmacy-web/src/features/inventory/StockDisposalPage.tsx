import type { CSSProperties } from 'react';
import { ClipboardCheck, Plus, Search, Trash2 } from 'lucide-react';
import { cn } from '../../lib/cn';
import { formatDate, formatNumber, translateDocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { ApiError } from '../../lib/apiClient';
import { getDisposalTypeMeta, type DisposalReceiptDto } from './disposal/disposalTypes';
import { useStockDisposal } from './disposal/useStockDisposal';
import { StockCountPanel } from './disposal/StockCountPanel';
import { DisposalDraftModal } from './disposal/DisposalDraftModal';

export function StockDisposalPage() {
  const state = useStockDisposal();
  const {
    activeTab, setActiveTab, selectedId, disposalModalOpen,
    disposalSearch, setDisposalSearch, loadingDisposals, disposalsError, isDisposalsError, filteredDisposals,
    startNewDisposal, selectDisposal,
  } = state;

  const disposalColumns: DataTableColumn<DisposalReceiptDto>[] = [
    {
      key: 'code', header: 'Mã Biên Bản',
      filterValue: (r) => r.disposalReceiptCode, filterPlaceholder: 'Tìm mã biên bản...',
      render: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.disposalReceiptCode}</span>,
    },
    {
      key: 'type', header: 'Loại xuất',
      filterValue: (r) => getDisposalTypeMeta(r.disposalType).label, filterPlaceholder: 'Tìm loại xuất...',
      render: (r) => { const meta = getDisposalTypeMeta(r.disposalType); return <StatusBadge label={meta.label} tone={meta.tone} />; },
    },
    {
      key: 'date', header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate), filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'loss', header: 'Thiệt hại (VNĐ)', align: 'right',
      render: (r) => <span className="font-mono-data font-bold text-error whitespace-nowrap">{formatNumber(r.items.reduce((sum, i) => sum + i.disposedQuantity * i.historicalCostPrice, 0))}</span>,
    },
    {
      key: 'status', header: 'Trạng thái',
      filterValue: (r) => translateDocumentStatus(r.status), filterPlaceholder: 'Tìm trạng thái...',
      render: (r) => <StatusBadge label={translateDocumentStatus(r.status)} tone={r.status === 'Completed' ? 'safe' : r.status === 'Cancelled' ? 'danger' : 'mint'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc</h2>
      </div>

      <div
        className="flex flex-wrap items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => setActiveTab('count')}
          className={cn(
            'inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'count'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70',
          )}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>1. Kiểm kê Tồn kho theo Lô</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('disposal')}
          className={cn(
            'inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'disposal'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70',
          )}
        >
          <Trash2 className="w-4 h-4" />
          <span>2. Biên bản Xuất hủy (Admin duyệt)</span>
        </button>
      </div>

      {activeTab === 'count' ? (
        <StockCountPanel state={state} />
      ) : (
        <div key="disposal" className="space-y-4 animate-fade-slide-in">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 shadow-clinical animate-intro-reveal">
            <div className="flex flex-wrap items-center gap-3">
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input type="text" value={disposalSearch} onChange={(e) => setDisposalSearch(e.target.value)} placeholder="Tìm mã biên bản, lý do..." className="h-9 pl-8 pr-3 w-60 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
              </div>
              <span className="text-[11px] text-outline">Nhấp vào một biên bản để xem chi tiết hoặc duyệt xuất hủy</span>
            </div>
            <button type="button" onClick={startNewDisposal} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
              <Plus className="w-4 h-4" /> Lập biên bản mới
            </button>
          </div>

          {isDisposalsError && (
            <FormErrorBanner
              message={
                disposalsError instanceof ApiError || disposalsError instanceof Error
                  ? disposalsError.message
                  : 'Không thể tải danh sách biên bản xuất hủy.'
              }
            />
          )}

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
            <DataTable
              columns={disposalColumns}
              data={filteredDisposals}
              rowKey={(r) => r.id}
              loading={loadingDisposals}
              onRowClick={selectDisposal}
              rowClassName={(r) => (selectedId === r.id && disposalModalOpen ? 'bg-secondary-fixed/25' : '')}
              pageSize={12}
              renderFooter={(rows) => {
                const completed = rows.filter((r) => r.status === 'Completed');
                const total = completed.reduce((sum, r) => sum + r.items.reduce((s, i) => s + i.disposedQuantity * i.historicalCostPrice, 0), 0);
                return (
                  <tr>
                    <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">Tổng thiệt hại (Trạng thái Hoàn tất: {completed.length} biên bản)</td>
                    <td className="py-3 px-4 text-right font-mono-data font-bold text-error whitespace-nowrap">{formatNumber(total)}</td>
                    <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
                  </tr>
                );
              }}
            />
          </div>

          <DisposalDraftModal state={state} />
        </div>
      )}
    </div>
  );
}
