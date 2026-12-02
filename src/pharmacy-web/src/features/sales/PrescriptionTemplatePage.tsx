import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ClipboardList, Lock, Plus, Search, Trash2, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface DrugOptionDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
}

export interface PrescriptionTemplateItemDto {
  id?: number;
  drugId: number;
  drugCode?: string | null;
  drugName?: string | null;
  unit?: string | null;
  quantity: number;
  dosageInstruction: string | null;
}

export interface PrescriptionTemplateDto {
  id: number;
  templateCode: string;
  templateName: string;
  diagnosis: string | null;
  notes: string | null;
  isActive: boolean;
  items?: PrescriptionTemplateItemDto[];
}

interface TemplateItemDraft {
  key: number;
  drugId: string;
  quantity: string;
  dosageInstruction: string;
}

function createEmptyItem(key: number): TemplateItemDraft {
  return {
    key,
    drugId: '',
    quantity: '1',
    dosageInstruction: '',
  };
}

export function PrescriptionTemplatePage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'Pharmacist');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [templateCode, setTemplateCode] = useState('');
  const [templateName, setTemplateName] = useState('');
  const [diagnosis, setDiagnosis] = useState('');
  const [notes, setNotes] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [nextRowKey, setNextRowKey] = useState(2);
  const [items, setItems] = useState<TemplateItemDraft[]>([createEmptyItem(1)]);
  const [error, setError] = useState<string | null>(null);

  const { data: templates = [], isLoading } = useQuery({
    queryKey: ['prescription-templates', keyword, includeInactive],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (includeInactive) p.set('includeInactive', 'true');
      const qs = p.toString();
      return apiGet<PrescriptionTemplateDto[]>(qs ? `/api/prescription-templates?${qs}` : '/api/prescription-templates');
    },
  });

  const { data: drugs = [] } = useQuery({
    queryKey: ['prescription-template-drugs'],
    queryFn: () => apiGet<DrugOptionDto[]>('/api/catalog/drugs'),
  });

  const startNew = () => {
    setSelectedId(null);
    setTemplateCode('');
    setTemplateName('');
    setDiagnosis('');
    setNotes('');
    setSelectedIsActive(true);
    setItems([createEmptyItem(nextRowKey)]);
    setNextRowKey((k) => k + 1);
    setError(null);
  };

  const selectTemplate = (t: PrescriptionTemplateDto) => {
    setSelectedId(t.id);
    setTemplateCode(t.templateCode);
    setTemplateName(t.templateName);
    setDiagnosis(t.diagnosis || '');
    setNotes(t.notes || '');
    setSelectedIsActive(t.isActive);

    const mapped = (t.items ?? []).map((item, idx) => ({
      key: nextRowKey + idx,
      drugId: String(item.drugId),
      quantity: String(item.quantity),
      dosageInstruction: item.dosageInstruction || '',
    }));

    if (mapped.length > 0) {
      setItems(mapped);
      setNextRowKey((k) => k + mapped.length);
    } else {
      setItems([createEmptyItem(nextRowKey)]);
      setNextRowKey((k) => k + 1);
    }
    setError(null);
  };

  const addItemRow = () => {
    setItems((prev) => [...prev, createEmptyItem(nextRowKey)]);
    setNextRowKey((k) => k + 1);
  };

  const removeItemRow = (key: number) => {
    setItems((prev) => (prev.length <= 1 ? prev : prev.filter((row) => row.key !== key)));
  };

  const updateItemRow = (key: number, field: keyof Omit<TemplateItemDraft, 'key'>, value: string) => {
    setItems((prev) => prev.map((row) => (row.key === key ? { ...row, [field]: value } : row)));
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !templateCode.trim()) throw new Error('Mã đơn mẫu không được để trống.');
      if (!templateName.trim()) throw new Error('Tên đơn mẫu không được để trống.');
      if (items.length === 0) throw new Error('Đơn mẫu phải có ít nhất 1 thuốc.');

      const normalizedItems = items.map((row, idx) => {
        const drugId = Number(row.drugId);
        const quantity = Number(row.quantity);
        if (!row.drugId || !Number.isInteger(drugId) || drugId <= 0) {
          throw new Error(`Dòng thuốc #${idx + 1}: Vui lòng chọn thuốc.`);
        }
        if (!Number.isFinite(quantity) || quantity <= 0) {
          throw new Error(`Dòng thuốc #${idx + 1}: Số lượng phải lớn hơn 0.`);
        }
        return {
          drugId,
          quantity,
          dosageInstruction: row.dosageInstruction.trim() || null,
        };
      });

      const payload = {
        templateName: templateName.trim(),
        diagnosis: diagnosis.trim() || null,
        notes: notes.trim() || null,
        items: normalizedItems,
      };

      if (selectedId) {
        await apiPut(`/api/prescription-templates/${selectedId}`, payload);
      } else {
        await apiPost('/api/prescription-templates', {
          templateCode: templateCode.trim(),
          ...payload,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật đơn mẫu thành công.' : 'Tạo đơn mẫu thành công.');
      qc.invalidateQueries({ queryKey: ['prescription-templates'] });
      if (!selectedId) startNew();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu đơn thuốc mẫu.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/prescription-templates/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái đơn mẫu.');
      qc.invalidateQueries({ queryKey: ['prescription-templates'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  const columns: DataTableColumn<PrescriptionTemplateDto>[] = [
    {
      key: 'code',
      header: 'Mã mẫu',
      render: (t) => <span className="font-mono-data font-bold text-primary">{t.templateCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên đơn mẫu',
      render: (t) => (
        <div className="space-y-0.5">
          <div className="font-semibold text-on-surface">{t.templateName}</div>
          {t.items && (
            <div className="text-[11px] text-outline">{t.items.length} thuốc</div>
          )}
        </div>
      ),
    },
    {
      key: 'diagnosis',
      header: 'Chẩn đoán',
      render: (t) => <span className="text-xs text-on-surface">{t.diagnosis || '—'}</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (t) => <StatusBadge label={t.isActive ? 'Hoạt động' : 'Đã khóa'} tone={t.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Đơn thuốc mẫu</h2>
        <p className="text-xs text-outline">Thiết lập toa mẫu theo phác đồ/chẩn đoán để kê nhanh tại quầy bán hàng POS</p>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[260px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm theo mã mẫu, tên đơn mẫu, chẩn đoán..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Hiện đã khóa</span>
        </label>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-6">
          <DataTable
            columns={columns}
            data={templates}
            rowKey={(t) => t.id}
            loading={isLoading}
            onRowClick={selectTemplate}
            rowClassName={(t) => (selectedId === t.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-6 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <div className="flex items-center gap-2">
              <ClipboardList className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa đơn mẫu #${selectedId}` : 'Tạo đơn mẫu mới'}</h3>
            </div>
            {canEdit && (
              <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
                <Plus className="w-3.5 h-3.5" /> Mới
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã đơn mẫu *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={templateCode}
                onChange={(e) => setTemplateCode(e.target.value)}
                placeholder="VD: DTM001"
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Tên đơn mẫu *</label>
              <input
                type="text"
                disabled={!canEdit}
                value={templateName}
                onChange={(e) => setTemplateName(e.target.value)}
                placeholder="VD: Cảm cúm thông thường"
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low"
              />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Chẩn đoán</label>
            <input
              type="text"
              disabled={!canEdit}
              value={diagnosis}
              onChange={(e) => setDiagnosis(e.target.value)}
              placeholder="VD: Viêm họng cấp, sốt nhẹ..."
              className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Ghi chú</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Lưu ý dùng thuốc hoặc chống chỉ định..."
              className="w-full px-2.5 py-1.5 rounded border border-input-border text-xs resize-none disabled:bg-surface-low"
            />
          </div>

          <div className="space-y-2 pt-1">
            <div className="flex items-center justify-between">
              <label className="text-[11px] font-semibold text-on-surface">Danh sách thuốc trong đơn mẫu *</label>
              {canEdit && (
                <button
                  type="button"
                  onClick={addItemRow}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  <Plus className="w-3.5 h-3.5" /> Thêm thuốc
                </button>
              )}
            </div>

            <div className="space-y-2">
              {items.map((row, idx) => (
                <div key={row.key} className="p-2.5 rounded-lg bg-surface-low border border-border-hairline space-y-2">
                  <div className="flex items-center gap-2">
                    <span className="text-[11px] font-mono-data font-bold text-outline w-5 shrink-0">#{idx + 1}</span>
                    <select
                      disabled={!canEdit}
                      value={row.drugId}
                      onChange={(e) => updateItemRow(row.key, 'drugId', e.target.value)}
                      className="flex-1 h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
                    >
                      <option value="">-- Chọn thuốc --</option>
                      {drugs.map((d) => (
                        <option key={d.drugId} value={String(d.drugId)}>
                          {d.drugCode} - {d.drugName} ({d.unit})
                        </option>
                      ))}
                    </select>
                    <input
                      type="number"
                      min={1}
                      disabled={!canEdit}
                      value={row.quantity}
                      onChange={(e) => updateItemRow(row.key, 'quantity', e.target.value)}
                      title="Số lượng"
                      className="w-20 h-9 px-2 rounded border border-input-border text-xs font-mono-data text-right bg-surface-lowest disabled:bg-surface-low"
                    />
                    {canEdit && (
                      <button
                        type="button"
                        disabled={items.length <= 1}
                        onClick={() => removeItemRow(row.key)}
                        title="Xóa dòng"
                        className="h-9 w-9 rounded border border-input-border bg-surface-lowest hover:border-error text-error inline-flex items-center justify-center cursor-pointer disabled:opacity-40 disabled:cursor-not-allowed"
                      >
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    )}
                  </div>
                  <div className="pl-7">
                    <input
                      type="text"
                      disabled={!canEdit}
                      value={row.dosageInstruction}
                      onChange={(e) => updateItemRow(row.key, 'dosageInstruction', e.target.value)}
                      placeholder="Liều dùng (VD: Ngày 2 lần, mỗi lần 1 viên sau ăn)"
                      className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
                    />
                  </div>
                </div>
              ))}
            </div>
          </div>

          {canEdit && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Tạo đơn mẫu'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  disabled={toggleMutation.isPending}
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-9 px-3 rounded-md border border-input-border text-xs font-semibold inline-flex items-center gap-1 cursor-pointer disabled:opacity-60"
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5 text-error" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
