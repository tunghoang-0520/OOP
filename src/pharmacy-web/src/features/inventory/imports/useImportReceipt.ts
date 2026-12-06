import { useEffect, useMemo, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../../lib/apiClient';
import { addDays, toIsoDateInput, type DocumentStatus } from '../../../lib/formatters';
import type { DrugUnitConversionDto } from '../useInventoryRules';
import type { DrugDto, FromPurchaseOrderState, ImportExcelResponse, ImportReceiptDto, SupplierDto, WorkingImportLine } from './importTypes';
import { printImportReceipt } from './importPrint';

export function useImportReceipt() {
  const qc = useQueryClient();
  const location = useLocation();
  const excelInputRef = useRef<HTMLInputElement>(null);

  const [detailModalOpen, setDetailModalOpen] = useState(false);
  const [filterFrom, setFilterFrom] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterStatus, setFilterStatus] = useState('');
  const [filterSupplierId, setFilterSupplierId] = useState('');
  const [filterKeyword, setFilterKeyword] = useState('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [receiptCode, setReceiptCode] = useState(`PNK-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [supplierId, setSupplierId] = useState(0);
  const [purchaseOrderId, setPurchaseOrderId] = useState<number | null>(null);
  const [linkedOrderCode, setLinkedOrderCode] = useState<string | null>(null);
  const [notes, setNotes] = useState('');
  const [discountAmount, setDiscountAmount] = useState(0);
  const [vatPercent, setVatPercent] = useState(0);
  const [paidAmount, setPaidAmount] = useState(0);
  const [lines, setLines] = useState<WorkingImportLine[]>([]);
  const [error, setError] = useState<string | null>(null);

  const [lineDrugId, setLineDrugId] = useState(0);
  const [lineConversionFactor, setLineConversionFactor] = useState(1);
  const [lineBatchNo, setLineBatchNo] = useState('');
  const [lineMfgDate, setLineMfgDate] = useState(toIsoDateInput(addDays(new Date(), -30)));
  const [lineExpDate, setLineExpDate] = useState(toIsoDateInput(addDays(new Date(), 365)));
  const [lineQty, setLineQty] = useState(10);
  const [linePrice, setLinePrice] = useState(50000);

  const { data: drugs = [] } = useQuery({
    queryKey: ['catalog-drugs-all'],
    queryFn: () => apiGet<DrugDto[]>('/api/catalog/drugs'),
  });

  const { data: lineUnitConversions = [] } = useQuery({
    queryKey: ['drug-unit-conversions', lineDrugId],
    queryFn: () => apiGet<DrugUnitConversionDto[]>(`/api/catalog/drugs/${lineDrugId}/units`),
    enabled: lineDrugId > 0,
    retry: false,
  });

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers-all'],
    queryFn: () => apiGet<SupplierDto[]>('/api/catalog/suppliers'),
  });

  const { data: receipts = [], isLoading } = useQuery({
    queryKey: ['imports', filterFrom, filterTo, filterStatus],
    queryFn: () => {
      const p = new URLSearchParams();
      if (filterFrom) p.set('fromDate', filterFrom);
      if (filterTo) p.set('toDate', filterTo);
      if (filterStatus) p.set('status', filterStatus);
      return apiGet<ImportReceiptDto[]>(`/api/imports?${p.toString()}`);
    },
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);
  const supplierMap = useMemo(() => new Map(suppliers.map((s) => [s.id, s.supplierName])), [suppliers]);

  const filteredReceipts = useMemo(() => {
    const q = filterKeyword.trim().toLowerCase();
    return receipts.filter((r) => {
      if (filterSupplierId && r.supplierId !== Number(filterSupplierId)) return false;
      if (!q) return true;
      return r.importReceiptCode.toLowerCase().includes(q) || (supplierMap.get(r.supplierId) || '').toLowerCase().includes(q);
    });
  }, [receipts, filterSupplierId, filterKeyword, supplierMap]);

  const isEditable = currentStatus === 'Draft';
  const subtotal = useMemo(() => lines.reduce((sum, l) => sum + l.quantity * l.unitImportPrice, 0), [lines]);
  const effectiveDiscount = Math.max(0, Number(discountAmount) || 0);
  const effectiveVatPercent = Math.max(0, Number(vatPercent) || 0);
  const effectivePaid = Math.max(0, Number(paidAmount) || 0);
  const vatAmount = useMemo(() => Math.round(Math.max(0, subtotal - effectiveDiscount) * (effectiveVatPercent / 100)), [subtotal, effectiveDiscount, effectiveVatPercent]);
  const totalImportAmount = useMemo(() => Math.max(0, subtotal - effectiveDiscount) + vatAmount, [subtotal, effectiveDiscount, vatAmount]);
  const debtAdded = Math.max(0, totalImportAmount - effectivePaid);

  const shelfLifeWarning = useMemo(() => {
    const exp = new Date(lineExpDate);
    const imp = new Date(documentDate);
    const mfg = new Date(lineMfgDate);
    if (exp <= mfg) return 'HSD phải lớn hơn NSX.';
    const diffDays = Math.floor((exp.getTime() - imp.getTime()) / (1000 * 60 * 60 * 24));
    if (diffDays <= 30) return `Cảnh báo BR01: HSD chỉ còn ${diffDays} ngày so với ngày nhập (yêu cầu > 30 ngày).`;
    return null;
  }, [lineExpDate, lineMfgDate, documentDate]);

  const startNew = () => {
    setSelectedId(null); setCurrentStatus('Draft'); setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date())); setSupplierId(suppliers[0]?.id || 0);
    setPurchaseOrderId(null); setLinkedOrderCode(null); setNotes('');
    setDiscountAmount(0); setVatPercent(0); setPaidAmount(0); setLines([]); setError(null);
  };

  useEffect(() => {
    const po = (location.state as { fromPurchaseOrder?: FromPurchaseOrderState } | null)?.fromPurchaseOrder;
    if (!po) return;
    const today = toIsoDateInput(new Date());
    const nextYear = toIsoDateInput(addDays(new Date(), 365));
    const tsSuffix = Date.now().toString().slice(-4);
    setSelectedId(null); setCurrentStatus('Draft'); setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(today); setPurchaseOrderId(po.purchaseOrderId); setLinkedOrderCode(po.orderCode);
    setSupplierId(po.supplierId); setNotes(`Nhập theo đơn đặt ${po.orderCode}`);
    setDiscountAmount(0); setVatPercent(0); setPaidAmount(0);
    setLines(po.items.map((item) => ({
      drugId: item.drugId, batchNumber: `LOT-${item.drugId}-${tsSuffix}`,
      manufactureDate: today, expiryDate: nextYear, quantity: item.remainingQuantity, unitImportPrice: item.estimatedUnitPrice,
    })));
    setError(null); setDetailModalOpen(true);
    window.history.replaceState({}, document.title);
  }, [location.state]);

  const selectReceipt = (r: ImportReceiptDto) => {
    setSelectedId(r.id); setCurrentStatus(r.status); setReceiptCode(r.importReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(r.documentDate))); setSupplierId(r.supplierId);
    setPurchaseOrderId(r.purchaseOrderId ?? null);
    setLinkedOrderCode(r.purchaseOrderCode ?? (r.purchaseOrderId ? `#${r.purchaseOrderId}` : null));
    setNotes(r.notes || ''); setDiscountAmount(r.discountAmount ?? 0);
    setVatPercent(r.vatPercent ?? 0); setPaidAmount(r.paidAmount ?? 0);
    setLines(r.items.map((i) => ({
      drugId: i.drugId, batchNumber: i.batchNumber,
      manufactureDate: toIsoDateInput(new Date(i.manufactureDate)),
      expiryDate: toIsoDateInput(new Date(i.expiryDate)),
      quantity: i.quantity, unitImportPrice: i.unitImportPrice,
    })));
    setError(null); setDetailModalOpen(true);
  };

  const handleCopyReceipt = () => {
    const source = selectedId ? receipts.find((r) => r.id === selectedId) : undefined;
    const copiedLines: WorkingImportLine[] = source
      ? source.items.map((i) => ({
          drugId: i.drugId, batchNumber: i.batchNumber,
          manufactureDate: toIsoDateInput(new Date(i.manufactureDate)),
          expiryDate: toIsoDateInput(new Date(i.expiryDate)),
          quantity: i.quantity, unitImportPrice: i.unitImportPrice,
        }))
      : lines.map((l) => ({ ...l }));

    setSelectedId(null); setCurrentStatus('Draft'); setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date())); setSupplierId(source ? source.supplierId : supplierId);
    setPurchaseOrderId(null); setLinkedOrderCode(null); setNotes(source ? source.notes || '' : notes);
    setDiscountAmount(source ? (source.discountAmount ?? 0) : effectiveDiscount);
    setVatPercent(source ? (source.vatPercent ?? 0) : effectiveVatPercent);
    setPaidAmount(source ? (source.paidAmount ?? 0) : effectivePaid);
    setLines(copiedLines); setError(null);
    toast.success('Đã sao chép phiếu nhập sang bản nháp mới.');
  };

  const handlePrintReceipt = () => printImportReceipt({
    lines, drugMap, supplierName: supplierMap.get(supplierId) || `NCC #${supplierId}`,
    receiptCode, documentDate, currentStatus, notes,
    subtotal, effectiveDiscount, effectiveVatPercent, vatAmount, totalImportAmount, effectivePaid, debtAdded,
  });

  const addLine = () => {
    setError(null);
    if (!lineDrugId) { setError('Vui lòng chọn thuốc cần nhập.'); return; }
    if (!lineBatchNo.trim()) { setError('Số lô không được để trống.'); return; }
    if (lineQty <= 0 || linePrice <= 0) { setError('Số lượng và đơn giá nhập phải lớn hơn 0.'); return; }
    if (lines.some((l) => l.drugId === lineDrugId && l.batchNumber.toLowerCase() === lineBatchNo.trim().toLowerCase())) {
      setError('Trùng thuốc và số lô trong cùng phiếu nhập.'); return;
    }
    const factor = Math.max(1, lineConversionFactor);
    setLines((prev) => [...prev, {
      drugId: lineDrugId, batchNumber: lineBatchNo.trim(),
      manufactureDate: lineMfgDate, expiryDate: lineExpDate,
      quantity: lineQty * factor, unitImportPrice: factor > 1 ? Math.round((linePrice / factor) * 100) / 100 : linePrice,
    }]);
    setLineBatchNo(''); setLineConversionFactor(1);
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!receiptCode.trim()) throw new Error('Mã phiếu nhập không được để trống.');
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (lines.length === 0) throw new Error('Phiếu nhập phải có ít nhất 1 dòng thuốc.');
      const payload = {
        importReceiptCode: receiptCode.trim(), documentDate, supplierId,
        purchaseOrderId: purchaseOrderId ?? null, notes: notes.trim() || null,
        discountAmount: effectiveDiscount, vatPercent: effectiveVatPercent, paidAmount: effectivePaid, items: lines,
      };
      if (selectedId) { await apiPut(`/api/imports/${selectedId}`, payload); return selectedId; }
      const res = await apiPost<{ id: number }>('/api/imports', payload);
      return res.id;
    },
    onSuccess: (id) => { toast.success('Đã lưu phiếu nhập nháp.'); setSelectedId(id); qc.invalidateQueries({ queryKey: ['imports'] }); },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu phiếu nhập.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => { if (!selectedId) throw new Error('Vui lòng lưu nháp phiếu nhập trước khi duyệt.'); await apiPost(`/api/imports/${selectedId}/approve`); },
    onSuccess: () => {
      toast.success('Duyệt nhập kho thành công! Đã sinh lô FEFO và cập nhật công nợ NCC.');
      setCurrentStatus('Completed');
      ['imports', 'batches', 'dashboard', 'purchase-orders', 'catalog-drugs', 'catalog-drugs-all'].forEach((k) => qc.invalidateQueries({ queryKey: [k] }));
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi duyệt nhập kho.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      const reason = window.prompt('Nhập lý do hủy phiếu nhập:') || 'Hủy phiếu nhập';
      await apiPost(`/api/imports/${selectedId}/cancel`, { reason });
    },
    onSuccess: () => { toast.success('Đã hủy phiếu nhập.'); setCurrentStatus('Cancelled'); qc.invalidateQueries({ queryKey: ['imports'] }); },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy phiếu nhập.'),
  });

  const excelImportMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<ImportExcelResponse>('/api/imports/import-excel', formData);
    },
    onSuccess: (res) => {
      const rawItems = Array.isArray(res) ? res : res?.items ?? [];
      if (rawItems.length === 0) { toast.warning('File không có dòng dữ liệu hợp lệ nào.'); return; }
      const importedLines: WorkingImportLine[] = rawItems.map((i) => ({
        drugId: Number(i.drugId), batchNumber: String(i.batchNumber || '').trim(),
        manufactureDate: i.manufactureDate ? toIsoDateInput(new Date(i.manufactureDate)) : toIsoDateInput(addDays(new Date(), -30)),
        expiryDate: i.expiryDate ? toIsoDateInput(new Date(i.expiryDate)) : toIsoDateInput(addDays(new Date(), 365)),
        quantity: Number(i.quantity) || 1, unitImportPrice: Number(i.unitImportPrice) || 0,
      }));
      let addedCount = 0;
      setLines((prev) => {
        if (prev.length === 0) { addedCount = importedLines.length; return importedLines; }
        const existingKeys = new Set(prev.map((l) => `${l.drugId}::${l.batchNumber.toLowerCase()}`));
        const uniqueNew = importedLines.filter((l) => !existingKeys.has(`${l.drugId}::${l.batchNumber.toLowerCase()}`));
        addedCount = uniqueNew.length;
        return [...prev, ...uniqueNew];
      });
      setError(null);
      toast.success(addedCount > 0 ? `Đã nhập ${addedCount} dòng thuốc từ Excel/CSV.` : 'Các dòng trong file đều đã tồn tại trong phiếu.');
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi đọc file Excel/CSV.'),
  });

  return {
    excelInputRef, detailModalOpen, setDetailModalOpen,
    filterFrom, setFilterFrom, filterTo, setFilterTo, filterStatus, setFilterStatus,
    filterSupplierId, setFilterSupplierId, filterKeyword, setFilterKeyword,
    selectedId, currentStatus, receiptCode, setReceiptCode, documentDate, setDocumentDate,
    supplierId, setSupplierId, purchaseOrderId, setPurchaseOrderId, linkedOrderCode, setLinkedOrderCode,
    notes, setNotes, discountAmount, setDiscountAmount, vatPercent, setVatPercent, paidAmount, setPaidAmount,
    lines, setLines, error,
    lineDrugId, setLineDrugId, lineConversionFactor, setLineConversionFactor,
    lineBatchNo, setLineBatchNo, lineMfgDate, setLineMfgDate, lineExpDate, setLineExpDate,
    lineQty, setLineQty, linePrice, setLinePrice,
    drugs, lineUnitConversions, suppliers, isLoading, drugMap, supplierMap, filteredReceipts,
    isEditable, subtotal, effectiveVatPercent, vatAmount, totalImportAmount, debtAdded, shelfLifeWarning,
    startNew, selectReceipt, handleCopyReceipt, handlePrintReceipt, addLine,
    saveDraftMutation, approveMutation, cancelMutation, excelImportMutation,
  };
}
