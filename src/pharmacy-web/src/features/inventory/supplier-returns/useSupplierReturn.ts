import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../../lib/apiClient';
import { toIsoDateInput } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import { printSupplierReturnReceipt } from './supplierReturnPrint';
import {
  generateReturnCode,
  type BatchManagementResultDto,
  type ReturnLineDraft,
  type SupplierDto,
  type SupplierReturnReceiptDto,
} from './supplierReturnTypes';

export function useSupplierReturn() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [filterKeyword, setFilterKeyword] = useState('');
  const [filterSupplierId, setFilterSupplierId] = useState(0);
  const [filterStatus, setFilterStatus] = useState('');
  const [detailModalOpen, setDetailModalOpen] = useState(false);

  const [selectedReceipt, setSelectedReceipt] = useState<SupplierReturnReceiptDto | null>(null);

  const [returnCode, setReturnCode] = useState(generateReturnCode);
  const [documentDate, setDocumentDate] = useState(() => toIsoDateInput(new Date()));
  const [supplierId, setSupplierId] = useState(0);
  const [reason, setReason] = useState('Hàng lỗi / cận date / sai quy cách');
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<ReturnLineDraft[]>([]);

  const [addBatchId, setAddBatchId] = useState(0);
  const [addQty, setAddQty] = useState(1);
  const [addUnitPrice, setAddUnitPrice] = useState(0);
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
  const batchMap = useMemo(
    () => new Map(inStockBatches.map((b) => [b.row.batchId, b.row])),
    [inStockBatches]
  );

  const selectedSupplier = useMemo(
    () => (supplierId > 0 ? supplierMap.get(supplierId) ?? null : null),
    [supplierId, supplierMap]
  );

  const supplierBatches = useMemo(() => {
    if (!selectedSupplier) return [];
    return inStockBatches.filter(
      (b) =>
        (b.row.supplierCode && b.row.supplierCode === selectedSupplier.supplierCode) ||
        b.row.supplierName === selectedSupplier.supplierName
    );
  }, [inStockBatches, selectedSupplier]);

  const filteredReceipts = useMemo(() => {
    const q = filterKeyword.trim().toLowerCase();
    return receipts.filter((r) => {
      if (filterSupplierId > 0 && r.supplierId !== filterSupplierId) return false;
      if (filterStatus && r.status !== filterStatus) return false;
      if (!q) return true;
      const supName = (
        supplierMap.get(r.supplierId)?.supplierName ||
        r.supplierName ||
        ''
      ).toLowerCase();
      return r.returnCode.toLowerCase().includes(q) || supName.includes(q);
    });
  }, [receipts, filterKeyword, filterSupplierId, filterStatus, supplierMap]);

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
    setDetailModalOpen(true);
  };

  const openReceiptDetail = (r: SupplierReturnReceiptDto) => {
    setSelectedReceipt(r);
    setError(null);
    setDetailModalOpen(true);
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

  const handleSupplierChange = (nextSupplierId: number) => {
    setSupplierId(nextSupplierId);
    setAddBatchId(0);
    setAddUnitPrice(0);
    setLines([]);
    setError(null);
  };

  const handleAddLine = () => {
    setError(null);
    if (!selectedSupplier) {
      setError('Vui lòng chọn nhà cung cấp trước khi chọn lô thuốc xuất trả.');
      return;
    }
    const b = batchMap.get(addBatchId);
    if (!b) {
      setError('Vui lòng chọn lô thuốc cần xuất trả.');
      return;
    }
    const belongsToSupplier =
      (b.supplierCode && b.supplierCode === selectedSupplier.supplierCode) ||
      b.supplierName === selectedSupplier.supplierName;
    if (!belongsToSupplier) {
      setError(`Lô ${b.batchNumber} không thuộc nhà cung cấp ${selectedSupplier.supplierName}.`);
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
      { batchId: b.batchId, quantity: addQty, unitReturnPrice: addUnitPrice },
    ]);
    setAddBatchId(0);
    setAddQty(1);
    setAddUnitPrice(0);
  };

  const invalidateAfterMutation = () => {
    qc.invalidateQueries({ queryKey: ['supplier-returns'] });
    qc.invalidateQueries({ queryKey: ['batches'] });
    qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
    qc.invalidateQueries({ queryKey: ['catalog-suppliers-all'] });
    qc.invalidateQueries({ queryKey: ['dashboard'] });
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
        items: lines.map((l) => ({
          drugBatchId: l.batchId,
          quantity: l.quantity,
          unitReturnPrice: l.unitReturnPrice,
        })),
      });
    },
    onSuccess: (created) => {
      toast.success(`Đã lập phiếu xuất trả ${created.returnCode} và trừ tồn kho / công nợ NCC.`);
      setSelectedReceipt(created);
      setError(null);
      invalidateAfterMutation();
    },
    onError: (err) =>
      setError(
        err instanceof ApiError || err instanceof Error
          ? err.message
          : 'Lỗi lập phiếu xuất trả NCC.'
      ),
  });

  const completeMutation = useMutation({
    mutationFn: (id: number) =>
      apiPost<SupplierReturnReceiptDto>(`/api/supplier-returns/${id}/complete`, {}),
    onSuccess: (updated) => {
      toast.success(
        `Đã hoàn tất phiếu xuất trả ${updated.returnCode} và trừ tồn kho / công nợ NCC.`
      );
      setSelectedReceipt(updated);
      setError(null);
      invalidateAfterMutation();
    },
    onError: (err) =>
      setError(
        err instanceof ApiError || err instanceof Error
          ? err.message
          : 'Không thể hoàn tất phiếu xuất trả.'
      ),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: number) => {
      const cancelReason = window.prompt('Nhập lý do hủy phiếu xuất trả hàng NCC (Admin ≤ 24h):');
      if (!cancelReason || !cancelReason.trim()) {
        return Promise.reject(new Error('CANCELLED_PROMPT'));
      }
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
      invalidateAfterMutation();
    },
    onError: (err) => {
      if (err instanceof Error && err.message === 'CANCELLED_PROMPT') return;
      toast.error(err instanceof ApiError ? err.message : 'Không thể hủy phiếu xuất trả.');
    },
  });

  const handlePrintReceipt = (receipt: SupplierReturnReceiptDto) => {
    printSupplierReturnReceipt(receipt, supplierMap, batchMap);
  };

  return {
    isAdmin,
    filterKeyword,
    setFilterKeyword,
    filterSupplierId,
    setFilterSupplierId,
    filterStatus,
    setFilterStatus,
    detailModalOpen,
    setDetailModalOpen,
    selectedReceipt,
    returnCode,
    setReturnCode,
    documentDate,
    setDocumentDate,
    supplierId,
    reason,
    setReason,
    notes,
    setNotes,
    lines,
    removeLine: (idx: number) => setLines((p) => p.filter((_, i) => i !== idx)),
    addBatchId,
    addQty,
    setAddQty,
    addUnitPrice,
    setAddUnitPrice,
    error,
    suppliers,
    supplierMap,
    batchMap,
    selectedSupplier,
    supplierBatches,
    filteredReceipts,
    loadingReceipts,
    draftTotalAmount,
    createMutation,
    completeMutation,
    cancelMutation,
    startNewReceipt,
    openReceiptDetail,
    handleSelectBatchToAdd,
    handleSupplierChange,
    handleAddLine,
    handlePrintReceipt,
  };
}
