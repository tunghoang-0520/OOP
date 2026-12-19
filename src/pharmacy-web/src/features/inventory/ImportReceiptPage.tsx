import { useState, type CSSProperties } from 'react';
import { PackagePlus, Plus, RotateCcw, Search } from 'lucide-react';
import { cn } from '../../lib/cn';
import { formatDate, formatNumber, translateDocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useImportReceipt } from './imports/useImportReceipt';
import { ImportDetailModal } from './imports/ImportDetailModal';
import type { ImportReceiptDto } from './imports/importTypes';
import { SupplierReturnSection } from './supplier-returns/SupplierReturnSection';

export function ImportReceiptPage() {
  const [activeTab, setActiveTab] = useState<'imports' | 'returns'>('imports');
  const state = useImportReceipt();
  const {
    detailModalOpen, setDetailModalOpen,
    filterFrom, setFilterFrom, filterTo, setFilterTo, filterStatus, setFilterStatus,
    filterSupplierId, setFilterSupplierId, filterKeyword, setFilterKeyword,
    selectedId, suppliers, isLoading, supplierMap, filteredReceipts,
    startNew, selectReceipt,
  } = state;

  const columns: DataTableColumn<ImportReceiptDto>[] = [
    {
      key: 'code', header: 'Mã Phiếu',
      filterValue: (r) => r.importReceiptCode, filterPlaceholder: 'Tìm mã phiếu...',
      render: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.importReceiptCode}</span>,
    },
    {
      key: 'supplier', header: 'Nhà cung cấp',
      filterValue: (r) => supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`, filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => <span className="text-xs font-medium">{supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}</span>,
    },
    {
      key: 'date', header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate), filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'total', header: 'Tổng tiền (VNĐ)', align: 'right',
      render: (r) => <span className="font-mono-data font-bold whitespace-nowrap">{formatNumber(r.totalImportAmount ?? r.items.reduce((sum, i) => sum + i.quantity * i.unitImportPrice, 0))}</span>,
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
        <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Nhập kho</h2>
        {activeTab === 'imports' && (
          <button type="button" onClick={() => { startNew(); setDetailModalOpen(true); }} className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45">
            <Plus className="w-4 h-4" /> Tạo phiếu nhập mới
          </button>
        )}
      </div>

      <div
        className="flex flex-wrap items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => setActiveTab('imports')}
          className={cn(
            'inline-flex items-center gap-2 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'imports'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          )}
        >
          <PackagePlus className="w-4 h-4" />
          <span>Phiếu nhập kho</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('returns')}
          className={cn(
            'inline-flex items-center gap-2 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98]',
            activeTab === 'returns'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          )}
        >
          <RotateCcw className="w-4 h-4" />
          <span>Trả hàng NCC</span>
        </button>
      </div>

      {activeTab === 'imports' ? (
        <div key="imports" className="space-y-4 animate-fade-slide-in">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal">
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input type="text" value={filterKeyword} onChange={(e) => setFilterKeyword(e.target.value)} placeholder="Tìm mã phiếu, tên NCC..." className="h-9 pl-8 pr-3 w-52 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none" />
            </div>
            <DateInputVi value={filterFrom} onChange={setFilterFrom} className="w-36" />
            <span className="text-xs text-outline">đến</span>
            <DateInputVi value={filterTo} onChange={setFilterTo} className="w-36" />
            <select value={filterSupplierId} onChange={(e) => setFilterSupplierId(e.target.value)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[200px] transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
              <option value="">Tất cả nhà cung cấp</option>
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.supplierName}</option>)}
            </select>
            <select value={filterStatus} onChange={(e) => setFilterStatus(e.target.value)} className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none">
              <option value="">Tất cả trạng thái</option>
              <option value="Draft">Nháp</option>
              <option value="Completed">Hoàn tất</option>
              <option value="Cancelled">Đã hủy</option>
            </select>
            <span className="text-[11px] text-outline ml-auto">Nhấp vào một phiếu để xem chi tiết</span>
          </div>

          <DataTable
            columns={columns}
            data={filteredReceipts}
            rowKey={(r) => r.id}
            loading={isLoading}
            onRowClick={selectReceipt}
            rowClassName={(r) => (selectedId === r.id && detailModalOpen ? 'bg-secondary-fixed/25' : '')}
            pageSize={12}
            renderFooter={(rows) => {
              const completed = rows.filter((r) => r.status === 'Completed');
              const total = completed.reduce((sum, r) => sum + (r.totalImportAmount ?? r.items.reduce((s, i) => s + i.quantity * i.unitImportPrice, 0)), 0);
              return (
                <tr>
                  <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">Tổng tiền (Trạng thái Hoàn tất: {completed.length} phiếu)</td>
                  <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">{formatNumber(total)}</td>
                  <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
                </tr>
              );
            }}
          />

          <ImportDetailModal state={state} />
        </div>
      ) : (
        <SupplierReturnSection />
      )}
    </div>
  );
}
