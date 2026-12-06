import { Plus, Search } from 'lucide-react';
import { formatDate, formatNumber } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { usePurchaseOrder } from './purchase/usePurchaseOrder';
import {
  getStatusMeta,
  type PurchaseOrderDto,
} from './purchase/purchaseOrderTypes';
import { PurchaseOrderDetailModal } from './purchase/PurchaseOrderDetailModal';

export function PurchaseOrderPage() {
  const po = usePurchaseOrder();

  const columns: DataTableColumn<PurchaseOrderDto>[] = [
    {
      key: 'code',
      header: 'Mã Đơn',
      filterValue: (r) => r.orderCode,
      filterPlaceholder: 'Tìm mã đơn...',
      render: (r) => (
        <span className="font-mono-data font-bold text-primary whitespace-nowrap">
          {r.orderCode}
        </span>
      ),
    },
    {
      key: 'supplier',
      header: 'Nhà cung cấp',
      filterValue: (r) =>
        r.supplierName || po.supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => (
        <span className="text-xs font-medium">
          {r.supplierName || po.supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}
        </span>
      ),
    },
    {
      key: 'date',
      header: 'Ngày đặt',
      filterValue: (r) => formatDate(r.documentDate),
      filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => (
        <span className="font-mono-data text-xs whitespace-nowrap">
          {formatDate(r.documentDate)}
        </span>
      ),
    },
    {
      key: 'total',
      header: 'Dự kiến (VNĐ)',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold whitespace-nowrap">
          {formatNumber(
            r.totalEstimatedAmount ??
              r.items.reduce(
                (sum, i) => sum + i.orderedQuantity * i.estimatedUnitPrice,
                0
              )
          )}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      filterValue: (r) => getStatusMeta(r.orderStatus).label,
      filterPlaceholder: 'Tìm trạng thái...',
      render: (r) => {
        const meta = getStatusMeta(r.orderStatus);
        return <StatusBadge label={meta.label} tone={meta.tone} />;
      },
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Đặt hàng Nhà cung cấp (PO)
          </h2>
        </div>
        <button
          type="button"
          onClick={() => {
            po.startNew();
            po.setDetailModalOpen(true);
          }}
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
        >
          <Plus className="w-4 h-4" /> Tạo đơn đặt mới
        </button>
      </div>

      <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={po.filterKeyword}
            onChange={(e) => po.setFilterKeyword(e.target.value)}
            placeholder="Tìm mã đơn, tên NCC..."
            className="h-9 pl-8 pr-3 w-52 rounded-md border border-input-border bg-surface-lowest text-xs"
          />
        </div>
        <DateInputVi
          value={po.filterFrom}
          onChange={po.setFilterFrom}
          className="w-36"
        />
        <span className="text-xs text-outline">đến</span>
        <DateInputVi
          value={po.filterTo}
          onChange={po.setFilterTo}
          className="w-36"
        />
        <select
          value={po.filterSupplierId}
          onChange={(e) => po.setFilterSupplierId(e.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[200px]"
        >
          <option value="">Tất cả nhà cung cấp</option>
          {po.suppliers.map((s) => (
            <option key={s.id} value={s.id}>
              {s.supplierName}
            </option>
          ))}
        </select>
        <select
          value={po.filterStatus}
          onChange={(e) => po.setFilterStatus(e.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="Draft">Nháp</option>
          <option value="Approved">Đã duyệt (Đang đặt)</option>
          <option value="PartiallyReceived">Nhập một phần</option>
          <option value="Completed">Hoàn thành</option>
          <option value="Cancelled">Đã hủy</option>
        </select>
        <span className="text-[11px] text-outline ml-auto">
          Nhấp vào một đơn để xem chi tiết
        </span>
      </div>

      <DataTable
        columns={columns}
        data={po.filteredOrders}
        rowKey={(r) => r.id}
        loading={po.isLoading}
        onRowClick={po.selectOrder}
        rowClassName={(r) =>
          po.selectedId === r.id && po.detailModalOpen
            ? 'bg-secondary-fixed/25'
            : ''
        }
        pageSize={12}
        renderFooter={(rows) => {
          const completed = rows.filter((r) => r.orderStatus === 'Completed');
          const total = completed.reduce(
            (sum, r) =>
              sum +
              (r.totalEstimatedAmount ??
                r.items.reduce(
                  (s, i) => s + i.orderedQuantity * i.estimatedUnitPrice,
                  0
                )),
            0
          );
          return (
            <tr>
              <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">
                Tổng tiền (Trạng thái Hoàn thành: {completed.length} đơn)
              </td>
              <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                {formatNumber(total)}
              </td>
              <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
            </tr>
          );
        }}
      />

      <PurchaseOrderDetailModal
        open={po.detailModalOpen}
        onClose={() => po.setDetailModalOpen(false)}
        selectedId={po.selectedId}
        currentStatus={po.currentStatus}
        orderCode={po.orderCode}
        onOrderCodeChange={po.setOrderCode}
        documentDate={po.documentDate}
        onDocumentDateChange={po.setDocumentDate}
        expectedDeliveryDate={po.expectedDeliveryDate}
        onExpectedDeliveryDateChange={po.setExpectedDeliveryDate}
        supplierId={po.supplierId}
        onSupplierIdChange={po.setSupplierId}
        notes={po.notes}
        onNotesChange={po.setNotes}
        lines={po.lines}
        error={po.error}
        isEditable={po.isEditable}
        totalEstimatedAmount={po.totalEstimatedAmount}
        drugs={po.drugs}
        suppliers={po.suppliers}
        drugMap={po.drugMap}
        lineDrugId={po.lineDrugId}
        onSelectLineDrug={po.handleSelectLineDrug}
        lineQty={po.lineQty}
        onLineQtyChange={po.setLineQty}
        linePrice={po.linePrice}
        onLinePriceChange={po.setLinePrice}
        selectedPriceHint={po.selectedPriceHint}
        onAddLine={po.addLine}
        onUpdateLineField={po.updateLineField}
        onRemoveLine={po.removeLine}
        canCreateImport={po.canCreateImport}
        canCancel={po.canCancel}
        isSaving={po.saveDraftMutation.isPending}
        isApproving={po.approveMutation.isPending}
        isCancelling={po.cancelMutation.isPending}
        onSaveDraft={() => po.saveDraftMutation.mutate()}
        onApprove={() => po.approveMutation.mutate()}
        onCancelOrder={() => po.cancelMutation.mutate()}
        onCreateImportFromPo={po.handleCreateImportFromPo}
        onPrintOrder={po.handlePrintOrder}
      />
    </div>
  );
}
