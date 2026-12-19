import { Plus, Search } from 'lucide-react';
import { formatDate, formatNumber, translateDocumentStatus } from '../../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../../components/ui/DataTable';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { cn } from '../../../lib/cn';
import { SupplierReturnDetailModal } from './SupplierReturnDetailModal';
import { useSupplierReturn } from './useSupplierReturn';
import type { SupplierReturnReceiptDto } from './supplierReturnTypes';

export function SupplierReturnSection() {
  const sr = useSupplierReturn();

  const columns: DataTableColumn<SupplierReturnReceiptDto>[] = [
    {
      key: 'returnCode',
      header: 'Mã Phiếu Trả',
      filterValue: (r) => r.returnCode,
      filterPlaceholder: 'Tìm mã phiếu trả...',
      render: (r) => (
        <span className="font-mono-data font-bold text-primary whitespace-nowrap">
          {r.returnCode}
        </span>
      ),
    },
    {
      key: 'documentDate',
      header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate),
      filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => (
        <span className="font-mono-data text-xs whitespace-nowrap">
          {formatDate(r.documentDate)}
        </span>
      ),
    },
    {
      key: 'supplierId',
      header: 'Nhà cung cấp',
      filterValue: (r) =>
        sr.supplierMap.get(r.supplierId)?.supplierName || r.supplierName || `NCC #${r.supplierId}`,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => {
        const sup = sr.supplierMap.get(r.supplierId);
        return (
          <span className="font-medium text-xs">
            {sup?.supplierName || r.supplierName || `NCC #${r.supplierId}`}
          </span>
        );
      },
    },
    {
      key: 'totalReturnAmount',
      header: 'Tổng tiền trả (VNĐ)',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold text-on-surface whitespace-nowrap">
          {formatNumber(r.totalReturnAmount)}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      filterValue: (r) => translateDocumentStatus(r.status),
      filterPlaceholder: 'Tìm trạng thái...',
      render: (r) => (
        <StatusBadge
          label={translateDocumentStatus(r.status)}
          tone={r.status === 'Completed' ? 'safe' : r.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
  ];

  return (
    <div key="returns" className="space-y-4 animate-fade-slide-in">
      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal">
        <div className="relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={sr.filterKeyword}
            onChange={(e) => sr.setFilterKeyword(e.target.value)}
            placeholder="Tìm mã phiếu trả, tên NCC..."
            className="h-9 pl-8 pr-3 w-56 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={sr.filterSupplierId}
          onChange={(e) => sr.setFilterSupplierId(Number(e.target.value))}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[220px] transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value={0}>-- Tất cả nhà cung cấp --</option>
          {sr.suppliers.map((s) => (
            <option key={s.id} value={s.id}>
              {s.supplierName}
            </option>
          ))}
        </select>
        <select
          value={sr.filterStatus}
          onChange={(e) => sr.setFilterStatus(e.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">-- Tất cả trạng thái --</option>
          <option value="Completed">Hoàn tất</option>
          <option value="Cancelled">Đã hủy</option>
          <option value="Draft">Nháp</option>
        </select>
        <span className="text-[11px] text-outline">Nhấp vào một phiếu để xem chi tiết</span>
        <button
          type="button"
          onClick={sr.startNewReceipt}
          className="ml-auto btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
        >
          <Plus className="w-4 h-4" />
          <span>Tạo phiếu trả hàng NCC</span>
        </button>
      </div>

      <DataTable
        columns={columns}
        data={sr.filteredReceipts}
        rowKey={(r) => r.id}
        loading={sr.loadingReceipts}
        onRowClick={sr.openReceiptDetail}
        rowClassName={(r) =>
          cn(
            'cursor-pointer',
            sr.selectedReceipt?.id === r.id && sr.detailModalOpen ? 'bg-primary-fixed/40' : ''
          )
        }
        pageSize={12}
        emptyText="Chưa có phiếu xuất trả nhà cung cấp nào."
        renderFooter={(rows) => {
          const completed = rows.filter((r) => r.status === 'Completed');
          const total = completed.reduce((sum, r) => sum + r.totalReturnAmount, 0);
          return (
            <tr>
              <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">
                Tổng tiền trả (Trạng thái Hoàn tất: {completed.length} phiếu)
              </td>
              <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                {formatNumber(total)}
              </td>
              <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
            </tr>
          );
        }}
      />

      <SupplierReturnDetailModal
        open={sr.detailModalOpen}
        onClose={() => sr.setDetailModalOpen(false)}
        isAdmin={sr.isAdmin}
        selectedReceipt={sr.selectedReceipt}
        error={sr.error}
        suppliers={sr.suppliers}
        supplierMap={sr.supplierMap}
        batchMap={sr.batchMap}
        selectedSupplier={sr.selectedSupplier}
        supplierBatches={sr.supplierBatches}
        returnCode={sr.returnCode}
        onReturnCodeChange={sr.setReturnCode}
        documentDate={sr.documentDate}
        onDocumentDateChange={sr.setDocumentDate}
        supplierId={sr.supplierId}
        onSupplierChange={sr.handleSupplierChange}
        reason={sr.reason}
        onReasonChange={sr.setReason}
        notes={sr.notes}
        onNotesChange={sr.setNotes}
        addBatchId={sr.addBatchId}
        onSelectBatchToAdd={sr.handleSelectBatchToAdd}
        addQty={sr.addQty}
        onAddQtyChange={sr.setAddQty}
        addUnitPrice={sr.addUnitPrice}
        onAddUnitPriceChange={sr.setAddUnitPrice}
        lines={sr.lines}
        draftTotalAmount={sr.draftTotalAmount}
        onAddLine={sr.handleAddLine}
        onRemoveLine={sr.removeLine}
        isCreating={sr.createMutation.isPending}
        isCompleting={sr.completeMutation.isPending}
        isCancelling={sr.cancelMutation.isPending}
        onCreate={() => sr.createMutation.mutate()}
        onComplete={(id) => sr.completeMutation.mutate(id)}
        onCancel={(id) => sr.cancelMutation.mutate(id)}
        onPrint={sr.handlePrintReceipt}
      />
    </div>
  );
}
