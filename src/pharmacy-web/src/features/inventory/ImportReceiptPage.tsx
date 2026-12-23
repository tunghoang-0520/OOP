import { useMemo, type CSSProperties } from 'react';
import { CheckCircle2, Clock3, FileSpreadsheet, Plus, RefreshCw, Search, Wallet } from 'lucide-react';
import { formatDate, formatNumber, formatVnd, translateDocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { useImportReceipt } from './imports/useImportReceipt';
import { ImportDetailModal } from './imports/ImportDetailModal';
import type { ImportReceiptDto } from './imports/importTypes';

function computeReceiptTotal(r: ImportReceiptDto): number {
  if (r.totalImportAmount !== undefined && r.totalImportAmount !== null) {
    return r.totalImportAmount;
  }
  const subtotal = r.items.reduce((sum, i) => sum + i.quantity * i.unitImportPrice, 0);
  return (subtotal - (r.discountAmount ?? 0)) + (r.vatAmount ?? 0);
}

export function ImportReceiptPage() {
  const state = useImportReceipt();
  const {
    detailModalOpen, setDetailModalOpen,
    filterFrom, setFilterFrom, filterTo, setFilterTo, filterStatus, setFilterStatus,
    filterSupplierId, setFilterSupplierId, filterKeyword, setFilterKeyword,
    selectedId, suppliers, isLoading, supplierMap, filteredReceipts,
    startNew, selectReceipt,
  } = state;

  // Derive top KPI metrics directly from the currently filtered receipt list
  const summary = useMemo(() => {
    const totalCount = filteredReceipts.length;
    const completedReceipts = filteredReceipts.filter((r) => r.status === 'Completed');
    const draftCount = filteredReceipts.filter((r) => r.status === 'Draft').length;
    const cancelledCount = filteredReceipts.filter((r) => r.status === 'Cancelled').length;
    const completedValue = completedReceipts.reduce((sum, r) => sum + computeReceiptTotal(r), 0);
    const totalDebtAdded = completedReceipts.reduce(
      (sum, r) => sum + Math.max(0, computeReceiptTotal(r) - (r.paidAmount ?? 0)),
      0
    );
    return {
      totalCount,
      completedCount: completedReceipts.length,
      draftCount,
      cancelledCount,
      completedValue,
      totalDebtAdded,
    };
  }, [filteredReceipts]);

  const hasActiveFilter = Boolean(filterKeyword || filterFrom || filterTo || filterSupplierId || filterStatus);

  const columns: DataTableColumn<ImportReceiptDto>[] = [
    {
      key: 'code', header: 'Mã Phiếu',
      filterValue: (r) => r.importReceiptCode, filterPlaceholder: 'Tìm mã phiếu...',
      render: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.importReceiptCode}</span>,
    },
    {
      key: 'supplier', header: 'Nhà cung cấp',
      filterValue: (r) => supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`, filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => <span className="text-xs font-medium text-on-surface">{supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}</span>,
    },
    {
      key: 'date', header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate), filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'total', header: 'Tổng tiền (VNĐ)', align: 'right',
      render: (r) => <span className="font-mono-data font-bold text-on-surface whitespace-nowrap">{formatNumber(computeReceiptTotal(r))}</span>,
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
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Nhập kho</h2>
          <p className="text-xs text-outline mt-0.5">
            Lập phiếu nhập lô hàng, kiểm tra hạn dùng GPP và ghi nhận công nợ nhà cung cấp
          </p>
        </div>
        <button
          type="button"
          onClick={() => { startNew(); setDetailModalOpen(true); }}
          className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
        >
          <Plus className="w-4 h-4" /> Tạo phiếu nhập mới
        </button>
      </div>

      <div
        className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <KpiCard
          title="Tổng phiếu nhập"
          valueText={formatNumber(summary.totalCount)}
          unitText="phiếu"
          badgeText={`Hoàn tất: ${summary.completedCount}`}
          subText={`Nháp: ${summary.draftCount} • Hủy: ${summary.cancelledCount}`}
          tone="primary"
          progressRatio={summary.totalCount > 0 ? summary.completedCount / summary.totalCount : 0.1}
          icon={<FileSpreadsheet className="w-4 h-4" />}
        />
        <KpiCard
          title="Tổng giá trị nhập hoàn tất"
          valueText={formatVnd(summary.completedValue)}
          badgeText={`${summary.completedCount} phiếu`}
          subText="Đã hạch toán vào tồn kho"
          tone="success"
          progressRatio={summary.completedValue > 0 ? 0.85 : 0.1}
          icon={<CheckCircle2 className="w-4 h-4" />}
        />
        <KpiCard
          title="Phiếu nháp chờ duyệt"
          valueText={formatNumber(summary.draftCount)}
          unitText="phiếu"
          badgeText="Chưa vào kho"
          subText="Cần kiểm tra & duyệt nhập kho"
          tone={summary.draftCount > 0 ? 'warning' : 'primaryDark'}
          progressRatio={summary.totalCount > 0 ? summary.draftCount / summary.totalCount : 0.1}
          icon={<Clock3 className="w-4 h-4" />}
        />
        <KpiCard
          title="Công nợ NCC phát sinh"
          valueText={formatVnd(summary.totalDebtAdded)}
          badgeText={summary.totalDebtAdded > 0 ? 'Cần theo dõi' : 'Đã tất toán'}
          subText="Từ các phiếu đã duyệt"
          tone={summary.totalDebtAdded > 0 ? 'danger' : 'success'}
          progressRatio={summary.completedValue > 0 ? summary.totalDebtAdded / summary.completedValue : 0.1}
          icon={<Wallet className="w-4 h-4" />}
        />
      </div>

      <div className="space-y-4 animate-fade-slide-in">
        <div className="bg-surface-lowest p-4 rounded-xl border border-border-hairline shadow-clinical space-y-2.5 animate-intro-reveal">
          <div className="flex items-center justify-between gap-2">
            <span className="text-[11px] font-bold uppercase tracking-wider text-outline">Bộ lọc đa tiêu chí</span>
            <div className="flex items-center gap-3">
              {hasActiveFilter && (
                <button
                  type="button"
                  onClick={() => {
                    setFilterKeyword('');
                    setFilterFrom('');
                    setFilterTo('');
                    setFilterSupplierId('');
                    setFilterStatus('');
                  }}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
                </button>
              )}
              <span className="text-[11px] text-outline hidden sm:inline">Nhấp vào một phiếu để xem chi tiết</span>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2.5">
            <div className="relative flex-1 min-w-[210px] max-w-xs">
              <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input
                type="text"
                value={filterKeyword}
                onChange={(e) => setFilterKeyword(e.target.value)}
                placeholder="Tìm mã phiếu, tên NCC..."
                className="w-full h-9 pl-8 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>
            <div className="flex items-center gap-1.5">
              <DateInputVi value={filterFrom} onChange={setFilterFrom} className="w-36" />
              <span className="text-xs text-outline">đến</span>
              <DateInputVi value={filterTo} onChange={setFilterTo} className="w-36" />
            </div>
            <select
              value={filterSupplierId}
              onChange={(e) => setFilterSupplierId(e.target.value)}
              className="h-9 px-3 rounded-lg border border-input-border bg-surface-low/50 text-xs max-w-[220px] cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            >
              <option value="">Tất cả nhà cung cấp</option>
              {suppliers.map((s) => <option key={s.id} value={s.id}>{s.supplierName}</option>)}
            </select>
            <select
              value={filterStatus}
              onChange={(e) => setFilterStatus(e.target.value)}
              className="h-9 px-3 rounded-lg border border-input-border bg-surface-low/50 text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            >
              <option value="">Tất cả trạng thái</option>
              <option value="Draft">Nháp</option>
              <option value="Completed">Hoàn tất</option>
              <option value="Cancelled">Đã hủy</option>
            </select>
          </div>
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
            const total = completed.reduce((sum, r) => sum + computeReceiptTotal(r), 0);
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
    </div>
  );
}
