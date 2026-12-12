import { Eye, Search } from 'lucide-react';
import { formatDateTime, formatVnd } from '../../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../../components/ui/DataTable';
import { DateInputVi } from '../../../components/ui/DateInputVi';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import {
  getCashVarianceToneClass,
  isShiftOpen,
  type WorkShiftDetailDto,
} from './shiftTypes';

interface ShiftHistoryTableProps {
  shifts: WorkShiftDetailDto[];
  loading: boolean;
  fromDate: string;
  toDate: string;
  statusFilter: string;
  keyword: string;
  onFromDateChange: (value: string) => void;
  onToDateChange: (value: string) => void;
  onStatusFilterChange: (value: string) => void;
  onKeywordChange: (value: string) => void;
  onSelectShift: (shift: WorkShiftDetailDto) => void;
}

/** Renders the shift history filter bar and paginated/sortable data table. */
export function ShiftHistoryTable({
  shifts,
  loading,
  fromDate,
  toDate,
  statusFilter,
  keyword,
  onFromDateChange,
  onToDateChange,
  onStatusFilterChange,
  onKeywordChange,
  onSelectShift,
}: ShiftHistoryTableProps) {
  const columns: DataTableColumn<WorkShiftDetailDto>[] = [
    {
      key: 'shiftCode',
      header: 'Mã Ca',
      render: (s) => <span className="font-mono-data font-bold text-primary">{s.shiftCode}</span>,
    },
    {
      key: 'openedBy',
      header: 'Mở ca',
      render: (s) => (
        <div className="text-xs">
          <div className="font-semibold text-on-surface">{s.openedByUserName}</div>
          <div className="text-outline font-mono-data">{formatDateTime(s.openedAt)}</div>
        </div>
      ),
    },
    {
      key: 'closedBy',
      header: 'Đóng / Giao ca',
      render: (s) =>
        s.closedAt ? (
          <div className="text-xs">
            <div className="font-semibold text-on-surface">{s.closedByUserName}</div>
            <div className="text-outline font-mono-data">{formatDateTime(s.closedAt)}</div>
          </div>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
    {
      key: 'openingCash',
      header: 'Tiền đầu ca',
      align: 'right',
      render: (s) => <span className="font-mono-data text-xs">{formatVnd(s.openingCash)}</span>,
    },
    {
      key: 'expectedCash',
      header: 'Lý thuyết két',
      align: 'right',
      render: (s) => (
        <span className="font-mono-data font-semibold text-xs">{formatVnd(s.expectedCash)}</span>
      ),
    },
    {
      key: 'actualCash',
      header: 'Thực kiểm',
      align: 'right',
      render: (s) =>
        s.actualClosingCash !== null ? (
          <span className="font-mono-data font-bold text-xs">
            {formatVnd(s.actualClosingCash)}
          </span>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
    {
      key: 'variance',
      header: 'Chênh lệch',
      align: 'right',
      render: (s) => {
        if (s.cashVariance === null) return <span className="text-xs text-outline">—</span>;
        const toneClass = getCashVarianceToneClass(s.cashVariance);
        const prefix = s.cashVariance > 0 ? '+' : '';
        return (
          <span className={`font-mono-data font-bold text-xs ${toneClass}`}>
            {prefix}
            {formatVnd(s.cashVariance)}
          </span>
        );
      },
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (s) => (
        <StatusBadge
          label={isShiftOpen(s.status) ? 'Đang mở' : 'Đã đóng'}
          tone={isShiftOpen(s.status) ? 'safe' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Chi tiết',
      align: 'center',
      render: (s) => (
        <button
          type="button"
          onClick={() => onSelectShift(s)}
          className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 cursor-pointer"
        >
          <Eye className="w-3.5 h-3.5" /> Xem
        </button>
      ),
    },
  ];

  return (
    <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-4 space-y-3">
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3">
        <h3 className="font-headline text-sm font-bold text-on-surface">Lịch sử Ca làm việc</h3>
        <div className="flex flex-wrap items-center gap-2">
          <DateInputVi
            value={fromDate}
            onChange={(v) => onFromDateChange(v)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <span className="text-xs text-outline">đến</span>
          <DateInputVi
            value={toDate}
            onChange={(v) => onToDateChange(v)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          />
          <select
            value={statusFilter}
            onChange={(e) => onStatusFilterChange(e.target.value)}
            className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
          >
            <option value="">Tất cả trạng thái</option>
            <option value="Open">Đang mở</option>
            <option value="Closed">Đã đóng</option>
          </select>
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={keyword}
              onChange={(e) => onKeywordChange(e.target.value)}
              placeholder="Tìm mã ca, nhân viên..."
              className="h-9 pl-8 pr-3 rounded-lg border border-input-border text-xs bg-surface-lowest"
            />
          </div>
        </div>
      </div>

      <DataTable
        columns={columns}
        data={shifts}
        rowKey={(s) => s.id}
        loading={loading}
        emptyText="Chưa có dữ liệu ca làm việc trong khoảng thời gian đã chọn."
      />
    </div>
  );
}
