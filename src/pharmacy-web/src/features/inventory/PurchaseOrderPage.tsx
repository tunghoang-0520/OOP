import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ArrowRightCircle,
  CheckCircle,
  Plus,
  Printer,
  Save,
  Search,
  Trash2,
  XCircle,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDate,
  formatNumber,
  formatVnd,
  toIsoDateInput,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { NumberInput } from '../../components/ui/NumberInput';
import { StatusBadge, type BadgeTone } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { cn } from '../../lib/cn';

type PurchaseOrderStatus =
  | 'Draft'
  | 'Approved'
  | 'PartiallyReceived'
  | 'Completed'
  | 'Cancelled';

interface DrugDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
}

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
}

interface PurchaseOrderItemDto {
  id?: number;
  drugId: number;
  drugCode?: string;
  drugName?: string;
  unit?: string;
  orderedQuantity: number;
  receivedQuantity: number;
  remainingQuantity?: number;
  estimatedUnitPrice: number;
  lineTotal?: number;
}

interface PurchaseOrderDto {
  id: number;
  orderCode: string;
  documentDate: string;
  expectedDeliveryDate: string | null;
  supplierId: number;
  supplierName?: string;
  orderStatus: PurchaseOrderStatus;
  notes: string | null;
  totalEstimatedAmount?: number;
  items: PurchaseOrderItemDto[];
}

interface SuggestedPurchasePriceDto {
  drugId: number;
  suggestedPrice: number;
  source: 'LastSupplierImport' | 'LastImport' | 'LatestBatch' | 'None';
}

interface WorkingPurchaseOrderLine {
  drugId: number;
  orderedQuantity: number;
  receivedQuantity: number;
  estimatedUnitPrice: number;
}

const ORDER_STATUS_META: Record<
  PurchaseOrderStatus,
  { label: string; tone: BadgeTone }
> = {
  Draft: { label: 'Nháp', tone: 'mint' },
  Approved: { label: 'Đã duyệt (Đang đặt)', tone: 'primary' },
  PartiallyReceived: { label: 'Nhập một phần', tone: 'warning' },
  Completed: { label: 'Hoàn thành', tone: 'safe' },
  Cancelled: { label: 'Đã hủy', tone: 'danger' },
};

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function getStatusMeta(status: PurchaseOrderStatus) {
  return ORDER_STATUS_META[status] ?? { label: status, tone: 'neutral' as BadgeTone };
}

export function PurchaseOrderPage() {
  const qc = useQueryClient();
  const navigate = useNavigate();

  // Filters
  const [filterFrom, setFilterFrom] = useState(
    toIsoDateInput(addDays(new Date(), -90))
  );
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterSupplierId, setFilterSupplierId] = useState<string>('');
  const [filterStatus, setFilterStatus] = useState<string>('');
  const [filterKeyword, setFilterKeyword] = useState('');
  const [detailModalOpen, setDetailModalOpen] = useState(false);

  // Form / Detail state
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<PurchaseOrderStatus>('Draft');
  const [orderCode, setOrderCode] = useState(`DDH-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [expectedDeliveryDate, setExpectedDeliveryDate] = useState(
    toIsoDateInput(addDays(new Date(), 3))
  );
  const [supplierId, setSupplierId] = useState<number>(0);
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<WorkingPurchaseOrderLine[]>([]);
  const [error, setError] = useState<string | null>(null);

  // Add-line input state
  const [lineDrugId, setLineDrugId] = useState<number>(0);
  const [lineQty, setLineQty] = useState<number>(10);
  const [linePrice, setLinePrice] = useState<number>(0);

  const { data: drugs = [] } = useQuery({
    queryKey: ['catalog-drugs-all'],
    queryFn: () => apiGet<DrugDto[]>('/api/catalog/drugs'),
  });

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers-all'],
    queryFn: () => apiGet<SupplierDto[]>('/api/catalog/suppliers'),
  });

  const { data: suggestedPrices = [] } = useQuery({
    queryKey: ['purchase-orders', 'suggested-prices', supplierId],
    queryFn: () => {
      const qs = supplierId > 0 ? `?supplierId=${supplierId}` : '';
      return apiGet<SuggestedPurchasePriceDto[]>(
        `/api/purchase-orders/suggested-prices${qs}`
      );
    },
  });

  const suggestedPriceMap = useMemo(
    () => new Map(suggestedPrices.map((p) => [p.drugId, p])),
    [suggestedPrices]
  );

  const selectedPriceHint = useMemo(() => {
    if (!lineDrugId) return null;
    const item = suggestedPriceMap.get(lineDrugId);
    if (!item || item.source === 'None') return 'Chưa có lịch sử nhập (tạm để 0 đ)';
    if (item.source === 'LastSupplierImport') return 'Gợi ý từ lần nhập gần nhất của NCC này';
    if (item.source === 'LastImport') return 'Gợi ý từ lần nhập kho gần nhất';
    return 'Gợi ý từ đơn giá lô hiện có';
  }, [lineDrugId, suggestedPriceMap]);

  const handleSelectLineDrug = (drugId: number) => {
    setLineDrugId(drugId);
    if (drugId > 0) {
      const suggested = suggestedPriceMap.get(drugId);
      setLinePrice(suggested ? suggested.suggestedPrice : 0);
    } else {
      setLinePrice(0);
    }
  };

  const { data: orders = [], isLoading } = useQuery({
    queryKey: [
      'purchase-orders',
      filterFrom,
      filterTo,
      filterSupplierId,
      filterStatus,
    ],
    queryFn: () => {
      const p = new URLSearchParams();
      if (filterFrom) p.set('fromDate', filterFrom);
      if (filterTo) p.set('toDate', filterTo);
      if (filterSupplierId) p.set('supplierId', filterSupplierId);
      if (filterStatus) p.set('status', filterStatus);
      return apiGet<PurchaseOrderDto[]>(`/api/purchase-orders?${p.toString()}`);
    },
  });

  const drugMap = useMemo(
    () => new Map(drugs.map((d) => [d.drugId, d])),
    [drugs]
  );
  const supplierMap = useMemo(
    () => new Map(suppliers.map((s) => [s.id, s.supplierName])),
    [suppliers]
  );

  const filteredOrders = useMemo(() => {
    const q = filterKeyword.trim().toLowerCase();
    if (!q) return orders;
    return orders.filter((o) => {
      const supName = (o.supplierName || supplierMap.get(o.supplierId) || '').toLowerCase();
      return o.orderCode.toLowerCase().includes(q) || supName.includes(q);
    });
  }, [orders, filterKeyword, supplierMap]);

  const isEditable = currentStatus === 'Draft';

  const totalEstimatedAmount = useMemo(
    () =>
      lines.reduce(
        (sum, l) => sum + l.orderedQuantity * l.estimatedUnitPrice,
        0
      ),
    [lines]
  );

  const remainingItems = useMemo(
    () =>
      lines
        .map((l) => ({
          ...l,
          remainingQuantity: Math.max(0, l.orderedQuantity - l.receivedQuantity),
        }))
        .filter((l) => l.remainingQuantity > 0),
    [lines]
  );

  const canCreateImport =
    Boolean(selectedId) &&
    (currentStatus === 'Approved' || currentStatus === 'PartiallyReceived') &&
    remainingItems.length > 0;

  const canCancel =
    Boolean(selectedId) &&
    (currentStatus === 'Draft' || currentStatus === 'Approved');

  const startNew = () => {
    setSelectedId(null);
    setCurrentStatus('Draft');
    setOrderCode(`DDH-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date()));
    setExpectedDeliveryDate(toIsoDateInput(addDays(new Date(), 3)));
    setSupplierId(suppliers[0]?.id || 0);
    setNotes('');
    setLines([]);
    setError(null);
    setDetailModalOpen(true);
  };

  const selectOrder = (po: PurchaseOrderDto) => {
    setSelectedId(po.id);
    setCurrentStatus(po.orderStatus);
    setOrderCode(po.orderCode);
    setDocumentDate(toIsoDateInput(new Date(po.documentDate)));
    setExpectedDeliveryDate(
      po.expectedDeliveryDate
        ? toIsoDateInput(new Date(po.expectedDeliveryDate))
        : ''
    );
    setSupplierId(po.supplierId);
    setNotes(po.notes || '');
    setLines(
      po.items.map((i) => ({
        drugId: i.drugId,
        orderedQuantity: i.orderedQuantity,
        receivedQuantity: i.receivedQuantity ?? 0,
        estimatedUnitPrice: i.estimatedUnitPrice,
      }))
    );
    setError(null);
    setDetailModalOpen(true);
  };

  const addLine = () => {
    setError(null);
    if (!lineDrugId) {
      setError('Vui lòng chọn thuốc cần đặt.');
      return;
    }
    if (lineQty <= 0 || linePrice < 0) {
      setError('Số lượng đặt phải lớn hơn 0 và đơn giá dự kiến không âm.');
      return;
    }
    if (lines.some((l) => l.drugId === lineDrugId)) {
      setError('Thuốc này đã có trong đơn đặt hàng.');
      return;
    }

    setLines((prev) => [
      ...prev,
      {
        drugId: lineDrugId,
        orderedQuantity: lineQty,
        receivedQuantity: 0,
        estimatedUnitPrice: linePrice,
      },
    ]);
    setLineDrugId(0);
  };

  const updateLineField = (
    idx: number,
    field: 'orderedQuantity' | 'estimatedUnitPrice',
    value: number
  ) => {
    setLines((prev) =>
      prev.map((l, i) =>
        i === idx
          ? {
              ...l,
              [field]: field === 'orderedQuantity' ? Math.max(1, value) : Math.max(0, value),
            }
          : l
      )
    );
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!orderCode.trim()) throw new Error('Mã đơn đặt hàng không được để trống.');
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (lines.length === 0)
        throw new Error('Đơn đặt hàng phải có ít nhất 1 dòng thuốc.');

      const payload = {
        orderCode: orderCode.trim(),
        documentDate,
        expectedDeliveryDate: expectedDeliveryDate || null,
        supplierId,
        notes: notes.trim() || null,
        items: lines.map((l) => ({
          drugId: l.drugId,
          orderedQuantity: l.orderedQuantity,
          estimatedUnitPrice: l.estimatedUnitPrice,
        })),
      };

      if (selectedId) {
        await apiPut(`/api/purchase-orders/${selectedId}`, payload);
        return selectedId;
      } else {
        const res = await apiPost<{ id: number }>('/api/purchase-orders', payload);
        return res.id;
      }
    },
    onSuccess: (id) => {
      toast.success('Đã lưu đơn đặt hàng nháp.');
      setSelectedId(id);
      qc.invalidateQueries({ queryKey: ['purchase-orders'] });
    },
    onError: (e) =>
      setError(
        e instanceof ApiError || e instanceof Error
          ? e.message
          : 'Lỗi lưu đơn đặt hàng.'
      ),
  });

  const approveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId)
        throw new Error('Vui lòng lưu nháp đơn đặt hàng trước khi duyệt.');
      await apiPost(`/api/purchase-orders/${selectedId}/approve`);
    },
    onSuccess: () => {
      toast.success('Đã duyệt đơn đặt hàng NCC.');
      setCurrentStatus('Approved');
      qc.invalidateQueries({ queryKey: ['purchase-orders'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs-all'] });
    },
    onError: (e) =>
      setError(
        e instanceof ApiError || e instanceof Error
          ? e.message
          : 'Lỗi duyệt đơn đặt hàng.'
      ),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      const reason =
        window.prompt('Nhập lý do hủy đơn đặt hàng:') || 'Hủy đơn đặt hàng';
      await apiPost(`/api/purchase-orders/${selectedId}/cancel`, { reason });
    },
    onSuccess: () => {
      toast.success('Đã hủy đơn đặt hàng.');
      setCurrentStatus('Cancelled');
      qc.invalidateQueries({ queryKey: ['purchase-orders'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs-all'] });
    },
    onError: (e) =>
      setError(
        e instanceof ApiError || e instanceof Error
          ? e.message
          : 'Không thể hủy đơn đặt hàng.'
      ),
  });

  const handleCreateImportFromPo = () => {
    if (!selectedId || remainingItems.length === 0) return;
    navigate('/imports', {
      state: {
        fromPurchaseOrder: {
          purchaseOrderId: selectedId,
          orderCode,
          supplierId,
          notes,
          items: remainingItems.map((item) => ({
            drugId: item.drugId,
            remainingQuantity: item.remainingQuantity,
            estimatedUnitPrice: item.estimatedUnitPrice,
          })),
        },
      },
    });
  };

  const handlePrintOrder = () => {
    if (lines.length === 0) {
      toast.error('Đơn đặt hàng chưa có dòng thuốc để in.');
      return;
    }

    const win = window.open('', '_blank', 'width=920,height=720');
    if (!win) {
      toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
      return;
    }

    const supplierName = supplierMap.get(supplierId) || `NCC #${supplierId}`;
    const statusLabel = getStatusMeta(currentStatus).label;

    const rowsHtml = lines
      .map((l, idx) => {
        const drug = drugMap.get(l.drugId);
        const drugLabel = drug
          ? `${drug.drugCode} - ${drug.drugName}`
          : `Thuốc #${l.drugId}`;
        const unitLabel = drug?.unit || '—';
        const remaining = Math.max(0, l.orderedQuantity - l.receivedQuantity);
        const lineTotal = l.orderedQuantity * l.estimatedUnitPrice;
        return `
          <tr>
            <td style="text-align:center;">${idx + 1}</td>
            <td>${escapeHtml(drugLabel)}</td>
            <td style="text-align:center;">${escapeHtml(unitLabel)}</td>
            <td style="text-align:right;">${escapeHtml(formatNumber(l.orderedQuantity))}</td>
            <td style="text-align:right;">${escapeHtml(formatNumber(l.receivedQuantity))}</td>
            <td style="text-align:right;">${escapeHtml(formatNumber(remaining))}</td>
            <td style="text-align:right;">${escapeHtml(formatVnd(l.estimatedUnitPrice))}</td>
            <td style="text-align:right;font-weight:600;">${escapeHtml(formatVnd(lineTotal))}</td>
          </tr>`;
      })
      .join('');

    const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Đơn đặt hàng NCC - ${escapeHtml(orderCode)}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 13px; }
    h1 { text-align: center; margin: 0 0 4px; font-size: 20px; letter-spacing: 0.5px; }
    .subtitle { text-align: center; color: #4b5563; margin-bottom: 18px; font-size: 12px; }
    .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 8px 24px; margin-bottom: 16px; padding: 12px; border: 1px solid #d1d5db; border-radius: 6px; }
    .meta div span { color: #4b5563; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 16px; }
    th, td { border: 1px solid #d1d5db; padding: 6px 8px; }
    th { background: #f3f4f6; text-align: left; font-size: 11px; text-transform: uppercase; }
    .summary { width: 320px; margin-left: auto; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; }
    .summary-row { display: flex; justify-content: space-between; padding: 3px 0; font-weight: 700; font-size: 14px; }
    .signatures { display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; margin-top: 36px; }
    .signatures div p { margin-bottom: 56px; font-weight: 600; }
    @media print { body { margin: 12px; } }
  </style>
</head>
<body>
  <h1>ĐƠN ĐẶT HÀNG NHÀ CUNG CẤP</h1>
  <div class="subtitle">Trạng thái: ${escapeHtml(statusLabel)}</div>
  <div class="meta">
    <div><span>Mã đơn đặt:</span> <strong>${escapeHtml(orderCode)}</strong></div>
    <div><span>Ngày lập đơn:</span> <strong>${escapeHtml(formatDate(documentDate))}</strong></div>
    <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(supplierName)}</strong></div>
    <div><span>Ngày giao dự kiến:</span> <strong>${escapeHtml(expectedDeliveryDate ? formatDate(expectedDeliveryDate) : '—')}</strong></div>
    <div style="grid-column: span 2;"><span>Ghi chú:</span> ${escapeHtml(notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:40px;">STT</th>
        <th>Thuốc</th>
        <th style="text-align:center;">ĐVT</th>
        <th style="text-align:right;">SL đặt</th>
        <th style="text-align:right;">Đã nhận</th>
        <th style="text-align:right;">Còn lại</th>
        <th style="text-align:right;">Đơn giá dự kiến</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row"><span>Tổng dự kiến:</span><span>${escapeHtml(formatVnd(totalEstimatedAmount))}</span></div>
  </div>
  <div class="signatures">
    <div><p>Người lập đơn</p><span>(Ký, họ tên)</span></div>
    <div><p>Quản lý kho</p><span>(Ký, họ tên)</span></div>
    <div><p>Xác nhận NCC</p><span>(Ký, họ tên)</span></div>
  </div>
  <script>window.onload = function() { window.print(); };</script>
</body>
</html>`;

    win.document.open();
    win.document.write(html);
    win.document.close();
  };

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
      filterValue: (r) => r.supplierName || supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => (
        <span className="text-xs font-medium">
          {r.supplierName || supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}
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

  const currentStatusMeta = getStatusMeta(currentStatus);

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
            startNew();
            setDetailModalOpen(true);
          }}
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
        >
          <Plus className="w-4 h-4" /> Tạo đơn đặt mới
        </button>
      </div>

      {/* Filters */}
      <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={filterKeyword}
            onChange={(e) => setFilterKeyword(e.target.value)}
            placeholder="Tìm mã đơn, tên NCC..."
            className="h-9 pl-8 pr-3 w-52 rounded-md border border-input-border bg-surface-lowest text-xs"
          />
        </div>
        <DateInputVi
          value={filterFrom}
          onChange={setFilterFrom}
          className="w-36"
        />
        <span className="text-xs text-outline">đến</span>
        <DateInputVi
          value={filterTo}
          onChange={setFilterTo}
          className="w-36"
        />
        <select
          value={filterSupplierId}
          onChange={(e) => setFilterSupplierId(e.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[200px]"
        >
          <option value="">Tất cả nhà cung cấp</option>
          {suppliers.map((s) => (
            <option key={s.id} value={s.id}>
              {s.supplierName}
            </option>
          ))}
        </select>
        <select
          value={filterStatus}
          onChange={(e) => setFilterStatus(e.target.value)}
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
        data={filteredOrders}
        rowKey={(r) => r.id}
        loading={isLoading}
        onRowClick={selectOrder}
        rowClassName={(r) =>
          selectedId === r.id && detailModalOpen ? 'bg-secondary-fixed/25' : ''
        }
        pageSize={12}
        renderFooter={(rows) => {
          const completed = rows.filter((r) => r.orderStatus === 'Completed');
          const total = completed.reduce(
            (sum, r) =>
              sum +
              (r.totalEstimatedAmount ??
                r.items.reduce((s, i) => s + i.orderedQuantity * i.estimatedUnitPrice, 0)),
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

      <Modal
        open={detailModalOpen}
        onClose={() => setDetailModalOpen(false)}
        title={selectedId ? `Chi tiết Đơn đặt hàng ${orderCode}` : 'Soạn Đơn đặt hàng mới'}
        maxWidthClass="max-w-5xl"
      >
        <div className="space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2 border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <h3 className="font-headline text-sm font-bold text-on-surface">
                {selectedId ? `Đơn đặt hàng #${selectedId}` : 'Soạn đơn đặt hàng mới'}
              </h3>
              <StatusBadge
                label={currentStatusMeta.label}
                tone={currentStatusMeta.tone}
              />
            </div>
            <div className="font-mono-data text-base font-bold text-primary">
              Tổng dự kiến: {formatVnd(totalEstimatedAmount)}
            </div>
          </div>

          {/* Toolbar */}
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              disabled={lines.length === 0}
              onClick={handlePrintOrder}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <Printer className="w-3.5 h-3.5 text-primary" />
              <span>In đơn đặt hàng</span>
            </button>

            {canCreateImport && (
              <button
                type="button"
                onClick={handleCreateImportFromPo}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-emerald-600 text-white text-xs font-semibold hover:bg-emerald-700 cursor-pointer"
              >
                <ArrowRightCircle className="w-3.5 h-3.5" />
                <span>Tạo phiếu nhập từ đơn đặt</span>
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          {/* Header Fields */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">
                Mã đơn đặt *
              </label>
              <input
                type="text"
                disabled={!isEditable}
                value={orderCode}
                onChange={(e) => setOrderCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">
                Ngày lập đơn *
              </label>
              <DateInputVi
                disabled={!isEditable}
                value={documentDate}
                onChange={setDocumentDate}
                className="w-full"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">
                Ngày giao dự kiến
              </label>
              <DateInputVi
                disabled={!isEditable}
                value={expectedDeliveryDate}
                onChange={setExpectedDeliveryDate}
                className="w-full"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">
                Nhà cung cấp *
              </label>
              <select
                disabled={!isEditable}
                value={supplierId}
                onChange={(e) => setSupplierId(Number(e.target.value))}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
              >
                <option value={0}>-- Chọn NCC --</option>
                {suppliers.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.supplierName}
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* Add line */}
          {isEditable && (
            <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline space-y-2.5">
              <div className="text-[11px] font-bold uppercase text-primary">
                Thêm dòng thuốc đặt hàng
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
                <select
                  value={lineDrugId}
                  onChange={(e) => handleSelectLineDrug(Number(e.target.value))}
                  className="sm:col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                >
                  <option value={0}>-- Chọn thuốc --</option>
                  {drugs.map((d) => (
                    <option key={d.drugId} value={d.drugId}>
                      {d.drugCode} - {d.drugName} ({d.unit})
                    </option>
                  ))}
                </select>
                <NumberInput
                  min={1}
                  fallbackValue={1}
                  value={lineQty}
                  onValueChange={setLineQty}
                  placeholder="SL đặt"
                  className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <NumberInput
                  min={0}
                  value={linePrice}
                  onValueChange={setLinePrice}
                  placeholder="Đơn giá dự kiến"
                  className="sm:col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <button
                  type="button"
                  onClick={addLine}
                  className="sm:col-span-2 h-8 rounded bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
                >
                  + Thêm
                </button>
              </div>
              {selectedPriceHint && (
                <div className="text-[11px] text-outline">
                  Đơn giá dự kiến: <span className="font-medium text-primary">{selectedPriceHint}</span>
                </div>
              )}
            </div>
          )}

          {/* Line Table */}
          <div className="border border-border-hairline rounded-lg overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[10px]">
                  <th className="py-2 px-3">Thuốc</th>
                  <th className="py-2 px-3 text-right">SL đặt</th>
                  <th className="py-2 px-3 text-right">Đã nhận</th>
                  <th className="py-2 px-3 text-right">Còn lại</th>
                  <th className="py-2 px-3 text-right">Đơn giá dự kiến</th>
                  <th className="py-2 px-3 text-right">Thành tiền</th>
                  {isEditable && <th className="py-2 px-2" />}
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {lines.length === 0 ? (
                  <tr>
                    <td
                      colSpan={isEditable ? 7 : 6}
                      className="py-6 text-center text-outline"
                    >
                      Chưa có dòng thuốc nào trong đơn đặt hàng.
                    </td>
                  </tr>
                ) : (
                  lines.map((l, idx) => {
                    const drug = drugMap.get(l.drugId);
                    const remaining = Math.max(
                      0,
                      l.orderedQuantity - l.receivedQuantity
                    );
                    const lineTotal = l.orderedQuantity * l.estimatedUnitPrice;
                    return (
                      <tr key={`${l.drugId}-${idx}`}>
                        <td className="py-2 px-3 font-medium">
                          {drug
                            ? `${drug.drugCode} - ${drug.drugName}`
                            : `Thuốc #${l.drugId}`}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">
                          {isEditable ? (
                            <NumberInput
                              min={1}
                              fallbackValue={1}
                              value={l.orderedQuantity}
                              onValueChange={(val) =>
                                updateLineField(idx, 'orderedQuantity', Math.max(1, val))
                              }
                              className="w-20 h-7 px-1.5 text-right rounded border border-input-border bg-surface-lowest font-mono-data text-xs"
                            />
                          ) : (
                            formatNumber(l.orderedQuantity)
                          )}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data text-emerald-700">
                          {formatNumber(l.receivedQuantity)}
                        </td>
                        <td
                          className={cn(
                            'py-2 px-3 text-right font-mono-data font-semibold',
                            remaining > 0 ? 'text-amber-700' : 'text-outline'
                          )}
                        >
                          {formatNumber(remaining)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data">
                          {isEditable ? (
                            <NumberInput
                              min={0}
                              value={l.estimatedUnitPrice}
                              onValueChange={(val) =>
                                updateLineField(idx, 'estimatedUnitPrice', Math.max(0, val))
                              }
                              className="w-28 h-7 px-1.5 text-right rounded border border-input-border bg-surface-lowest font-mono-data text-xs"
                            />
                          ) : (
                            formatVnd(l.estimatedUnitPrice)
                          )}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">
                          {formatVnd(lineTotal)}
                        </td>
                        {isEditable && (
                          <td className="py-2 px-2 text-center">
                            <button
                              type="button"
                              onClick={() =>
                                setLines((p) => p.filter((_, i) => i !== idx))
                              }
                              className="p-1 text-error hover:bg-rose-50 rounded cursor-pointer"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </td>
                        )}
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {/* Notes */}
          <div>
            <label className="block text-[11px] font-semibold mb-1">
              Ghi chú đơn đặt hàng
            </label>
            <input
              type="text"
              disabled={!isEditable}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
            />
          </div>

          {/* Action Buttons */}
          <div className="flex flex-wrap gap-2 pt-1">
            {isEditable && (
              <>
                <button
                  type="button"
                  disabled={saveDraftMutation.isPending}
                  onClick={() => saveDraftMutation.mutate()}
                  className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50"
                >
                  <Save className="w-3.5 h-3.5 text-primary" />
                  <span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
                </button>
                {selectedId && (
                  <button
                    type="button"
                    disabled={approveMutation.isPending}
                    onClick={() => approveMutation.mutate()}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
                  >
                    <CheckCircle className="w-3.5 h-3.5" />
                    <span>Duyệt đơn đặt</span>
                  </button>
                )}
              </>
            )}

            {canCancel && (
              <button
                type="button"
                disabled={cancelMutation.isPending}
                onClick={() => cancelMutation.mutate()}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50"
              >
                <XCircle className="w-3.5 h-3.5" />
                <span>Hủy đơn</span>
              </button>
            )}
          </div>
        </div>
      </Modal>
    </div>
  );
}
