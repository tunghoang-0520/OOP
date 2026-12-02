import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, FileSpreadsheet, FolderKanban, Lock, Plus, Search, Unlock, Upload } from 'lucide-react';
import { toast } from 'sonner';
import { apiDownload, apiGet, apiPatch, apiPost, apiPostForm, apiPut, ApiError } from '../../lib/apiClient';
import { formatDate, formatNumber, formatVnd, type CustomerTier } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { Modal } from '../../components/ui/Modal';
import { useAuth } from '../../context/AuthContext';

interface CustomerGroupDto {
  id: number;
  groupCode: string;
  groupName: string;
  description: string | null;
  isActive: boolean;
}

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  customerGroupId: number | null;
  customerGroupName?: string | null;
  dateOfBirth: string | null;
  gender: number | null;
  address: string | null;
  citizenId: string | null;
  healthInsuranceNumber: string | null;
  allergyNotes: string | null;
  currentDebt: number;
  loyaltyPoints: number;
  memberTier: CustomerTier;
  isActive: boolean;
}

interface ImportCustomersResponse {
  importedCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  errors?: Array<{ row?: number; customerCode?: string; message?: string } | string>;
}

function formatGenderLabel(gender: number | null | undefined): string {
  switch (gender) {
    case 1:
      return 'Nam';
    case 2:
      return 'Nữ';
    case 3:
      return 'Khác';
    default:
      return '—';
  }
}

export function CustomerCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'Pharmacist');
  const qc = useQueryClient();
  const importInputRef = useRef<HTMLInputElement | null>(null);
  const [isExporting, setIsExporting] = useState(false);

  const [keyword, setKeyword] = useState('');
  const [tierFilter, setTierFilter] = useState('');
  const [customerGroupFilter, setCustomerGroupFilter] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [groupModalOpen, setGroupModalOpen] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [customerCode, setCustomerCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [customerGroupId, setCustomerGroupId] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('');
  const [gender, setGender] = useState('');
  const [address, setAddress] = useState('');
  const [citizenId, setCitizenId] = useState('');
  const [healthInsuranceNumber, setHealthInsuranceNumber] = useState('');
  const [allergyNotes, setAllergyNotes] = useState('');
  const [currentDebt, setCurrentDebt] = useState(0);
  const [selectedTier, setSelectedTier] = useState<CustomerTier>('Standard');
  const [selectedPoints, setSelectedPoints] = useState(0);
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: customerGroups = [] } = useQuery({
    queryKey: ['customer-groups'],
    queryFn: () => apiGet<CustomerGroupDto[]>('/api/customers/groups?includeInactive=true'),
  });

  const activeGroups = customerGroups.filter((g) => g.isActive);
  const groupNameMap = new Map(customerGroups.map((g) => [g.id, g.groupName]));

  const { data: customers = [], isLoading } = useQuery({
    queryKey: ['customers', keyword, tierFilter, customerGroupFilter, includeInactive],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (tierFilter) p.set('tier', tierFilter);
      if (customerGroupFilter) p.set('customerGroupId', customerGroupFilter);
      if (includeInactive) p.set('includeInactive', 'true');
      return apiGet<CustomerDto[]>(`/api/customers?${p.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setCustomerCode('');
    setFullName('');
    setPhoneNumber('');
    setCustomerGroupId('');
    setDateOfBirth('');
    setGender('');
    setAddress('');
    setCitizenId('');
    setHealthInsuranceNumber('');
    setAllergyNotes('');
    setCurrentDebt(0);
    setSelectedTier('Standard');
    setSelectedPoints(0);
    setSelectedIsActive(true);
    setError(null);
  };

  const selectCustomer = (c: CustomerDto) => {
    setSelectedId(c.id);
    setCustomerCode(c.customerCode);
    setFullName(c.fullName);
    setPhoneNumber(c.phoneNumber || '');
    setCustomerGroupId(c.customerGroupId ? String(c.customerGroupId) : '');
    setDateOfBirth(c.dateOfBirth ? c.dateOfBirth.slice(0, 10) : '');
    setGender(c.gender ? String(c.gender) : '');
    setAddress(c.address || '');
    setCitizenId(c.citizenId || '');
    setHealthInsuranceNumber(c.healthInsuranceNumber || '');
    setAllergyNotes(c.allergyNotes || '');
    setCurrentDebt(c.currentDebt ?? 0);
    setSelectedTier(c.memberTier);
    setSelectedPoints(c.loyaltyPoints ?? 0);
    setSelectedIsActive(c.isActive);
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !customerCode.trim()) throw new Error('Mã khách hàng không được để trống.');
      if (!fullName.trim()) throw new Error('Họ tên khách hàng không được để trống.');

      const profilePayload = {
        fullName: fullName.trim(),
        phoneNumber: phoneNumber.trim() || null,
        customerGroupId: customerGroupId ? Number(customerGroupId) : null,
        dateOfBirth: dateOfBirth || null,
        gender: gender ? Number(gender) : null,
        address: address.trim() || null,
        citizenId: citizenId.trim() || null,
        healthInsuranceNumber: healthInsuranceNumber.trim() || null,
        allergyNotes: allergyNotes.trim() || null,
      };

      if (selectedId) {
        await apiPut(`/api/customers/${selectedId}`, profilePayload);
      } else {
        await apiPost('/api/customers', {
          customerCode: customerCode.trim(),
          ...profilePayload,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật khách hàng thành công.' : 'Thêm khách hàng thành công.');
      qc.invalidateQueries({ queryKey: ['customers'] });
      if (!selectedId) startNew();
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu khách hàng.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) => apiPatch(`/api/customers/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khách hàng.');
      qc.invalidateQueries({ queryKey: ['customers'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  const handleExport = async () => {
    try {
      setIsExporting(true);
      const p = new URLSearchParams();
      p.set('format', 'xlsx');
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (tierFilter) p.set('tier', tierFilter);
      if (customerGroupFilter) p.set('customerGroupId', customerGroupFilter);
      if (includeInactive) p.set('includeInactive', 'true');
      await apiDownload(`/api/customers/export?${p.toString()}`, 'danh-muc-khach-hang.xlsx');
      toast.success('Đã xuất tệp Excel danh mục khách hàng.');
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
      return apiPostForm<ImportCustomersResponse>('/api/customers/import', formData);
    },
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['customers'] });
      const created = res?.importedCount ?? 0;
      const updated = res?.updatedCount ?? 0;
      const skipped = res?.skippedCount ?? 0;
      toast.success(`Nhập danh mục KH hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`);
      if (res?.errors && res.errors.length > 0) {
        const firstErr = res.errors[0];
        const msg = typeof firstErr === 'string' ? firstErr : firstErr?.message || 'Lỗi dữ liệu';
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${msg}`);
      }
    },
    onError: (err) => {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp KH.');
    },
  });

  const columns: DataTableColumn<CustomerDto>[] = [
    {
      key: 'code',
      header: 'Mã KH',
      render: (c) => (
        <div>
          <span className="font-mono-data font-bold text-primary">{c.customerCode}</span>
          {(c.customerGroupName || (c.customerGroupId ? groupNameMap.get(c.customerGroupId) : null)) && (
            <div className="text-[10px] text-outline mt-0.5">
              {c.customerGroupName || groupNameMap.get(c.customerGroupId!)}
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Họ tên & Hồ sơ GPP',
      render: (c) => (
        <div className="space-y-0.5">
          <div className="font-semibold text-on-surface flex items-center gap-1.5">
            <span>{c.fullName}</span>
            {c.gender && (
              <span className="text-[10px] font-normal text-outline">({formatGenderLabel(c.gender)})</span>
            )}
          </div>
          <div className="text-[11px] text-outline flex flex-wrap gap-x-2">
            <span>{c.phoneNumber || '—'}</span>
            {c.dateOfBirth && <span>• NS: {formatDate(c.dateOfBirth)}</span>}
            {c.citizenId && <span className="font-mono-data">• CCCD: {c.citizenId}</span>}
            {c.healthInsuranceNumber && <span className="font-mono-data">• BHYT: {c.healthInsuranceNumber}</span>}
          </div>
          {c.allergyNotes && (
            <div className="inline-flex items-center gap-1 text-[10px] font-semibold text-error bg-error-container/50 px-1.5 py-0.5 rounded">
              <AlertTriangle className="w-3 h-3 shrink-0" />
              <span>Dị ứng: {c.allergyNotes}</span>
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'tier',
      header: 'Hạng / Điểm / Công nợ',
      render: (c) => (
        <div className="space-y-1">
          <div className="flex items-center gap-2">
            <StatusBadge
              label={c.memberTier}
              tone={c.memberTier === 'VIP' ? 'danger' : c.memberTier === 'Gold' ? 'warning' : c.memberTier === 'Silver' ? 'mint' : 'neutral'}
            />
            <span className="font-mono-data text-xs font-bold">{formatNumber(c.loyaltyPoints)} đ</span>
          </div>
          {c.currentDebt > 0 && (
            <div className="text-[11px] font-mono-data font-semibold text-error">
              Nợ: {formatVnd(c.currentDebt)}
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (c) => <StatusBadge label={c.isActive ? 'Hoạt động' : 'Đã khóa'} tone={c.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Khách hàng</h2>
        </div>
        <div className="flex items-center gap-2">
          <button
            type="button"
            disabled={isExporting}
            onClick={handleExport}
            className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest hover:border-primary text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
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
                className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest hover:border-primary text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
              >
                <Upload className="w-4 h-4 text-primary" />
                <span>{importMutation.isPending ? 'Đang nhập...' : 'Nhập CSV/Excel'}</span>
              </button>
            </>
          )}
          <button
            type="button"
            onClick={() => setGroupModalOpen(true)}
            className="h-9 px-3.5 rounded-md border border-input-border bg-surface-lowest hover:border-primary text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer"
          >
            <FolderKanban className="w-4 h-4 text-primary" />
            <span>QL Nhóm KH ({customerGroups.length})</span>
          </button>
        </div>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm SĐT, CCCD, BHYT, mã KH, họ tên..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
        <select
          value={customerGroupFilter}
          onChange={(e) => setCustomerGroupFilter(e.target.value)}
          className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs"
        >
          <option value="">Tất cả nhóm KH</option>
          {activeGroups.map((g) => (
            <option key={g.id} value={String(g.id)}>
              {g.groupName}
            </option>
          ))}
        </select>
        <select
          value={tierFilter}
          onChange={(e) => setTierFilter(e.target.value)}
          className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs"
        >
          <option value="">Tất cả hạng</option>
          <option value="Standard">Standard</option>
          <option value="Silver">Silver</option>
          <option value="Gold">Gold</option>
          <option value="VIP">VIP</option>
        </select>
        <label className="inline-flex items-center gap-1.5 text-xs cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Hiện đã khóa</span>
        </label>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={customers}
            rowKey={(c) => c.id}
            loading={isLoading}
            onRowClick={selectCustomer}
            rowClassName={(c) => (selectedId === c.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa KH #${selectedId}` : 'Thêm khách hàng'}</h3>
            {canEdit && (
              <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
                <Plus className="w-3.5 h-3.5" /> Mới
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          {selectedId && (
            <div className="p-2.5 rounded-lg bg-surface-low border border-border-hairline flex items-center justify-between text-xs">
              <div className="flex items-center gap-2">
                <StatusBadge
                  label={selectedTier}
                  tone={selectedTier === 'VIP' ? 'danger' : selectedTier === 'Gold' ? 'warning' : selectedTier === 'Silver' ? 'mint' : 'neutral'}
                />
                <span className="font-mono-data font-bold">{formatNumber(selectedPoints)} điểm</span>
              </div>
              <div className="font-mono-data text-[11px]">
                Công nợ: <span className={currentDebt > 0 ? 'font-bold text-error' : 'font-semibold text-on-surface'}>{formatVnd(currentDebt)}</span>
              </div>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã KH *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={customerCode}
                onChange={(e) => setCustomerCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Nhóm khách hàng</label>
              <select
                disabled={!canEdit}
                value={customerGroupId}
                onChange={(e) => setCustomerGroupId(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
              >
                <option value="">-- Chọn nhóm KH --</option>
                {activeGroups.map((g) => (
                  <option key={g.id} value={String(g.id)}>
                    {g.groupName}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Họ tên *</label>
            <input type="text" disabled={!canEdit} value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số điện thoại</label>
              <input type="text" disabled={!canEdit} value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Giới tính</label>
              <select
                disabled={!canEdit}
                value={gender}
                onChange={(e) => setGender(e.target.value)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low"
              >
                <option value="">-- Chưa chọn --</option>
                <option value="1">Nam</option>
                <option value="2">Nữ</option>
                <option value="3">Khác</option>
              </select>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày sinh</label>
              <input type="date" disabled={!canEdit} value={dateOfBirth} onChange={(e) => setDateOfBirth(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Công nợ hiện tại</label>
              <input
                type="text"
                disabled
                value={formatVnd(currentDebt)}
                className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-low text-on-surface"
              />
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số CCCD</label>
              <input type="text" disabled={!canEdit} value={citizenId} onChange={(e) => setCitizenId(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số thẻ BHYT</label>
              <input type="text" disabled={!canEdit} value={healthInsuranceNumber} onChange={(e) => setHealthInsuranceNumber(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Địa chỉ</label>
            <input type="text" disabled={!canEdit} value={address} onChange={(e) => setAddress(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1 text-error">Ghi chú dị ứng / Tiền sử dị ứng (GPP)</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={allergyNotes}
              onChange={(e) => setAllergyNotes(e.target.value)}
              placeholder="Ví dụ: Dị ứng Penicillin, Aspirin..."
              className="w-full px-2.5 py-1.5 rounded border border-input-border text-xs resize-none"
            />
          </div>

          {canEdit && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khách hàng'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-9 px-3 rounded-md border border-input-border text-xs font-semibold inline-flex items-center gap-1 cursor-pointer"
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5 text-error" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>

      <CustomerGroupManagerModal
        open={groupModalOpen}
        onClose={() => setGroupModalOpen(false)}
        groups={customerGroups}
        canEdit={canEdit}
      />
    </div>
  );
}

function CustomerGroupManagerModal({
  open,
  onClose,
  groups,
  canEdit,
}: {
  open: boolean;
  onClose: () => void;
  groups: CustomerGroupDto[];
  canEdit: boolean;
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
      if (!editId && !code.trim()) throw new Error('Mã nhóm KH không được để trống.');
      if (!name.trim()) throw new Error('Tên nhóm KH không được để trống.');
      if (editId) {
        await apiPut(`/api/customers/groups/${editId}`, {
          groupName: name.trim(),
          description: desc.trim() || null,
        });
      } else {
        await apiPost('/api/customers/groups', {
          groupCode: code.trim(),
          groupName: name.trim(),
          description: desc.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(editId ? 'Cập nhật nhóm khách hàng thành công.' : 'Thêm nhóm khách hàng thành công.');
      qc.invalidateQueries({ queryKey: ['customer-groups'] });
      qc.invalidateQueries({ queryKey: ['customers'] });
      reset();
    },
    onError: (e) => setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu nhóm khách hàng.'),
  });

  const toggleGroup = useMutation({
    mutationFn: (g: CustomerGroupDto) =>
      apiPatch(`/api/customers/groups/${g.id}/active`, { isActive: !g.isActive }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhóm khách hàng.');
      qc.invalidateQueries({ queryKey: ['customer-groups'] });
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quản lý Nhóm Khách hàng"
      subtitle="Thêm mới, chỉnh sửa hoặc khóa/mở khóa nhóm phân loại khách hàng."
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={err} />

        {canEdit && (
          <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end bg-surface-low p-3 rounded-lg">
            <div className="sm:col-span-3">
              <label className="block text-[11px] font-semibold mb-1">Mã nhóm *</label>
              <input
                type="text"
                disabled={Boolean(editId)}
                value={code}
                onChange={(e) => setCode(e.target.value)}
                placeholder="NKH04"
                className="w-full h-8 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest disabled:bg-surface-container"
              />
            </div>
            <div className="sm:col-span-4">
              <label className="block text-[11px] font-semibold mb-1">Tên nhóm *</label>
              <input
                type="text"
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Khách BHYT..."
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
                className="flex-1 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-50"
              >
                {editId ? 'Lưu' : 'Thêm'}
              </button>
              {editId && (
                <button type="button" onClick={reset} className="px-2 h-8 rounded border border-input-border text-xs cursor-pointer">
                  Hủy
                </button>
              )}
            </div>
          </div>
        )}

        <div className="divide-y divide-surface-container border border-border-hairline rounded-lg overflow-hidden">
          {groups.length === 0 ? (
            <div className="px-3.5 py-6 text-center text-xs text-outline">Chưa có nhóm khách hàng nào.</div>
          ) : (
            groups.map((g) => (
              <div key={g.id} className="px-3.5 py-2.5 flex items-center justify-between gap-2 text-xs bg-surface-lowest hover:bg-surface-low/50">
                <div>
                  <span className="font-mono-data font-bold text-primary mr-2">{g.groupCode}</span>
                  <span className="font-semibold text-on-surface">{g.groupName}</span>
                  {g.description && <span className="text-outline ml-2">— {g.description}</span>}
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <StatusBadge label={g.isActive ? 'Hoạt động' : 'Đã khóa'} tone={g.isActive ? 'safe' : 'neutral'} />
                  {canEdit && (
                    <>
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
                    </>
                  )}
                </div>
              </div>
            ))
          )}
        </div>
      </div>
    </Modal>
  );
}
