import { useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, FileSpreadsheet, FolderTree, Lock, Plus, Search, Unlock, Upload } from 'lucide-react';
import { toast } from 'sonner';
import { apiDownload, apiGet, apiPatch, apiPost, apiPostForm, apiPut, ApiError } from '../../lib/apiClient';
import { formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface SupplierGroupDto {
  id: number;
  groupCode: string;
  groupName: string;
  description: string | null;
  isActive: boolean;
}

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  supplierGroupId: number | null;
  contactPerson: string | null;
  paymentTermDays: number;
  taxCode: string | null;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  currentDebt: number;
  isActive: boolean;
}

interface ImportSuppliersResponse {
  importedCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  errors?: Array<{ row?: number; supplierCode?: string; message?: string } | string>;
}

const HIGH_DEBT_THRESHOLD = 50_000_000;

export function SupplierCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();
  const importInputRef = useRef<HTMLInputElement | null>(null);

  const [keyword, setKeyword] = useState('');
  const [supplierGroupFilter, setSupplierGroupFilter] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [groupModalOpen, setGroupModalOpen] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);
  const [isExporting, setIsExporting] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [supplierCode, setSupplierCode] = useState('');
  const [supplierName, setSupplierName] = useState('');
  const [supplierGroupId, setSupplierGroupId] = useState('');
  const [contactPerson, setContactPerson] = useState('');
  const [paymentTermDays, setPaymentTermDays] = useState('30');
  const [taxCode, setTaxCode] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [selectedDebt, setSelectedDebt] = useState(0);
  const [formError, setFormError] = useState<string | null>(null);

  const { data: supplierGroups = [] } = useQuery({
    queryKey: ['catalog-supplier-groups'],
    queryFn: () => apiGet<SupplierGroupDto[]>('/api/catalog/supplier-groups?includeInactive=true'),
  });

  const activeGroups = useMemo(() => supplierGroups.filter((g) => g.isActive), [supplierGroups]);
  const groupNameMap = useMemo(() => new Map(supplierGroups.map((g) => [g.id, g.groupName])), [supplierGroups]);

  const buildFilterParams = () => {
    const params = new URLSearchParams();
    if (keyword.trim()) params.set('keyword', keyword.trim());
    if (supplierGroupFilter) params.set('supplierGroupId', supplierGroupFilter);
    if (includeInactive) params.set('includeInactive', 'true');
    return params;
  };

  const { data: suppliers = [], isLoading } = useQuery({
    queryKey: ['catalog-suppliers', keyword, supplierGroupFilter, includeInactive],
    queryFn: () => {
      const params = buildFilterParams();
      return apiGet<SupplierDto[]>(`/api/catalog/suppliers?${params.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setSupplierCode('');
    setSupplierName('');
    setSupplierGroupId('');
    setContactPerson('');
    setPaymentTermDays('30');
    setTaxCode('');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setSelectedIsActive(true);
    setSelectedDebt(0);
    setFormError(null);
    setFormModalOpen(true);
  };

  const selectRow = (s: SupplierDto) => {
    setSelectedId(s.id);
    setSupplierCode(s.supplierCode);
    setSupplierName(s.supplierName);
    setSupplierGroupId(s.supplierGroupId ? String(s.supplierGroupId) : '');
    setContactPerson(s.contactPerson || '');
    setPaymentTermDays(String(s.paymentTermDays ?? 30));
    setTaxCode(s.taxCode || '');
    setPhoneNumber(s.phoneNumber || '');
    setEmail(s.email || '');
    setAddress(s.address || '');
    setSelectedIsActive(s.isActive);
    setSelectedDebt(s.currentDebt);
    setFormError(null);
    setFormModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !supplierCode.trim()) throw new Error('Mã nhà cung cấp không được để trống.');
      if (!supplierName.trim()) throw new Error('Tên nhà cung cấp không được để trống.');

      const parsedTermDays = Number(paymentTermDays);
      if (Number.isNaN(parsedTermDays) || parsedTermDays < 0 || !Number.isInteger(parsedTermDays)) {
        throw new Error('Kỳ hạn thanh toán phải là số nguyên không âm.');
      }

      const commonPayload = {
        supplierName: supplierName.trim(),
        supplierGroupId: supplierGroupId ? Number(supplierGroupId) : null,
        contactPerson: contactPerson.trim() || null,
        paymentTermDays: parsedTermDays,
        taxCode: taxCode.trim() || null,
        phoneNumber: phoneNumber.trim() || null,
        email: email.trim() || null,
        address: address.trim() || null,
      };

      if (selectedId) {
        await apiPut(`/api/catalog/suppliers/${selectedId}`, commonPayload);
      } else {
        await apiPost('/api/catalog/suppliers', {
          supplierCode: supplierCode.trim(),
          ...commonPayload,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật nhà cung cấp thành công.' : 'Thêm nhà cung cấp thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      setFormModalOpen(false);
    },
    onError: (err) => setFormError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lưu NCC.'),
  });

  const handleExport = async () => {
    try {
      setIsExporting(true);
      const params = buildFilterParams();
      await apiDownload(`/api/catalog/suppliers/export?${params.toString()}`, 'danh-muc-nha-cung-cap.xlsx');
      toast.success('Đã xuất tệp Excel danh mục nhà cung cấp.');
    } catch (err) {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể xuất Excel.');
    } finally {
      setIsExporting(false);
    }
  };

  const importMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<ImportSuppliersResponse>('/api/catalog/suppliers/import', formData);
    },
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      const created = res?.importedCount ?? 0;
      const updated = res?.updatedCount ?? 0;
      const skipped = res?.skippedCount ?? 0;
      toast.success(`Nhập danh mục NCC hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`);
      if (res?.errors && res.errors.length > 0) {
        const firstErr = res.errors[0];
        const msg = typeof firstErr === 'string' ? firstErr : firstErr?.message || 'Lỗi dữ liệu';
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${msg}`);
      }
    },
    onError: (err) => {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp NCC.');
    },
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/catalog/suppliers/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhà cung cấp.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (err) => toast.error(err instanceof ApiError ? err.message : 'Không thể đổi trạng thái.'),
  });

  const columns: DataTableColumn<SupplierDto>[] = [
    {
      key: 'code',
      header: 'Mã NCC',
      render: (r) => <span className="font-mono-data text-base font-bold text-primary">{r.supplierCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên nhà cung cấp',
      render: (r) => {
        const groupName = r.supplierGroupId ? groupNameMap.get(r.supplierGroupId) : null;
        return (
          <div>
            <div className="flex items-center gap-2 flex-wrap">
              <span className="text-base font-semibold text-on-surface">{r.supplierName}</span>
              {groupName && (
                <span className="px-2 py-0.5 rounded-md bg-surface-container text-xs font-medium text-on-surface-variant">
                  {groupName}
                </span>
              )}
            </div>
            <div className="text-xs text-outline mt-0.5">{r.address || 'Chưa cập nhật địa chỉ'}</div>
          </div>
        );
      },
    },
    {
      key: 'contact',
      header: 'Liên hệ / MST',
      render: (r) => (
        <div className="text-sm">
          <div className="font-medium text-on-surface">{r.contactPerson || '—'}</div>
          <div className="font-mono-data text-xs">{r.phoneNumber || '—'}</div>
          <div className="font-mono-data text-xs text-outline">MST: {r.taxCode || '—'}</div>
        </div>
      ),
    },
    {
      key: 'debt',
      header: 'Công nợ & Hạn thanh toán',
      align: 'right',
      render: (r) => {
        const termDays = r.paymentTermDays ?? 30;
        const hasDebt = r.currentDebt > 0;
        const isHighDebt = r.currentDebt >= HIGH_DEBT_THRESHOLD;
        const isUrgentTerm = hasDebt && termDays <= 15;
        return (
          <div className="flex flex-col items-end gap-0.5">
            <span className={cn('font-mono-data text-base font-bold', hasDebt ? 'text-error' : 'text-tertiary')}>
              {formatVnd(r.currentDebt)}
            </span>
            <span className="text-xs text-outline">Hạn thanh toán: {termDays} ngày</span>
            {(isHighDebt || isUrgentTerm) && (
              <StatusBadge
                label={isUrgentTerm ? 'Cảnh báo hạn ngắn' : 'Công nợ cao'}
                tone={isHighDebt ? 'danger' : 'warning'}
              />
            )}
          </div>
        );
      },
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => (
        <StatusBadge label={r.isActive ? 'Hoạt động' : 'Đã khóa'} tone={r.isActive ? 'safe' : 'neutral'} />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-2xl font-bold text-on-surface">Nhà cung cấp</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={isExporting}
            onClick={handleExport}
            className="h-10 px-3.5 rounded-lg border border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 text-sm font-semibold inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
          >
            <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
            <span>{isExporting ? 'Đang xuất...' : 'Xuất Excel'}</span>
          </button>
          {canEdit && (
            <>
              <input
                ref={importInputRef}
                type="file"
                accept=".xlsx,.csv"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) {
                    importMutation.mutate(file);
                    e.target.value = '';
                  }
                }}
              />
              <button
                type="button"
                disabled={importMutation.isPending}
                onClick={() => importInputRef.current?.click()}
                className="h-10 px-3.5 rounded-lg border border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 text-sm font-semibold inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
              >
                <Upload className="w-4 h-4 text-primary" />
                <span>{importMutation.isPending ? 'Đang nhập...' : 'Nhập tệp'}</span>
              </button>
              <button
                type="button"
                onClick={() => setGroupModalOpen(true)}
                className="h-10 px-3.5 rounded-lg border border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 text-sm font-semibold inline-flex items-center gap-2 cursor-pointer active:scale-[0.98] transition-all"
              >
                <FolderTree className="w-4 h-4 text-primary" />
                <span>Nhóm nhà cung cấp</span>
              </button>
              <button
                type="button"
                onClick={startNew}
                className="btn-primary-gradient btn-shine h-10 px-4 rounded-lg text-white text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98]"
              >
                <Plus className="w-4 h-4" />
                <span>Thêm nhà cung cấp</span>
              </button>
            </>
          )}
        </div>
      </div>

      <div className="bg-surface-lowest p-3.5 rounded-2xl border border-border-hairline shadow-clinical flex flex-wrap items-center gap-3 animate-intro-reveal">
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã NCC, tên nhà cung cấp, số điện thoại..."
            className="w-full h-11 pl-10 pr-3.5 bg-surface-low/50 border border-input-border rounded-xl text-base focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>
        <select
          value={supplierGroupFilter}
          onChange={(e) => setSupplierGroupFilter(e.target.value)}
          className="h-11 px-3.5 bg-surface-low/50 border border-input-border rounded-xl text-base focus:bg-surface-lowest focus:border-primary outline-none transition-all"
        >
          <option value="">Tất cả nhóm NCC</option>
          {supplierGroups.map((g) => (
            <option key={g.id} value={g.id}>
              {g.groupName}
              {!g.isActive ? ' — Đã khóa' : ''}
            </option>
          ))}
        </select>
        <label className="inline-flex items-center gap-2 text-base cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal">
        <DataTable
          columns={columns}
          data={suppliers}
          rowKey={(r) => r.id}
          loading={isLoading}
          onRowClick={selectRow}
          rowClassName={(r) => (selectedId === r.id && formModalOpen ? 'bg-secondary-fixed/25' : '')}
        />
      </div>

      <Modal
        open={formModalOpen}
        onClose={() => setFormModalOpen(false)}
        title={selectedId ? 'Sửa nhà cung cấp' : 'Thêm nhà cung cấp'}
        maxWidthClass="max-w-xl"
      >
        <div className="space-y-4">
          <FormErrorBanner message={formError} />

          {selectedId && selectedDebt > 0 && (
            <div
              className={cn(
                'p-3 rounded-xl border text-sm flex items-start gap-2.5',
                selectedDebt >= HIGH_DEBT_THRESHOLD || Number(paymentTermDays || 30) <= 15
                  ? 'bg-rose-50 border-rose-200 text-error'
                  : 'bg-amber-50 border-amber-200 text-amber-800'
              )}
            >
              <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
              <div>
                <div className="font-semibold">
                  Công nợ hiện tại: {formatVnd(selectedDebt)} · Hạn thanh toán: {Number(paymentTermDays || 30)} ngày
                </div>
                {(selectedDebt >= HIGH_DEBT_THRESHOLD || Number(paymentTermDays || 30) <= 15) && (
                  <div className="text-xs opacity-90 mt-0.5">
                    Lưu ý đối chiếu công nợ trước khi lập phiếu nhập mới.
                  </div>
                )}
              </div>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã NCC *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={supplierCode}
                onChange={(e) => setSupplierCode(e.target.value)}
                placeholder="NCC001"
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã số thuế</label>
              <input
                type="text"
                disabled={!canEdit}
                value={taxCode}
                onChange={(e) => setTaxCode(e.target.value)}
                placeholder="Nhập MST..."
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Tên nhà cung cấp *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={supplierName}
              onChange={(e) => setSupplierName(e.target.value)}
              placeholder="Nhập tên nhà cung cấp..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Nhóm NCC</label>
              <select
                disabled={!canEdit}
                value={supplierGroupId}
                onChange={(e) => setSupplierGroupId(e.target.value)}
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base bg-surface-lowest disabled:bg-surface-low focus:border-primary outline-none transition-all"
              >
                <option value="">-- Chưa phân nhóm --</option>
                {activeGroups.map((g) => (
                  <option key={g.id} value={g.id}>
                    {g.groupName}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Hạn thanh toán</label>
              <input
                type="number"
                min={0}
                disabled={!canEdit}
                value={paymentTermDays}
                onChange={(e) => setPaymentTermDays(e.target.value)}
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Người liên hệ</label>
            <input
              type="text"
              disabled={!canEdit}
              value={contactPerson}
              onChange={(e) => setContactPerson(e.target.value)}
              placeholder="Nhập tên người liên hệ..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Số điện thoại</label>
              <input
                type="tel"
                disabled={!canEdit}
                value={phoneNumber}
                onChange={(e) => setPhoneNumber(e.target.value)}
                placeholder="Nhập SĐT..."
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Email</label>
              <input
                type="email"
                disabled={!canEdit}
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="email@domain.com"
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Địa chỉ</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder="Nhập địa chỉ..."
              className="w-full p-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          {selectedId && (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Công nợ</label>
                <input
                  type="text"
                  disabled
                  value={formatVnd(selectedDebt)}
                  className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Trạng thái</label>
                <div className="h-11 flex items-center">
                  <StatusBadge label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'} tone={selectedIsActive ? 'safe' : 'neutral'} />
                </div>
              </div>
            </div>
          )}

          {canEdit && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => {
                  setFormError(null);
                  saveMutation.mutate();
                }}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm nhà cung cấp'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
                >
                  {selectedIsActive ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </Modal>

      <SupplierGroupManagerModal
        open={groupModalOpen}
        onClose={() => setGroupModalOpen(false)}
        groups={supplierGroups}
      />
    </div>
  );
}

function SupplierGroupManagerModal({
  open,
  onClose,
  groups,
}: {
  open: boolean;
  onClose: () => void;
  groups: SupplierGroupDto[];
}) {
  const qc = useQueryClient();
  const [editId, setEditId] = useState<number | null>(null);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');
  const [err, setErr] = useState<string | null>(null);

  const reset = () => {
    setEditId(null);
    setCode('');
    setName('');
    setDesc('');
    setErr(null);
  };

  const saveGroup = useMutation({
    mutationFn: async () => {
      if (!editId && !code.trim()) throw new Error('Mã nhóm NCC không được để trống.');
      if (!name.trim()) throw new Error('Tên nhóm NCC không được để trống.');
      if (editId) {
        await apiPut(`/api/catalog/supplier-groups/${editId}`, {
          groupName: name.trim(),
          description: desc.trim() || null,
        });
      } else {
        await apiPost('/api/catalog/supplier-groups', {
          groupCode: code.trim(),
          groupName: name.trim(),
          description: desc.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(editId ? 'Cập nhật nhóm NCC thành công.' : 'Thêm nhóm NCC mới thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-supplier-groups'] });
      reset();
    },
    onError: (e) => setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu nhóm NCC.'),
  });

  const toggleGroup = useMutation({
    mutationFn: (g: SupplierGroupDto) =>
      apiPatch(`/api/catalog/supplier-groups/${g.id}/active`, { isActive: !g.isActive }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhóm NCC.');
      qc.invalidateQueries({ queryKey: ['catalog-supplier-groups'] });
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quản lý Nhóm nhà cung cấp"
      subtitle="Thêm mới, chỉnh sửa hoặc khóa/mở khóa nhóm nhà cung cấp."
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={err} />

        <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end bg-surface-low p-3 rounded-lg">
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mã nhóm</label>
            <input
              type="text"
              disabled={Boolean(editId)}
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="NCC01"
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest disabled:bg-surface-container"
            />
          </div>
          <div className="sm:col-span-4">
            <label className="block text-[11px] font-semibold mb-1">Tên nhóm *</label>
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mô tả</label>
            <input
              type="text"
              value={desc}
              onChange={(e) => setDesc(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-2 flex gap-1">
            <button
              type="button"
              disabled={saveGroup.isPending}
              onClick={() => saveGroup.mutate()}
              className="flex-1 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
            >
              {editId ? 'Lưu' : 'Thêm'}
            </button>
            {editId && (
              <button
                type="button"
                onClick={reset}
                className="px-2 h-8 rounded border border-input-border text-xs cursor-pointer"
              >
                Hủy
              </button>
            )}
          </div>
        </div>

        <div className="divide-y divide-surface-container border border-border-hairline rounded-lg overflow-hidden">
          {groups.length === 0 ? (
            <div className="px-3.5 py-4 text-xs text-outline text-center">Chưa có nhóm nhà cung cấp nào.</div>
          ) : (
            groups.map((g) => (
              <div
                key={g.id}
                className="px-3.5 py-2.5 flex items-center justify-between gap-2 text-xs bg-surface-lowest hover:bg-surface-low/50"
              >
                <div>
                  <span className="font-mono-data font-bold text-primary mr-2">{g.groupCode}</span>
                  <span className="font-semibold text-on-surface">{g.groupName}</span>
                  {g.description && <span className="text-outline ml-2">— {g.description}</span>}
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <StatusBadge label={g.isActive ? 'Hoạt động' : 'Đã khóa'} tone={g.isActive ? 'safe' : 'neutral'} />
                  <button
                    type="button"
                    onClick={() => {
                      setEditId(g.id);
                      setCode(g.groupCode);
                      setName(g.groupName);
                      setDesc(g.description || '');
                      setErr(null);
                    }}
                    className="text-primary font-semibold hover:underline cursor-pointer"
                  >
                    Sửa
                  </button>
                  <button
                    type="button"
                    onClick={() => toggleGroup.mutate(g)}
                    className="text-on-surface-variant font-semibold hover:underline cursor-pointer"
                  >
                    {g.isActive ? 'Khóa' : 'Mở'}
                  </button>
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </Modal>
  );
}
