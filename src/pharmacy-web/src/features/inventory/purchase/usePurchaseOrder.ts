import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { addDays, toIsoDateInput } from '../../../lib/formatters';
import { printPurchaseOrder } from './purchaseOrderPrint';
import type {
  DrugDto,
  PurchaseOrderDto,
  PurchaseOrderStatus,
  SuggestedPurchasePriceDto,
  SupplierDto,
  WorkingPurchaseOrderLine,
} from './purchaseOrderTypes';

export function usePurchaseOrder() {
  const qc = useQueryClient();
  const navigate = useNavigate();

  // Bộ lọc danh sách đơn đặt hàng
  const [filterFrom, setFilterFrom] = useState(
    toIsoDateInput(addDays(new Date(), -90))
  );
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterSupplierId, setFilterSupplierId] = useState<string>('');
  const [filterStatus, setFilterStatus] = useState<string>('');
  const [filterKeyword, setFilterKeyword] = useState('');
  const [detailModalOpen, setDetailModalOpen] = useState(false);

  // State chi tiết đơn đặt hàng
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

  // State dòng thuốc đang thêm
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

  const removeLine = (idx: number) => {
    setLines((prev) => prev.filter((_, i) => i !== idx));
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
      }
      const res = await apiPost<{ id: number }>('/api/purchase-orders', payload);
      return res.id;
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

  // Chuyển sang màn hình Nhập kho và truyền sẵn các dòng còn lại của PO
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
    printPurchaseOrder({
      orderCode,
      documentDate,
      expectedDeliveryDate,
      supplierId,
      supplierName: supplierMap.get(supplierId) || `NCC #${supplierId}`,
      currentStatus,
      notes,
      lines,
      drugMap,
      totalEstimatedAmount,
    });
  };

  return {
    filterFrom,
    setFilterFrom,
    filterTo,
    setFilterTo,
    filterSupplierId,
    setFilterSupplierId,
    filterStatus,
    setFilterStatus,
    filterKeyword,
    setFilterKeyword,
    detailModalOpen,
    setDetailModalOpen,
    selectedId,
    currentStatus,
    orderCode,
    setOrderCode,
    documentDate,
    setDocumentDate,
    expectedDeliveryDate,
    setExpectedDeliveryDate,
    supplierId,
    setSupplierId,
    notes,
    setNotes,
    lines,
    error,
    lineDrugId,
    lineQty,
    setLineQty,
    linePrice,
    setLinePrice,
    drugs,
    suppliers,
    drugMap,
    supplierMap,
    filteredOrders,
    isLoading,
    isEditable,
    totalEstimatedAmount,
    selectedPriceHint,
    canCreateImport,
    canCancel,
    saveDraftMutation,
    approveMutation,
    cancelMutation,
    startNew,
    selectOrder,
    handleSelectLineDrug,
    addLine,
    updateLineField,
    removeLine,
    handleCreateImportFromPo,
    handlePrintOrder,
  };
}
