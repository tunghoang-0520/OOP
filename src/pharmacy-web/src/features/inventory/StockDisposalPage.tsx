import { useMemo, type CSSProperties } from 'react';
import { ClipboardCheck, Clock3, FileWarning, Flame, PackageMinus, Plus, RefreshCw, Search, Trash2 } from 'lucide-react';
import { cn } from '../../lib/cn';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { KpiCard } from '../../components/ui/KpiCard';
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

  // Derive disposal tab KPIs strictly from the currently filtered disposal receipts
  const disposalSummary = useMemo(() => {
    const totalCount = filteredDisposals.length;
    const completed = filteredDisposals.filter((r) => r.status === 'Completed');
    const draftCount = filteredDisposals.filter((r) => r.status === 'Draft').length;
    const cancelledCount = filteredDisposals.filter((r) => r.status === 'Cancelled').length;
    const completedBatchesCount = completed.reduce((sum, r) => sum + r.items.length, 0);
    const completedLossTotal = completed.reduce(
      (sum, r) => sum + r.items.reduce((s, i) => s + i.disposedQuantity * i.historicalCostPrice, 0),
      0
    );
    return {
      totalCount,
      completedCount: completed.length,
      draftCount,
      cancelledCount,
      completedBatchesCount,
      completedLossTotal,
    };
  }, [filteredDisposals]);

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
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc</h2>
          <p className="text-xs text-outline mt-0.5">
            Kiểm kê thực tế theo lô hàng và lập biên bản xuất hủy theo quy trình kiểm soát kép BR04
          </p>
        </div>
      </div>

      <div
        className="flex flex-wrap items-center gap-2 border-b border-border-hairline pb-2.5 animate-intro-reveal"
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
          <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal">
            <KpiCard
              title="Tổng biên bản"
              valueText={formatNumber(disposalSummary.totalCount)}
              unitText="biên bản"
              badgeText={`Hoàn tất: ${disposalSummary.completedCount}`}
              subText={`Nháp: ${disposalSummary.draftCount} • Hủy: ${disposalSummary.cancelledCount}`}
              tone="primary"
              progressRatio={disposalSummary.totalCount > 0 ? disposalSummary.completedCount / disposalSummary.totalCount : 0.1}
              icon={<FileWarning className="w-4 h-4" />}
            />
            <KpiCard
              title="Biên bản chờ Admin duyệt"
              valueText={formatNumber(disposalSummary.draftCount)}
              unitText="biên bản"
              badgeText="Kiểm soát kép BR04"
              subText="Người lập không tự duyệt"
              tone={disposalSummary.draftCount > 0 ? 'warning' : 'primaryDark'}
              progressRatio={disposalSummary.totalCount > 0 ? disposalSummary.draftCount / disposalSummary.totalCount : 0.1}
              icon={<Clock3 className="w-4 h-4" />}
            />
            <KpiCard
              title="Tổng lô xuất hủy (Hoàn tất)"
              valueText={formatNumber(disposalSummary.completedBatchesCount)}
              unitText="lô"
              badgeText={`${disposalSummary.completedCount} biên bản`}
              subText="Đã trừ tồn kho chính thức"
              tone="primaryDark"
              progressRatio={disposalSummary.completedBatchesCount > 0 ? 0.72 : 0.1}
              icon={<PackageMinus className="w-4 h-4" />}
            />
            <KpiCard
              title="Tổng giá trị thiệt hại"
              valueText={formatVnd(disposalSummary.completedLossTotal)}
              badgeText="Đã hạch toán"
              subText="Theo giá vốn lịch sử lô"
              tone={disposalSummary.completedLossTotal > 0 ? 'danger' : 'success'}
              progressRatio={disposalSummary.completedLossTotal > 0 ? 0.85 : 0.1}
              icon={<Flame className="w-4 h-4" />}
            />
          </div>

          <div className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3 shadow-clinical animate-intro-reveal">
            <div className="flex flex-wrap items-center gap-3 flex-1 min-w-[260px]">
              <div className="relative flex-1 max-w-xs">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  type="text"
                  value={disposalSearch}
                  onChange={(e) => setDisposalSearch(e.target.value)}
                  placeholder="Tìm mã biên bản, lý do..."
                  className="w-full h-9 pl-8 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                />
              </div>
              {disposalSearch && (
                <button
                  type="button"
                  onClick={() => setDisposalSearch('')}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
                </button>
              )}
              <span className="text-[11px] text-outline hidden md:inline">Nhấp vào một biên bản để xem chi tiết hoặc duyệt xuất hủy</span>
            </div>
            <button
              type="button"
              onClick={startNewDisposal}
              className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
            >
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
