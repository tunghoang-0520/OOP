import { ClipboardCheck, Plus, Search, Trash2 } from 'lucide-react';
import { cn } from '../../lib/cn';
import { formatDate, formatNumber, translateDocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { getDisposalTypeMeta, type DisposalReceiptDto } from './disposal/disposalTypes';
import { useStockDisposal } from './disposal/useStockDisposal';
import { StockCountPanel } from './disposal/StockCountPanel';
import { DisposalDraftModal } from './disposal/DisposalDraftModal';
import { StockAdjustmentModal } from './disposal/StockAdjustmentModal';

export function StockDisposalPage() {
  const state = useStockDisposal();
  const {
    activeTab, setActiveTab, selectedId, disposalModalOpen,
    disposalSearch, setDisposalSearch, loadingDisposals, filteredDisposals,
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
      <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc [Master-Detail #2]</h2>

      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button
          type="button"
          onClick={() => setActiveTab('count')}
          className={cn('inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors', activeTab === 'count' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container')}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>1. Kiểm kê Tồn kho theo Lô</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('disposal')}
          className={cn('inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors', activeTab === 'disposal' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container')}
        >
          <Trash2 className="w-4 h-4" />
          <span>2. Biên bản Xuất hủy (Admin duyệt)</span>
        </button>
      </div>

      {activeTab === 'count' ? (
        <StockCountPanel state={state} />
      ) : (
        <div key="disposal" className="space-y-4 animate-tab-transition">
          <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-3">
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input type="text" value={disposalSearch} onChange={(e) => setDisposalSearch(e.target.value)} placeholder="Tìm mã biên bản, lý do..." className="h-9 pl-8 pr-3 w-60 rounded-md border border-input-border bg-surface-lowest text-xs" />
              </div>
              <span className="text-[11px] text-outline">Nhấp vào một biên bản để xem chi tiết hoặc duyệt xuất hủy</span>
            </div>
            <button type="button" onClick={startNewDisposal} className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer">
              <Plus className="w-4 h-4" /> Lập biên bản mới
            </button>
          </div>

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

          <DisposalDraftModal state={state} />
        </div>
      )}

      <StockAdjustmentModal state={state} />
    </div>
  );
}
