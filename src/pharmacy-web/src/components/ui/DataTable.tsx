import React, { useEffect, useMemo, useRef, useState } from 'react';
import { ChevronLeft, ChevronRight, Filter, Inbox, Search, X } from 'lucide-react';
import { cn } from '../../lib/cn';

export interface DataTableColumn<T> {
  key: string;
  header: string;
  align?: 'left' | 'right' | 'center';
  className?: string;
  headerClassName?: string;
  filterValue?: (row: T) => string | number | null | undefined;
  filterPlaceholder?: string;
  render: (row: T, index: number) => React.ReactNode;
}

interface ColumnFilterState {
  text: string;
  selected: string[];
}

interface DataTableProps<T> {
  columns: DataTableColumn<T>[];
  data: T[];
  rowKey: (row: T, index: number) => string | number;
  rowClassName?: (row: T, index: number) => string;
  onRowClick?: (row: T) => void;
  emptyText?: string;
  emptyDescription?: string;
  pageSize?: number;
  loading?: boolean;
  stickyHeader?: boolean;
  maxHeightClass?: string;
  renderFooter?: (filteredRows: T[]) => React.ReactNode;
}

const SKELETON_WIDTHS = ['w-4/5', 'w-3/5', 'w-full', 'w-2/3', 'w-3/4'];

export function DataTable<T>({
  columns,
  data,
  rowKey,
  rowClassName,
  onRowClick,
  emptyText = 'Không có dữ liệu phù hợp.',
  emptyDescription,
  pageSize = 15,
  loading = false,
  stickyHeader = true,
  maxHeightClass,
  renderFooter,
}: DataTableProps<T>) {
  const [page, setPage] = useState(1);
  const [columnFilters, setColumnFilters] = useState<Record<string, ColumnFilterState>>({});
  const [openFilterKey, setOpenFilterKey] = useState<string | null>(null);
  const [popoverPos, setPopoverPos] = useState<{ top: number; left: number } | null>(null);
  const popoverRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!openFilterKey) return;
    const handlePointerDown = (event: MouseEvent) => {
      const target = event.target as HTMLElement | null;
      if (popoverRef.current?.contains(target)) return;
      if (target?.closest('[data-column-filter-trigger]')) return;
      setOpenFilterKey(null);
    };
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpenFilterKey(null);
    };
    document.addEventListener('mousedown', handlePointerDown);
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.removeEventListener('mousedown', handlePointerDown);
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [openFilterKey]);

  const activeFilterCount = useMemo(
    () =>
      Object.values(columnFilters).filter(
        (f) => f.text.trim().length > 0 || f.selected.length > 0
      ).length,
    [columnFilters]
  );

  const filteredData = useMemo(() => {
    const activeEntries = columns
      .filter((col) => col.filterValue && columnFilters[col.key])
      .map((col) => ({ col, filter: columnFilters[col.key] }))
      .filter(({ filter }) => filter.text.trim().length > 0 || filter.selected.length > 0);

    if (activeEntries.length === 0) return data;

    return data.filter((row) =>
      activeEntries.every(({ col, filter }) => {
        const raw = col.filterValue?.(row);
        const textVal = raw == null ? '' : String(raw).trim();
        const lowerVal = textVal.toLowerCase();
        const query = filter.text.trim().toLowerCase();
        if (query && !lowerVal.includes(query)) return false;
        if (filter.selected.length > 0 && !filter.selected.includes(textVal)) return false;
        return true;
      })
    );
  }, [data, columns, columnFilters]);

  const totalPages = Math.max(1, Math.ceil(filteredData.length / pageSize));
  const safePage = Math.min(page, totalPages);

  const pagedRows = useMemo(() => {
    const start = (safePage - 1) * pageSize;
    return filteredData.slice(start, start + pageSize);
  }, [filteredData, safePage, pageSize]);

  const startIndex = filteredData.length === 0 ? 0 : (safePage - 1) * pageSize + 1;
  const endIndex = Math.min(filteredData.length, safePage * pageSize);

  const openColumn = useMemo(
    () => columns.find((c) => c.key === openFilterKey) ?? null,
    [columns, openFilterKey]
  );

  const openColumnUniqueValues = useMemo(() => {
    if (!openColumn?.filterValue) return [];
    const set = new Set<string>();
    for (const row of data) {
      const raw = openColumn.filterValue(row);
      const val = raw == null ? '' : String(raw).trim();
      if (val) set.add(val);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b, 'vi'));
  }, [data, openColumn]);

  const updateColumnFilter = (key: string, updater: (prev: ColumnFilterState) => ColumnFilterState) => {
    setPage(1);
    setColumnFilters((prev) => {
      const current = prev[key] ?? { text: '', selected: [] };
      const next = updater(current);
      if (!next.text.trim() && next.selected.length === 0) {
        const copy = { ...prev };
        delete copy[key];
        return copy;
      }
      return { ...prev, [key]: next };
    });
  };

  const handleToggleFilter = (colKey: string, event: React.MouseEvent<HTMLButtonElement>) => {
    event.stopPropagation();
    if (openFilterKey === colKey) {
      setOpenFilterKey(null);
      return;
    }
    const rect = event.currentTarget.getBoundingClientRect();
    const popoverWidth = 264;
    const left = Math.max(12, Math.min(rect.left, window.innerWidth - popoverWidth - 12));
    const top = Math.min(rect.bottom + 6, window.innerHeight - 320);
    setPopoverPos({ top, left });
    setOpenFilterKey(colKey);
  };

  return (
    <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden flex flex-col">
      <div className={cn('overflow-x-auto w-full custom-scroll', maxHeightClass && 'overflow-y-auto', maxHeightClass)}>
        <table className="w-full text-left border-collapse">
          <thead className={cn(stickyHeader && 'sticky top-0 z-10')}>
            <tr className="bg-surface-low/95 backdrop-blur-xs text-slate-600 text-[11px] font-bold uppercase tracking-wider border-b border-border-hairline">
              {columns.map((col) => {
                const filterState = columnFilters[col.key];
                const isFiltered = Boolean(
                  filterState && (filterState.text.trim().length > 0 || filterState.selected.length > 0)
                );
                return (
                  <th
                    key={col.key}
                    className={cn(
                      'py-3.5 px-4 whitespace-nowrap',
                      col.align === 'right' && 'text-right',
                      col.align === 'center' && 'text-center',
                      col.headerClassName
                    )}
                  >
                    <span className="inline-flex items-center gap-1.5">
                      <span>{col.header}</span>
                      {col.filterValue && (
                        <button
                          type="button"
                          data-column-filter-trigger="true"
                          onClick={(e) => handleToggleFilter(col.key, e)}
                          title={`Lọc theo ${col.header}`}
                          className={cn(
                            'p-1 rounded-md transition-all cursor-pointer',
                            isFiltered
                              ? 'bg-primary text-white shadow-xs'
                              : openFilterKey === col.key
                                ? 'bg-primary/15 text-primary'
                                : 'text-outline/70 hover:text-primary hover:bg-surface-container'
                          )}
                        >
                          <Filter className="w-3 h-3" />
                        </button>
                      )}
                    </span>
                  </th>
                );
              })}
            </tr>
          </thead>
          <tbody className="divide-y divide-border-hairline/70 text-sm text-on-surface">
            {loading ? (
              Array.from({ length: 6 }).map((_, rowIdx) => (
                <tr key={`skeleton-${rowIdx}`} className="even:bg-surface/40">
                  {columns.map((col, colIdx) => {
                    const widthCls = SKELETON_WIDTHS[(rowIdx + colIdx) % SKELETON_WIDTHS.length];
                    return (
                      <td
                        key={col.key}
                        className={cn(
                          'py-3.5 px-4',
                          col.align === 'right' && 'text-right',
                          col.align === 'center' && 'text-center'
                        )}
                      >
                        <div
                          className={cn(
                            'h-4 rounded-md skeleton-shimmer',
                            widthCls,
                            col.align === 'right' && 'ml-auto',
                            col.align === 'center' && 'mx-auto'
                          )}
                        />
                      </td>
                    );
                  })}
                </tr>
              ))
            ) : pagedRows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="py-12 px-4 text-center">
                  <div className="flex flex-col items-center justify-center gap-2.5 max-w-sm mx-auto">
                    <div className="w-12 h-12 rounded-2xl bg-surface-low border border-border-hairline flex items-center justify-center text-outline/80">
                      <Inbox className="w-6 h-6" />
                    </div>
                    <div className="space-y-1">
                      <p className="text-sm font-semibold text-on-surface">{emptyText}</p>
                      {emptyDescription && (
                        <p className="text-xs text-outline leading-relaxed">{emptyDescription}</p>
                      )}
                    </div>
                    {activeFilterCount > 0 && (
                      <button
                        type="button"
                        onClick={() => {
                          setColumnFilters({});
                          setPage(1);
                        }}
                        className="mt-1 inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-primary/10 text-primary text-xs font-semibold hover:bg-primary/20 transition-colors cursor-pointer"
                      >
                        <X className="w-3.5 h-3.5" />
                        Xóa {activeFilterCount} bộ lọc cột
                      </button>
                    )}
                  </div>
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
                      'even:bg-surface/40 hover:bg-primary/[0.045] transition-colors duration-150',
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
          {renderFooter && filteredData.length > 0 && (
            <tfoot className="bg-surface-low/95 border-t-2 border-border-hairline text-xs">
              {renderFooter(filteredData)}
            </tfoot>
          )}
        </table>
      </div>

      {(filteredData.length > 0 || activeFilterCount > 0) && (
        <div className="px-4 py-3 border-t border-surface-container flex flex-col sm:flex-row items-center justify-between gap-2 bg-surface-lowest">
          <div className="flex flex-wrap items-center gap-2 text-xs text-outline">
            <span>
              Hiển thị <strong className="text-on-surface">{startIndex} - {endIndex}</strong> trên tổng số{' '}
              <strong className="text-on-surface">{filteredData.length.toLocaleString('vi-VN')}</strong> bản ghi
              {activeFilterCount > 0 && data.length !== filteredData.length && (
                <span> (lọc từ {data.length.toLocaleString('vi-VN')})</span>
              )}
            </span>
            {activeFilterCount > 0 && (
              <button
                type="button"
                onClick={() => {
                  setColumnFilters({});
                  setPage(1);
                }}
                className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-primary/10 text-primary font-semibold hover:bg-primary/20 cursor-pointer"
              >
                <X className="w-3 h-3" /> Xóa {activeFilterCount} bộ lọc cột
              </button>
            )}
          </div>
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

      {openColumn && popoverPos && (
        <div
          ref={popoverRef}
          style={{ top: popoverPos.top, left: popoverPos.left }}
          className="fixed z-50 w-[264px] bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical-lg p-3 text-left normal-case tracking-normal animate-fade-slide-in"
        >
          <div className="flex items-center justify-between mb-2">
            <span className="text-xs font-bold text-on-surface truncate">
              Lọc: {openColumn.header}
            </span>
            <button
              type="button"
              onClick={() => setOpenFilterKey(null)}
              className="p-0.5 rounded text-outline hover:text-on-surface hover:bg-surface-container cursor-pointer"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          </div>

          <div className="relative mb-2">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              autoFocus
              value={columnFilters[openColumn.key]?.text ?? ''}
              onChange={(e) =>
                updateColumnFilter(openColumn.key, (prev) => ({
                  ...prev,
                  text: e.target.value,
                }))
              }
              placeholder={openColumn.filterPlaceholder ?? 'Tìm trong cột...'}
              className="w-full h-8 pl-8 pr-7 rounded-lg bg-surface-low border border-border-hairline text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30"
            />
            {(columnFilters[openColumn.key]?.text ?? '').length > 0 && (
              <button
                type="button"
                onClick={() =>
                  updateColumnFilter(openColumn.key, (prev) => ({
                    ...prev,
                    text: '',
                  }))
                }
                className="absolute right-2 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface cursor-pointer"
              >
                <X className="w-3 h-3" />
              </button>
            )}
          </div>

          {openColumnUniqueValues.length > 0 && (
            <div className="max-h-44 overflow-y-auto border border-border-hairline rounded-lg divide-y divide-border-hairline/50 mb-2 bg-surface-low/40">
              {openColumnUniqueValues
                .filter((val) => {
                  const q = (columnFilters[openColumn.key]?.text ?? '').trim().toLowerCase();
                  return !q || val.toLowerCase().includes(q);
                })
                .slice(0, 60)
                .map((val) => {
                  const checked = columnFilters[openColumn.key]?.selected.includes(val) ?? false;
                  return (
                    <label
                      key={val}
                      className="flex items-center gap-2 px-2.5 py-1.5 text-xs text-on-surface hover:bg-surface-container/60 cursor-pointer select-none"
                    >
                      <input
                        type="checkbox"
                        checked={checked}
                        onChange={() =>
                          updateColumnFilter(openColumn.key, (prev) => ({
                            ...prev,
                            selected: prev.selected.includes(val)
                              ? prev.selected.filter((item) => item !== val)
                              : [...prev.selected, val],
                          }))
                        }
                        className="rounded border-border-hairline text-primary focus:ring-primary/30"
                      />
                      <span className="truncate" title={val}>
                        {val}
                      </span>
                    </label>
                  );
                })}
            </div>
          )}

          <div className="flex items-center justify-between gap-2 pt-1">
            <button
              type="button"
              onClick={() =>
                updateColumnFilter(openColumn.key, () => ({ text: '', selected: [] }))
              }
              className="px-2.5 py-1 rounded-lg text-xs font-semibold text-outline hover:text-on-surface hover:bg-surface-container cursor-pointer"
            >
              Xóa lọc
            </button>
            <button
              type="button"
              onClick={() => setOpenFilterKey(null)}
              className="px-3 py-1 rounded-lg text-xs font-bold bg-primary text-white hover:bg-primary-dark cursor-pointer"
            >
              Áp dụng
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
