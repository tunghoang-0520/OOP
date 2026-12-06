import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { formatDate, toIsoDateInput, type DocumentStatus } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import {
  generateAdjustmentCode,
  getDisposalTypeMeta,
  normalizeDisposalType,
  type DisposableBatchDto,
  type DisposalLineItem,
  type DisposalReceiptDto,
  type DisposalType,
  type StockCountEvaluationDto,
  type StockCountRow,
} from './disposalTypes';
import { printDisposalReceipt, printStockCountReport } from './disposalPrint';

export function useStockDisposal() {
  const { user, hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<'count' | 'disposal'>('count');
  const [countRefDate, setCountRefDate] = useState(toIsoDateInput(new Date()));
  const [countRows, setCountRows] = useState<StockCountRow[]>([]);
  const [evalResult, setEvalResult] = useState<StockCountEvaluationDto | null>(null);
  const [showAdjustModal, setShowAdjustModal] = useState(false);
  const [adjCode, setAdjCode] = useState(generateAdjustmentCode());
  const [adjDate, setAdjDate] = useState(toIsoDateInput(new Date()));
  const [adjReason, setAdjReason] = useState('Điều chỉnh tồn kho theo kết quả kiểm kê thực tế');
  const [adjNotes, setAdjNotes] = useState('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [disposalCode, setDisposalCode] = useState(`PXH-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [disposalType, setDisposalType] = useState<DisposalType>('ExpiredOrDamaged');
  const [reason, setReason] = useState('Thuốc hết hạn / hư hỏng theo kiểm kê');
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<DisposalLineItem[]>([]);
  const [addBatchId, setAddBatchId] = useState(0);
  const [addQty, setAddQty] = useState(1);
  const [error, setError] = useState<string | null>(null);

  const [countSearch, setCountSearch] = useState('');
  const [countFilter, setCountFilter] = useState<'all' | 'variance' | 'expired'>('all');
  const [batchSearch, setBatchSearch] = useState('');
  const [batchDropdownOpen, setBatchDropdownOpen] = useState(false);
  const [disposalModalOpen, setDisposalModalOpen] = useState(false);
  const [disposalSearch, setDisposalSearch] = useState('');

  const { data: batches = [] } = useQuery({
    queryKey: ['disposable-batches'],
    queryFn: () => apiGet<DisposableBatchDto[]>('/api/disposals/disposable-batches'),
  });

  const { data: disposals = [], isLoading: loadingDisposals } = useQuery({
    queryKey: ['disposals'],
    queryFn: () => apiGet<DisposalReceiptDto[]>('/api/disposals'),
  });

  useEffect(() => {
    if (batches.length > 0 && countRows.length === 0) {
      setCountRows(
        batches.map((b) => ({
          batchId: b.batchId, drugCode: b.drugCode, drugName: b.drugName, batchNumber: b.batchNumber,
          expiryDate: b.expiryDate, bookQuantity: b.quantityOnHand, actualQuantity: b.quantityOnHand,
          historicalCostPrice: b.historicalCostPrice, note: '',
        }))
      );
    }
  }, [batches, countRows.length]);

  const batchMap = useMemo(() => new Map(batches.map((b) => [b.batchId, b])), [batches]);
  const varianceRows = useMemo(() => countRows.filter((r) => r.actualQuantity !== r.bookQuantity), [countRows]);

  const filteredCountRows = useMemo(() => {
    const q = countSearch.trim().toLowerCase();
    const refTime = new Date(countRefDate).setHours(23, 59, 59, 999);
    return countRows.filter((r) => {
      if (countFilter === 'variance' && r.actualQuantity === r.bookQuantity) return false;
      if (countFilter === 'expired' && new Date(r.expiryDate).getTime() > refTime) return false;
      if (!q) return true;
      return r.batchNumber.toLowerCase().includes(q) || r.drugName.toLowerCase().includes(q);
    });
  }, [countRows, countSearch, countFilter, countRefDate]);

  const expiredSuggestedBatches = useMemo(() => {
    const todayEnd = new Date().setHours(23, 59, 59, 999);
    const usedIds = new Set(lines.map((l) => l.batchId));
    return batches.filter((b) => b.quantityOnHand > 0 && new Date(b.expiryDate).getTime() <= todayEnd && !usedIds.has(b.batchId));
  }, [batches, lines]);

  const filteredDisposalBatches = useMemo(() => {
    const q = batchSearch.trim().toLowerCase();
    const usedIds = new Set(lines.map((l) => l.batchId));
    return batches
      .filter((b) => !usedIds.has(b.batchId))
      .filter((b) => !q || b.batchNumber.toLowerCase().includes(q) || b.drugName.toLowerCase().includes(q))
      .slice(0, 30);
  }, [batches, batchSearch, lines]);

  const totalLoss = useMemo(() => lines.reduce((sum, l) => sum + l.disposedQuantity * l.historicalCostPrice, 0), [lines]);

  const filteredDisposals = useMemo(() => {
    const q = disposalSearch.trim().toLowerCase();
    if (!q) return disposals;
    return disposals.filter(
      (r) => r.disposalReceiptCode.toLowerCase().includes(q) || r.disposalReason.toLowerCase().includes(q) || getDisposalTypeMeta(r.disposalType).label.toLowerCase().includes(q)
    );
  }, [disposals, disposalSearch]);

  const evaluateMutation = useMutation({
    mutationFn: () =>
      apiPost<StockCountEvaluationDto>('/api/disposals/stock-count/evaluate', {
        referenceDate: countRefDate,
        lines: countRows.map((r) => ({ batchId: r.batchId, actualQuantity: r.actualQuantity, note: r.note || null })),
      }),
    onSuccess: (res) => {
      setEvalResult(res);
      toast.success(`Đã đối chiếu ${res.totalCountedBatches} lô: ${res.totalCountedBatches - res.matchedBatchCount} lô lệch / hết hạn.`);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Lỗi đối chiếu kiểm kê.'),
  });

  const adjustStockMutation = useMutation({
    mutationFn: async () => {
      if (!adjCode.trim()) throw new Error('Mã phiếu điều chỉnh không được để trống.');
      if (!adjReason.trim()) throw new Error('Lý do cân bằng kho không được để trống.');
      if (varianceRows.length === 0) throw new Error('Không có lô nào có chênh lệch để cân bằng.');
      return apiPost('/api/disposals/stock-adjustments', {
        adjustmentCode: adjCode.trim(), documentDate: adjDate, reason: adjReason.trim(),
        notes: adjNotes.trim() || null,
        items: varianceRows.map((r) => ({ batchId: r.batchId, actualQuantity: r.actualQuantity })),
      });
    },
    onSuccess: () => {
      toast.success(`Đã cân bằng kho theo thực tế cho ${varianceRows.length} lô có chênh lệch.`);
      setCountRows((prev) => prev.map((r) => ({ ...r, bookQuantity: r.actualQuantity })));
      setEvalResult(null); setShowAdjustModal(false);
      qc.invalidateQueries({ queryKey: ['disposable-batches'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (e) => toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi cân bằng kho theo thực tế.'),
  });

  const openAdjustModal = () => {
    if (varianceRows.length === 0) { toast.info('Tất cả lô đang khớp với tồn sổ sách, không cần cân bằng.'); return; }
    setAdjCode(generateAdjustmentCode()); setAdjDate(countRefDate);
    setAdjReason('Điều chỉnh tồn kho theo kết quả kiểm kê thực tế'); setAdjNotes(''); setShowAdjustModal(true);
  };

  const transferToDisposal = () => {
    if (!evalResult) { toast.warning('Vui lòng bấm "Đối chiếu chênh lệch" trước khi chuyển sang biên bản xuất hủy.'); return; }
    const candidates = evalResult.items.filter((i) => i.suggestedDisposalQuantity > 0);
    if (candidates.length === 0) { toast.info('Không có lô nào hết hạn hoặc thiếu hụt cần lập biên bản xuất hủy.'); return; }
    setSelectedId(null); setCurrentStatus('Draft'); setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDisposalType('ExpiredOrDamaged'); setReason(`Xuất hủy theo kết quả kiểm kê ngày ${formatDate(countRefDate)}`);
    setLines(candidates.map((c) => ({ batchId: c.batchId, disposedQuantity: c.suggestedDisposalQuantity, historicalCostPrice: batchMap.get(c.batchId)?.historicalCostPrice ?? 0 })));
    setActiveTab('disposal'); setDisposalModalOpen(true);
    toast.success(`Đã nạp ${candidates.length} lô cần hủy sang Tab Biên bản Xuất hủy.`);
  };

  const startNewDisposal = () => {
    setSelectedId(null); setCurrentStatus('Draft'); setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date())); setDisposalType('ExpiredOrDamaged');
    setReason('Thuốc hết hạn / hư hỏng'); setNotes(''); setLines([]); setError(null); setDisposalModalOpen(true);
  };

  const selectDisposal = (d: DisposalReceiptDto) => {
    setSelectedId(d.id); setCurrentStatus(d.status); setDisposalCode(d.disposalReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(d.documentDate))); setDisposalType(normalizeDisposalType(d.disposalType));
    setReason(d.disposalReason); setNotes(d.notes || ''); setLines(d.items.map((i) => ({ ...i })));
    setError(null); setDisposalModalOpen(true);
  };

  const selectedDisposalRecord = useMemo(
    () => (selectedId ? disposals.find((d) => d.id === selectedId) ?? null : null),
    [disposals, selectedId]
  );

  const handlePrintStockCount = () => printStockCountReport(countRows, countRefDate, user?.fullName || user?.username || 'Nhân viên kho');

  const handlePrintDisposal = () => printDisposalReceipt({
    lines, batchMap, disposalCode, documentDate, disposalType, currentStatus, reason, notes, totalLoss,
    creatorName: selectedDisposalRecord?.createdByUserName || user?.fullName || user?.username || 'Thủ kho',
    approverName: selectedDisposalRecord?.approvedByUserName || (currentStatus === 'Completed' ? 'Admin' : 'Chưa duyệt'),
  });

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!disposalCode.trim()) throw new Error('Mã biên bản không được để trống.');
      if (!reason.trim()) throw new Error('Lý do xuất hủy không được để trống.');
      if (lines.length === 0) throw new Error('Biên bản phải có ít nhất 1 lô thuốc.');
      const payload = { disposalReceiptCode: disposalCode.trim(), documentDate, disposalType, disposalReason: reason.trim(), notes: notes.trim() || null, items: lines };
      if (selectedId) { await apiPut(`/api/disposals/${selectedId}`, payload); return selectedId; }
      const res = await apiPost<{ id: number }>('/api/disposals', payload);
      return res.id;
    },
    onSuccess: (id) => { toast.success('Đã lưu biên bản xuất hủy nháp.'); setSelectedId(id); qc.invalidateQueries({ queryKey: ['disposals'] }); },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu biên bản.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) throw new Error('Vui lòng lưu nháp trước khi duyệt.');
      await apiPost(`/api/disposals/${selectedId}/approve`);
    },
    onSuccess: () => {
      toast.success('Admin đã duyệt xuất hủy! Đã trừ tồn kho lô tương ứng.');
      setCurrentStatus('Completed');
      qc.invalidateQueries({ queryKey: ['disposals'] }); qc.invalidateQueries({ queryKey: ['disposable-batches'] }); qc.invalidateQueries({ queryKey: ['batches'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi duyệt xuất hủy.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => { if (selectedId) await apiPost(`/api/disposals/${selectedId}/cancel`, { reason: 'Hủy bản nháp' }); },
    onSuccess: () => { toast.success('Đã hủy biên bản nháp.'); setCurrentStatus('Cancelled'); qc.invalidateQueries({ queryKey: ['disposals'] }); },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy nháp.'),
  });

  return {
    isAdmin, activeTab, setActiveTab,
    countRefDate, setCountRefDate, countRows, setCountRows, evalResult,
    showAdjustModal, setShowAdjustModal, adjCode, setAdjCode, adjDate, setAdjDate, adjReason, setAdjReason, adjNotes, setAdjNotes,
    selectedId, currentStatus, disposalCode, setDisposalCode, documentDate, setDocumentDate,
    disposalType, setDisposalType, reason, setReason, notes, setNotes, lines, setLines,
    addBatchId, setAddBatchId, addQty, setAddQty, error,
    countSearch, setCountSearch, countFilter, setCountFilter,
    batchSearch, setBatchSearch, batchDropdownOpen, setBatchDropdownOpen,
    disposalModalOpen, setDisposalModalOpen, disposalSearch, setDisposalSearch,
    batches, loadingDisposals, batchMap, varianceRows, filteredCountRows,
    expiredSuggestedBatches, filteredDisposalBatches, totalLoss, filteredDisposals,
    evaluateMutation, adjustStockMutation, openAdjustModal, transferToDisposal,
    startNewDisposal, selectDisposal, handlePrintStockCount, handlePrintDisposal,
    saveDraftMutation, approveMutation, cancelMutation,
  };
}
