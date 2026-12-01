import React, { useMemo, useState } from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { cn } from '../../lib/cn';

export interface DataTableColumn<T> {
  key: string;
  header: string;
  align?: 'left' | 'right' | 'center';
  className?: string;
  headerClassName?: string;
  render: (row: T, index: number) => React.ReactNode;
}

interface DataTableProps<T> {
  columns: DataTableColumn<T>[];
  data: T[];
  rowKey: (row: T, index: number) => string | number;
  rowClassName?: (row: T, index: number) => string;
  onRowClick?: (row: T) => void;
  emptyText?: string;
  pageSize?: number;
  loading?: boolean;
}

export function DataTable<T>({
  columns,
  data,
  rowKey,
  rowClassName,
  onRowClick,
  emptyText = 'Không có dữ liệu phù hợp.',
  pageSize = 15,
  loading = false,
}: DataTableProps<T>) {
  const [page, setPage] = useState(1);

  const totalPages = Math.max(1, Math.ceil(data.length / pageSize));
  const safePage = Math.min(page, totalPages);

  const pagedRows = useMemo(() => {
    const start = (safePage - 1) * pageSize;
    return data.slice(start, start + pageSize);
  }, [data, safePage, pageSize]);

  const startIndex = data.length === 0 ? 0 : (safePage - 1) * pageSize + 1;
  const endIndex = Math.min(data.length, safePage * pageSize);

  return (
    <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden flex flex-col">
      <div className="overflow-x-auto w-full">
        <table className="w-full text-left border-collapse">
          <thead>
            <tr className="bg-surface-low/90 text-outline text-[11px] font-bold uppercase tracking-wider border-b border-border-hairline">
              {columns.map((col) => (
                <th
                  key={col.key}
                  className={cn(
                    'py-3.5 px-4 whitespace-nowrap',
                    col.align === 'right' && 'text-right',
                    col.align === 'center' && 'text-center',
                    col.headerClassName
                  )}
                >
                  {col.header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-surface-container/80 text-[13px] text-on-surface">
            {loading ? (
              Array.from({ length: 5 }).map((_, rowIdx) => (
                <tr key={`skeleton-${rowIdx}`}>
                  {columns.map((col) => (
                    <td key={col.key} className="py-3.5 px-4">
                      <div className="h-4 rounded-md skeleton-shimmer w-4/5" />
                    </td>
                  ))}
                </tr>
              ))
            ) : pagedRows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="py-10 text-center text-outline">
                  {emptyText}
                </td>
              </tr>
            ) : (
              pagedRows.map((row, idx) => {
                const absoluteIdx = (safePage - 1) * pageSize + idx;
                return (
                  <tr
                    key={rowKey(row, absoluteIdx)}
                    onClick={onRowClick ? () => onRowClick(row) : undefined}
                    className={cn(
                      'hover:bg-surface-low/60 transition-colors',
                      onRowClick && 'cursor-pointer',
                      rowClassName?.(row, absoluteIdx)
                    )}
                  >
                    {columns.map((col) => (
                      <td
                        key={col.key}
                        className={cn(
                          'py-3 px-4 align-middle',
                          col.align === 'right' && 'text-right',
                          col.align === 'center' && 'text-center',
                          col.className
                        )}
                      >
                        {col.render(row, absoluteIdx)}
                      </td>
                    ))}
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {data.length > 0 && (
        <div className="px-4 py-3 border-t border-surface-container flex flex-col sm:flex-row items-center justify-between gap-2 bg-surface-lowest">
          <span className="text-xs text-outline">
            Hiển thị <strong className="text-on-surface">{startIndex} - {endIndex}</strong> trên tổng số{' '}
            <strong className="text-on-surface">{data.length.toLocaleString('vi-VN')}</strong> bản ghi
          </span>
          {totalPages > 1 && (
            <div className="flex items-center gap-1">
              <button
                type="button"
                disabled={safePage <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="inline-flex items-center gap-1 px-2.5 py-1 rounded text-xs font-medium text-on-surface-variant hover:bg-surface-container disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
              >
                <ChevronLeft className="w-3.5 h-3.5" /> Trước
              </button>
              <span className="font-mono-data text-xs px-2.5 py-1 rounded bg-primary text-white font-bold">
                {safePage} / {totalPages}
              </span>
              <button
                type="button"
                disabled={safePage >= totalPages}
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                className="inline-flex items-center gap-1 px-2.5 py-1 rounded text-xs font-medium text-on-surface-variant hover:bg-surface-container disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
              >
                Sau <ChevronRight className="w-3.5 h-3.5" />
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
