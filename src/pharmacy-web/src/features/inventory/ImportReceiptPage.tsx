import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, CheckCircle, Plus, Save, Trash2, XCircle } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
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
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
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
  status: DocumentStatus;
  notes: string | null;
  items: ImportReceiptItemDto[];
}

interface WorkingImportLine {
  drugId: number;
  batchNumber: string;
  manufactureDate: string;
  expiryDate: string;
  quantity: number;
  unitImportPrice: number;
}

export function ImportReceiptPage() {
  const qc = useQueryClient();

  const [filterFrom, setFilterFrom] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterStatus, setFilterStatus] = useState<string>('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<DocumentStatus>('Draft');
  const [receiptCode, setReceiptCode] = useState(`PNK-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(toIsoDateInput(new Date()));
  const [supplierId, setSupplierId] = useState<number>(0);
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<WorkingImportLine[]>([]);
  const [error, setError] = useState<string | null>(null);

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

  const isEditable = currentStatus === 'Draft';
  const totalAmount = useMemo(
    () => lines.reduce((sum, l) => sum + l.quantity * l.unitImportPrice, 0),
    [lines]
  );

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
    setNotes('');
    setLines([]);
    setError(null);
  };

  const selectReceipt = (r: ImportReceiptDto) => {
    setSelectedId(r.id);
    setCurrentStatus(r.status);
    setReceiptCode(r.importReceiptCode);
    setDocumentDate(toIsoDateInput(new Date(r.documentDate)));
    setSupplierId(r.supplierId);
    setNotes(r.notes || '');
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
        notes: notes.trim() || null,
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

  const columns: DataTableColumn<ImportReceiptDto>[] = [
    {
      key: 'code',
      header: 'Mã Phiếu',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.importReceiptCode}</span>,
    },
    {
      key: 'supplier',
      header: 'Nhà cung cấp',
      render: (r) => <span className="text-xs font-medium">{supplierMap.get(r.supplierId) || `NCC #${r.supplierId}`}</span>,
    },
    {
      key: 'date',
      header: 'Ngày lập',
      render: (r) => <span className="font-mono-data text-xs">{formatDate(r.documentDate)}</span>,
    },
    {
      key: 'total',
      header: 'Tổng tiền',
      align: 'right',
      render: (r) => (
        <span className="font-mono-data font-bold">
          {formatVnd(r.items.reduce((sum, i) => sum + i.quantity * i.unitImportPrice, 0))}
        </span>
      ),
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

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Nhập kho [Master-Detail #1]</h2>
        </div>
        <button
          type="button"
          onClick={startNew}
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-container cursor-pointer"
        >
          <Plus className="w-4 h-4" /> Tạo phiếu nhập mới
        </button>
      </div>

      {/* Filter */}
      <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <input
          type="date"
          value={filterFrom}
          onChange={(e) => setFilterFrom(e.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data"
        />
        <span className="text-xs text-outline">đến</span>
        <input
          type="date"
          value={filterTo}
          onChange={(e) => setFilterTo(e.target.value)}
          className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data"
        />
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
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        {/* Master List */}
        <div className="lg:col-span-5">
          <DataTable
            columns={columns}
            data={receipts}
            rowKey={(r) => r.id}
            loading={isLoading}
            onRowClick={selectReceipt}
            rowClassName={(r) => (selectedId === r.id ? 'bg-secondary-fixed/25' : '')}
            pageSize={10}
          />
        </div>

        {/* Detail Editor */}
        <div className="lg:col-span-7 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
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
              Tổng: {formatVnd(totalAmount)}
            </div>
          </div>

          <FormErrorBanner message={error} />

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
              <input
                type="date"
                disabled={!isEditable}
                value={documentDate}
                onChange={(e) => setDocumentDate(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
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
                <input
                  type="number"
                  min={1}
                  value={lineQty}
                  onChange={(e) => setLineQty(Number(e.target.value))}
                  placeholder="SL"
                  className="sm:col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                />
                <input
                  type="number"
                  min={1}
                  value={linePrice}
                  onChange={(e) => setLinePrice(Number(e.target.value))}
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
                  <input
                    type="date"
                    value={lineMfgDate}
                    onChange={(e) => setLineMfgDate(e.target.value)}
                    className="flex-1 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
                  />
                </div>
                <div className="sm:col-span-5 flex items-center gap-1.5 text-xs">
                  <span className="text-outline shrink-0">HSD:</span>
                  <input
                    type="date"
                    value={lineExpDate}
                    onChange={(e) => setLineExpDate(e.target.value)}
                    className="flex-1 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data"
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
                        <td className="py-2 px-3 font-mono-data font-bold text-primary">{l.batchNumber}</td>
                        <td className="py-2 px-3 font-mono-data text-[11px]">
                          {formatDate(l.manufactureDate)} → {formatDate(l.expiryDate)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(l.quantity)}</td>
                        <td className="py-2 px-3 text-right font-mono-data">{formatVnd(l.unitImportPrice)}</td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">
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
          </div>
        </div>
      </div>
    </div>
  );
}
