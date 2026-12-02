import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Ban, Plus, Printer, RotateCcw, Send, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import {
  formatDate,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateDocumentStatus,
  type BatchStatus,
  type DocumentStatus,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  phone?: string | null;
  address?: string | null;
  currentDebt: number;
  isActive: boolean;
}

interface BatchManagementItemDto {
  row: {
    batchId: number;
    drugId: number;
    drugCode: string;
    drugName: string;
    unit: string;
    supplierCode: string;
    supplierName: string;
    batchNumber: string;
    expiryDate: string;
    quantityOnHand: number;
    historicalCostPrice: number;
    status: BatchStatus;
  };
}

interface BatchManagementResultDto {
  items: BatchManagementItemDto[];
}

interface SupplierReturnItemDto {
  id?: number;
  batchId: number;
  batchNumber?: string;
  drugCode?: string;
  drugName?: string;
  unit?: string;
  quantity: number;
  unitReturnPrice: number;
  lineTotal?: number;
}

interface SupplierReturnReceiptDto {
  id: number;
  returnCode: string;
  documentDate: string;
  supplierId: number;
  supplierName?: string | null;
  totalReturnAmount: number;
  reason: string;
  notes: string | null;
  status: DocumentStatus;
  items: SupplierReturnItemDto[];
}

interface ReturnLineDraft {
  batchId: number;
  quantity: number;
  unitReturnPrice: number;
}

function generateReturnCode(): string {
  return `THNCC-${Date.now().toString().slice(-6)}`;
}

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

export function SupplierReturnPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  // Filters for Master list
  const [filterSupplierId, setFilterSupplierId] = useState<number>(0);
  const [filterStatus, setFilterStatus] = useState<string>('');

  // Selected receipt (null = create new mode)
  const [selectedReceipt, setSelectedReceipt] = useState<SupplierReturnReceiptDto | null>(null);

  // Create form state
  const [returnCode, setReturnCode] = useState<string>(generateReturnCode);
  const [documentDate, setDocumentDate] = useState<string>(toIsoDateInput(new Date()));
  const [supplierId, setSupplierId] = useState<number>(0);
  const [reason, setReason] = useState<string>('Hàng lỗi / cận date / sai quy cách');
  const [notes, setNotes] = useState<string>('');
  const [lines, setLines] = useState<ReturnLineDraft[]>([]);

  // Line item adder state
  const [addBatchId, setAddBatchId] = useState<number>(0);
  const [addQty, setAddQty] = useState<number>(1);
  const [addUnitPrice, setAddUnitPrice] = useState<number>(0);
  const [error, setError] = useState<string | null>(null);

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers', '', false],
    queryFn: () => apiGet<SupplierDto[]>('/api/catalog/suppliers'),
  });

  const { data: batchResult } = useQuery({
    queryKey: ['batches', 'supplier-return-in-stock'],
    queryFn: () => apiGet<BatchManagementResultDto>('/api/batches?onlyInStock=true'),
  });

  const { data: receipts = [], isLoading: loadingReceipts } = useQuery({
    queryKey: ['supplier-returns'],
    queryFn: () => apiGet<SupplierReturnReceiptDto[]>('/api/supplier-returns'),
  });

  const inStockBatches = useMemo(
    () => (batchResult?.items ?? []).filter((b) => b.row.quantityOnHand > 0),
    [batchResult]
  );

  const supplierMap = useMemo(() => new Map(suppliers.map((s) => [s.id, s])), [suppliers]);
  const batchMap = useMemo(() => new Map(inStockBatches.map((b) => [b.row.batchId, b.row])), [inStockBatches]);

  const filteredReceipts = useMemo(() => {
    return receipts.filter((r) => {
      if (filterSupplierId > 0 && r.supplierId !== filterSupplierId) return false;
      if (filterStatus && r.status !== filterStatus) return false;
      return true;
    });
  }, [receipts, filterSupplierId, filterStatus]);

  const draftTotalAmount = useMemo(
    () => lines.reduce((sum, l) => sum + l.quantity * l.unitReturnPrice, 0),
    [lines]
  );

  const startNewReceipt = () => {
    setSelectedReceipt(null);
    setReturnCode(generateReturnCode());
    setDocumentDate(toIsoDateInput(new Date()));
    setSupplierId(0);
    setReason('Hàng lỗi / cận date / sai quy cách');
    setNotes('');
    setLines([]);
    setAddBatchId(0);
    setAddQty(1);
    setAddUnitPrice(0);
    setError(null);
  };

  const handleSelectBatchToAdd = (batchId: number) => {
    setAddBatchId(batchId);
    const b = batchMap.get(batchId);
    if (b) {
      setAddUnitPrice(b.historicalCostPrice);
      setAddQty(1);
    } else {
      setAddUnitPrice(0);
    }
  };

  const handleAddLine = () => {
    setError(null);
    const b = batchMap.get(addBatchId);
    if (!b) {
      setError('Vui lòng chọn lô thuốc cần xuất trả.');
      return;
    }
    if (lines.some((l) => l.batchId === b.batchId)) {
      setError(`Lô ${b.batchNumber} (${b.drugName}) đã có trong danh sách trả.`);
      return;
    }
    if (!Number.isFinite(addQty) || addQty <= 0) {
      setError('Số lượng xuất trả phải lớn hơn 0.');
      return;
    }
    if (addQty > b.quantityOnHand) {
      setError(`Số lượng trả (${addQty}) vượt quá tồn kho hiện tại của lô (${b.quantityOnHand}).`);
      return;
    }
    if (!Number.isFinite(addUnitPrice) || addUnitPrice < 0) {
      setError('Đơn giá trả không hợp lệ.');
      return;
    }

    setLines((prev) => [
      ...prev,
      {
        batchId: b.batchId,
        quantity: addQty,
        unitReturnPrice: addUnitPrice,
      },
    ]);
    setAddBatchId(0);
    setAddQty(1);
    setAddUnitPrice(0);
  };

  const createMutation = useMutation({
    mutationFn: async () => {
      if (!returnCode.trim()) throw new Error('Mã phiếu trả hàng không được để trống.');
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (!reason.trim()) throw new Error('Lý do xuất trả không được để trống.');
      if (lines.length === 0) throw new Error('Phiếu xuất trả phải có ít nhất 1 lô thuốc.');

      return apiPost<SupplierReturnReceiptDto>('/api/supplier-returns', {
        returnCode: returnCode.trim(),
        documentDate,
        supplierId,
        reason: reason.trim(),
        notes: notes.trim() || null,
        items: lines,
      });
    },
    onSuccess: (created) => {
      toast.success(`Đã lập phiếu xuất trả ${created.returnCode} và trừ tồn kho / công nợ NCC.`);
      setSelectedReceipt(created);
      setError(null);
      qc.invalidateQueries({ queryKey: ['supplier-returns'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err) => setError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lập phiếu xuất trả NCC.'),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => {
      const cancelReason = window.prompt('Nhập lý do hủy phiếu xuất trả hàng NCC (Admin ≤ 24h):');
      if (!cancelReason || !cancelReason.trim()) return Promise.reject(new Error('CANCELLED_PROMPT'));
      return apiPost<SupplierReturnReceiptDto>(`/api/supplier-returns/${id}/cancel`, {
        reason: cancelReason.trim(),
      });
    },
    onSuccess: (updated) => {
      toast.success('Đã hủy phiếu xuất trả và hoàn lại tồn kho / công nợ NCC.');
      if (updated && selectedReceipt && updated.id === selectedReceipt.id) {
        setSelectedReceipt(updated);
      } else if (selectedReceipt) {
        setSelectedReceipt({ ...selectedReceipt, status: 'Cancelled' });
      }
      qc.invalidateQueries({ queryKey: ['supplier-returns'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (err) => {
      if (err instanceof Error && err.message === 'CANCELLED_PROMPT') return;
      toast.error(err instanceof ApiError ? err.message : 'Không thể hủy phiếu xuất trả.');
    },
  });

  const handlePrintReceipt = (receipt: SupplierReturnReceiptDto) => {
    const win = window.open('', '_blank', 'width=920,height=720');
    if (!win) {
      toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
      return;
    }

    const sup = supplierMap.get(receipt.supplierId);
    const supplierLabel = sup
      ? `${sup.supplierCode} - ${sup.supplierName}`
      : receipt.supplierName || `NCC #${receipt.supplierId}`;

    const rowsHtml = receipt.items
      .map((item, idx) => {
        const b = batchMap.get(item.batchId);
        const drugLabel =
          item.drugCode && item.drugName
            ? `${item.drugCode} - ${item.drugName}`
            : b
              ? `${b.drugCode} - ${b.drugName}`
              : `Lô #${item.batchId}`;
        const batchNumber = item.batchNumber || b?.batchNumber || `#${item.batchId}`;
        const lineTotal = item.lineTotal ?? item.quantity * item.unitReturnPrice;

        return `
          <tr>
            <td style="text-align:center;">${idx + 1}</td>
            <td>${escapeHtml(drugLabel)}</td>
            <td style="font-family:monospace;">${escapeHtml(batchNumber)}</td>
            <td style="text-align:right;">${escapeHtml(formatNumber(item.quantity))}</td>
            <td style="text-align:right;">${escapeHtml(formatVnd(item.unitReturnPrice))}</td>
            <td style="text-align:right;font-weight:600;">${escapeHtml(formatVnd(lineTotal))}</td>
          </tr>`;
      })
      .join('');

    const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Phiếu xuất trả NCC - ${escapeHtml(receipt.returnCode)}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 13px; }
    h1 { text-align: center; margin: 0 0 4px; font-size: 20px; letter-spacing: 0.5px; }
    .subtitle { text-align: center; color: #4b5563; margin-bottom: 18px; font-size: 12px; }
    .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 8px 24px; margin-bottom: 16px; padding: 12px; border: 1px solid #d1d5db; border-radius: 6px; }
    .meta div span { color: #4b5563; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 16px; }
    th, td { border: 1px solid #d1d5db; padding: 6px 8px; }
    th { background: #f3f4f6; text-align: left; font-size: 11px; text-transform: uppercase; }
    .summary { width: 340px; margin-left: auto; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; }
    .summary-row { display: flex; justify-content: space-between; padding: 3px 0; }
    .summary-total { border-top: 1px solid #9ca3af; margin-top: 6px; padding-top: 6px; font-weight: 700; font-size: 14px; }
    .signatures { display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; margin-top: 36px; }
    .signatures div p { margin-bottom: 56px; font-weight: 600; }
    @media print { body { margin: 12px; } }
  </style>
</head>
<body>
  <h1>PHIẾU XUẤT TRẢ HÀNG NHÀ CUNG CẤP</h1>
  <div class="subtitle">Trạng thái: ${escapeHtml(translateDocumentStatus(receipt.status))}</div>
  <div class="meta">
    <div><span>Mã phiếu trả:</span> <strong>${escapeHtml(receipt.returnCode)}</strong></div>
    <div><span>Ngày chứng từ:</span> <strong>${escapeHtml(formatDate(receipt.documentDate))}</strong></div>
    <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(supplierLabel)}</strong></div>
    <div><span>SĐT / Địa chỉ NCC:</span> ${escapeHtml([sup?.phone, sup?.address].filter(Boolean).join(' - ') || '—')}</div>
    <div><span>Lý do xuất trả:</span> <strong>${escapeHtml(receipt.reason)}</strong></div>
    <div><span>Ghi chú:</span> ${escapeHtml(receipt.notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:40px;">STT</th>
        <th>Thuốc</th>
        <th>Số lô</th>
        <th style="text-align:right;">SL trả</th>
        <th style="text-align:right;">Đơn giá trả</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row summary-total">
      <span>Tổng tiền xuất trả:</span>
      <span>${escapeHtml(formatVnd(receipt.totalReturnAmount))}</span>
    </div>
  </div>
  <div class="signatures">
    <div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div>
    <div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div>
    <div><p>Đại diện Nhà cung cấp</p><span>(Ký, họ tên)</span></div>
  </div>
</body>
</html>`;

    win.document.open();
    win.document.write(html);
    win.document.close();
    win.focus();
    setTimeout(() => win.print(), 250);
  };

  const columns: DataTableColumn<SupplierReturnReceiptDto>[] = [
    {
      key: 'returnCode',
      header: 'Mã Phiếu Trả',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.returnCode}</span>,
    },
    {
      key: 'documentDate',
      header: 'Ngày lập',
      render: (r) => <span className="font-mono-data text-xs">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'supplierId',
      header: 'Nhà cung cấp',
      render: (r) => {
        const sup = supplierMap.get(r.supplierId);
        return <span className="font-medium text-xs">{sup?.supplierName || r.supplierName || `NCC #${r.supplierId}`}</span>;
      },
    },
    {
      key: 'totalReturnAmount',
      header: 'Tổng tiền trả',
      align: 'right',
      render: (r) => <span className="font-mono-data font-bold text-on-surface">{formatVnd(r.totalReturnAmount)}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => (
        <StatusBadge
          label={translateDocumentStatus(r.status)}
          tone={r.status === 'Completed' ? 'safe' : r.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
  ];

  const isViewMode = selectedReceipt !== null;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Xuất trả hàng Nhà cung cấp</h2>
        </div>
        <button
          type="button"
          onClick={startNewReceipt}
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
        >
          <Plus className="w-4 h-4" />
          <span>Lập phiếu trả mới</span>
        </button>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        {/* Left: Master list + Filters */}
        <div className="lg:col-span-6 space-y-3">
          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-3 grid grid-cols-1 sm:grid-cols-2 gap-2.5">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Lọc theo Nhà cung cấp</label>
              <select
                value={filterSupplierId}
                onChange={(e) => setFilterSupplierId(Number(e.target.value))}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
              >
                <option value={0}>-- Tất cả nhà cung cấp --</option>
                {suppliers.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.supplierName}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Trạng thái</label>
              <select
                value={filterStatus}
                onChange={(e) => setFilterStatus(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
              >
                <option value="">-- Tất cả trạng thái --</option>
                <option value="Completed">Hoàn tất</option>
                <option value="Cancelled">Đã hủy</option>
                <option value="Draft">Nháp</option>
              </select>
            </div>
          </div>

          <DataTable
            columns={columns}
            data={filteredReceipts}
            rowKey={(r) => r.id}
            loading={loadingReceipts}
            onRowClick={(r) => {
              setSelectedReceipt(r);
              setError(null);
            }}
            rowClassName={(r) =>
              cn(
                'cursor-pointer',
                selectedReceipt?.id === r.id ? 'bg-primary-fixed/40' : ''
              )
            }
            emptyText="Chưa có phiếu xuất trả nhà cung cấp nào."
          />
        </div>

        {/* Right: Detail / Create Form */}
        <div className="lg:col-span-6 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <RotateCcw className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold text-on-surface">
                {isViewMode ? `Chi tiết phiếu: ${selectedReceipt.returnCode}` : 'Lập phiếu xuất trả NCC'}
              </h3>
            </div>
            {isViewMode && (
              <StatusBadge
                label={translateDocumentStatus(selectedReceipt.status)}
                tone={
                  selectedReceipt.status === 'Completed'
                    ? 'safe'
                    : selectedReceipt.status === 'Cancelled'
                      ? 'danger'
                      : 'mint'
                }
              />
            )}
          </div>

          <FormErrorBanner message={error} />

          {isViewMode ? (
            <div className="space-y-4">
              <div className="grid grid-cols-2 gap-3 text-xs bg-surface-low p-3.5 rounded-lg border border-border-hairline">
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Mã phiếu trả</span>
                  <span className="font-mono-data font-bold text-primary">{selectedReceipt.returnCode}</span>
                </div>
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Ngày chứng từ</span>
                  <span className="font-mono-data font-semibold">{formatDate(selectedReceipt.documentDate)}</span>
                </div>
                <div className="col-span-2">
                  <span className="text-on-surface-variant block text-[11px]">Nhà cung cấp</span>
                  <span className="font-semibold">
                    {supplierMap.get(selectedReceipt.supplierId)?.supplierName ||
                      selectedReceipt.supplierName ||
                      `NCC #${selectedReceipt.supplierId}`}
                  </span>
                </div>
                <div className="col-span-2">
                  <span className="text-on-surface-variant block text-[11px]">Lý do xuất trả</span>
                  <span>{selectedReceipt.reason}</span>
                </div>
                {selectedReceipt.notes && (
                  <div className="col-span-2">
                    <span className="text-on-surface-variant block text-[11px]">Ghi chú</span>
                    <span>{selectedReceipt.notes}</span>
                  </div>
                )}
              </div>

              <div className="border border-border-hairline rounded-lg overflow-hidden">
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-surface-low text-outline uppercase text-[10px]">
                      <th className="py-2 px-3">Lô thuốc</th>
                      <th className="py-2 px-3 text-right">SL Trả</th>
                      <th className="py-2 px-3 text-right">Đơn giá trả</th>
                      <th className="py-2 px-3 text-right">Thành tiền</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {selectedReceipt.items.map((item, idx) => {
                      const b = batchMap.get(item.batchId);
                      const batchNo = item.batchNumber || b?.batchNumber || `#${item.batchId}`;
                      const drugName = item.drugName || b?.drugName || '';
                      const lineTotal = item.lineTotal ?? item.quantity * item.unitReturnPrice;
                      return (
                        <tr key={`${item.batchId}-${idx}`}>
                          <td className="py-2 px-3">
                            <span className="font-mono-data font-bold text-primary mr-1.5">{batchNo}</span>
                            <span>{drugName}</span>
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold">
                            {formatNumber(item.quantity)}
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data">
                            {formatVnd(item.unitReturnPrice)}
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold text-on-surface">
                            {formatVnd(lineTotal)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              <div className="flex items-center justify-between p-3 rounded-lg bg-surface-low border border-border-hairline">
                <span className="text-xs font-semibold text-on-surface-variant">Tổng tiền xuất trả:</span>
                <span className="font-mono-data text-base font-bold text-primary">
                  {formatVnd(selectedReceipt.totalReturnAmount)}
                </span>
              </div>

              {selectedReceipt.status === 'Completed' && (
                <div className="flex flex-wrap gap-2 pt-1">
                  <button
                    type="button"
                    onClick={() => handlePrintReceipt(selectedReceipt)}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer"
                  >
                    <Printer className="w-3.5 h-3.5 text-primary" />
                    <span>In phiếu trả NCC</span>
                  </button>
                  {isAdmin && (
                    <button
                      type="button"
                      disabled={cancelMutation.isPending}
                      onClick={() => cancelMutation.mutate(selectedReceipt.id)}
                      className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50"
                    >
                      <Ban className="w-3.5 h-3.5" />
                      <span>Hủy phiếu (Admin, 24h)</span>
                    </button>
                  )}
                </div>
              )}
            </div>
          ) : (
            <div className="space-y-3.5">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu trả *</label>
                  <input
                    type="text"
                    value={returnCode}
                    onChange={(e) => setReturnCode(e.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày chứng từ</label>
                  <input
                    type="date"
                    value={documentDate}
                    onChange={(e) => setDocumentDate(e.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhà cung cấp *</label>
                <select
                  value={supplierId}
                  onChange={(e) => setSupplierId(Number(e.target.value))}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
                >
                  <option value={0}>-- Chọn nhà cung cấp --</option>
                  {suppliers.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.supplierName} (Nợ: {formatVnd(s.currentDebt)})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Lý do xuất trả *</label>
                <input
                  type="text"
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ghi chú</label>
                <input
                  type="text"
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder="Ghi chú thêm (tùy chọn)..."
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              {/* Add batch line */}
              <div className="p-3 rounded-lg bg-surface-low border border-border-hairline space-y-2">
                <div className="text-[11px] font-semibold text-on-surface-variant">Thêm lô thuốc xuất trả (Tồn &gt; 0)</div>
                <select
                  value={addBatchId}
                  onChange={(e) => handleSelectBatchToAdd(Number(e.target.value))}
                  className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                >
                  <option value={0}>-- Chọn lô thuốc --</option>
                  {inStockBatches.map((b) => (
                    <option key={b.row.batchId} value={b.row.batchId}>
                      {b.row.batchNumber} — {b.row.drugName} (Tồn: {b.row.quantityOnHand} | HSD: {formatDate(b.row.expiryDate)})
                    </option>
                  ))}
                </select>
                <div className="grid grid-cols-12 gap-2 items-end">
                  <div className="col-span-4">
                    <label className="block text-[10px] font-semibold text-on-surface-variant mb-0.5">Số lượng trả</label>
                    <input
                      type="number"
                      min={1}
                      value={addQty}
                      onChange={(e) => setAddQty(Math.max(1, Number(e.target.value)))}
                      className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                    />
                  </div>
                  <div className="col-span-5">
                    <label className="block text-[10px] font-semibold text-on-surface-variant mb-0.5">Đơn giá trả (đ)</label>
                    <input
                      type="number"
                      min={0}
                      value={addUnitPrice}
                      onChange={(e) => setAddUnitPrice(Math.max(0, Number(e.target.value)))}
                      className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                    />
                  </div>
                  <button
                    type="button"
                    onClick={handleAddLine}
                    className="col-span-3 h-8 rounded bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
                  >
                    + Thêm lô
                  </button>
                </div>
              </div>

              {/* Lines table */}
              <div className="border border-border-hairline rounded-lg overflow-hidden">
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-surface-low text-outline uppercase text-[10px]">
                      <th className="py-2 px-3">Lô thuốc</th>
                      <th className="py-2 px-3 text-right">SL</th>
                      <th className="py-2 px-3 text-right">Đơn giá</th>
                      <th className="py-2 px-3 text-right">Thành tiền</th>
                      <th className="py-2 px-2" />
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {lines.length === 0 ? (
                      <tr>
                        <td colSpan={5} className="py-5 text-center text-outline">
                          Chưa có lô thuốc nào được chọn.
                        </td>
                      </tr>
                    ) : (
                      lines.map((l, idx) => {
                        const b = batchMap.get(l.batchId);
                        return (
                          <tr key={`${l.batchId}-${idx}`}>
                            <td className="py-2 px-3">
                              <span className="font-mono-data font-bold text-primary mr-1.5">
                                {b?.batchNumber || `#${l.batchId}`}
                              </span>
                              <span>{b?.drugName}</span>
                            </td>
                            <td className="py-2 px-3 text-right font-mono-data font-bold">
                              {formatNumber(l.quantity)}
                            </td>
                            <td className="py-2 px-3 text-right font-mono-data">
                              {formatVnd(l.unitReturnPrice)}
                            </td>
                            <td className="py-2 px-3 text-right font-mono-data font-bold text-on-surface">
                              {formatVnd(l.quantity * l.unitReturnPrice)}
                            </td>
                            <td className="py-2 px-2 text-center">
                              <button
                                type="button"
                                onClick={() => setLines((p) => p.filter((_, i) => i !== idx))}
                                className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                              >
                                <Trash2 className="w-3.5 h-3.5" />
                              </button>
                            </td>
                          </tr>
                        );
                      })
                    )}
                  </tbody>
                </table>
              </div>

              <div className="flex items-center justify-between p-3 rounded-lg bg-surface-low border border-border-hairline">
                <span className="text-xs font-semibold text-on-surface-variant">Tổng giá trị xuất trả:</span>
                <span className="font-mono-data text-base font-bold text-primary">{formatVnd(draftTotalAmount)}</span>
              </div>

              <button
                type="button"
                disabled={createMutation.isPending}
                onClick={() => createMutation.mutate()}
                className="w-full h-10 rounded-lg bg-primary hover:bg-primary-container text-white text-xs font-semibold inline-flex items-center justify-center gap-2 cursor-pointer disabled:opacity-50"
              >
                <Send className="w-4 h-4" />
                <span>{createMutation.isPending ? 'Đang xử lý...' : 'Xác nhận Xuất trả NCC'}</span>
              </button>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
