import { useEffect, useMemo, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  AlertTriangle,
  CheckCircle,
  ClipboardList,
  Copy,
  FileSpreadsheet,
  Plus,
  Printer,
  Save,
  Search,
  Trash2,
  X,
  XCircle,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPostForm, apiPut, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDate,
  formatNumber,
  formatVnd,
  toIsoDateInput,
  translateDocumentStatus,
  type DocumentStatus,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { NumberInput } from '../../components/ui/NumberInput';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { cn } from '../../lib/cn';
import { type DrugUnitConversionDto } from './useInventoryRules';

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

interface ImportReceiptItemDto {
  drugId: number;
  batchNumber: string;
  manufactureDate: string;
  expiryDate: string;
  quantity: number;
  unitImportPrice: number;
}

interface ImportReceiptDto {
  id: number;
  importReceiptCode: string;
  documentDate: string;
  supplierId: number;
  purchaseOrderId?: number | null;
  purchaseOrderCode?: string | null;
  status: DocumentStatus;
  notes: string | null;
  discountAmount?: number;
  vatPercent?: number;
  vatAmount?: number;
  paidAmount?: number;
  totalImportAmount?: number;
  items: ImportReceiptItemDto[];
}

interface FromPurchaseOrderItem {
  drugId: number;
  remainingQuantity: number;
  estimatedUnitPrice: number;
}

interface FromPurchaseOrderState {
  purchaseOrderId: number;
  orderCode: string;
  supplierId: number;
  notes?: string | null;
  items: FromPurchaseOrderItem[];
}

type ImportExcelResponse =
  | ImportReceiptItemDto[]
  | { items?: ImportReceiptItemDto[]; message?: string };

interface WorkingImportLine {
  drugId: number;
  batchNumber: string;
  manufactureDate: string;
  expiryDate: string;
  quantity: number;
  unitImportPrice: number;
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function ImportReceiptPage() {
  const qc = useQueryClient();
  const location = useLocation();

  const [detailModalOpen, setDetailModalOpen] = useState(false);
  const [filterFrom, setFilterFrom] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterStatus, setFilterStatus] = useState<string>('');
  const [filterSupplierId, setFilterSupplierId] = useState<string>('');
  const [filterKeyword, setFilterKeyword] = useState<string>('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [receiptCode, setReceiptCode] = useState(`PNK-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [supplierId, setSupplierId] = useState<number>(0);
  const [purchaseOrderId, setPurchaseOrderId] = useState<number | null>(null);
  const [linkedOrderCode, setLinkedOrderCode] = useState<string | null>(null);
  const [notes, setNotes] = useState('');
  const [discountAmount, setDiscountAmount] = useState<number>(0);
  const [vatPercent, setVatPercent] = useState<number>(0);
  const [paidAmount, setPaidAmount] = useState<number>(0);
  const [lines, setLines] = useState<WorkingImportLine[]>([]);
  const [error, setError] = useState<string | null>(null);
  const excelInputRef = useRef<HTMLInputElement>(null);

  // Line input states
  const [lineDrugId, setLineDrugId] = useState<number>(0);
  const [lineConversionFactor, setLineConversionFactor] = useState<number>(1);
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
      const supName = (supplierMap.get(r.supplierId) || '').toLowerCase();
      return (
        r.importReceiptCode.toLowerCase().includes(q) ||
        supName.includes(q)
      );
    });
  }, [receipts, filterSupplierId, filterKeyword, supplierMap]);

  const isEditable = currentStatus === 'Draft';
  const subtotal = useMemo(
    () => lines.reduce((sum, l) => sum + l.quantity * l.unitImportPrice, 0),
    [lines]
  );
  const effectiveDiscount = Math.max(0, Number(discountAmount) || 0);
  const effectiveVatPercent = Math.max(0, Number(vatPercent) || 0);
  const effectivePaid = Math.max(0, Number(paidAmount) || 0);
  const vatAmount = useMemo(
    () => Math.round(Math.max(0, subtotal - effectiveDiscount) * (effectiveVatPercent / 100)),
    [subtotal, effectiveDiscount, effectiveVatPercent]
  );
  const totalImportAmount = useMemo(
    () => Math.max(0, subtotal - effectiveDiscount) + vatAmount,
    [subtotal, effectiveDiscount, vatAmount]
  );
  const debtAdded = Math.max(0, totalImportAmount - effectivePaid);

  // BR01 shelf-life warning check (> 30 days from importDate)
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
    setSelectedId(null);
    setCurrentStatus('Draft');
    setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date()));
    setSupplierId(suppliers[0]?.id || 0);
    setPurchaseOrderId(null);
    setLinkedOrderCode(null);
    setNotes('');
    setDiscountAmount(0);
    setVatPercent(0);
    setPaidAmount(0);
    setLines([]);
    setError(null);
  };

  useEffect(() => {
    const state = location.state as { fromPurchaseOrder?: FromPurchaseOrderState } | null;
    const po = state?.fromPurchaseOrder;
    if (!po) return;

    const today = toIsoDateInput(new Date());
    const nextYear = toIsoDateInput(addDays(new Date(), 365));
    const tsSuffix = Date.now().toString().slice(-4);

    setSelectedId(null);
    setCurrentStatus('Draft');
    setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(today);
    setPurchaseOrderId(po.purchaseOrderId);
    setLinkedOrderCode(po.orderCode);
    setSupplierId(po.supplierId);
    setNotes(`Nhập theo đơn đặt ${po.orderCode}`);
    setDiscountAmount(0);
    setVatPercent(0);
    setPaidAmount(0);
    setLines(
      po.items.map((item) => ({
        drugId: item.drugId,
        batchNumber: `LOT-${item.drugId}-${tsSuffix}`,
        manufactureDate: today,
        expiryDate: nextYear,
        quantity: item.remainingQuantity,
        unitImportPrice: item.estimatedUnitPrice,
      }))
    );
    setError(null);
    setDetailModalOpen(true);
    window.history.replaceState({}, document.title);
  }, [location.state]);

  const selectReceipt = (r: ImportReceiptDto) => {
    setSelectedId(r.id);
    setCurrentStatus(r.status);
    setReceiptCode(r.importReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(r.documentDate)));
    setSupplierId(r.supplierId);
    setPurchaseOrderId(r.purchaseOrderId ?? null);
    setLinkedOrderCode(
      r.purchaseOrderCode ?? (r.purchaseOrderId ? `#${r.purchaseOrderId}` : null)
    );
    setNotes(r.notes || '');
    setDiscountAmount(r.discountAmount ?? 0);
    setVatPercent(r.vatPercent ?? 0);
    setPaidAmount(r.paidAmount ?? 0);
    setLines(
      r.items.map((i) => ({
        drugId: i.drugId,
        batchNumber: i.batchNumber,
        manufactureDate: toIsoDateInput(new Date(i.manufactureDate)),
        expiryDate: toIsoDateInput(new Date(i.expiryDate)),
        quantity: i.quantity,
        unitImportPrice: i.unitImportPrice,
      }))
    );
    setError(null);
    setDetailModalOpen(true);
  };

  const handleCopyReceipt = () => {
    const source = selectedId ? receipts.find((r) => r.id === selectedId) : undefined;
    const copiedLines: WorkingImportLine[] = source
      ? source.items.map((i) => ({
          drugId: i.drugId,
          batchNumber: i.batchNumber,
          manufactureDate: toIsoDateInput(new Date(i.manufactureDate)),
          expiryDate: toIsoDateInput(new Date(i.expiryDate)),
          quantity: i.quantity,
          unitImportPrice: i.unitImportPrice,
        }))
      : lines.map((l) => ({ ...l }));

    setSelectedId(null);
    setCurrentStatus('Draft');
    setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date()));
    setSupplierId(source ? source.supplierId : supplierId);
    setPurchaseOrderId(null);
    setLinkedOrderCode(null);
    setNotes(source ? source.notes || '' : notes);
    setDiscountAmount(source ? (source.discountAmount ?? 0) : effectiveDiscount);
    setVatPercent(source ? (source.vatPercent ?? 0) : effectiveVatPercent);
    setPaidAmount(source ? (source.paidAmount ?? 0) : effectivePaid);
    setLines(copiedLines);
    setError(null);
    toast.success('Đã sao chép phiếu nhập sang bản nháp mới.');
  };

  const handlePrintReceipt = () => {
    if (lines.length === 0) {
      toast.error('Phiếu nhập chưa có dòng thuốc để in.');
      return;
    }

    const win = window.open('', '_blank', 'width=920,height=720');
    if (!win) {
      toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
      return;
    }

    const supplierName = supplierMap.get(supplierId) || `NCC #${supplierId}`;
    const rowsHtml = lines
      .map((l, idx) => {
        const drug = drugMap.get(l.drugId);
        const drugLabel = drug ? `${drug.drugCode} - ${drug.drugName}` : `Thuốc #${l.drugId}`;
        const lineTotal = l.quantity * l.unitImportPrice;
        return `
          <tr>
            <td style="text-align:center;">${idx + 1}</td>
            <td>${escapeHtml(drugLabel)}</td>
            <td style="font-family:monospace;">${escapeHtml(l.batchNumber)}</td>
            <td style="text-align:center;">${escapeHtml(formatDate(l.manufactureDate))}</td>
            <td style="text-align:center;">${escapeHtml(formatDate(l.expiryDate))}</td>
            <td style="text-align:right;">${escapeHtml(formatNumber(l.quantity))}</td>
            <td style="text-align:right;">${escapeHtml(formatVnd(l.unitImportPrice))}</td>
            <td style="text-align:right;font-weight:600;">${escapeHtml(formatVnd(lineTotal))}</td>
          </tr>`;
      })
      .join('');

    const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Phiếu nhập kho - ${escapeHtml(receiptCode)}</title>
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
  <h1>PHIẾU NHẬP KHO</h1>
  <div class="subtitle">Trạng thái: ${escapeHtml(translateDocumentStatus(currentStatus))}</div>
  <div class="meta">
    <div><span>Mã phiếu:</span> <strong>${escapeHtml(receiptCode)}</strong></div>
    <div><span>Ngày nhập:</span> <strong>${escapeHtml(formatDate(documentDate))}</strong></div>
    <div><span>Nhà cung cấp:</span> <strong>${escapeHtml(supplierName)}</strong></div>
    <div><span>Ghi chú:</span> ${escapeHtml(notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:40px;">STT</th>
        <th>Thuốc</th>
        <th>Số lô</th>
        <th style="text-align:center;">NSX</th>
        <th style="text-align:center;">HSD</th>
        <th style="text-align:right;">SL</th>
        <th style="text-align:right;">Đơn giá</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row"><span>Tạm tính:</span><span>${escapeHtml(formatVnd(subtotal))}</span></div>
    <div class="summary-row"><span>Chiết khấu:</span><span>-${escapeHtml(formatVnd(effectiveDiscount))}</span></div>
    <div class="summary-row"><span>VAT (${effectiveVatPercent}%):</span><span>${escapeHtml(formatVnd(vatAmount))}</span></div>
    <div class="summary-row summary-total"><span>Tổng thanh toán:</span><span>${escapeHtml(formatVnd(totalImportAmount))}</span></div>
    <div class="summary-row"><span>Tiền trả ngay NCC:</span><span>${escapeHtml(formatVnd(effectivePaid))}</span></div>
    <div class="summary-row"><span>Cộng vào công nợ NCC:</span><strong>${escapeHtml(formatVnd(debtAdded))}</strong></div>
  </div>
  <div class="signatures">
    <div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div>
    <div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div>
    <div><p>Đại diện NCC</p><span>(Ký, họ tên)</span></div>
  </div>
  <script>window.onload = function() { window.print(); };</script>
</body>
</html>`;

    win.document.open();
    win.document.write(html);
    win.document.close();
  };

  const addLine = () => {
    setError(null);
    if (!lineDrugId) {
      setError('Vui lòng chọn thuốc cần nhập.');
      return;
    }
    if (!lineBatchNo.trim()) {
      setError('Số lô không được để trống.');
      return;
    }
    if (lineQty <= 0 || linePrice <= 0) {
      setError('Số lượng và đơn giá nhập phải lớn hơn 0.');
      return;
    }
    if (lines.some((l) => l.drugId === lineDrugId && l.batchNumber.toLowerCase() === lineBatchNo.trim().toLowerCase())) {
      setError('Trùng thuốc và số lô trong cùng phiếu nhập.');
      return;
    }

    const factor = Math.max(1, lineConversionFactor);
    const convertedQty = lineQty * factor;
    const convertedPrice = factor > 1 ? Math.round((linePrice / factor) * 100) / 100 : linePrice;

    setLines((prev) => [
      ...prev,
      {
        drugId: lineDrugId,
        batchNumber: lineBatchNo.trim(),
        manufactureDate: lineMfgDate,
        expiryDate: lineExpDate,
        quantity: convertedQty,
        unitImportPrice: convertedPrice,
      },
    ]);
    setLineBatchNo('');
    setLineConversionFactor(1);
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!receiptCode.trim()) throw new Error('Mã phiếu nhập không được để trống.');
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (lines.length === 0) throw new Error('Phiếu nhập phải có ít nhất 1 dòng thuốc.');

      const payload = {
        importReceiptCode: receiptCode.trim(),
        documentDate,
        supplierId,
        purchaseOrderId: purchaseOrderId ?? null,
        notes: notes.trim() || null,
        discountAmount: effectiveDiscount,
        vatPercent: effectiveVatPercent,
        paidAmount: effectivePaid,
        items: lines,
      };

      if (selectedId) {
        await apiPut(`/api/imports/${selectedId}`, payload);
        return selectedId;
      } else {
        const res = await apiPost<{ id: number }>('/api/imports', payload);
        return res.id;
      }
    },
    onSuccess: (id) => {
      toast.success('Đã lưu phiếu nhập nháp.');
      setSelectedId(id);
      qc.invalidateQueries({ queryKey: ['imports'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu phiếu nhập.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) throw new Error('Vui lòng lưu nháp phiếu nhập trước khi duyệt.');
      await apiPost(`/api/imports/${selectedId}/approve`);
    },
    onSuccess: () => {
      toast.success('Duyệt nhập kho thành công! Đã sinh lô FEFO và cập nhật công nợ NCC.');
      setCurrentStatus('Completed');
      qc.invalidateQueries({ queryKey: ['imports'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
      qc.invalidateQueries({ queryKey: ['purchase-orders'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs'] });
      qc.invalidateQueries({ queryKey: ['catalog-drugs-all'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi duyệt nhập kho.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      const reason = window.prompt('Nhập lý do hủy phiếu nhập:') || 'Hủy phiếu nhập';
      await apiPost(`/api/imports/${selectedId}/cancel`, { reason });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu nhập.');
      setCurrentStatus('Cancelled');
      qc.invalidateQueries({ queryKey: ['imports'] });
    },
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
      if (rawItems.length === 0) {
        toast.warning('File không có dòng dữ liệu hợp lệ nào.');
        return;
      }

      const importedLines: WorkingImportLine[] = rawItems.map((i) => ({
        drugId: Number(i.drugId),
        batchNumber: String(i.batchNumber || '').trim(),
        manufactureDate: i.manufactureDate
          ? toIsoDateInput(new Date(i.manufactureDate))
          : toIsoDateInput(addDays(new Date(), -30)),
        expiryDate: i.expiryDate
          ? toIsoDateInput(new Date(i.expiryDate))
          : toIsoDateInput(addDays(new Date(), 365)),
        quantity: Number(i.quantity) || 1,
        unitImportPrice: Number(i.unitImportPrice) || 0,
      }));

      let addedCount = 0;
      setLines((prev) => {
        if (prev.length === 0) {
          addedCount = importedLines.length;
          return importedLines;
        }
        const existingKeys = new Set(prev.map((l) => `${l.drugId}::${l.batchNumber.toLowerCase()}`));
        const uniqueNew = importedLines.filter(
          (l) => !existingKeys.has(`${l.drugId}::${l.batchNumber.toLowerCase()}`)
        );
        addedCount = uniqueNew.length;
        return [...prev, ...uniqueNew];
      });
      setError(null);
      toast.success(
        addedCount > 0
          ? `Đã nhập ${addedCount} dòng thuốc từ Excel/CSV.`
          : 'Các dòng trong file đều đã tồn tại trong phiếu.'
      );
    },
    onError: (e) =>
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi đọc file Excel/CSV.'),
  });

  const columns: DataTableColumn<ImportReceiptDto>[] = [
    {
      key: 'code',
      header: 'Mã Phiếu',
      filterValue: (r) => r.importReceiptCode,
      filterPlaceholder: 'Tìm mã phiếu...',
      render: (r) => (
        <span className="font-mono-data font-bold text-primary whitespace-nowrap">
          {r.importReceiptCode}
        </span>
      ),
    },
    {
      key: 'supplier',
      header: 'Nhà cung cấp',
      filterValue: (r) => supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`,
      filterPlaceholder: 'Tìm nhà cung cấp...',
      render: (r) => (
        <span className="text-xs font-medium">
          {supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}
        </span>
      ),
    },
    {
      key: 'date',
      header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate),
      filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => (
        <span className="font-mono-data text-xs whitespace-nowrap">{formatDate(r.documentDate)}</span>
      ),
    },
    {
      key: 'total',
      header: 'Tổng tiền (VNĐ)',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold whitespace-nowrap">
          {formatNumber(
            r.totalImportAmount ?? r.items.reduce((sum, i) => sum + i.quantity * i.unitImportPrice, 0)
          )}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      filterValue: (r) => translateDocumentStatus(r.status),
      filterPlaceholder: 'Tìm trạng thái...',
      render: (r) => (
        <StatusBadge
          label={translateDocumentStatus(r.status)}
          tone={r.status === 'Completed' ? 'safe' : r.status === 'Cancelled' ? 'danger' : 'mint'}
        />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Nhập kho</h2>
        </div>
        <button
          type="button"
          onClick={() => {
            startNew();
            setDetailModalOpen(true);
          }}
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
        >
          <Plus className="w-4 h-4" /> Tạo phiếu nhập mới
        </button>
      </div>

      {/* Filter */}
      <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={filterKeyword}
            onChange={(e) => setFilterKeyword(e.target.value)}
            placeholder="Tìm mã phiếu, tên NCC..."
            className="h-9 pl-8 pr-3 w-52 rounded-md border border-input-border bg-surface-lowest text-xs"
          />
        </div>
        <DateInputVi value={filterFrom} onChange={setFilterFrom} className="w-36" />
        <span className="text-xs text-outline">đến</span>
        <DateInputVi value={filterTo} onChange={setFilterTo} className="w-36" />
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
          <option value="Completed">Hoàn tất</option>
          <option value="Cancelled">Đã hủy</option>
        </select>
        <span className="text-[11px] text-outline ml-auto">
          Nhấp vào một phiếu để xem chi tiết
        </span>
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
          const total = completed.reduce(
            (sum, r) =>
              sum +
              (r.totalImportAmount ??
                r.items.reduce((s, i) => s + i.quantity * i.unitImportPrice, 0)),
            0
          );
          return (
            <tr>
              <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">
                Tổng tiền (Trạng thái Hoàn tất: {completed.length} phiếu)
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
        title={selectedId ? `Chi tiết Phiếu nhập ${receiptCode}` : 'Soạn Phiếu nhập kho mới'}
        maxWidthClass="max-w-5xl"
      >
        <div className="space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2 border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <h3 className="font-headline text-sm font-bold text-on-surface">
                {selectedId ? `Phiếu nhập #${selectedId}` : 'Soạn phiếu nhập mới'}
              </h3>
              <StatusBadge
                label={translateDocumentStatus(currentStatus)}
                tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'}
              />
            </div>
            <div className="font-mono-data text-base font-bold text-primary">
              Tổng: {formatVnd(totalImportAmount)}
            </div>
          </div>

          {/* Toolbar actions */}
          <div className="flex flex-wrap items-center gap-2">
            <input
              ref={excelInputRef}
              type="file"
              accept=".xlsx,.csv"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) {
                  excelImportMutation.mutate(file);
                }
                e.target.value = '';
              }}
            />
            {isEditable && (
              <button
                type="button"
                disabled={excelImportMutation.isPending}
                onClick={() => excelInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-low text-xs font-semibold hover:bg-surface-container cursor-pointer disabled:opacity-50"
              >
                <FileSpreadsheet className="w-3.5 h-3.5 text-primary" />
                <span>{excelImportMutation.isPending ? 'Đang nhập file...' : 'Nhập từ Excel/CSV'}</span>
              </button>
            )}
            <button
              type="button"
              disabled={!selectedId}
              onClick={handleCopyReceipt}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <Copy className="w-3.5 h-3.5 text-primary" />
              <span>Sao chép phiếu</span>
            </button>
            <button
              type="button"
              disabled={lines.length === 0}
              onClick={handlePrintReceipt}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <Printer className="w-3.5 h-3.5 text-primary" />
              <span>In phiếu nhập kho</span>
            </button>
          </div>

          <FormErrorBanner message={error} />

          {purchaseOrderId && (
            <div className="flex items-center justify-between gap-2 px-3 py-2 rounded-lg bg-secondary-fixed/40 border border-teal-200 text-xs">
              <div className="flex items-center gap-2 text-on-secondary-fixed">
                <ClipboardList className="w-4 h-4 text-primary shrink-0" />
                <span>
                  Đang liên kết với Đơn đặt hàng:{' '}
                  <strong className="font-mono-data">
                    {linkedOrderCode || `#${purchaseOrderId}`}
                  </strong>
                </span>
              </div>
              {isEditable && (
                <button
                  type="button"
                  onClick={() => {
                    setPurchaseOrderId(null);
                    setLinkedOrderCode(null);
                  }}
                  className="inline-flex items-center gap-1 px-2 py-0.5 rounded bg-surface-lowest border border-input-border text-[11px] font-medium text-outline hover:text-error cursor-pointer"
                >
                  <X className="w-3 h-3" /> Gỡ liên kết
                </button>
              )}
            </div>
          )}

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã phiếu nhập *</label>
              <input
                type="text"
                disabled={!isEditable}
                value={receiptCode}
                onChange={(e) => setReceiptCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày nhập *</label>
              <DateInputVi
                value={documentDate}
                onChange={setDocumentDate}
                disabled={!isEditable}
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Nhà cung cấp *</label>
              <select
                disabled={!isEditable}
                value={supplierId}
                onChange={(e) => setSupplierId(Number(e.target.value))}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
              >
                <option value={0}>-- Chọn NCC --</option>
                {suppliers.map((s) => (
                  <option key={s.id} value={s.id}>{s.supplierName}</option>
                ))}
              </select>
            </div>
          </div>

          {/* Add line */}
          {isEditable && (
            <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline space-y-2.5">
              <div className="text-[11px] font-bold uppercase text-primary">Thêm dòng lô nhập</div>
              <div className="grid grid-cols-1 sm:grid-cols-12 gap-2">
                <select
                  value={lineDrugId}
                  onChange={(e) => {
                    setLineDrugId(Number(e.target.value));
                    setLineConversionFactor(1);
                  }}
                  className="sm:col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                >
                  <option value={0}>-- Chọn thuốc --</option>
                  {drugs.map((d) => (
                    <option key={d.drugId} value={d.drugId}>
                      {d.drugCode} - {d.drugName} ({d.unit})
                    </option>
                  ))}
                </select>
                <input
                  type="text"
                  value={lineBatchNo}
                  onChange={(e) => setLineBatchNo(e.target.value)}
                  placeholder="Số lô (VD: LO-2026)"
                  className="sm:col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <NumberInput
                  min={1}
                  fallbackValue={1}
                  value={lineQty}
                  onValueChange={setLineQty}
                  placeholder="SL"
                  className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <NumberInput
                  min={1}
                  value={linePrice}
                  onValueChange={setLinePrice}
                  placeholder="Giá nhập"
                  className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
              </div>

              {lineDrugId > 0 && lineUnitConversions.some((u) => !u.isBaseUnit && u.conversionFactor > 1) && (
                <div className="flex flex-wrap items-center gap-2 text-xs">
                  <span className="text-outline font-medium">Đơn vị nhập:</span>
                  <select
                    aria-label="Đơn vị quy đổi nhập kho"
                    value={lineConversionFactor}
                    onChange={(e) => setLineConversionFactor(Number(e.target.value))}
                    className="h-7 px-2 rounded border border-input-border bg-surface-lowest text-xs font-medium"
                  >
                    <option value={1}>{drugMap.get(lineDrugId)?.unit || 'Đơn vị gốc'} (×1)</option>
                    {lineUnitConversions
                      .filter((u) => !u.isBaseUnit && u.conversionFactor > 1)
                      .map((u) => (
                        <option key={u.id} value={u.conversionFactor}>
                          {u.unitName} (×{u.conversionFactor})
                        </option>
                      ))}
                  </select>
                  {lineConversionFactor > 1 && (
                    <span className="text-[11px] text-primary font-medium">
                      → Quy đổi: {formatNumber(lineQty * lineConversionFactor)} {drugMap.get(lineDrugId)?.unit} • Giá gốc:{' '}
                      {formatVnd(Math.round((linePrice / lineConversionFactor) * 100) / 100)}/{drugMap.get(lineDrugId)?.unit}
                    </span>
                  )}
                </div>
              )}

              <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-center">
                <div className="sm:col-span-4 flex items-center gap-1.5 text-xs">
                  <span className="text-outline shrink-0">NSX:</span>
                  <DateInputVi
                    value={lineMfgDate}
                    onChange={setLineMfgDate}
                    className="flex-1 h-8 px-2 rounded"
                  />
                </div>
                <div className="sm:col-span-5 flex items-center gap-1.5 text-xs">
                  <span className="text-outline shrink-0">HSD:</span>
                  <DateInputVi
                    value={lineExpDate}
                    onChange={setLineExpDate}
                    className="flex-1 h-8 px-2 rounded"
                  />
                </div>
                <div className="sm:col-span-3">
                  <button
                    type="button"
                    onClick={addLine}
                    className="w-full h-8 rounded bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
                  >
                    + Thêm vào phiếu
                  </button>
                </div>
              </div>

              {shelfLifeWarning && (
                <div className="flex items-center gap-1.5 text-[11px] font-semibold text-warning-text">
                  <AlertTriangle className="w-3.5 h-3.5 shrink-0" />
                  <span>{shelfLifeWarning}</span>
                </div>
              )}
            </div>
          )}

          {/* Line Table */}
          <div className="border border-border-hairline rounded-lg overflow-hidden">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[10px]">
                  <th className="py-2 px-3">Thuốc</th>
                  <th className="py-2 px-3">Số lô</th>
                  <th className="py-2 px-3">NSX / HSD</th>
                  <th className="py-2 px-3 text-right">SL</th>
                  <th className="py-2 px-3 text-right">Đơn giá</th>
                  <th className="py-2 px-3 text-right">Thành tiền</th>
                  {isEditable && <th className="py-2 px-2" />}
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {lines.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-6 text-center text-outline">
                      Chưa có dòng thuốc nào trong phiếu nhập.
                    </td>
                  </tr>
                ) : (
                  lines.map((l, idx) => {
                    const drug = drugMap.get(l.drugId);
                    return (
                      <tr key={`${l.drugId}-${l.batchNumber}-${idx}`}>
                        <td className="py-2 px-3 font-medium">{drug ? drug.drugName : `Thuốc #${l.drugId}`}</td>
                        <td className="py-2 px-3 font-mono-data font-bold text-primary whitespace-nowrap">{l.batchNumber}</td>
                        <td className="py-2 px-3 font-mono-data text-[11px] whitespace-nowrap">
                          {formatDate(l.manufactureDate)} → {formatDate(l.expiryDate)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">{formatNumber(l.quantity)}</td>
                        <td className="py-2 px-3 text-right font-mono-data whitespace-nowrap">{formatVnd(l.unitImportPrice)}</td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold whitespace-nowrap">
                          {formatVnd(l.quantity * l.unitImportPrice)}
                        </td>
                        {isEditable && (
                          <td className="py-2 px-2 text-center">
                            <button
                              type="button"
                              onClick={() => setLines((p) => p.filter((_, i) => i !== idx))}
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

          <div>
            <label className="block text-[11px] font-semibold mb-1">Ghi chú phiếu nhập</label>
            <input
              type="text"
              disabled={!isEditable}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
            />
          </div>

          {/* Financial inputs & summary card */}
          <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-start">
            <div className="md:col-span-7 grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Chiết khấu (VNĐ)</label>
                <NumberInput
                  min={0}
                  disabled={!isEditable}
                  value={discountAmount}
                  onValueChange={(val) => setDiscountAmount(Math.max(0, val))}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">VAT (%)</label>
                <NumberInput
                  min={0}
                  max={100}
                  step="0.5"
                  disabled={!isEditable}
                  value={vatPercent}
                  onValueChange={(val) => setVatPercent(Math.max(0, val))}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Tiền trả ngay NCC (VNĐ)</label>
                <NumberInput
                  min={0}
                  disabled={!isEditable}
                  value={paidAmount}
                  onValueChange={(val) => setPaidAmount(Math.max(0, val))}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
            </div>

            <div className="md:col-span-5 rounded-xl bg-surface-low border border-border-hairline p-3 space-y-1.5 text-xs">
              <div className="flex items-center justify-between">
                <span className="text-outline">Tạm tính:</span>
                <span className="font-mono-data font-medium">{formatVnd(subtotal)}</span>
              </div>
              <div className="flex items-center justify-between">
                <span className="text-outline">Tiền VAT ({effectiveVatPercent}%):</span>
                <span className="font-mono-data font-medium">{formatVnd(vatAmount)}</span>
              </div>
              <div className="flex items-center justify-between border-t border-surface-container pt-1.5">
                <span className="font-semibold text-on-surface">Tổng thanh toán:</span>
                <span className="font-mono-data font-bold text-primary text-sm">
                  {formatVnd(totalImportAmount)}
                </span>
              </div>
              <div className="flex items-center justify-between">
                <span className="text-outline">Cộng vào công nợ NCC:</span>
                <span className="font-mono-data font-bold text-warning-text">
                  {formatVnd(debtAdded)}
                </span>
              </div>
            </div>
          </div>

          <div className="flex flex-wrap gap-2 pt-1">
            {isEditable && (
              <>
                <button
                  type="button"
                  disabled={saveDraftMutation.isPending}
                  onClick={() => saveDraftMutation.mutate()}
                  className={cn(
                    'inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer'
                  )}
                >
                  <Save className="w-3.5 h-3.5 text-primary" />
                  <span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
                </button>
                {selectedId && (
                  <>
                    <button
                      type="button"
                      disabled={approveMutation.isPending}
                      onClick={() => approveMutation.mutate()}
                      className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
                    >
                      <CheckCircle className="w-3.5 h-3.5" />
                      <span>Duyệt nhập kho (ACID)</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => cancelMutation.mutate()}
                      className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer"
                    >
                      <XCircle className="w-3.5 h-3.5" />
                      <span>Hủy nháp</span>
                    </button>
                  </>
                )}
              </>
            )}
            <button
              type="button"
              onClick={() => setDetailModalOpen(false)}
              className="ml-auto h-9 px-4 rounded-md border border-input-border text-xs font-semibold hover:bg-surface-low cursor-pointer"
            >
              Đóng
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
