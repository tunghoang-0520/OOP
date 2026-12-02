import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, ArrowRight, CheckCircle, ClipboardCheck, Plus, Printer, Save, Scale, Search, ShieldAlert, Trash2, X, XCircle } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, toIsoDateInput, translateDocumentStatus, type DocumentStatus } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { DateInputVi } from '../../components/ui/DateInputVi';
import { NumberInput } from '../../components/ui/NumberInput';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

type DisposalType = 'ExpiredOrDamaged' | 'MinistryRecall' | 'InternalUse';

const DISPOSAL_TYPE_OPTIONS: { value: DisposalType; code: number; label: string; tone: 'danger' | 'warning' | 'mint' }[] = [
  { value: 'ExpiredOrDamaged', code: 1, label: 'Xuất hủy hỏng/hết hạn', tone: 'danger' },
  { value: 'MinistryRecall', code: 2, label: 'Thu hồi theo BYT', tone: 'warning' },
  { value: 'InternalUse', code: 3, label: 'Xuất dùng nội bộ', tone: 'mint' },
];

function normalizeDisposalType(value?: DisposalType | number | string | null): DisposalType {
  if (value === 2 || value === '2' || value === 'MinistryRecall') return 'MinistryRecall';
  if (value === 3 || value === '3' || value === 'InternalUse') return 'InternalUse';
  return 'ExpiredOrDamaged';
}

function getDisposalTypeMeta(value?: DisposalType | number | string | null) {
  const normalized = normalizeDisposalType(value);
  return DISPOSAL_TYPE_OPTIONS.find((o) => o.value === normalized) ?? DISPOSAL_TYPE_OPTIONS[0];
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function generateAdjustmentCode(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  const datePart = `${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}`;
  const timePart = `${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}`;
  return `KKDC-${datePart}-${timePart}`;
}

interface DisposableBatchDto {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  quantityOnHand: number;
  historicalCostPrice: number;
}

interface StockCountRow {
  batchId: number;
  drugCode: string;
  drugName: string;
  batchNumber: string;
  expiryDate: string;
  bookQuantity: number;
  actualQuantity: number;
  historicalCostPrice: number;
  note: string;
}

interface StockCountEvaluationDto {
  totalCountedBatches: number;
  matchedBatchCount: number;
  shortageBatchCount: number;
  surplusBatchCount: number;
  expiredBatchCount: number;
  totalShortageUnits: number;
  totalShortageLossValue: number;
  items: {
    batchId: number;
    drugCode: string;
    drugName: string;
    batchNumber: string;
    expiryDate: string;
    bookQuantity: number;
    actualQuantity: number;
    varianceQuantity: number;
    historicalCostPrice: number;
    shortageLossValue: number;
    isExpired: boolean;
    suggestedDisposalQuantity: number;
    statusLabel: string;
    note: string | null;
  }[];
}

interface DisposalReceiptDto {
  id: number;
  disposalReceiptCode: string;
  documentDate: string;
  disposalType?: DisposalType | number;
  disposalReason: string;
  status: DocumentStatus;
  notes: string | null;
  createdByUserName?: string | null;
  approvedByUserName?: string | null;
  items: {
    batchId: number;
    disposedQuantity: number;
    historicalCostPrice: number;
  }[];
}

export function StockDisposalPage() {
  const { user, hasRole } = useAuth();
  const isAdmin = hasRole('Admin');
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<'count' | 'disposal'>('count');

  // Tab 1: Stock Count
  const [countRefDate, setCountRefDate] = useState(toIsoDateInput(new Date()));
  const [countRows, setCountRows] = useState<StockCountRow[]>([]);
  const [evalResult, setEvalResult] = useState<StockCountEvaluationDto | null>(null);
  const [showAdjustModal, setShowAdjustModal] = useState(false);
  const [adjCode, setAdjCode] = useState(generateAdjustmentCode());
  const [adjDate, setAdjDate] = useState(toIsoDateInput(new Date()));
  const [adjReason, setAdjReason] = useState('Điều chỉnh tồn kho theo kết quả kiểm kê thực tế');
  const [adjNotes, setAdjNotes] = useState('');

  // Tab 2: Disposal Master-Detail
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [disposalCode, setDisposalCode] = useState(`PXH-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [disposalType, setDisposalType] = useState<DisposalType>('ExpiredOrDamaged');
  const [reason, setReason] = useState('Thuốc hết hạn / hư hỏng theo kiểm kê');
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<{ batchId: number; disposedQuantity: number; historicalCostPrice: number }[]>([]);
  const [addBatchId, setAddBatchId] = useState<number>(0);
  const [addQty, setAddQty] = useState<number>(1);
  const [error, setError] = useState<string | null>(null);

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
          batchId: b.batchId,
          drugCode: b.drugCode,
          drugName: b.drugName,
          batchNumber: b.batchNumber,
          expiryDate: b.expiryDate,
          bookQuantity: b.quantityOnHand,
          actualQuantity: b.quantityOnHand,
          historicalCostPrice: b.historicalCostPrice,
          note: '',
        }))
      );
    }
  }, [batches, countRows.length]);

  const batchMap = useMemo(() => new Map(batches.map((b) => [b.batchId, b])), [batches]);
  const [countSearch, setCountSearch] = useState('');
  const [countFilter, setCountFilter] = useState<'all' | 'variance' | 'expired'>('all');
  const [batchSearch, setBatchSearch] = useState('');
  const [batchDropdownOpen, setBatchDropdownOpen] = useState(false);

  const varianceRows = useMemo(
    () => countRows.filter((r) => r.actualQuantity !== r.bookQuantity),
    [countRows]
  );

  const filteredCountRows = useMemo(() => {
    const q = countSearch.trim().toLowerCase();
    const refTime = new Date(countRefDate).setHours(23, 59, 59, 999);
    return countRows.filter((r) => {
      if (countFilter === 'variance' && r.actualQuantity === r.bookQuantity) return false;
      if (countFilter === 'expired' && new Date(r.expiryDate).getTime() > refTime) return false;
      if (!q) return true;
      return (
        r.batchNumber.toLowerCase().includes(q) ||
        r.drugName.toLowerCase().includes(q)
      );
    });
  }, [countRows, countSearch, countFilter, countRefDate]);

  const [disposalModalOpen, setDisposalModalOpen] = useState(false);
  const [disposalSearch, setDisposalSearch] = useState('');

  const expiredSuggestedBatches = useMemo(() => {
    const todayEnd = new Date().setHours(23, 59, 59, 999);
    const usedIds = new Set(lines.map((l) => l.batchId));
    return batches.filter(
      (b) =>
        b.quantityOnHand > 0 &&
        new Date(b.expiryDate).getTime() <= todayEnd &&
        !usedIds.has(b.batchId)
    );
  }, [batches, lines]);

  const filteredDisposalBatches = useMemo(() => {
    const q = batchSearch.trim().toLowerCase();
    const usedIds = new Set(lines.map((l) => l.batchId));
    return batches
      .filter((b) => !usedIds.has(b.batchId))
      .filter((b) => {
        if (!q) return true;
        return (
          b.batchNumber.toLowerCase().includes(q) ||
          b.drugName.toLowerCase().includes(q)
        );
      })
      .slice(0, 30);
  }, [batches, batchSearch, lines]);
  const totalLoss = useMemo(
    () => lines.reduce((sum, l) => sum + l.disposedQuantity * l.historicalCostPrice, 0),
    [lines]
  );

  const evaluateMutation = useMutation({
    mutationFn: () =>
      apiPost<StockCountEvaluationDto>('/api/disposals/stock-count/evaluate', {
        referenceDate: countRefDate,
        lines: countRows.map((r) => ({
          batchId: r.batchId,
          actualQuantity: r.actualQuantity,
          note: r.note || null,
        })),
      }),
    onSuccess: (res) => {
      setEvalResult(res);
      const anomalyCount = res.totalCountedBatches - res.matchedBatchCount;
      toast.success(`Đã đối chiếu ${res.totalCountedBatches} lô: ${anomalyCount} lô lệch / hết hạn.`);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Lỗi đối chiếu kiểm kê.'),
  });

  const adjustStockMutation = useMutation({
    mutationFn: async () => {
      if (!adjCode.trim()) throw new Error('Mã phiếu điều chỉnh không được để trống.');
      if (!adjReason.trim()) throw new Error('Lý do cân bằng kho không được để trống.');
      if (varianceRows.length === 0) throw new Error('Không có lô nào có chênh lệch để cân bằng.');

      return apiPost('/api/disposals/stock-adjustments', {
        adjustmentCode: adjCode.trim(),
        documentDate: adjDate,
        reason: adjReason.trim(),
        notes: adjNotes.trim() || null,
        items: varianceRows.map((r) => ({
          batchId: r.batchId,
          actualQuantity: r.actualQuantity,
        })),
      });
    },
    onSuccess: () => {
      toast.success(`Đã cân bằng kho theo thực tế cho ${varianceRows.length} lô có chênh lệch.`);
      setCountRows((prev) => prev.map((r) => ({ ...r, bookQuantity: r.actualQuantity })));
      setEvalResult(null);
      setShowAdjustModal(false);
      qc.invalidateQueries({ queryKey: ['disposable-batches'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
      qc.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (e) => toast.error(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi cân bằng kho theo thực tế.'),
  });

  const openAdjustModal = () => {
    if (varianceRows.length === 0) {
      toast.info('Tất cả lô đang khớp với tồn sổ sách, không cần cân bằng.');
      return;
    }
    setAdjCode(generateAdjustmentCode());
    setAdjDate(countRefDate);
    setAdjReason('Điều chỉnh tồn kho theo kết quả kiểm kê thực tế');
    setAdjNotes('');
    setShowAdjustModal(true);
  };

  const handlePrintStockCount = () => {
    if (countRows.length === 0) {
      toast.info('Không có dữ liệu lô thuốc để in biên bản kiểm kê.');
      return;
    }
    const win = window.open('', '_blank', 'width=1020,height=720');
    if (!win) {
      toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
      return;
    }

    const inspectorName = user?.fullName || user?.username || 'Nhân viên kho';
    const matchedCount = countRows.filter((r) => r.actualQuantity === r.bookQuantity).length;
    const varianceCount = countRows.length - matchedCount;
    const totalVarianceValue = countRows.reduce(
      (sum, r) => sum + (r.actualQuantity - r.bookQuantity) * r.historicalCostPrice,
      0
    );

    const rowsHtml = countRows
      .map((r, idx) => {
        const diff = r.actualQuantity - r.bookQuantity;
        const diffValue = diff * r.historicalCostPrice;
        const diffText = diff > 0 ? `+${formatNumber(diff)}` : formatNumber(diff);
        const diffColor = diff < 0 ? '#dc2626' : diff > 0 ? '#059669' : '#374151';

        return `
          <tr>
            <td style="text-align:center;">${idx + 1}</td>
            <td style="font-family:monospace;">${escapeHtml(r.drugCode)}</td>
            <td>${escapeHtml(r.drugName)}</td>
            <td style="font-family:monospace;font-weight:600;">${escapeHtml(r.batchNumber)}</td>
            <td style="font-family:monospace;text-align:center;">${escapeHtml(formatDate(r.expiryDate))}</td>
            <td style="text-align:right;font-family:monospace;">${escapeHtml(formatNumber(r.bookQuantity))}</td>
            <td style="text-align:right;font-family:monospace;font-weight:600;">${escapeHtml(formatNumber(r.actualQuantity))}</td>
            <td style="text-align:right;font-family:monospace;font-weight:700;color:${diffColor};">${escapeHtml(diffText)}</td>
            <td style="text-align:right;font-family:monospace;">${escapeHtml(formatVnd(r.historicalCostPrice))}</td>
            <td style="text-align:right;font-family:monospace;font-weight:600;color:${diffColor};">${escapeHtml(formatVnd(diffValue))}</td>
            <td>${escapeHtml(r.note || '—')}</td>
          </tr>`;
      })
      .join('');

    const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Biên bản kiểm kê tồn kho - ${escapeHtml(formatDate(countRefDate))}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 12px; }
    .header { text-align: center; margin-bottom: 16px; }
    .pharmacy { font-size: 13px; font-weight: 700; text-transform: uppercase; color: #0f766e; letter-spacing: 0.5px; }
    h1 { margin: 4px 0; font-size: 19px; letter-spacing: 0.4px; }
    .subtitle { color: #4b5563; font-size: 12px; }
    .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 6px 24px; margin-bottom: 14px; padding: 10px 14px; border: 1px solid #d1d5db; border-radius: 6px; }
    .meta div span { color: #4b5563; }
    table { width: 100%; border-collapse: collapse; margin-bottom: 14px; }
    th, td { border: 1px solid #d1d5db; padding: 5px 7px; }
    th { background: #f3f4f6; text-align: left; font-size: 10px; text-transform: uppercase; }
    .summary { width: 380px; margin-left: auto; border: 1px solid #d1d5db; border-radius: 6px; padding: 8px 12px; }
    .summary-row { display: flex; justify-content: space-between; padding: 3px 0; }
    .summary-total { border-top: 1px solid #9ca3af; margin-top: 4px; padding-top: 6px; font-weight: 700; font-size: 13px; }
    .signatures { display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; margin-top: 32px; }
    .signatures div p { margin-bottom: 56px; font-weight: 600; }
    @media print { body { margin: 10px; } }
  </style>
</head>
<body>
  <div class="header">
    <div class="pharmacy">NHÀ THUỐC GPP PHARMCARE</div>
    <h1>BIÊN BẢN KIỂM KÊ TỒN KHO THEO LÔ</h1>
    <div class="subtitle">Ngày kiểm kê: ${escapeHtml(formatDate(countRefDate))}</div>
  </div>
  <div class="meta">
    <div><span>Người kiểm kê:</span> <strong>${escapeHtml(inspectorName)}</strong></div>
    <div><span>Tổng số lô kiểm kê:</span> <strong>${escapeHtml(formatNumber(countRows.length))} lô</strong></div>
    <div><span>Số lô khớp sổ sách:</span> <strong>${escapeHtml(formatNumber(matchedCount))} lô</strong></div>
    <div><span>Số lô có chênh lệch:</span> <strong>${escapeHtml(formatNumber(varianceCount))} lô</strong></div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:34px;">STT</th>
        <th>Mã thuốc</th>
        <th>Tên thuốc</th>
        <th>Số lô</th>
        <th style="text-align:center;">HSD</th>
        <th style="text-align:right;">Tồn sổ sách</th>
        <th style="text-align:right;">SL thực tế</th>
        <th style="text-align:right;">Chênh lệch</th>
        <th style="text-align:right;">Đơn giá vốn</th>
        <th style="text-align:right;">Giá trị lệch</th>
        <th>Ghi chú</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row summary-total">
      <span>Tổng giá trị chênh lệch:</span>
      <span>${escapeHtml(formatVnd(totalVarianceValue))}</span>
    </div>
  </div>
  <div class="signatures">
    <div><p>Người kiểm kê</p><span>(Ký, họ tên)</span></div>
    <div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div>
    <div><p>Quản lý nhà thuốc</p><span>(Ký, họ tên)</span></div>
  </div>
</body>
</html>`;

    win.document.open();
    win.document.write(html);
    win.document.close();
    win.focus();
    setTimeout(() => win.print(), 250);
  };

  const transferToDisposal = () => {
    if (!evalResult) {
      toast.warning('Vui lòng bấm "Đối chiếu chênh lệch" trước khi chuyển sang biên bản xuất hủy.');
      return;
    }
    const candidates = evalResult.items.filter((i) => i.suggestedDisposalQuantity > 0);
    if (candidates.length === 0) {
      toast.info('Không có lô nào hết hạn hoặc thiếu hụt cần lập biên bản xuất hủy.');
      return;
    }
    setSelectedId(null);
    setCurrentStatus('Draft');
    setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDisposalType('ExpiredOrDamaged');
    setReason(`Xuất hủy theo kết quả kiểm kê ngày ${formatDate(countRefDate)}`);
    setLines(
      candidates.map((c) => ({
        batchId: c.batchId,
        disposedQuantity: c.suggestedDisposalQuantity,
        historicalCostPrice: batchMap.get(c.batchId)?.historicalCostPrice ?? 0,
      }))
    );
    setActiveTab('disposal');
    setDisposalModalOpen(true);
    toast.success(`Đã nạp ${candidates.length} lô cần hủy sang Tab Biên bản Xuất hủy.`);
  };

  const startNewDisposal = () => {
    setSelectedId(null);
    setCurrentStatus('Draft');
    setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDocumentDate(toIsoDateInput(new Date()));
    setDisposalType('ExpiredOrDamaged');
    setReason('Thuốc hết hạn / hư hỏng');
    setNotes('');
    setLines([]);
    setError(null);
    setDisposalModalOpen(true);
  };

  const selectDisposal = (d: DisposalReceiptDto) => {
    setSelectedId(d.id);
    setCurrentStatus(d.status);
    setDisposalCode(d.disposalReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(d.documentDate)));
    setDisposalType(normalizeDisposalType(d.disposalType));
    setReason(d.disposalReason);
    setNotes(d.notes || '');
    setLines(d.items.map((i) => ({ ...i })));
    setError(null);
    setDisposalModalOpen(true);
  };

  const selectedDisposalRecord = useMemo(
    () => (selectedId ? disposals.find((d) => d.id === selectedId) ?? null : null),
    [disposals, selectedId]
  );

  const handlePrintDisposal = () => {
    if (lines.length === 0) {
      toast.info('Biên bản chưa có lô thuốc nào để in.');
      return;
    }
    const win = window.open('', '_blank', 'width=960,height=720');
    if (!win) {
      toast.error('Trình duyệt đã chặn cửa sổ in. Vui lòng cho phép popup.');
      return;
    }

    const typeMeta = getDisposalTypeMeta(disposalType);
    const creatorName = selectedDisposalRecord?.createdByUserName || user?.fullName || user?.username || 'Thủ kho';
    const approverName =
      selectedDisposalRecord?.approvedByUserName ||
      (currentStatus === 'Completed' ? 'Admin' : 'Chưa duyệt');

    const rowsHtml = lines
      .map((l, idx) => {
        const b = batchMap.get(l.batchId);
        const lineValue = l.disposedQuantity * l.historicalCostPrice;
        return `
          <tr>
            <td style="text-align:center;">${idx + 1}</td>
            <td style="font-family:monospace;">${escapeHtml(b?.drugCode || '—')}</td>
            <td>${escapeHtml(b?.drugName || `Lô #${l.batchId}`)}</td>
            <td style="font-family:monospace;font-weight:600;">${escapeHtml(b?.batchNumber || `#${l.batchId}`)}</td>
            <td style="font-family:monospace;text-align:center;">${escapeHtml(b?.expiryDate ? formatDate(b.expiryDate) : '—')}</td>
            <td style="text-align:right;font-family:monospace;font-weight:600;">${escapeHtml(formatNumber(l.disposedQuantity))}</td>
            <td style="text-align:right;font-family:monospace;">${escapeHtml(formatVnd(l.historicalCostPrice))}</td>
            <td style="text-align:right;font-family:monospace;font-weight:700;">${escapeHtml(formatVnd(lineValue))}</td>
          </tr>`;
      })
      .join('');

    const html = `<!doctype html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Biên bản xuất kho / hủy thuốc - ${escapeHtml(disposalCode)}</title>
  <style>
    body { font-family: Arial, sans-serif; color: #111827; margin: 24px; font-size: 13px; }
    .header { text-align: center; margin-bottom: 16px; }
    .pharmacy { font-size: 13px; font-weight: 700; text-transform: uppercase; color: #0f766e; letter-spacing: 0.5px; }
    h1 { margin: 4px 0; font-size: 20px; letter-spacing: 0.4px; }
    .subtitle { color: #4b5563; font-size: 12px; }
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
  <div class="header">
    <div class="pharmacy">NHÀ THUỐC GPP PHARMCARE</div>
    <h1>BIÊN BẢN XUẤT HỦY / XUẤT KHÁC</h1>
    <div class="subtitle">Trạng thái: ${escapeHtml(translateDocumentStatus(currentStatus))}</div>
  </div>
  <div class="meta">
    <div><span>Mã biên bản:</span> <strong>${escapeHtml(disposalCode)}</strong></div>
    <div><span>Ngày lập:</span> <strong>${escapeHtml(formatDate(documentDate))}</strong></div>
    <div><span>Loại xuất:</span> <strong>${escapeHtml(typeMeta.label)}</strong></div>
    <div><span>Người lập / Người duyệt:</span> <strong>${escapeHtml(creatorName)} / ${escapeHtml(approverName)}</strong></div>
    <div><span>Lý do:</span> <strong>${escapeHtml(reason)}</strong></div>
    <div><span>Ghi chú:</span> ${escapeHtml(notes || '—')}</div>
  </div>
  <table>
    <thead>
      <tr>
        <th style="text-align:center;width:36px;">STT</th>
        <th>Mã thuốc</th>
        <th>Tên thuốc</th>
        <th>Số lô</th>
        <th style="text-align:center;">HSD</th>
        <th style="text-align:right;">SL xuất</th>
        <th style="text-align:right;">Giá vốn</th>
        <th style="text-align:right;">Thành tiền</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <div class="summary-row summary-total">
      <span>Tổng giá trị xuất / thiệt hại:</span>
      <span>${escapeHtml(formatVnd(totalLoss))}</span>
    </div>
  </div>
  <div class="signatures">
    <div><p>Người lập phiếu</p><span>(Ký, họ tên)</span></div>
    <div><p>Thủ kho GPP</p><span>(Ký, họ tên)</span></div>
    <div><p>Người duyệt / Hội đồng</p><span>(Ký, họ tên)</span></div>
  </div>
</body>
</html>`;

    win.document.open();
    win.document.write(html);
    win.document.close();
    win.focus();
    setTimeout(() => win.print(), 250);
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!disposalCode.trim()) throw new Error('Mã biên bản không được để trống.');
      if (!reason.trim()) throw new Error('Lý do xuất hủy không được để trống.');
      if (lines.length === 0) throw new Error('Biên bản phải có ít nhất 1 lô thuốc.');

      const payload = {
        disposalReceiptCode: disposalCode.trim(),
        documentDate,
        disposalType,
        disposalReason: reason.trim(),
        notes: notes.trim() || null,
        items: lines,
      };
      if (selectedId) {
        await apiPut(`/api/disposals/${selectedId}`, payload);
        return selectedId;
      } else {
        const res = await apiPost<{ id: number }>('/api/disposals', payload);
        return res.id;
      }
    },
    onSuccess: (id) => {
      toast.success('Đã lưu biên bản xuất hủy nháp.');
      setSelectedId(id);
      qc.invalidateQueries({ queryKey: ['disposals'] });
    },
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
      qc.invalidateQueries({ queryKey: ['disposals'] });
      qc.invalidateQueries({ queryKey: ['disposable-batches'] });
      qc.invalidateQueries({ queryKey: ['batches'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi duyệt xuất hủy.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      await apiPost(`/api/disposals/${selectedId}/cancel`, { reason: 'Hủy bản nháp' });
    },
    onSuccess: () => {
      toast.success('Đã hủy biên bản nháp.');
      setCurrentStatus('Cancelled');
      qc.invalidateQueries({ queryKey: ['disposals'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy nháp.'),
  });

  const filteredDisposals = useMemo(() => {
    const q = disposalSearch.trim().toLowerCase();
    if (!q) return disposals;
    return disposals.filter(
      (r) =>
        r.disposalReceiptCode.toLowerCase().includes(q) ||
        r.disposalReason.toLowerCase().includes(q) ||
        getDisposalTypeMeta(r.disposalType).label.toLowerCase().includes(q)
    );
  }, [disposals, disposalSearch]);

  const disposalColumns: DataTableColumn<DisposalReceiptDto>[] = [
    {
      key: 'code',
      header: 'Mã Biên Bản',
      filterValue: (r) => r.disposalReceiptCode,
      filterPlaceholder: 'Tìm mã biên bản...',
      render: (r) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{r.disposalReceiptCode}</span>,
    },
    {
      key: 'type',
      header: 'Loại xuất',
      filterValue: (r) => getDisposalTypeMeta(r.disposalType).label,
      filterPlaceholder: 'Tìm loại xuất...',
      render: (r) => {
        const meta = getDisposalTypeMeta(r.disposalType);
        return <StatusBadge label={meta.label} tone={meta.tone} />;
      },
    },
    {
      key: 'date',
      header: 'Ngày lập',
      filterValue: (r) => formatDate(r.documentDate),
      filterPlaceholder: 'Tìm ngày (dd/MM/yyyy)...',
      render: (r) => <span className="font-mono-data text-xs whitespace-nowrap">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'loss',
      header: 'Thiệt hại (VNĐ)',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold text-error whitespace-nowrap">
          {formatNumber(r.items.reduce((sum, i) => sum + i.disposedQuantity * i.historicalCostPrice, 0))}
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

  const isEditable = currentStatus === 'Draft';

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Kiểm kê &amp; Xuất hủy Lô thuốc [Master-Detail #2]</h2>
              </div>

      {/* 2 Tabs */}
      <div className="inline-flex p-1 rounded-xl bg-surface-low border border-border-hairline gap-1">
        <button
          type="button"
          onClick={() => setActiveTab('count')}
          className={cn(
            'inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors',
            activeTab === 'count' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>1. Kiểm kê Tồn kho theo Lô</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('disposal')}
          className={cn(
            'inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold cursor-pointer transition-colors',
            activeTab === 'disposal' ? 'bg-primary text-white shadow-xs' : 'text-on-surface-variant hover:bg-surface-container'
          )}
        >
          <Trash2 className="w-4 h-4" />
          <span>2. Biên bản Xuất hủy (Admin duyệt)</span>
        </button>
      </div>

      {activeTab === 'count' ? (
        <div key="count" className="space-y-4 animate-tab-transition">
          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2 text-xs">
              <span className="font-semibold">Ngày đối chiếu:</span>
              <DateInputVi
                value={countRefDate}
                onChange={setCountRefDate}
              />
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  type="text"
                  value={countSearch}
                  onChange={(e) => setCountSearch(e.target.value)}
                  placeholder="Tìm mã lô hoặc tên thuốc..."
                  className="h-9 pl-8 pr-3 w-56 rounded-lg border border-input-border bg-surface-lowest text-xs"
                />
              </div>
              <select
                value={countFilter}
                onChange={(e) => setCountFilter(e.target.value as 'all' | 'variance' | 'expired')}
                className="h-9 px-2.5 rounded-lg border border-input-border bg-surface-lowest text-xs"
              >
                <option value="all">Tất cả lô ({countRows.length})</option>
                <option value="variance">Có chênh lệch ({varianceRows.length})</option>
                <option value="expired">Đã hết hạn</option>
              </select>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                disabled={evaluateMutation.isPending}
                onClick={() => evaluateMutation.mutate()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer disabled:opacity-50"
              >
                <ClipboardCheck className="w-4 h-4" />
                <span>Đối chiếu chênh lệch</span>
              </button>
              <button
                type="button"
                disabled={varianceRows.length === 0 || adjustStockMutation.isPending}
                onClick={openAdjustModal}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-amber-600 text-white text-xs font-semibold hover:bg-amber-700 cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
              >
                <Scale className="w-4 h-4" />
                <span>Cân bằng kho theo thực tế{varianceRows.length > 0 ? ` (${varianceRows.length})` : ''}</span>
              </button>
              <button
                type="button"
                onClick={transferToDisposal}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-secondary-container text-on-secondary-container text-xs font-semibold hover:bg-secondary hover:text-white cursor-pointer"
              >
                <span>Chuyển sang Biên bản Xuất hủy</span>
                <ArrowRight className="w-4 h-4" />
              </button>
              <button
                type="button"
                onClick={handlePrintStockCount}
                className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-container cursor-pointer"
              >
                <Printer className="w-4 h-4 text-primary" />
                <span>In biên bản kiểm kê</span>
              </button>
            </div>
          </div>

          {evalResult && (
            <div className="p-3.5 rounded-xl bg-surface-lowest border border-border-hairline flex flex-wrap gap-6 text-xs">
              <span>Đã kiểm: <strong>{evalResult.totalCountedBatches} lô</strong></span>
              <span>Lô lệch / hết hạn: <strong className="text-error">{evalResult.totalCountedBatches - evalResult.matchedBatchCount} lô</strong></span>
              <span>ĐVT đề xuất hủy: <strong className="font-mono-data">{formatNumber(evalResult.items.reduce((sum, i) => sum + i.suggestedDisposalQuantity, 0))}</strong></span>
              <span>Thiệt hại thiếu hụt: <strong className="font-mono-data text-error">{formatVnd(evalResult.totalShortageLossValue)}</strong></span>
            </div>
          )}

          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[11px] border-b border-border-hairline">
                  <th className="py-3 px-4">Mã Lô</th>
                  <th className="py-3 px-4">Tên Thuốc</th>
                  <th className="py-3 px-4">HSD</th>
                  <th className="py-3 px-4 text-right">Tồn Sổ Sách</th>
                  <th className="py-3 px-4 text-right">SL Thực Tế</th>
                  <th className="py-3 px-4 text-right">Chênh Lệch</th>
                  <th className="py-3 px-4">Ghi chú kiểm kê</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {filteredCountRows.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-outline">
                      Không tìm thấy lô thuốc phù hợp với điều kiện lọc.
                    </td>
                  </tr>
                ) : (
                  filteredCountRows.map((row) => {
                    const diff = row.actualQuantity - row.bookQuantity;
                    const isExpiredRow = new Date(row.expiryDate).getTime() <= new Date(countRefDate).setHours(23, 59, 59, 999);
                    return (
                      <tr key={row.batchId} className={cn(diff < 0 && 'bg-rose-50/40', isExpiredRow && diff === 0 && 'bg-amber-50/35')}>
                        <td className="py-2.5 px-4 font-mono-data font-bold text-primary whitespace-nowrap">{row.batchNumber}</td>
                        <td className="py-2.5 px-4 font-medium">{row.drugName}</td>
                        <td className="py-2.5 px-4 font-mono-data whitespace-nowrap">
                          <span>{formatDate(row.expiryDate)}</span>
                          {isExpiredRow && (
                            <span className="ml-1.5 px-1.5 py-0.5 rounded bg-rose-100 text-rose-700 text-[10px] font-bold">
                              Hết hạn
                            </span>
                          )}
                        </td>
                        <td className="py-2.5 px-4 text-right font-mono-data font-bold">{formatNumber(row.bookQuantity)}</td>
                        <td className="py-2.5 px-4 text-right">
                          <NumberInput
                            min={0}
                            value={row.actualQuantity}
                            onValueChange={(val) => {
                              const safeVal = Math.max(0, val);
                              setCountRows((prev) => prev.map((r) => (r.batchId === row.batchId ? { ...r, actualQuantity: safeVal } : r)));
                            }}
                            className="w-24 h-8 px-2 text-right rounded border border-input-border font-mono-data"
                          />
                        </td>
                        <td className={cn('py-2.5 px-4 text-right font-mono-data font-bold', diff < 0 ? 'text-error' : diff > 0 ? 'text-tertiary' : 'text-outline')}>
                          {diff > 0 ? `+${diff}` : diff}
                        </td>
                        <td className="py-2.5 px-4">
                          <input
                            type="text"
                            value={row.note}
                            onChange={(e) => {
                              const val = e.target.value;
                              setCountRows((prev) => prev.map((r) => (r.batchId === row.batchId ? { ...r, note: val } : r)));
                            }}
                            placeholder="Ghi chú..."
                            className="w-full h-8 px-2 rounded border border-input-border"
                          />
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      ) : (
        <div key="disposal" className="space-y-4 animate-tab-transition">
          <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-3">
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  type="text"
                  value={disposalSearch}
                  onChange={(e) => setDisposalSearch(e.target.value)}
                  placeholder="Tìm mã biên bản, lý do..."
                  className="h-9 pl-8 pr-3 w-60 rounded-md border border-input-border bg-surface-lowest text-xs"
                />
              </div>
              <span className="text-[11px] text-outline">
                Nhấp vào một biên bản để xem chi tiết hoặc duyệt xuất hủy
              </span>
            </div>
            <button
              type="button"
              onClick={startNewDisposal}
              className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
            >
              <Plus className="w-4 h-4" /> Lập biên bản mới
            </button>
          </div>

          <DataTable
            columns={disposalColumns}
            data={filteredDisposals}
            rowKey={(r) => r.id}
            loading={loadingDisposals}
            onRowClick={selectDisposal}
            rowClassName={(r) => (selectedId === r.id && disposalModalOpen ? 'bg-secondary-fixed/25' : '')}
            pageSize={12}
            renderFooter={(rows) => {
              const completed = rows.filter((r) => r.status === 'Completed');
              const total = completed.reduce(
                (sum, r) =>
                  sum + r.items.reduce((s, i) => s + i.disposedQuantity * i.historicalCostPrice, 0),
                0
              );
              return (
                <tr>
                  <td colSpan={3} className="py-3 px-4 font-bold text-on-surface">
                    Tổng thiệt hại (Trạng thái Hoàn tất: {completed.length} biên bản)
                  </td>
                  <td className="py-3 px-4 text-right font-mono-data font-bold text-error whitespace-nowrap">
                    {formatNumber(total)}
                  </td>
                  <td className="py-3 px-4 text-xs text-outline">VNĐ</td>
                </tr>
              );
            }}
          />

          <Modal
            open={disposalModalOpen}
            onClose={() => setDisposalModalOpen(false)}
            title={selectedId ? `Chi tiết Biên bản ${disposalCode}` : 'Lập Biên bản Xuất hủy mới'}
            maxWidthClass="max-w-4xl"
          >
            <div className="space-y-4">
            <div className="flex items-center justify-between border-b border-surface-container pb-3">
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="font-headline text-sm font-bold">
                  {selectedId ? `Biên bản #${selectedId}` : 'Biên bản xuất hủy mới'}
                </h3>
                <StatusBadge
                  label={translateDocumentStatus(currentStatus)}
                  tone={currentStatus === 'Completed' ? 'safe' : currentStatus === 'Cancelled' ? 'danger' : 'mint'}
                />
                <StatusBadge
                  label={getDisposalTypeMeta(disposalType).label}
                  tone={getDisposalTypeMeta(disposalType).tone}
                />
              </div>
              <span className="font-mono-data text-base font-bold text-error">
                Thiệt hại: {formatVnd(totalLoss)}
              </span>
            </div>

            {!isAdmin && (
              <div className="flex items-center gap-2 p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs font-medium">
                <ShieldAlert className="w-4 h-4 shrink-0" />
                <span>Quy tắc BR04: Thủ kho chỉ lập &amp; lưu nháp biên bản; quyền <strong>Duyệt xuất hủy</strong> chỉ dành cho Admin.</span>
              </div>
            )}

            <FormErrorBanner message={error} />

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Mã biên bản *</label>
                <input
                  type="text"
                  disabled={!isEditable}
                  value={disposalCode}
                  onChange={(e) => setDisposalCode(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Ngày lập</label>
                <DateInputVi
                  disabled={!isEditable}
                  value={documentDate}
                  onChange={setDocumentDate}
                  className="w-full"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Loại xuất *</label>
                <select
                  disabled={!isEditable}
                  value={disposalType}
                  onChange={(e) => setDisposalType(e.target.value as DisposalType)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs disabled:bg-surface-low"
                >
                  {DISPOSAL_TYPE_OPTIONS.map((opt) => (
                    <option key={opt.value} value={opt.value}>
                      {opt.label}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1">Lý do xuất hủy *</label>
                <input
                  type="text"
                  disabled={!isEditable}
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1">Ghi chú</label>
                <input
                  type="text"
                  disabled={!isEditable}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder="Ghi chú thêm (tùy chọn)..."
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs disabled:bg-surface-low"
                />
              </div>
            </div>

            {isEditable && expiredSuggestedBatches.length > 0 && (
              <div className="p-3 rounded-lg bg-rose-50/80 border border-rose-200 space-y-2">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="flex items-center gap-1.5 text-xs font-semibold text-rose-800">
                    <AlertTriangle className="w-4 h-4 text-rose-600 shrink-0" />
                    <span>Đề xuất xuất hủy: phát hiện {expiredSuggestedBatches.length} lô đã hết hạn còn tồn kho</span>
                  </div>
                  <button
                    type="button"
                    onClick={() => {
                      setLines((prev) => [
                        ...prev,
                        ...expiredSuggestedBatches.map((b) => ({
                          batchId: b.batchId,
                          disposedQuantity: b.quantityOnHand,
                          historicalCostPrice: b.historicalCostPrice,
                        })),
                      ]);
                      toast.success(`Đã thêm ${expiredSuggestedBatches.length} lô hết hạn vào biên bản.`);
                    }}
                    className="h-7 px-2.5 rounded bg-rose-600 hover:bg-rose-700 text-white text-[11px] font-semibold cursor-pointer"
                  >
                    + Thêm tất cả ({expiredSuggestedBatches.length} lô)
                  </button>
                </div>
                <div className="flex flex-wrap gap-1.5">
                  {expiredSuggestedBatches.slice(0, 8).map((b) => (
                    <button
                      key={b.batchId}
                      type="button"
                      onClick={() =>
                        setLines((prev) => [
                          ...prev,
                          {
                            batchId: b.batchId,
                            disposedQuantity: b.quantityOnHand,
                            historicalCostPrice: b.historicalCostPrice,
                          },
                        ])
                      }
                      className="px-2 py-1 rounded bg-white border border-rose-200 hover:border-rose-400 text-[11px] text-rose-900 font-medium cursor-pointer"
                    >
                      <span className="font-mono-data font-bold">{b.batchNumber}</span> • {b.drugName} (HSD: {formatDate(b.expiryDate)}, Tồn: {formatNumber(b.quantityOnHand)}) +
                    </button>
                  ))}
                </div>
              </div>
            )}

            {isEditable && (
              <div className="grid grid-cols-12 gap-2 p-3 rounded-lg bg-surface-low border border-border-hairline items-center">
                <div className="col-span-7 relative">
                  <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                  <input
                    type="text"
                    value={batchSearch}
                    onFocus={() => setBatchDropdownOpen(true)}
                    onBlur={() => setTimeout(() => setBatchDropdownOpen(false), 180)}
                    onChange={(e) => {
                      setBatchSearch(e.target.value);
                      setAddBatchId(0);
                      setBatchDropdownOpen(true);
                    }}
                    placeholder="Gõ mã lô hoặc tên thuốc để tìm & chọn..."
                    className="w-full h-8 pl-8 pr-2.5 rounded border border-input-border bg-surface-lowest text-xs"
                  />
                  {batchDropdownOpen && (
                    <div className="absolute left-0 right-0 top-9 z-30 max-h-56 overflow-y-auto rounded-lg border border-border-hairline bg-surface-lowest shadow-clinical-lg divide-y divide-surface-container">
                      {filteredDisposalBatches.length === 0 ? (
                        <div className="p-2.5 text-xs text-outline text-center">Không tìm thấy lô thuốc phù hợp.</div>
                      ) : (
                        filteredDisposalBatches.map((b) => {
                          const isExp = new Date(b.expiryDate).getTime() <= new Date().setHours(23, 59, 59, 999);
                          return (
                            <button
                              key={b.batchId}
                              type="button"
                              onMouseDown={(e) => {
                                e.preventDefault();
                                setAddBatchId(b.batchId);
                                setBatchSearch(`${b.batchNumber} — ${b.drugName} (Tồn: ${b.quantityOnHand})`);
                                setAddQty(isExp ? b.quantityOnHand : 1);
                                setBatchDropdownOpen(false);
                              }}
                              className="w-full text-left px-3 py-2 hover:bg-surface-low text-xs flex items-center justify-between gap-2 cursor-pointer"
                            >
                              <div className="truncate">
                                <span className="font-mono-data font-bold text-primary">{b.batchNumber}</span> — {b.drugName}
                              </div>
                              <div className="shrink-0 text-[11px] font-mono-data text-outline">
                                Tồn: <strong>{b.quantityOnHand}</strong> • HSD: {formatDate(b.expiryDate)}
                                {isExp && <span className="ml-1 text-rose-600 font-bold">(Hết hạn)</span>}
                              </div>
                            </button>
                          );
                        })
                      )}
                    </div>
                  )}
                </div>
                <NumberInput
                  min={1}
                  fallbackValue={1}
                  value={addQty}
                  onValueChange={(val) => setAddQty(Math.max(1, val))}
                  className="col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <button
                  type="button"
                  onClick={() => {
                    let target = batchMap.get(addBatchId);
                    if (!target && batchSearch.trim()) {
                      const q = batchSearch.trim().toLowerCase();
                      target = batches.find(
                        (b) =>
                          b.batchNumber.toLowerCase() === q ||
                          `${b.batchNumber} — ${b.drugName}`.toLowerCase().startsWith(q)
                      );
                    }
                    if (!target) {
                      toast.warning('Vui lòng chọn hoặc gõ đúng mã lô thuốc cần hủy.');
                      return;
                    }
                    if (lines.some((l) => l.batchId === target!.batchId)) return;
                    setLines((prev) => [
                      ...prev,
                      { batchId: target!.batchId, disposedQuantity: addQty, historicalCostPrice: target!.historicalCostPrice },
                    ]);
                    setAddBatchId(0);
                    setBatchSearch('');
                    setAddQty(1);
                  }}
                  className="col-span-3 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
                >
                  + Thêm lô
                </button>
              </div>
            )}

            <div className="border border-border-hairline rounded-lg overflow-hidden">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-surface-low text-outline uppercase text-[10px]">
                    <th className="py-2 px-3">Lô thuốc</th>
                    <th className="py-2 px-3 text-right">SL Hủy</th>
                    <th className="py-2 px-3 text-right">Giá vốn</th>
                    <th className="py-2 px-3 text-right">Thiệt hại</th>
                    {isEditable && <th className="py-2 px-2" />}
                  </tr>
                </thead>
                <tbody className="divide-y divide-surface-container">
                  {lines.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="py-5 text-center text-outline">Chưa có lô thuốc nào.</td>
                    </tr>
                  ) : (
                    lines.map((l, idx) => {
                      const b = batchMap.get(l.batchId);
                      return (
                        <tr key={`${l.batchId}-${idx}`}>
                          <td className="py-2 px-3">
                            <span className="font-mono-data font-bold text-primary mr-1.5">{b?.batchNumber || `#${l.batchId}`}</span>
                            <span>{b?.drugName}</span>
                          </td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(l.disposedQuantity)}</td>
                          <td className="py-2 px-3 text-right font-mono-data">{formatVnd(l.historicalCostPrice)}</td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold text-error">
                            {formatVnd(l.disposedQuantity * l.historicalCostPrice)}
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

            <div className="flex flex-wrap gap-2">
              {isEditable && (
                <>
                  <button
                    type="button"
                    disabled={saveDraftMutation.isPending}
                    onClick={() => saveDraftMutation.mutate()}
                    className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer"
                  >
                    <Save className="w-3.5 h-3.5 text-primary" />
                    <span>{selectedId ? 'Cập nhật nháp' : 'Lưu nháp'}</span>
                  </button>
                  {selectedId && (
                    <>
                      <button
                        type="button"
                        disabled={!isAdmin || approveMutation.isPending}
                        onClick={() => approveMutation.mutate()}
                        className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-45 disabled:cursor-not-allowed"
                      >
                        <CheckCircle className="w-3.5 h-3.5" />
                        <span>Duyệt xuất hủy (Admin)</span>
                      </button>
                      <button
                        type="button"
                        onClick={() => cancelMutation.mutate()}
                        className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold cursor-pointer"
                      >
                        <XCircle className="w-3.5 h-3.5" />
                        <span>Hủy nháp</span>
                      </button>
                    </>
                  )}
                </>
              )}
              {(selectedId !== null || lines.length > 0) && (
                <button
                  type="button"
                  onClick={handlePrintDisposal}
                  className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-low cursor-pointer ml-auto"
                >
                  <Printer className="w-3.5 h-3.5 text-primary" />
                  <span>In biên bản xuất</span>
                </button>
              )}
            </div>
            </div>
          </Modal>
        </div>
      )}

      {showAdjustModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/45 p-4">
          <div className="w-full max-w-2xl rounded-xl bg-surface-lowest border border-border-hairline shadow-xl overflow-hidden">
            <div className="flex items-center justify-between px-5 py-3.5 border-b border-surface-container bg-surface-low">
              <div className="flex items-center gap-2">
                <Scale className="w-4 h-4 text-amber-600" />
                <h3 className="font-headline text-sm font-bold text-on-surface">
                  Xác nhận Cân bằng kho theo thực tế ({varianceRows.length} lô lệch)
                </h3>
              </div>
              <button
                type="button"
                onClick={() => setShowAdjustModal(false)}
                className="p-1 rounded hover:bg-surface-container text-on-surface-variant cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            <div className="p-5 space-y-4 max-h-[75vh] overflow-y-auto">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Mã phiếu điều chỉnh *</label>
                  <input
                    type="text"
                    value={adjCode}
                    onChange={(e) => setAdjCode(e.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold mb-1">Ngày điều chỉnh *</label>
                  <DateInputVi
                    value={adjDate}
                    onChange={setAdjDate}
                    className="w-full"
                  />
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-semibold mb-1">Lý do cân bằng kho *</label>
                <input
                  type="text"
                  value={adjReason}
                  onChange={(e) => setAdjReason(e.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              <div>
                <label className="block text-[11px] font-semibold mb-1">Ghi chú</label>
                <input
                  type="text"
                  value={adjNotes}
                  onChange={(e) => setAdjNotes(e.target.value)}
                  placeholder="Ghi chú thêm (tùy chọn)..."
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              <div className="border border-border-hairline rounded-lg overflow-hidden">
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-surface-low text-outline uppercase text-[10px]">
                      <th className="py-2 px-3">Mã lô</th>
                      <th className="py-2 px-3">Tên thuốc</th>
                      <th className="py-2 px-3 text-right">Sổ sách</th>
                      <th className="py-2 px-3 text-right">Thực tế</th>
                      <th className="py-2 px-3 text-right">Chênh lệch</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {varianceRows.map((r) => {
                      const diff = r.actualQuantity - r.bookQuantity;
                      return (
                        <tr key={r.batchId}>
                          <td className="py-2 px-3 font-mono-data font-bold text-primary">{r.batchNumber}</td>
                          <td className="py-2 px-3">{r.drugName}</td>
                          <td className="py-2 px-3 text-right font-mono-data">{formatNumber(r.bookQuantity)}</td>
                          <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(r.actualQuantity)}</td>
                          <td className={cn('py-2 px-3 text-right font-mono-data font-bold', diff < 0 ? 'text-error' : 'text-tertiary')}>
                            {diff > 0 ? `+${formatNumber(diff)}` : formatNumber(diff)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="flex items-center justify-end gap-2 px-5 py-3.5 border-t border-surface-container bg-surface-low">
              <button
                type="button"
                onClick={() => setShowAdjustModal(false)}
                className="h-9 px-4 rounded-md border border-input-border bg-surface-lowest text-xs font-semibold hover:bg-surface-container cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="button"
                disabled={adjustStockMutation.isPending}
                onClick={() => adjustStockMutation.mutate()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
              >
                <Scale className="w-3.5 h-3.5" />
                <span>{adjustStockMutation.isPending ? 'Đang cân bằng...' : 'Xác nhận cân bằng kho'}</span>
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
